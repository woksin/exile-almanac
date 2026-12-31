using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Recap.Weeks;

/// <summary>Time played in one kind of place.</summary>
/// <param name="Kind">The kind of place.</param>
/// <param name="Seconds">How long.</param>
public record KindShare(AreaKind Kind, int Seconds);

/// <summary>One week of play, Monday to Sunday on this machine's clock.</summary>
/// <param name="Id">The Monday, as yyyy-MM-dd.</param>
/// <param name="StartsAt">When the week starts.</param>
/// <param name="Days">Seconds played each day, Monday first.</param>
/// <param name="Shares">Where the time went, most first.</param>
/// <param name="Sessions">How many sessions.</param>
/// <param name="LongestSeconds">The longest session.</param>
/// <param name="Maps">Maps opened.</param>
/// <param name="Levels">Levels gained.</param>
/// <param name="TopLevel">The highest level reached this week, or 0.</param>
/// <param name="TopCharacter">Who reached it.</param>
/// <param name="Deaths">Deaths.</param>
/// <param name="DeadliestArea">Where most of them were, or empty.</param>
/// <param name="FirstSeen">Areas entered for the first time ever.</param>
/// <param name="Sold">Items sold.</param>
/// <param name="SoldDivine">What they brought in.</param>
/// <param name="BestSale">The most expensive one, or empty.</param>
/// <param name="FromItems">Change in the vault's worth from having more or fewer items.</param>
/// <param name="FromPrices">Change in the vault's worth from prices.</param>
[ReadModel]
public record PlayedWeek(
    string Id, DateTimeOffset StartsAt, int[] Days, KindShare[] Shares, int Sessions, int LongestSeconds, int Maps, int Levels, int TopLevel, string TopCharacter,
    int Deaths, string DeadliestArea, string[] FirstSeen, int Sold, double SoldDivine, string BestSale, double FromItems, double FromPrices)
{
    /// <summary>Every week with play in it, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The weeks, again after every change.</returns>
    public static ISubject<IEnumerable<PlayedWeek>> AllWeeks(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<Sale>(), models.Observe<VaultLedger>(), Build).AsLiveQuery();

    internal static IEnumerable<PlayedWeek> Build(Visit[] visits, IEnumerable<Sale> sales, IEnumerable<VaultLedger> ledgers)
    {
        var firstSeen = visits.Where(visit => visit.Area.Kind is not (AreaKind.Hideout or AreaKind.Unknown)).DistinctBy(visit => visit.Area.Code)
            .ToLookup(visit => Monday(visit.EnteredAt), visit => visit.Area.Name);
        var sold = sales.Where(sale => sale is { State: SaleState.Sold, ClosedAt: not null }).ToLookup(sale => Monday(sale.ClosedAt!.Value));
        var worth = ledgers.SelectMany(ledger => VaultWorth.Value(ledger, []).History.Skip(1)).ToLookup(point => Monday(point.At));
        return [.. visits.GroupBy(visit => Monday(visit.EnteredAt)).OrderByDescending(week => week.Key)
            .Select(week => Build(week.Key, [.. week], [.. firstSeen[week.Key]], [.. sold[week.Key]], [.. worth[week.Key]]))];
    }

    static PlayedWeek Build(DateTime monday, Visit[] visits, string[] firstSeen, Sale[] sold, WorthPoint[] worth)
    {
        var top = visits.SelectMany(visit => visit.Levels.Select(level => (level.Level, visit.Character))).OrderByDescending(level => level.Level).FirstOrDefault();
        var sessions = visits.GroupBy(visit => visit.SessionId.Value).Select(session => Seconds(session)).ToArray();
        return new(
            monday.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), new DateTimeOffset(monday),
            [.. Enumerable.Range(0, 7).Select(day => Seconds(visits.Where(visit => visit.EnteredAt.ToLocalTime().Date == monday.AddDays(day))))],
            [.. visits.GroupBy(visit => visit.Area.Kind).Select(kind => new KindShare(kind.Key, Seconds(kind))).OrderByDescending(share => share.Seconds)],
            sessions.Length, sessions.Max(),
            visits.Where(visit => visit.Area.Kind == AreaKind.Map).DistinctBy(visit => (visit.Area.Code, visit.Instance)).Count(),
            visits.Sum(visit => visit.Levels.Length), top.Level, top.Character ?? string.Empty,
            visits.Sum(visit => visit.Deaths.Length),
            visits.Where(visit => visit.Deaths.Length > 0).GroupBy(visit => visit.Area.Name).MaxBy(area => area.Sum(visit => visit.Deaths.Length))?.Key ?? string.Empty,
            firstSeen, sold.Length, sold.Sum(sale => sale.SoldDivine), sold.MaxBy(sale => sale.SoldDivine)?.Item.Name ?? string.Empty,
            worth.Sum(point => point.FromItems), worth.Sum(point => point.FromPrices));
    }

    static int Seconds(IEnumerable<Visit> visits) => (int)visits.Sum(visit => visit.Duration.TotalSeconds);

    static DateTime Monday(DateTimeOffset at)
    {
        var day = at.ToLocalTime().Date;
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }
}
