using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Vault.Worth.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Recap.Story;

/// <summary>An area and when it was entered.</summary>
/// <param name="Name">The area.</param>
/// <param name="At">When.</param>
public record PlaceSeen(string Name, DateTimeOffset At);

/// <summary>The area that took most time.</summary>
/// <param name="Name">The area.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="Seconds">Time spent there.</param>
/// <param name="Stays">How many times it was entered.</param>
/// <param name="Next">The seconds of the areas after it, longest first.</param>
public record FavouritePlace(string Name, AreaKind Kind, int Seconds, int Stays, int[] Next);

/// <summary>The area with most deaths.</summary>
/// <param name="Name">The area.</param>
/// <param name="Deaths">How many.</param>
/// <param name="Stays">How many times it was entered.</param>
/// <param name="SecondsIn">The middle time between walking in and dying.</param>
/// <param name="ReturnedAfter">Whether it was entered again after the last death.</param>
public record DeadliestPlace(string Name, int Deaths, int Stays, int SecondsIn, bool ReturnedAfter);

/// <summary>The longest session.</summary>
/// <param name="StartedAt">When it began.</param>
/// <param name="EndedAt">When it ended.</param>
/// <param name="Areas">Areas entered.</param>
/// <param name="Deaths">Deaths.</param>
/// <param name="UsualSeconds">How long the middle session lasts.</param>
public record LongestSession(DateTimeOffset StartedAt, DateTimeOffset EndedAt, int Areas, int Deaths, int UsualSeconds);

/// <summary>One day of play.</summary>
/// <param name="Day">The day, in local time.</param>
/// <param name="Seconds">Time played.</param>
/// <param name="Maps">Maps opened.</param>
/// <param name="Levels">Levels gained.</param>
/// <param name="Deaths">Deaths.</param>
public record DayPlayed(DateTimeOffset Day, int Seconds, int Maps, int Levels, int Deaths);

/// <summary>How one character climbed.</summary>
/// <param name="Name">The character.</param>
/// <param name="Class">Its class.</param>
/// <param name="Level">Its level.</param>
/// <param name="Curve">Every level the log saw.</param>
/// <param name="SlowestLevel">The level that took longest to reach.</param>
/// <param name="SlowestSeconds">The time played between the level before and that one.</param>
/// <param name="AsLongAsLevel">The highest level first reached within that same time from the start, or 0 when the start is not recorded.</param>
public record Climb(string Name, string Class, int Level, LevelPoint[] Curve, int SlowestLevel, int SlowestSeconds, int AsLongAsLevel);

/// <summary>The count at which the vault was worth most.</summary>
/// <param name="At">When.</param>
/// <param name="Divine">Its worth then.</param>
/// <param name="TopItem">The stack worth most.</param>
/// <param name="TopDivine">What that stack was worth.</param>
/// <param name="Counts">How many counts there are.</param>
/// <param name="Worth">The worth at every count, oldest first.</param>
/// <param name="MirrorDivine">What a Mirror of Kalandra cost at that moment, or 0.</param>
public record RichestCount(DateTimeOffset At, double Divine, string TopItem, double TopDivine, int Counts, double[] Worth, double MirrorDivine);

/// <summary>The sale that brought most.</summary>
/// <param name="Item">The item.</param>
/// <param name="Divine">What it sold for.</param>
/// <param name="AskedDivine">The first price asked.</param>
/// <param name="Seconds">How long it took.</param>
/// <param name="Sold">How many items were sold.</param>
/// <param name="AllDivine">What all of them brought.</param>
public record BestSale(string Item, double Divine, double AskedDivine, int Seconds, int Sold, double AllDivine);

/// <summary>The craft that cost most.</summary>
/// <param name="Goal">What it was for.</param>
/// <param name="SpentDivine">What it cost.</param>
/// <param name="ResultDivine">What the player said it was worth.</param>
/// <param name="Finished">Whether it is finished.</param>
/// <param name="TopItem">The material that cost most, or empty.</param>
/// <param name="TopDivine">What that material cost.</param>
/// <param name="Crafts">How many crafts there are.</param>
public record DearestCraft(string Goal, double SpentDivine, double ResultDivine, bool Finished, string TopItem, double TopDivine, int Crafts);

/// <summary>What a price did meanwhile. A Divine Orb is in Exalted Orbs, anything else in Divine Orbs.</summary>
/// <param name="From">When the first price is from.</param>
/// <param name="To">When the last is from.</param>
/// <param name="Prices">The last price of each day, oldest first.</param>
public record PriceMeanwhile(DateTimeOffset From, DateTimeOffset To, double[] Prices);

