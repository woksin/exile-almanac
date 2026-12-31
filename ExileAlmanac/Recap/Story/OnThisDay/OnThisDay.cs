using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Recap.Story.OnThisDay;

/// <summary>How far back a day lies.</summary>
public enum DaysAgo
{
    Unknown = 0,
    Week = 1,
    Month = 2,
    FourMonths = 3
}

/// <summary>What happened on this day some time ago.</summary>
/// <param name="Id">How far back.</param>
/// <param name="Day">The day, in local time.</param>
/// <param name="Seconds">Time played.</param>
/// <param name="Maps">Maps opened.</param>
/// <param name="Deaths">Deaths.</param>
/// <param name="TopLevel">The highest level reached that day, or 0.</param>
/// <param name="TopCharacter">Who reached it.</param>
/// <param name="FirstSeen">Areas seen for the first time.</param>
/// <param name="Sold">Items sold.</param>
/// <param name="Crafted">Crafts finished.</param>
[ReadModel]
public record DayBack(DaysAgo Id, DateTimeOffset Day, int Seconds, int Maps, int Deaths, int TopLevel, string TopCharacter, string[] FirstSeen, string[] Sold, string[] Crafted)
{
    static readonly TimeSpan _untilNextDayIsNoticed = TimeSpan.FromMinutes(10);

    /// <summary>A week, a month and four months ago, the nearest first; days without anything recorded are left out.</summary>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The days, again after every change.</returns>
    public static ISubject<IEnumerable<DayBack>> OnThisDay(IReadModels models, TimeProvider clock) =>
        Timeline.Observe(models).CombineLatest(
            models.Observe<Sale>(), models.Observe<Craft>(), Observable.Interval(_untilNextDayIsNoticed).StartWith(0),
            (visits, sales, crafts, _) => Build(visits, sales, crafts, clock.GetLocalNow().Date)).AsLiveQuery();

    // The almanac does not know when leagues begin or end, so "a league ago" is a plain four months.
    internal static IEnumerable<DayBack> Build(Visit[] visits, IEnumerable<Sale> sales, IEnumerable<Craft> crafts, DateTime today)
    {
        Sale[] allSales = [.. sales];
        Craft[] allCrafts = [.. crafts];
        return [.. new[] { (DaysAgo.Week, today.AddDays(-7)), (DaysAgo.Month, today.AddMonths(-1)), (DaysAgo.FourMonths, today.AddMonths(-4)) }
            .Select(back => Build(back.Item1, back.Item2, visits, allSales, allCrafts))
            .Where(day => day.Seconds > 0 || day.Sold.Length > 0 || day.Crafted.Length > 0)];
    }

    static DayBack Build(DaysAgo ago, DateTime day, Visit[] visits, Sale[] sales, Craft[] crafts)
    {
        Visit[] played = [.. visits.Where(visit => visit.EnteredAt.ToLocalTime().Date == day)];
        var top = played.SelectMany(visit => visit.Levels.Select(level => (level.Level, visit.Character))).OrderByDescending(level => level.Level).FirstOrDefault();
        return new(
            ago, new(day), (int)played.Sum(visit => visit.Duration.TotalSeconds), MapRun.Build(played, [], [], []).Count(), played.Sum(visit => visit.Deaths.Length),
            top.Level, top.Character ?? string.Empty,
            [.. visits.Where(visit => visit.Area.Kind is not (AreaKind.Hideout or AreaKind.Unknown)).DistinctBy(visit => visit.Area.Code)
                .Where(visit => visit.EnteredAt.ToLocalTime().Date == day).Select(visit => visit.Area.Name)],
            [.. sales.Where(sale => sale.State == SaleState.Sold && sale.ClosedAt?.ToLocalTime().Date == day).Select(sale => sale.Item.Name)],
            [.. crafts.Where(craft => craft.FinishedAt?.ToLocalTime().Date == day).Select(craft => craft.Goal)]);
    }
}
