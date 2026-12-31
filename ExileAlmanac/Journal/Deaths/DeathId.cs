using System.Globalization;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Journal.Deaths;

/// <summary>Identifies one death: who died, and the second the log gives.</summary>
/// <param name="Value">The character and the time.</param>
public record DeathId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Converts text to an identity.</summary>
    /// <param name="value">The character and the time.</param>
    public static implicit operator DeathId(string value) => new(value);

    /// <summary>The identity of a character's death.</summary>
    /// <param name="character">Who died.</param>
    /// <param name="at">When.</param>
    /// <returns>The same identity every time the log is read.</returns>
    public static DeathId For(CharacterName character, DateTimeOffset at) => new(string.Create(CultureInfo.InvariantCulture, $"{character.Value}:{at.ToUnixTimeSeconds()}"));
}
