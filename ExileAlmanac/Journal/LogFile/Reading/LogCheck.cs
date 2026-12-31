using System.Text;
using System.Text.RegularExpressions;
using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Journal.LogFile.Reading;

/// <summary>What the reader recognized in one file, before filtering by character.</summary>
/// <param name="Counts">The count and last occurrence of each supported line kind.</param>
/// <param name="Findings">Possible problems backed by the lines seen so far.</param>
/// <param name="Examples">Redacted examples of game lines that nearly matched.</param>
public record LogCheck(LogLineCount[] Counts, LogFinding[] Findings, string[] Examples);

/// <summary>Counts for one supported log line kind.</summary>
/// <param name="Kind">The kind of line.</param>
/// <param name="Count">How many lines matched.</param>
/// <param name="LastAt">When the last matching line was written.</param>
public record LogLineCount(LogLineKind Kind, long Count, DateTimeOffset? LastAt);

/// <summary>The recognized kinds of game log lines.</summary>
public enum LogLineKind
{
    Opening,
    Area,
    AreaName,
    Level,
    Death,
    Reward,
    PassivePicked,
    PassiveTakenBack
}

/// <summary>The reason to question how a log was read.</summary>
public enum LogFindingKind
{
    NoAreas,
    NoLevels,
    PossibleNonEnglish,
    NearMisses,
    MissingRecently,
    NonEnglishLevels
}

/// <summary>A finding, with the kind of line and session window if it went missing.</summary>
/// <param name="Kind">What the check found.</param>
/// <param name="Line">The kind of line if it went missing.</param>
/// <param name="Sessions">How many completed sessions it went missing for.</param>
public record LogFinding(LogFindingKind Kind, LogLineKind? Line = null, int? Sessions = null);

/// <summary>Checks line shapes in a single pass without retaining original lines.</summary>
internal sealed partial class LogDiagnostics
{
    const int RecentSessions = 5;
    const int MaxExamples = 5;
    const int CampaignAreasToCheck = 20;
    const string SceneSource = "[SCENE] Set Source";
    static readonly LogLineKind[] _kinds = Enum.GetValues<LogLineKind>();
    static readonly HashSet<string> _templateWords = new(StringComparer.Ordinal)
    {
        "Generating", "level", "area", "with", "seed", "SCENE", "Set", "Source", "is", "now", "has", "been", "slain", "You", "have", "received"
    };

    readonly LineTally[] _tallies = [.. _kinds.Select(_ => new LineTally())];
    readonly List<string> _examples = [];
    DateTimeOffset _lastMatch;
    int _seenInSession;
    int _finishedSessions;
    int _campaignAreas;
    long _nearMisses;
    long _unmatchedNotices;
    bool _localizedLevels;

    internal void Seen(LogLineKind kind, DateTimeOffset at)
    {
        if (kind == LogLineKind.Opening || at - _lastMatch > LogReader.LongestPause)
            FinishSession();

        var tally = _tallies[(int)kind];
        tally.Count++;
        tally.LastAt = at;
        _seenInSession |= 1 << (int)kind;
        _lastMatch = at;
    }

    internal void SeenLevel(bool localized, DateTimeOffset at)
    {
        _localizedLevels |= localized;
        Seen(LogLineKind.Level, at);
    }

    internal void SeenArea(string code, DateTimeOffset at)
    {
        Seen(LogLineKind.Area, at);
        if (_campaignAreas < CampaignAreasToCheck && Count(LogLineKind.Level) == 0 && AreaCatalog.Find(code).Kind == AreaKind.Campaign)
            _campaignAreas++;
    }

    internal void Unmatched(ReadOnlySpan<char> header, ReadOnlySpan<char> text, DateTimeOffset at)
    {
        var notice = IsSystemNotice(text);
        var scene = text.StartsWith(SceneSource, StringComparison.Ordinal);
        if (!notice && !scene && !text.StartsWith("Generating", StringComparison.Ordinal))
            return;
        if (!IsClientHeader(header))
            return;

        // The 1.0 log format confirmed in poe2brain issue 19 includes [SCENE] Set Source [Hunting Grounds].
        if (scene && AreaName().IsMatch(text))
        {
            // The game sets these while it loads.
            if (!Placeholder().IsMatch(text))
                Seen(LogLineKind.AreaName, at);
            return;
        }

        if (notice && !LooksLikeEnglishNotice(text))
        {
            _unmatchedNotices++;
            return;
        }

        _nearMisses++;
        if (_nearMisses <= MaxExamples)
            _examples.Add(Redacted(text, notice));
    }

