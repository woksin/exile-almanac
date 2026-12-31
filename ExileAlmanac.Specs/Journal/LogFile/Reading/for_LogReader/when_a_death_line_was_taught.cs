using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.LogFile.RecognisingDeaths;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_a_death_line_was_taught : Specification
{
    const string Wording = "が倒れました。";
    static readonly DateTimeOffset _start = new(2026, 1, 2, 19, 0, 0, TimeSpan.Zero);
    readonly LogReader _reader = new(TimeZoneInfo.Utc);
    readonly HashSet<string> _own = new(StringComparer.Ordinal) { "Trailkeeper" };

    void Establish()
    {
        Read(0, "Generating level 10 area \"G1_11\" with seed 1");
        Read(1, ": Trailkeeper" + Wording);
        Read(2, ": Trailkeeper (モンク)は現在レベル12です");
        Read(3, ": PartyWalker (モンク)は現在レベル12です");
        Read(4, ": PartyWalker" + Wording);
        Read(5, ": Trailkeeper has been slain.");
        Read(6, ": Trailkeeper" + Wording);
        Read(7, "#Trailkeeper: Trailkeeper" + Wording);
        Read(8, ": Trailkeeper: Trailkeeper" + Wording);
        Read(9, ": Trailkeeper" + Wording, "[INFO Other 42]");
    }

    [Fact]
    void should_suggest_only_game_notices_for_a_claimed_name_seen_levelling()
    {
        var candidates = _reader.DeathCandidates(_own);

        candidates.Select(candidate => candidate.Wording).ShouldEqual([Wording, Wording]);
        candidates.MaxBy(candidate => candidate.Notice.At).Notice.At.ShouldEqual(_start.AddSeconds(6));
        candidates.Last().Notice.AreaCode.ShouldEqual("G1_11");
    }

    [Fact]
    void should_replay_a_taught_line_and_take_back_only_the_deaths_it_added()
    {
        var session = _reader.Sessions.Single();
        var choice = new DeathLineRecognised(Guid.NewGuid(), Wording);
        var id = PlaySessionId.For(_start);
        var prior = new PlaySession(id, _start, null, [.. session.Entries]);
        var deaths = _reader.RecognisedDeaths(choice.Wording, _own);
        var recorded = (DeathsReadFromRecognisedLine)new RecordPlay(id, _start, [])
        {
            DeathLineId = choice.LineId,
            RecognisedDeaths = [.. deaths.Select(death => new PlayEntry(PlayEntryKind.Death, death.At, death.Name))]
        }.Handle(prior, null).Single();
        var after = PlaySession.Reduce(recorded, prior)!;
        var takenBack = (RecognisedDeathsTakenBack)new TakeBackRecognisedDeaths(id, choice.LineId).Handle(after).Single();

        after.Entries.Where(entry => entry.Kind == PlayEntryKind.Death).Select(entry => entry.At).ShouldEqual([_start.AddSeconds(1), _start.AddSeconds(5), _start.AddSeconds(6)]);
        _reader.CheckIncluding(deaths).Counts.Single(count => count.Kind == LogLineKind.Death).Count.ShouldEqual(3L);
        PlaySession.Reduce(takenBack, after)!.Entries.ShouldEqual(prior.Entries);
    }

    void Read(int second, string text, string source = "[INFO Client 987]") =>
        _reader.Read(FormattableString.Invariant($"{_start.AddSeconds(second):yyyy/MM/dd HH:mm:ss} 123 123abc {source} {text}"));
}
