using System.Text.RegularExpressions;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Campaign.Rewards.Checking;

internal record MatchedReward(RewardNotice Notice, string? Choice, bool Guessed);

/// <summary>Fits log notices to the catalog without inferring completion just from a visit.</summary>
internal static partial class RewardMatches
{
    static readonly string _points = Plain(RewardCatalog.PassivePoints);
    static readonly string _weaponSetPoints = Plain(RewardCatalog.WeaponSetPoints);
    static readonly ILookup<string, (RewardDefinition Reward, string? Choice)> _wording = RewardCatalog.All.Where(reward => !reward.Points)
        .SelectMany(reward => reward.Choices.Length == 0 ? new[] { (Reward: reward, Choice: (string?)null) } : reward.Choices.Select(choice => (Reward: reward, Choice: (string?)choice)))
        .ToLookup(item => Plain(item.Choice ?? item.Reward.Gives!));

    internal static (Dictionary<string, MatchedReward> Seen, UnplacedReward[] Unplaced) Place(
        Dictionary<string, int> entered, IEnumerable<RewardNotice> notices)
    {
        // Fit each notice once. A tick overrides the row, not the matching: confirming a guess must not move the same points to another reward.
        var seen = new Dictionary<string, MatchedReward>(StringComparer.Ordinal);
        var unplaced = new List<UnplacedReward>();
        foreach (var notice in notices)
        {
            var text = RewardText.Plain(notice.Text);
            var plain = Plain(text);
            if (plain == _weaponSetPoints)
                continue;

            if (plain == _points)
            {
                if (FitPoints(notice, entered, seen) is { } reward)
                {
                    seen.Add(reward.Id, new(notice, null, true));
                    continue;
                }
            }
            else if (FitWording(plain, notice.AreaCode) is { } match && seen.TryAdd(match.Reward.Id, new(notice, match.Choice, false)))
                continue;

            unplaced.Add(new(text, notice.AreaCode.Length > 0 ? AreaCatalog.Find(notice.AreaCode).Name : "", notice.SessionId.Value, notice.At));
        }
        return (seen, [.. unplaced]);
    }

    static RewardDefinition? FitPoints(RewardNotice notice, Dictionary<string, int> entered, Dictionary<string, MatchedReward> seen) =>
        RewardCatalog.All.Where(reward => reward.Points && !seen.ContainsKey(reward.Id)
            && (reward.Area == notice.AreaCode || reward.PointsAlsoIn.Contains(notice.AreaCode))
            && entered.GetValueOrDefault(reward.Area, int.MaxValue) <= notice.VisitIndex)
            .MinBy(reward => entered[reward.Area]);

    static (RewardDefinition Reward, string? Choice)? FitWording(string text, string area)
    {
        var candidates = _wording[text];
        var here = candidates.Where(item => item.Reward.Area == area).ToArray();
        if (here.Length == 1)
            return here[0];
        return candidates.Count() == 1 ? candidates.Single() : null;
    }

    static string Plain(string text) => Spacing().Replace(
        Connective().Replace(RewardText.Plain(text).ToLowerInvariant(), "").Replace("%", "").Replace("+", ""), " ").Trim().TrimEnd('.');

    [GeneratedRegex(@"\bto\b")]
    private static partial Regex Connective();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spacing();
}
