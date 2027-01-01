using System.Reactive.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Commands;
using ExileAlmanac.Atlas.Bosses;
using ExileAlmanac.Atlas.Bosses.Winning;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;
using ExileAlmanac.Atlas.Runs.Noting;
using ExileAlmanac.Campaign.Levelling.Noting;
using ExileAlmanac.Campaign.Rewards.Taking;
using ExileAlmanac.Demo.Showing;
using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.PuttingOn;
using ExileAlmanac.Gear.Resistances.Sources;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Claiming;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Deaths;
using ExileAlmanac.Journal.Deaths.Explaining;
using ExileAlmanac.Journal.LogFile.Choosing;
using ExileAlmanac.Journal.LogFile.Following;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Plans.Listing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions.Recording;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Market.Watches.Setting;
using ExileAlmanac.Recap.Capsules.Listing;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Vault.Sales.Offering;
using ExileAlmanac.Vault.Sales.Selling;
using ExileAlmanac.Vault.Savings.Starting;
using ExileAlmanac.Vault.Worth.Counting;
using ExileAlmanac.Vault.Worth.Listing;
using ExileAlmanac.Workbench.Crafts.Spending;
using ExileAlmanac.Workbench.Crafts.Starting;

namespace ExileAlmanac.Demo.Filling;