/// <summary>
/// The story of a league. A part with too little behind it is left out. The log never names the league, so play is
/// counted from a moment the player chooses; prices, counts, sales and crafts belong to the league itself.
/// </summary>
/// <param name="Id">The league, or empty.</param>
/// <param name="From">The first moment played.</param>
/// <param name="To">The last moment played.</param>
/// <param name="Seconds">Time played.</param>
/// <param name="TownSeconds">Time in towns and hideouts.</param>
/// <param name="Sessions">Sessions.</param>
/// <param name="Maps">Maps opened.</param>
/// <param name="UsualMapSeconds">How long the middle map takes, or 0.</param>
/// <param name="Areas">Different areas seen.</param>
/// <param name="Deaths">Deaths.</param>
/// <param name="Hours">Seconds played in each hour of the day.</param>
/// <param name="Days">Every day played, oldest first.</param>
/// <param name="BestDay">Among days of an hour or more, the one with fewest deaths per hour; the longest when tied.</param>
/// <param name="WorstDay">The day with most deaths.</param>
/// <param name="First">The first area.</param>
/// <param name="Last">The last area outside town.</param>
/// <param name="Favourite">Where most time went, town aside.</param>
/// <param name="Deadliest">Where most deaths were.</param>
/// <param name="Longest">The longest session.</param>
/// <param name="Climbs">The characters.</param>
/// <param name="Richest">The richest count.</param>
/// <param name="Sale">The best sale.</param>
/// <param name="Craft">The dearest craft.</param>
/// <param name="Divine">What a Divine Orb did.</param>
/// <param name="Mirror">What a Mirror of Kalandra did.</param>
[ReadModel]
public record LeagueStory(
    string Id, DateTimeOffset From, DateTimeOffset To, int Seconds, int TownSeconds, int Sessions, int Maps, int UsualMapSeconds, int Areas, int Deaths, int[] Hours,
    DayPlayed[] Days, DayPlayed? BestDay, DayPlayed? WorstDay, PlaceSeen? First, PlaceSeen? Last, FavouritePlace? Favourite, DeadliestPlace? Deadliest, LongestSession? Longest,
    Climb[] Climbs, RichestCount? Richest, BestSale? Sale, DearestCraft? Craft, PriceMeanwhile? Divine, PriceMeanwhile? Mirror)
{
    /// <summary>Stands for the league with the latest count, sale, craft or price, for when none is chosen.</summary>
    internal const string Latest = "latest";

    const string MirrorOfKalandra = "CurrencyDuplicate";
    const int FewestDays = 3;
    const int FewestSessions = 3;
    const int FewestDeaths = 3;
    const int FewestLevels = 5;
    const int Hour = 3600;

    /// <summary>The story so far; empty until something was played.</summary>
    /// <param name="league">The league whose prices, counts, sales and crafts belong to it; "latest" takes the one with the latest of those.</param>
    /// <param name="since">Count from this moment, in seconds since 1970; 0 counts everything.</param>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<LeagueStory>> StoryOfLeague(string league, long since, IReadModels models) =>
        Timeline.Observe(models).CombineLatest(
            models.Observe<VaultLedger>(), models.Observe<Sale>(), models.Observe<Craft>(), models.Observe<PriceList>(),
            (visits, ledgers, sales, crafts, lists) => Build(league, DateTimeOffset.FromUnixTimeSeconds(since), visits, ledgers, sales, crafts, lists)).AsLiveQuery();

    internal static IEnumerable<LeagueStory> Build(
        string league, DateTimeOffset since, Visit[] all, IEnumerable<VaultLedger> ledgers, IEnumerable<Sale> sales, IEnumerable<Craft> crafts, IEnumerable<PriceList> lists)
    {
        Visit[] visits = [.. all.Where(visit => visit.EnteredAt >= since)];
        if (visits.Length == 0)
            return [];

        PriceList[] prices = [.. lists];
        if (league == Latest)
            league = LatestOf(ledgers, sales, crafts, prices);

        MapRun[] runs = [.. MapRun.Build(visits, [], [], [])];
        Visit[] outside = [.. visits.Where(visit => visit.Area.Kind is not (AreaKind.Town or AreaKind.Hideout))];
        var from = visits[0].EnteredAt;
        var days = DaysOf(visits, runs);
        var mirror = Quotes.History(prices, league, MirrorOfKalandra);
        var seconds = Total(visits);
        var enoughDays = days.Length >= FewestDays;
        return
        [
            new(
                league, from, visits[^1].LeftAt, seconds, seconds - Total(outside), visits.DistinctBy(visit => visit.SessionId).Count(),
                runs.Length, Middle(runs.Select(run => run.Seconds)), visits.DistinctBy(visit => visit.Area.Code).Count(), visits.Sum(visit => visit.Deaths.Length), HoursOf(visits), days,
                enoughDays ? days.Where(day => day.Seconds >= Hour).OrderBy(day => (double)day.Deaths / day.Seconds).ThenByDescending(day => day.Seconds).FirstOrDefault() : null,
                enoughDays ? days.Where(day => day.Deaths >= FewestDeaths).OrderByDescending(day => day.Deaths).ThenBy(day => day.Seconds).FirstOrDefault() : null,
                outside.Length > 1 ? new(outside[0].Area.Name, outside[0].EnteredAt) : null, outside.Length > 1 ? new(outside[^1].Area.Name, outside[^1].EnteredAt) : null,
                FavouriteOf(outside), DeadliestOf(visits), LongestOf(visits), ClimbsOf(all, since),
                RichestOf(ledgers.FirstOrDefault(ledger => ledger.Id.Value == league), from, mirror),
                BestOf([.. sales.Where(sale => sale.League == league && sale is { State: SaleState.Sold, ClosedAt: not null } && sale.ClosedAt >= from)]),
                DearestOf([.. crafts.Where(craft => craft.League == league && craft.StartedAt >= from && craft.SpentDivine > 0)]),
                Meanwhile(Quotes.History(prices, league, Goods.Divine), from), Meanwhile(mirror, from))
        ];
    }

    // What the player recorded says more about which league they play than the prices that were collected.
    static string LatestOf(IEnumerable<VaultLedger> ledgers, IEnumerable<Sale> sales, IEnumerable<Craft> crafts, PriceList[] prices) =>
        ledgers.Where(ledger => ledger.Counts.Length > 0).Select(ledger => (League: ledger.Id.Value, ledger.Counts[^1].At))
            .Concat(sales.Select(sale => (sale.League, At: sale.ClosedAt ?? sale.Asked[^1].At)))
            .Concat(crafts.Select(craft => (craft.League, At: craft.FinishedAt ?? craft.StartedAt)))
            .OrderByDescending(used => used.At).Select(used => used.League).FirstOrDefault()
        ?? prices.OrderByDescending(list => list.Items.SelectMany(item => item.Recent).Select(point => point.At).DefaultIfEmpty().Max()).FirstOrDefault()?.League
        ?? string.Empty;

    static DayPlayed[] DaysOf(Visit[] visits, MapRun[] runs)
    {
        var maps = runs.CountBy(run => run.StartedAt.ToLocalTime().Date).ToDictionary();
        return [.. visits.GroupBy(visit => visit.EnteredAt.ToLocalTime().Date).Select(day => new DayPlayed(
            new(day.Key), Total(day), maps.GetValueOrDefault(day.Key), day.Sum(visit => visit.Levels.Length), day.Sum(visit => visit.Deaths.Length)))];
    }

    static int[] HoursOf(Visit[] visits)
    {
        var hours = new double[24];
        foreach (var visit in visits)
        {
            var end = visit.LeftAt.ToLocalTime();
            for (var at = visit.EnteredAt.ToLocalTime(); at < end;)
            {
                var next = at.AddTicks(TimeSpan.TicksPerHour - (at.Ticks % TimeSpan.TicksPerHour));
                hours[at.Hour] += ((next < end ? next : end) - at).TotalSeconds;
                at = next.ToLocalTime();
            }
        }
        return [.. hours.Select(hour => (int)hour)];
    }

    static FavouritePlace? FavouriteOf(Visit[] outside)
    {
        var places = outside.GroupBy(visit => visit.Area.Code).OrderByDescending(Total).ToArray();
        return places.Length < 3 ? null
            : new(places[0].First().Area.Name, places[0].First().Area.Kind, Total(places[0]), places[0].Count(), [.. places.Skip(1).Take(5).Select(Total)]);
    }

    static DeadliestPlace? DeadliestOf(Visit[] visits)
    {
        var place = visits.GroupBy(visit => visit.Area.Code).OrderByDescending(area => area.Sum(visit => visit.Deaths.Length)).ThenBy(area => area.Count()).First().ToArray();
        var deaths = place.Sum(visit => visit.Deaths.Length);
        return deaths < FewestDeaths ? null : new(
            place[0].Area.Name, deaths, place.Length, Middle(place.SelectMany(visit => visit.Deaths.Select(death => (int)(death - visit.EnteredAt).TotalSeconds))),
            place[^1].Deaths.Length == 0);
    }

    static LongestSession? LongestOf(Visit[] visits)
    {
        var sessions = visits.GroupBy(visit => visit.SessionId).Select(session => session.ToArray()).OrderByDescending(Total).ToArray();
        return sessions.Length < FewestSessions ? null : new(
            sessions[0][0].EnteredAt, sessions[0][^1].LeftAt, sessions[0].Length, sessions[0].Sum(visit => visit.Deaths.Length), Middle(sessions.Select(Total)));
    }

    // Time played is counted from the character's own start, so a later starting point does not make its levels look quick.
    static Climb[] ClimbsOf(Visit[] all, DateTimeOffset since)
    {
        var names = all.Where(visit => visit.EnteredAt >= since && visit.Character.Length > 0).Select(visit => visit.Character).Distinct();
        return [.. CharacterSummary.Summarize(all, names.Select(name => new ClaimedCharacter(name, false)))
            .Where(character => character.Curve.Count(point => point.At >= since) >= FewestLevels).Select(ClimbOf)];
    }

    static Climb ClimbOf(CharacterSummary character)
    {
        var curve = character.Curve;
        var (level, seconds) = curve.Zip(curve.Skip(1)).Where(pair => pair.Second.Level == pair.First.Level + 1)
            .Select(pair => (pair.Second.Level, Seconds: pair.Second.PlayedSeconds - pair.First.PlayedSeconds)).OrderByDescending(step => step.Seconds).FirstOrDefault();
        var early = curve[0].Level <= 2 ? curve.LastOrDefault(point => point.PlayedSeconds <= seconds && point.Level < level)?.Level ?? 0 : 0;
        return new(character.Id, character.Class, character.Level, curve, level, seconds, early);
    }

    static RichestCount? RichestOf(VaultLedger? ledger, DateTimeOffset from, PricePoint[] mirror)
    {
        VaultCount[] counts = [.. (ledger?.Counts ?? []).Where(count => count.At >= from && count.Items.Length > 0)];
        if (counts.Length < 2)
            return null;

        var richest = counts.MaxBy(Worth)!;
        var top = richest.Items.MaxBy(item => item.Count * item.DivineEach)!;
        return new(richest.At, Worth(richest), top.Name, top.Count * top.DivineEach, counts.Length, [.. counts.Select(Worth)], Quotes.At(mirror, richest.At));
    }

    static double Worth(VaultCount count) => count.Items.Sum(item => item.Count * item.DivineEach);

    static BestSale? BestOf(Sale[] sold)
    {
        if (sold.Length < 2)
            return null;

        var best = sold.MaxBy(sale => sale.SoldDivine)!;
        return new(best.Item.Name, best.SoldDivine, best.Asked[0].Divine, (int)(best.ClosedAt!.Value - best.Asked[0].At).TotalSeconds, sold.Length, sold.Sum(sale => sale.SoldDivine));
    }

    static DearestCraft? DearestOf(Craft[] crafts)
    {
        if (crafts.MaxBy(craft => craft.SpentDivine) is not { } dearest)
            return null;

        var top = dearest.Steps.GroupBy(step => step.Name).Select(item => (Name: item.Key, Divine: item.Sum(step => step.Count * step.DivineEach))).OrderByDescending(item => item.Divine).FirstOrDefault();
        return new(dearest.Goal, dearest.SpentDivine, dearest.ResultDivine, dearest.State == CraftState.Finished, top.Name ?? string.Empty, top.Divine, crafts.Length);
    }

    static PriceMeanwhile? Meanwhile(PricePoint[] history, DateTimeOffset from)
    {
        PricePoint[] days = [.. history.Where(point => point.At >= from).GroupBy(point => point.At.ToLocalTime().Date).Select(day => day.Last())];
        return days.Length < FewestDays ? null : new(days[0].At, days[^1].At, [.. days.Select(day => day.Divine)]);
    }

    static int Total(IEnumerable<Visit> visits) => (int)visits.Sum(visit => visit.Duration.TotalSeconds);

    static int Middle(IEnumerable<int> values)
    {
        int[] ordered = [.. values.Order()];
        return ordered.Length == 0 ? 0 : ordered[ordered.Length / 2];
    }
}
