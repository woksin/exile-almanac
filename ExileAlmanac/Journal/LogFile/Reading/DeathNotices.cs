namespace ExileAlmanac.Journal.LogFile.Reading;

/// <summary>A possible death, with only the parts needed to recognise it and put it in a session.</summary>
internal record DeathNotice(string Name, DateTimeOffset At, DateTimeOffset StartedAt, string AreaCode);

/// <summary>Keeps a bounded sample of unmatched game notices, never the original log lines.</summary>
internal sealed class DeathNotices(string? learned)
{
    internal const int MaximumWordingLength = 160;
    const int MaximumNameLength = 64;
    const int MaximumBodies = 2048;
    const int MaximumSamplesPerBody = 2048;
    readonly Dictionary<string, List<Place>> _notices = new(StringComparer.Ordinal);

    internal IEnumerable<(string Wording, DeathNotice Notice)> Candidates(IEnumerable<string> names, HashSet<string> own)
    {
        // Some languages do not put a space after a name. Prefer the longest known matching name.
        var known = names.OrderByDescending(name => name.Length).ToLookup(name => name[0]);
        foreach (var (body, places) in _notices)
        {
            var name = known[body[0]].FirstOrDefault(name => NameStarts(body, name));
            if (name is null || !own.Contains(name) || body.Length - name.Length > MaximumWordingLength)
                continue;
            var wording = body[name.Length..];
            foreach (var place in places)
                yield return (wording, place.WithName(name));
        }
    }

    internal IEnumerable<DeathNotice> WithWording(string wording, HashSet<string> own)
    {
        foreach (var name in own)
            if (_notices.TryGetValue(name + wording, out var places))
                foreach (var place in places)
                    yield return place.WithName(name);
    }

    internal void Read(ReadOnlySpan<char> text, DateTimeOffset at, DateTimeOffset startedAt, string areaCode)
    {
        var body = text[2..];
        if (body.Length is < 2 or > MaximumNameLength + MaximumWordingLength || HasControl(body))
            return;
        var matchesLearned = learned is not null && body.EndsWith(learned, StringComparison.Ordinal) && body.Length > learned.Length;
        var key = body.ToString();
        if (!_notices.TryGetValue(key, out var places))
        {
            if (_notices.Count >= MaximumBodies && !matchesLearned)
                return;
            _notices.Add(key, places = []);
        }
        var place = new Place(at, startedAt, areaCode);
        if (places.Count < MaximumSamplesPerBody || matchesLearned)
            places.Add(place);
        else
            places[^1] = place;
    }

    static bool NameStarts(string body, string name) => body.Length > name.Length && body.StartsWith(name, StringComparison.Ordinal)
        && !char.IsAsciiLetterOrDigit(body[name.Length]) && body[name.Length] != '_';

    static bool HasControl(ReadOnlySpan<char> value)
    {
        foreach (var character in value)
            if (char.IsControl(character))
                return true;
        return false;
    }

    readonly record struct Place(DateTimeOffset At, DateTimeOffset StartedAt, string AreaCode)
    {
        internal DeathNotice WithName(string name) => new(name, At, StartedAt, AreaCode);
    }
}
