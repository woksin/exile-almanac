using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Savings.Listing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Vault.Savings.Measuring;

/// <summary>What is saved for one goal and why there is still something left. Left now is left at the start, minus earned, minus held prices, plus the target's price.</summary>
/// <param name="Divine">What the last count is worth at today's prices.</param>
/// <param name="CountedAt">When the last count was made.</param>
/// <param name="HoursSince">Hours played since then.</param>
/// <param name="AtStart">What was saved at the start; the first count when there was none yet.</param>
/// <param name="CountedBeforeStart">Whether there was a count when the goal started.</param>
/// <param name="LeftAtStart">What was left at the start.</param>
/// <param name="Earned">What came from having more or fewer items since the start.</param>
/// <param name="FromPrices">What prices did to the items that count since the start.</param>
/// <param name="Left">What is left now; zero or less when there is enough.</param>
/// <param name="HoursLow">The hours left at the fast end of the pace, or nothing when that end does not get there.</param>
/// <param name="HoursHigh">The hours left at the slow end, or nothing when that end does not get there.</param>
public record SavedSoFar(
    double Divine, DateTimeOffset CountedAt, double HoursSince, double AtStart, bool CountedBeforeStart, double LeftAtStart,
    double Earned, double FromPrices, double Left, double? HoursLow, double? HoursHigh);

/// <summary>How far the player is with something they save for.</summary>
/// <param name="Id">The goal.</param>
/// <param name="Goal">What it is.</param>
/// <param name="TargetAtStart">What it cost when it started, in Divine Orbs.</param>
/// <param name="Target">What it costs now.</param>
/// <param name="TargetMoved">What its price added since the start.</param>
/// <param name="PriceMissing">Whether the item has no price now, so the one from the start is used.</param>
/// <param name="Saved">What is saved, or nothing until the vault was counted.</param>
/// <param name="Pace">What the player gains per hour played.</param>
[ReadModel]
public record SavingProgress(SavingId Id, Saving Goal, double TargetAtStart, double Target, double TargetMoved, bool PriceMissing, SavedSoFar? Saved, SavingPace Pace)
{
    /// <summary>The goals underway in a league, the one nearest to done first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The goals, again after every change.</returns>
    public static ISubject<IEnumerable<SavingProgress>> ProgressInLeague(string league, IReadModels models) =>
        models.Observe<Saving>().CombineLatest(models.Observe<VaultLedger>(), models.Observe<PriceList>(), Timeline.Observe(models), (savings, ledgers, prices, visits) =>
        {
            var ledger = ledgers.FirstOrDefault(vault => vault.Id.Value == league);
            PriceList[] lists = [.. prices.Where(list => list.League == league)];
            return (IEnumerable<SavingProgress>)[.. savings.Where(saving => saving.League == league && saving.State == SavingState.Underway)
                .Select(saving => Measure(saving, ledger, lists, visits))
                .OrderByDescending(progress => (progress.Saved?.Divine ?? 0) / progress.Target).ThenBy(progress => progress.Goal.StartedAt)];
        }).AsLiveQuery();

    internal static SavingProgress Measure(Saving saving, VaultLedger? ledger, PriceList[] prices, Visit[] visits)
    {
        var price = saving.ItemId.Length == 0 ? null : prices.SelectMany(list => list.Items).FirstOrDefault(item => item.ItemId == saving.ItemId);
        var atStart = saving.Count * saving.DivineEach;
        var target = saving.Count * (price?.Divine ?? saving.DivineEach);
        var worth = SavedWorth.Of(ledger, saving.Only, prices);
        var pace = SavingPace.From(worth?.History ?? [], visits);
        return new(
            saving.Id, saving, atStart, target, target - atStart, saving.ItemId.Length > 0 && price is null,
            worth is null ? null : SoFar(saving, worth, target, atStart, pace, visits), pace);
    }

    static SavedSoFar SoFar(Saving saving, VaultWorth worth, double target, double targetAtStart, SavingPace pace, Visit[] visits)
    {
        var counted = worth.History[^1].At;
        var atStart = saving.SavedDivine ?? worth.History[0].Divine;

        // The first count of all explains nothing: everything in it was there before.
        var earned = worth.History.Skip(1).Where(point => point.At > saving.StartedAt).Sum(point => point.FromItems);
        var left = target - worth.Divine;
        return new(
            worth.Divine, counted, SavingPace.HoursPlayed(visits, counted, DateTimeOffset.MaxValue), atStart, saving.SavedDivine is not null, targetAtStart - atStart,
            earned, worth.Divine - atStart - earned, left, HoursFor(left, pace.High), HoursFor(left, pace.Low));
    }

    static double? HoursFor(double left, double? perHour) => left > 0 && perHour > 0 ? left / perHour : null;
}
