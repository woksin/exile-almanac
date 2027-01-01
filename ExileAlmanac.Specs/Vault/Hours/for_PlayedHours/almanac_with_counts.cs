using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;
using ExileAlmanac.Vault.Hours.Reading;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Specs.Vault.Hours.for_PlayedHours;

public class almanac_with_counts : Specification
{
    protected const string League = "Invented";
    protected const string Exile = "Wayfarer";
    protected static readonly DateTimeOffset _at = DateTimeOffset.UnixEpoch.AddDays(1);
    protected readonly QueryScenario<PlayedHours> _almanac = new();
    protected PlayedHours[] _reports = [];

    protected async Task ReadHours()
    {
        var result = await _almanac.Perform(nameof(PlayedHours.HoursInLeague), new QueryArguments { ["league"] = League });
        result.IsSuccess.ShouldBeTrue();
        _reports = [.. (IEnumerable<PlayedHours>)result.Data];
    }

    protected void Given<T>(string id, T model) where T : class => _almanac.Given.ForEventSource(id).ReadModel(model);

    protected void Claim(string name, bool released = false) => _almanac.Given.ForEventSource(name).ReadModel(new ClaimedCharacter(name, released));

    protected void CountIn(string league, params VaultCount[] counts) => _almanac.Given.ForEventSource(league).ReadModel(new VaultLedger(league, counts));

    protected static VaultCount Count(int hour, int orbs, double each = 1) => new(_at.AddHours(hour), [new("orb", "Orb", orbs, each)]);

    protected void Play(DateTimeOffset from, DateTimeOffset to, params PlayEntry[] entries)
    {
        var id = PlaySessionId.For(from);
        _almanac.Given.ForEventSource(id.Value.ToString()).ReadModel(new PlaySession(id, from, to, entries));
    }

    protected void Map(int hour, string name)
    {
        var at = _at.AddHours(hour);
        Play(at, at.AddHours(1), new(PlayEntryKind.Area, at, "MapRiverside", Instance: hour + 1), new(PlayEntryKind.Death, at.AddMinutes(1), name));
    }

    void Destroy() => _almanac.Dispose();
}