/// <summary>
/// Plays the invented player once, mostly through the same commands as the app. Each part ends
/// with something it looks for before it starts, so another start adds nothing.
/// </summary>
public sealed partial class DemoFiller(
    IServiceScopeFactory scopes, LogLibrary library, PriceBoard board, DemoProgress progress, TimeProvider clock, IHostApplicationLifetime lifetime, ILogger<DemoFiller> logger) : BackgroundService
{
    internal static readonly Guid Plan = Id("plan");
    internal static readonly Guid LastSale = Id($"sale {InventedItems.Sales.Length - 1}");
    static readonly TimeSpan _lookAgain = TimeSpan.FromSeconds(1);
    static readonly TimeSpan _tryAgain = TimeSpan.FromSeconds(10);

    internal async Task Fill(CancellationToken cancellationToken)
    {
        var path = (await All<ChosenLogFile>()).FirstOrDefault()?.Path;
        if (path is null)
        {
            // Take the moment from the path, which holds whole seconds, so the log comes out the same when it is written again.
            path = InventedLogFile.PathFor(clock.GetLocalNow().DateTime);
            await InventedLogFile.Keep(path, InventedLogFile.MomentOf(path)!.Value, cancellationToken);
            await Tell(new ClaimCharacter(InventedLog.First), cancellationToken);
            await Tell(new ClaimCharacter(InventedLog.Second), cancellationToken);
            await Tell(new ChooseLogFile(path), cancellationToken);
        }

        // Somebody who told the almanac to stop following the log has seen the demo, so leave it as it is.
        if (InventedLogFile.MomentOf(path) is not { } moment)
            return;
        await InventedLogFile.Keep(path, moment, cancellationToken);

        if (!(await All<SessionPlan>()).Any(plan => plan.Id.Value == Plan))
            await WriteDownPlay(path, moment, cancellationToken);
        if (!(await All<SealedCapsule>()).Any(capsule => capsule.Id.Value == Capsule))
            await WriteDownMore(Entries(path, moment), cancellationToken);
        if (!(await All<OpenedWaystone>()).Any(waystone => waystone.Id.Value == LastWaystone))
            await OpenWaystones(Entries(path, moment), cancellationToken);
        await WriteDownWishes(cancellationToken);
        progress.Reach(DemoStep.WaitingForPrices);
        if (!(await All<Sale>()).Any(sale => sale.Id.Value == LastSale))
            await Trade(cancellationToken);
        await WriteDownEarlierCounts(moment, cancellationToken);
        if (!(await All<Drop>()).Any(drop => drop.Id.Value == LastDrop))
        {
            var (league, prices) = await Prices(cancellationToken);
            await TradeMore(league, prices, Entries(path, moment), cancellationToken);
        }
    }

    static PlayEntry[] Entries(string path, DateTime moment)
    {
        var reader = new LogReader(TimeZoneInfo.Local);
        foreach (var line in InventedLog.Write(moment, rewardPairs: InventedLogFile.HasRewardPairs(path)))
            reader.Read(line);
        return [.. reader.Sessions.SelectMany(session => session.Entries)];
    }

    static IEnumerable<string> Runs(PlayEntry[] entries) => entries
        .Where(entry => entry.Kind == PlayEntryKind.Area && !BossArenas.Holds(RunOf(entry)) && AreaCatalog.Find(entry.Subject).Kind == AreaKind.Map)
        .Select(RunOf).Distinct();

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        try
        {
            await started.Task.WaitAsync(stoppingToken);
            while (!await TryFill(stoppingToken))
                await Task.Delay(_tryAgain, clock, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>Chronicle often starts later than the almanac, so what fails is tried again from where it stopped.</summary>
    async Task<bool> TryFill(CancellationToken cancellationToken)
    {
        try
        {
            await Fill(cancellationToken);
            progress.Reach(DemoStep.Written);
            return true;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            DemoFillerMessages.Stopped(logger, error);
            return false;
        }
    }

    static Guid Id(string what) => new(SHA256.HashData(Encoding.UTF8.GetBytes($"demo:{what}")).AsSpan(0, 16));

    async Task WriteDownPlay(string path, DateTime moment, CancellationToken cancellationToken)
    {
        // The status changes to following only after everything in the log is recorded.
        await library.Status.FirstAsync(status => status.State == LogState.Following && status.Path == path).ToTask(cancellationToken);
        await Until<ClaimedCharacter>(claims => claims.Count(claim => !claim.Released) >= 2, cancellationToken);

        var entries = Entries(path, moment);

        await ExplainDeaths(entries, cancellationToken);
        await NoteRuns(entries, cancellationToken);
        await NoteBossWins(entries, cancellationToken);
        await Tell(new NoteArea("G1_4", "Took me far too long. Follow the road next time."), cancellationToken);
        await WearGear(cancellationToken);
        if (InventedLogFile.HasRewardPairs(path))
        {
            foreach (var tick in InventedRewards.Ticks) await Tell(tick, cancellationToken);
        }

        var level = entries.Last(entry => entry.Kind == PlayEntryKind.Level && entry.Subject == InventedLog.Second).Number;
        await Tell(
            new PlanSession(Plan, 90, [new(PlanStepKind.Maps, 5, Guid.Empty, ""), new(PlanStepKind.Level, level + 1, Guid.Empty, ""), new(PlanStepKind.Own, 0, Guid.Empty, "Sort the stash")]),
            cancellationToken);
    }

    async Task ExplainDeaths(PlayEntry[] entries, CancellationToken cancellationToken)
    {
        (string Cause, string Lesson)[] reasons =
        [
            ("Stood still to loot", "Clear the screen first"), ("Walked into a pack with no mana", "Wait for the flask"),
            ("Stood still to loot", ""), ("Did not see the ground effect", "Turn the effects down")
        ];
        var deaths = entries.Where(entry => entry.Kind == PlayEntryKind.Death).TakeLast(reasons.Length + 2).Zip(reasons);
        foreach (var (death, (cause, lesson)) in deaths)
            await Tell(new ExplainDeath(DeathId.For(death.Subject, death.At), cause, lesson), cancellationToken);
    }

    async Task NoteRuns(PlayEntry[] entries, CancellationToken cancellationToken)
    {
        (double Divine, string Note)[] notes = [(0.4, ""), (2.1, "Two good drops from one chest"), (0.2, "Skip this layout next time")];
        var runs = Runs(entries).TakeLast(notes.Length + 1).Zip(notes);
        foreach (var (run, (divine, note)) in runs)
            await Tell(new NoteRun(run, divine, note), cancellationToken);
    }

    async Task NoteBossWins(PlayEntry[] entries, CancellationToken cancellationToken)
    {
        // The last arena of a morning without a death in it is one the invented player won.
        var tries = entries.Select((entry, at) => (Entry: entry, Next: entries.ElementAtOrDefault(at + 1)))
            .Where(step => step.Entry.Kind == PlayEntryKind.Area && BossArenas.Holds(RunOf(step.Entry)) && step.Next?.Kind == PlayEntryKind.Area);
        foreach (var won in tries)
            await Tell(new RecordBossDefeat(RunOf(won.Entry), "Kept moving and took my time"), cancellationToken);
    }

    static string RunOf(PlayEntry area) => $"{area.Subject}:{area.Instance}";

    async Task WearGear(CancellationToken cancellationToken)
    {
        foreach (var (at, gear) in InventedItems.Gear.Index())
        {
            var item = Id($"item {at}");
            await Tell(new KeepItem(item, gear.Text, gear.Origin, gear.PaidDivine, "", "", gear.Note), cancellationToken);
            if (gear.Slot is { } slot)
                await Tell(new PutOnItem(item, InventedLog.Second, slot, clock.GetUtcNow().AddDays(-gear.WornForDays)), cancellationToken);
        }
        await Tell(new NoteResistanceSources(InventedLog.Second, 60, 20, 30, 10, 0), cancellationToken);
    }

    async Task Trade(CancellationToken cancellationToken)
    {
        var (league, prices) = await Prices(cancellationToken);

        var craft = Id("craft");
        await Tell(new StartCraft(craft, league, "Wand with +5 spell skills and cast speed", InventedItems.CraftBase, 3.5), cancellationToken);
        foreach (var (name, count, note) in InventedItems.CraftMaterials.Where(material => prices.ContainsKey(material.Name)))
            await Tell(new SpendOnCraft(craft, prices[name].ItemId, count, note), cancellationToken);

        // The count comes before the last sale, which marks that all of this is written down.
        foreach (var (at, sale) in InventedItems.Sales.Index().SkipLast(1))
            await Sell(at, sale);

        await Tell(new CountVault(league, [.. InventedItems.Vault.Where(item => prices.ContainsKey(item.Name)).Select(item => new ItemCount(prices[item.Name].ItemId, item.Count))]), cancellationToken);
        await Until<VaultLedger>(ledgers => ledgers.Any(ledger => ledger.Id.Value == league), cancellationToken);
        await Tell(new StartSaving(Id("saving"), league, "", 1, "A better wand", 150, []), cancellationToken);
        if (prices.GetValueOrDefault("Omen of Whittling") is { } omen)
            await Tell(new SetPriceWatch(Id("watch"), league, omen.ItemId, omen.Name, PriceDirection.AtMost, Math.Round(omen.Divine * 0.8, 3)), cancellationToken);

        await Sell(InventedItems.Sales.Length - 1, InventedItems.Sales[^1]);

        async Task Sell(int at, InventedSale sale)
        {
            // A stack that has no price today is offered at one Divine Orb a piece; it is invented either way.
            var worth = sale.Material.Length == 0 ? 1 : sale.Count * (prices.GetValueOrDefault(sale.Material)?.Divine ?? 1);
            await Tell(new OfferItem(Id($"sale {at}"), league, sale.Text, Math.Round(sale.Asking * worth, 2)), cancellationToken);
            if (sale.Got is { } got)
                await Tell(new SellItem(Id($"sale {at}"), Math.Round(got * worth, 2)), cancellationToken);
        }
    }

    async Task<(string League, Dictionary<string, PricedItem> Items)> Prices(CancellationToken cancellationToken)
    {
        // Wait for the whole month of prices, so nothing is counted at a price of weeks ago.
        var priced = await board.Source.FirstAsync(source => source is { League.Length: > 0, PricedUntil: not null, HoursLeft: 0 }).ToTask(cancellationToken);
        var league = priced.League;
        var lists = await Until<PriceList>(known => known.Any(list => list.League == league), cancellationToken);
        var prices = lists.Where(list => list.League == league).SelectMany(list => list.Items).DistinctBy(item => item.Name).ToDictionary(item => item.Name);
        return (league, prices);
    }

    async Task<T[]> All<T>()
        where T : class
    {
        await using var scope = scopes.CreateAsyncScope();
        return [.. await scope.ServiceProvider.GetRequiredService<IReadModels>().GetInstances<T>()];
    }

    /// <summary>Looks again until the read model has caught up with what was just told.</summary>
    async Task<T[]> Until<T>(Func<T[], bool> enough, CancellationToken cancellationToken)
        where T : class
    {
        while (true)
        {
            var found = await All<T>();
            if (enough(found))
                return found;
            await Task.Delay(_lookAgain, clock, cancellationToken);
        }
    }

    async Task Tell(object command, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandPipeline>().Execute(command, cancellationToken: cancellationToken);
        if (!result.IsSuccess)
            DemoFillerMessages.Refused(logger, command.GetType().Name, string.Join(' ', result.ValidationResults.Select(problem => problem.Message)));
    }
}

internal static partial class DemoFillerMessages
{
    [LoggerMessage(LogLevel.Warning, "The demo could not do {Command}: {Reason}")]
    internal static partial void Refused(ILogger logger, string command, string reason);

    [LoggerMessage(LogLevel.Warning, "The invented play is not finished yet; trying again in a moment")]
    internal static partial void Stopped(ILogger logger, Exception exception);
}
