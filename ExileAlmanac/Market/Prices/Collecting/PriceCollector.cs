using Cratis.Arc.Commands;
using ExileAlmanac.Market.Leagues;

namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>What the collector last saw. Kept in memory; the prices themselves are events.</summary>
public sealed class PriceBoard : IDisposable
{
    readonly BehaviorSubject<PriceSource> _source = new(new(string.Empty, [], null, true));

    /// <summary>Gets the state, again after every change.</summary>
    public IObservable<PriceSource> Source => _source;

    /// <summary>Gets the leagues poe.ninja has prices for; empty until it was reached.</summary>
    public IReadOnlyCollection<string> Leagues => _source.Value.Leagues;

    /// <summary>Changes the state.</summary>
    /// <param name="change">Gives the new state from the old.</param>
    public void Report(Func<PriceSource, PriceSource> change) => _source.OnNext(change(_source.Value));

    /// <inheritdoc/>
    public void Dispose() => _source.Dispose();
}

/// <summary>Fetches prices about once an hour, which is how often poe.ninja refreshes them. Uniques move slower and are fetched less often.</summary>
public sealed class PriceCollector(
    IServiceScopeFactory scopes, PriceBoard board, TimeProvider clock, IConfiguration configuration, IHostApplicationLifetime lifetime, ILogger<PriceCollector> logger) : BackgroundService
{
    static readonly TimeSpan _exchangeInterval = TimeSpan.FromHours(1);
    static readonly TimeSpan _uniqueInterval = TimeSpan.FromHours(6);
    static readonly TimeSpan _politePause = TimeSpan.FromSeconds(2);
    readonly Dictionary<string, DateTimeOffset> _fetched = [];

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
                try
                {
                    await Collect(stoppingToken);
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                {
                    PriceCollectorMessages.Unreachable(logger, error);
                    board.Report(source => source with { Reachable = false });
                    await Task.Delay(TimeSpan.FromMinutes(5), clock, stoppingToken);
                }
                await Task.Delay(TimeSpan.FromSeconds(10), clock, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    async Task Collect(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var ninja = scope.ServiceProvider.GetRequiredService<PoeNinja>();
        if (board.Leagues.Count == 0)
        {
            var leagues = await ninja.Leagues(cancellationToken);
            board.Report(source => source with { Leagues = leagues });
        }

        var chosen = await scope.ServiceProvider.GetRequiredService<IReadModels>().GetInstanceById<ChosenLeague>(LeagueChoiceId.ThisMachine.Value);
        var league = chosen?.Name is { Length: > 0 } name ? name : board.Leagues.FirstOrDefault() ?? string.Empty;
        board.Report(source => source.League == league ? source : source with { League = league });
        if (league.Length == 0)
            return;

        var pipeline = scope.ServiceProvider.GetRequiredService<ICommandPipeline>();
        foreach (var category in PoeNinja.ExchangeCategories.Concat(PoeNinja.UniqueCategories))
        {
            var key = PriceListId.For(league, category);
            var interval = PoeNinja.UniqueCategories.Contains(category) ? _uniqueInterval : _exchangeInterval;
            if (_fetched.TryGetValue(key.Value, out var last) && clock.GetUtcNow() - last < interval)
                continue;

            var fetched = await ninja.Prices(league, category, cancellationToken);
            var now = clock.GetUtcNow();
            _fetched[key.Value] = now;
            if (fetched.Prices.Length > 0)
            {
                var result = await pipeline.Execute(new RecordPrices(key, league, category, fetched.Prices, fetched.Earlier, now), cancellationToken: cancellationToken);
                if (!result.IsSuccess)
                    PriceCollectorMessages.NotRecorded(logger, category);
            }
            board.Report(source => source with { CheckedAt = now, Reachable = true });
            await Task.Delay(_politePause, clock, cancellationToken);
        }
    }
}

internal static partial class PriceCollectorMessages
{
    [LoggerMessage(LogLevel.Warning, "Prices could not be fetched; trying again in five minutes")]
    internal static partial void Unreachable(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Warning, "The prices for {Category} could not be recorded")]
    internal static partial void NotRecorded(ILogger logger, string category);
}