    internal LogCheck Snapshot(IEnumerable<DeathNotice>? deaths = null)
    {
        var findings = new List<LogFinding>();
        var areas = Count(LogLineKind.Area);
        if (Count(LogLineKind.Opening) >= 5 && areas == 0)
            findings.Add(new(LogFindingKind.NoAreas));

        var levels = Count(LogLineKind.Level);
        var englishNotices = Count(LogLineKind.Death) + Count(LogLineKind.Reward);
        if (_localizedLevels)
            findings.Add(new(LogFindingKind.NonEnglishLevels));
        else if (areas >= 5 && levels + englishNotices == 0 && _unmatchedNotices >= 12)
            findings.Add(new(LogFindingKind.PossibleNonEnglish));
        else if (_campaignAreas >= CampaignAreasToCheck && levels == 0)
            findings.Add(new(LogFindingKind.NoLevels));

        if (_nearMisses > 0)
            findings.Add(new(LogFindingKind.NearMisses));

        // Only areas come with every session. Rewards end with the campaign, and levels and deaths grow rare on their own.
        // The current session may still be in progress.
        for (var i = (int)LogLineKind.Area; i <= (int)LogLineKind.AreaName; i++)
        {
            if ((_seenInSession & (1 << i)) == 0 && _tallies[i].MissingRecently(_finishedSessions))
                findings.Add(new(LogFindingKind.MissingRecently, _kinds[i], RecentSessions));
        }

        LogLineCount[] counts = [.. _tallies.Select((tally, index) => new LogLineCount(_kinds[index], tally.Count, tally.LastAt))];
        if (deaths is not null)
        {
            var index = (int)LogLineKind.Death;
            var count = counts[index];
            foreach (var death in deaths)
                count = count with { Count = count.Count + 1, LastAt = count.LastAt is { } last && last > death.At ? last : death.At };
            counts[index] = count;
        }

        return new(
            counts,
            [.. findings],
            [.. _examples.Distinct(StringComparer.Ordinal)]);
    }

    internal static bool IsSystemNotice(ReadOnlySpan<char> text)
    {
        if (!text.StartsWith(": ", StringComparison.Ordinal))
            return false;
        var body = text[2..].TrimStart();
        if (body.IsEmpty || body[0] is '@' or '#' or '$' or '%' or '&')
            return false;
        var space = body.IndexOf(' ');
        return !(space < 0 ? body : body[..space]).Contains(':');
    }

    internal static bool IsClientHeader(ReadOnlySpan<char> header)
    {
        var bracket = header.IndexOf('[');
        if (bracket < 0 || header[..bracket].ContainsAnyExcept(" 0123456789abcdefABCDEF"))
            return false;

        var client = header[bracket..];
        const string info = "[INFO Client ";
        const string debug = "[DEBUG Client ";
        var pid = client.StartsWith(info, StringComparison.Ordinal) ? client[info.Length..]
            : client.StartsWith(debug, StringComparison.Ordinal) ? client[debug.Length..] : [];
        return !pid.IsEmpty && !pid.ContainsAnyExceptInRange('0', '9');
    }

    static bool LooksLikeEnglishNotice(ReadOnlySpan<char> text) => text.Contains(" is now level", StringComparison.Ordinal)
        || text.Contains(" has been slain", StringComparison.Ordinal)
        || text.Contains(" has received", StringComparison.Ordinal)
        || text.StartsWith(": You have received", StringComparison.Ordinal);

    static string Redacted(ReadOnlySpan<char> text, bool notice)
    {
        // Only project known template words, structural punctuation and standalone numbers. Nothing free-form passes through.
        const string punctuation = "\"()[]:.,";
        var output = new StringBuilder();
        if (notice && !text.StartsWith(": You have received", StringComparison.Ordinal))
        {
            output.Append(": Name");
            var end = text[2..].IndexOf(' ');
            text = end < 0 ? [] : text[(end + 3)..];
        }

        foreach (var token in text[..Math.Min(text.Length, 240)].ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (output.Length > 0)
                output.Append(' ');
            var word = token.AsSpan().Trim(punctuation);
            var literal = !word.IsEmpty && (!word.ContainsAnyExceptInRange('0', '9') || _templateWords.Contains(word.ToString()));
            if (word.IsEmpty)
            {
                output.Append(token);
                continue;
            }

            var start = token.Length - token.AsSpan().TrimStart(punctuation).Length;
            output.Append(token.AsSpan(0, start));
            if (literal)
                output.Append(word);
            else
                output.Append('…');
            output.Append(token.AsSpan(start + word.Length));
        }
        return output.ToString();
    }

    [GeneratedRegex(@"^\[SCENE\] Set Source \[[^\[\]\r\n]+\]$")]
    private static partial Regex AreaName();

    [GeneratedRegex(@"\[(\(null\)|\(unknown\)|Act \d+)\]$")]
    private static partial Regex Placeholder();

    long Count(LogLineKind kind) => _tallies[(int)kind].Count;

    void FinishSession()
    {
        if ((_seenInSession & ~(1 << (int)LogLineKind.Opening)) != 0)
        {
            _finishedSessions++;
            for (var i = 0; i < _tallies.Length; i++)
            {
                if ((_seenInSession & (1 << i)) != 0)
                    _tallies[i].SeenIn(_finishedSessions);
            }
        }
        _seenInSession = 0;
    }

    sealed class LineTally
    {
        int _lastSession;
        int _previousSession;
        int _thirdLastSession;

        public long Count { get; set; }
        public DateTimeOffset? LastAt { get; set; }

        public void SeenIn(int session) => (_thirdLastSession, _previousSession, _lastSession) = (_previousSession, _lastSession, session);

        public bool MissingRecently(int session) => _thirdLastSession > 0 && _lastSession - _thirdLastSession < RecentSessions
            && session - _lastSession >= RecentSessions;
    }
}
