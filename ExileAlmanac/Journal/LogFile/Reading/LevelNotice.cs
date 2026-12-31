using System.Globalization;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Journal.LogFile.Reading;

/// <summary>Reads the client's localized level-up announcement.</summary>
internal partial record LevelNotice(string Name, string Class, int Level, bool Localized)
{
    // LOG_LEVEL_UP in Exiled Exchange 2 (MIT), dataParser/output/<locale>/client_strings.js.
    // Thai and Turkish follow the supplied templates; neither file is published there.
    // Keep both Portuguese forms: the current EE2 data uses "agora está no nível".
    static readonly (string Before, string After, int Locale)[] _endings =
    [
        (" is now level ", "", 0),
        (" ist jetzt Stufe ", "", 1),
        (" vient de passer au niveau ", ".", 2),
        (" es ahora nivel ", "", 3),
        (" chegou ao nível ", "", 4),
        (" agora está no nível ", "", 4),
        (" достигает ", " уровня", 5),
        ("의 레벨이 ", "이(가) 되었습니다", 6),
        ("は現在レベル", "です", 7),
        (" ขึ้นเลเวล ", " แล้ว", 8),
        (" 現在等級 ", "", 9),
        (" artık ", ". seviyede", 10)
    ];

    [GeneratedRegex(@"^: (\S{1,64}) \(([^)]{1,40})\)(.*)$")]
    private static partial Regex Shape();

    internal static LevelNotice? Read(string text)
    {
        if (Shape().Match(text) is not { Success: true } line)
            return null;

        var ending = line.Groups[3].ValueSpan;
        foreach (var (before, after, locale) in _endings)
        {
            if (ending.Length <= before.Length + after.Length || !ending.StartsWith(before, StringComparison.Ordinal) || !ending.EndsWith(after, StringComparison.Ordinal))
                continue;
            var digits = ending[before.Length..(ending.Length - after.Length)];
            if (digits.Length <= 3 && !digits.ContainsAnyExceptInRange('0', '9') && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var level))
                return new(line.Groups[1].Value, LocalClassNames.InEnglish(locale, line.Groups[2].Value), level, locale != 0);
        }
        return null;
    }
}
