using Cratis.Arc.Commands;
using ExileAlmanac.Market.Leagues;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>What the collector last saw. Kept in memory; the prices themselves are events.</summary>
public sealed class PriceBoard : IDisposable
{
    readonly BehaviorSubject<PriceSource> _source = new(new(string.Empty, [], null, 0, true));
    readonly BehaviorSubject<ExchangeHour[]> _hours = new([]);

    /// <summary>Gets the state, again after every change.</summary>
    public IObservable<PriceSource> Source => _source;

    /// <summary>Gets the last day on the exchange in the followed league, oldest hour first, again after every change.</summary>
    public IObservable<ExchangeHour[]> Hours => _hours;

    /// <summary>Gets the leagues with trade in the last hour, the busiest first; empty until the exchange was reached.</summary>
    public IReadOnlyCollection<string> Leagues => _source.Value.Leagues;

    /// <summary>Changes the state.</summary>
    /// <param name="change">Gives the new state from the old.</param>
    public void Report(Func<PriceSource, PriceSource> change) => _source.OnNext(change(_source.Value));

    /// <summary>Adds an hour, and drops those more than a day older.</summary>
    /// <param name="hour">The hour.</param>
    public void Add(ExchangeHour hour) => _hours.OnNext([.. _hours.Value.Where(earlier => earlier.At > hour.At.AddDays(-1)), hour]);

    /// <summary>Forgets every hour, for another league.</summary>
    public void Clear() => _hours.OnNext([]);

    /// <inheritdoc/>
    public void Dispose()
    {
        _source.Dispose();
        _hours.Dispose();
    }
}

/// <summary>
/// Follows the currency exchange of one league. The first time it goes back a month, one hour per day, so a new almanac
/// starts with a history; after that it reads each hour once, when it is finished.
/// </summary>
public sealed class PriceCollector(
    IServiceScopeFactory scopes, PriceBoard board, TimeProvider clock, IConfiguration configuration, IHostApplicationLifetime lifetime, ILogger<PriceCollector> logger) : BackgroundService
{
    internal const int DaysBack = 30;
    const int HoursBack = 24;
    static readonly TimeSpan _politePause = TimeSpan.FromSeconds(1);
    static readonly TimeSpan _idlePause = TimeSpan.FromSeconds(20);
    static readonly TimeSpan _unavailablePause = TimeSpan.FromMinutes(5);
    readonly Queue<DateTimeOffset> _ahead = [];
    ExchangeTape _tape = new();
    string _league = string.Empty;
    DateTimeOffset _recorded;
    DateTimeOffset _last;

    /// <summary>Gives the hours to read, oldest first: one per day for the past month, then every hour of the last day.</summary>
    /// <param name="newest">The start of the newest finished hour.</param>
    /// <param name="recorded">The end of the last hour whose prices are recorded; days before it are left out.</param>
    /// <returns>The start of each hour.</returns>
    internal static IEnumerable<DateTimeOffset> Plan(DateTimeOffset newest, DateTimeOffset recorded) =>
        Enumerable.Range(1, DaysBack - 1).Select(day => newest.AddDays(day - DaysBack)).Where(hour => hour.AddHours(1) > recorded)
            .Concat(Enumerable.Range(1, HoursBack).Select(hour => newest.AddHours(hour - HoursBack)));

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Market:Collect", true))
            return;

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        try
        {
            await started.Task.WaitAsync(stoppingToken);
            while (true)
            {
                TimeSpan pause;
                try
                {
                    pause = await Step(stoppingToken);
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                {
                    PriceCollectorMessages.Unreachable(logger, error);
                    board.Report(source => source with { Reachable = false });
                    pause = _unavailablePause;
                }
                await Task.Delay(pause, clock, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    async Task<TimeSpan> Step(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var feed = scope.ServiceProvider.GetRequiredService<ExchangeFeed>();
        var newest = ExchangeFeed.HourOf(clock.GetUtcNow()).AddHours(-1);
        if (board.Leagues.Count == 0)
        {
            // The newest hour can be published a little late, and then the one before it names the leagues just as well.
            if ((await feed.Read(newest, cancellationToken) ?? await feed.Read(newest.AddHours(-1), cancellationToken)) is not { } latest)
                return _unavailablePause;
            board.Report(source => source with { Leagues = [.. latest.Leagues.Keys], Reachable = true });
        }

        var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var chosen = await models.GetInstanceById<ChosenLeague>(LeagueChoiceId.ThisMachine.Value);
        var league = chosen?.Name is { Length: > 0 } name ? name : board.Leagues.First();
        if (league != _league)
            await Follow(league, newest, models);

        if (_ahead.Count == 0 && _last < newest)
            _ahead.Enqueue(_last.AddHours(1));
        if (!_ahead.TryPeek(out var start))
            return _idlePause;

        var hours = await feed.Read(start, cancellationToken);
        if (hours is null && start == newest)
            return _unavailablePause;

        _ahead.Dequeue();
        _last = start;
        if (hours?.Leagues.GetValueOrDefault(league) is { } hour)
        {
            board.Add(hour);
            _tape.Add(hour);
            if (hour.At > _recorded)
                await Record(league, hour.At, scope.ServiceProvider.GetRequiredService<ICommandPipeline>(), cancellationToken);
        }
        board.Report(source => source with
        {
            PricedUntil = start.AddHours(1), HoursLeft = _ahead.Count, Reachable = true, Leagues = start == newest && hours is not null ? [.. hours.Leagues.Keys] : source.Leagues
        });
        return _politePause;
    }

    async Task Follow(string league, DateTimeOffset newest, IReadModels models)
    {
        var known = await models.GetInstances<PriceList>();
        _recorded = known.Where(list => list.League == league).SelectMany(list => list.Items).Select(item => item.Recent[^1].At).DefaultIfEmpty().Max();
        _tape = new();
        _ahead.Clear();
        foreach (var hour in Plan(newest, _recorded))
            _ahead.Enqueue(hour);
        board.Clear();
        _league = league;
        board.Report(source => source with { League = league, PricedUntil = null, HoursLeft = _ahead.Count });
    }

    async Task Record(string league, DateTimeOffset at, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        foreach (var category in _tape.Prices().GroupBy(price => Goods.Find(price.ItemId).Category))
        {
            var result = await pipeline.Execute(new RecordPrices(PriceListId.For(league, category.Key), league, category.Key, [.. category], at), cancellationToken: cancellationToken);
            if (!result.IsSuccess)
                PriceCollectorMessages.NotRecorded(logger, category.Key);
        }
        _recorded = at;
    }
}

internal static partial class PriceCollectorMessages
{
    [LoggerMessage(LogLevel.Warning, "The currency exchange could not be read; trying again in five minutes")]
    internal static partial void Unreachable(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Warning, "The prices for {Category} could not be recorded")]
    internal static partial void NotRecorded(ILogger logger, string category);
}
