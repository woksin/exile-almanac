using ExileAlmanac.Campaign.Rewards.Taking;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;

namespace ExileAlmanac.Campaign.Rewards.Checking;

/// <summary>What is known about a reward for this character.</summary>
public enum RewardState { Visited = 0, NotVisited = 1, Taken = 2 }

/// <summary>A reward and the evidence, if any, that this character took it.</summary>
public record RewardRow(
    string Id, int Act, string AreaCode, string AreaName, string How, string? Gives, string[] Choices,
    RewardState State, string? Choice, bool Ticked, bool Guessed, Guid? SessionId, DateTimeOffset? ReceivedAt);

/// <summary>A bonus added up from checked rewards and those still open.</summary>
public record BonusTotal(string Name, string Unit, int Taken, int Open);

/// <summary>Resistances from the player's own ticks, not guesses or the campaign penalty.</summary>
public record TickedResistances(int Fire, int Cold, int Lightning, int Chaos);

/// <summary>A log notice the almanac could not put on the checklist.</summary>
public record UnplacedReward(string Text, string AreaName, Guid SessionId, DateTimeOffset At);

/// <summary>The permanent rewards checklist for one character.</summary>
[ReadModel]
public record RewardChecklist(string Id, RewardRow[] Rows, BonusTotal[] Totals, int OpenChoices, TickedResistances Resistances, UnplacedReward[] Unplaced)
{
    /// <summary>Permanent rewards for your characters, most recently played first.</summary>
    public static ISubject<IEnumerable<RewardChecklist>> MyRewardChecklists(IReadModels models) =>
        RewardPlay.Observe(models).Select(play => (IEnumerable<RewardChecklist>)play.Checklists).AsLiveQuery();
}

internal record RewardPlay(PlaySession[] Sessions, Visit[] Visits, RewardChecklist[] Checklists)
{
    internal static IObservable<RewardPlay> Observe(IReadModels models) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), RewardHistory.Read)
            .CombineLatest(models.Observe<RewardTicks>(), (history, ticks) => new RewardPlay(history.Sessions, history.Visits, Check(history, ticks)));

    internal static RewardChecklist[] Check(RewardHistory history, IEnumerable<RewardTicks> ticks)
    {
        var played = history.Visits.Select((visit, index) => (Visit: visit, Index: index)).ToLookup(entry => entry.Visit.Character);
        var notices = history.Notices.ToLookup(notice => notice.Character);
        var byCharacter = ticks.ToDictionary(tick => tick.Id.Value, tick => tick.Taken, StringComparer.Ordinal);
        return [.. history.Characters.OrderByDescending(name => played[name].LastOrDefault().Visit?.LeftAt).ThenBy(name => name, StringComparer.Ordinal)
            .Select(name => For(name, played[name].DistinctBy(entry => entry.Visit.Area.Code).ToDictionary(entry => entry.Visit.Area.Code, entry => entry.Index),
                notices[name], byCharacter.GetValueOrDefault(name) ?? []))];
    }

    static RewardChecklist For(string character, Dictionary<string, int> entered, IEnumerable<RewardNotice> notices, CampaignRewardTaken[] ticks)
    {
        var (seen, unplaced) = RewardMatches.Place(entered, notices);
        var ticked = ticks.ToDictionary(tick => tick.RewardId.Value, tick => tick.Choice.Length == 0 ? null : tick.Choice, StringComparer.Ordinal);
        var rows = RewardCatalog.All.Select(reward => Row(reward, entered.ContainsKey(reward.Area), ticked, seen)).ToArray();
        var totals = rows.Zip(RewardCatalog.All)
            .SelectMany(pair => pair.Second.BonusesFor(pair.First.Choice).Select(bonus => (bonus, pair.First.State)))
            .GroupBy(entry => (entry.bonus.Name, entry.bonus.Unit))
            .Select(group => new BonusTotal(group.Key.Name, group.Key.Unit,
                group.Where(entry => entry.State == RewardState.Taken).Sum(entry => entry.bonus.Amount),
                group.Where(entry => entry.State != RewardState.Taken).Sum(entry => entry.bonus.Amount))).ToArray();
        var bonuses = RewardCatalog.All.Where(reward => ticked.ContainsKey(reward.Id)).SelectMany(reward => reward.BonusesFor(ticked[reward.Id])).ToArray();
        int Resistance(string element) => bonuses.Where(bonus => bonus.Name == $"{element} resistance" && bonus.Unit == "%").Sum(bonus => bonus.Amount);
        return new(character, rows, totals, rows.Count(row => row.State != RewardState.Taken && row.Choices.Length > 0),
            new(Resistance("Fire"), Resistance("Cold"), Resistance("Lightning"), Resistance("Chaos")), unplaced);
    }

    static RewardRow Row(RewardDefinition reward, bool entered, Dictionary<string, string?> ticked, Dictionary<string, MatchedReward> seen)
    {
        var tick = ticked.TryGetValue(reward.Id, out var choice);
        var match = seen.GetValueOrDefault(reward.Id);
        var state = tick || match is not null ? RewardState.Taken : entered ? RewardState.Visited : RewardState.NotVisited;
        return new(reward.Id, reward.Act, reward.Area, reward.AreaName, reward.How, reward.Gives, reward.Choices,
            state, tick ? choice : match?.Choice, tick, !tick && match is { Guessed: true },
            tick ? null : match?.Notice.SessionId.Value, tick ? null : match?.Notice.At);
    }
}


internal record RewardHistory(PlaySession[] Sessions, Visit[] Visits, RewardNotice[] Notices, string[] Characters)
{
    internal static RewardHistory Read(IEnumerable<PlaySession> sessions, IEnumerable<ClaimedCharacter> claims)
    {
        PlaySession[] all = [.. sessions];
        ClaimedCharacter[] own = [.. claims.Where(claim => !claim.Released)];
        var notices = new List<RewardNotice>();
        var visits = Timeline.Build(all, own, notices);
        return new(all, visits, [.. notices], [.. own.Select(claim => claim.Id.Value)]);
    }
}
