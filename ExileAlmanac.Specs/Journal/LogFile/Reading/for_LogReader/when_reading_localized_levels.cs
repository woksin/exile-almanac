using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_reading_localized_levels : Specification
{
    const string Header = "2026/01/02 19:00:01 123 123abc [INFO Client 987] ";
    readonly LogReader _reader = new(TimeZoneInfo.Utc);

    [Theory]
    [InlineData("Trailkeeper (Mönch) ist jetzt Stufe 12", "Monk")]
    [InlineData("Trailkeeper (Évocateur) vient de passer au niveau 12.", "Invoker")]
    [InlineData("Trailkeeper (Monje) es ahora nivel 12", "Monk")]
    [InlineData("Trailkeeper (Monge) chegou ao nível 12", "Monk")]
    [InlineData("Trailkeeper (Monge) agora está no nível 12", "Monk")]
    [InlineData("Trailkeeper (Монах) достигает 12 уровня", "Monk")]
    [InlineData("Trailkeeper (몽크)의 레벨이 12이(가) 되었습니다", "Monk")]
    [InlineData("Trailkeeper (モンク)は現在レベル12です", "Monk")]
    [InlineData("Trailkeeper (Monk) ขึ้นเลเวล 12 แล้ว", "Monk")]
    [InlineData("Trailkeeper (僧侶) 現在等級 12", "Monk")]
    [InlineData("Trailkeeper (Keşiş) artık 12. seviyede", "Keşiş")]
    [InlineData("Trailkeeper (Unbekannte Klasse) ist jetzt Stufe 12", "Unbekannte Klasse")]
    void should_record_the_level_and_normalize_only_known_classes(string announcement, string english)
    {
        _reader.Read(Header + ": " + announcement);

        var entry = _reader.Sessions.Single().Entries.Single();
        entry.Kind.ShouldEqual(PlayEntryKind.Level);
        entry.Subject.ShouldEqual("Trailkeeper");
        var reached = (CharacterLevelReached)new RecordPlay(new(Guid.NewGuid()), entry.At, [entry]).Handle(null, null).Last();
        reached.Level.ShouldEqual(12);
        reached.Class.ShouldEqual(english);
        _reader.Check.Findings.Single().Kind.ShouldEqual(LogFindingKind.NonEnglishLevels);
    }
}
