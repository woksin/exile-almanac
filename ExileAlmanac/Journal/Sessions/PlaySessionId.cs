using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ExileAlmanac.Journal.Sessions;

/// <summary>One continuous stretch of play.</summary>
/// <param name="Value">The underlying identifier.</param>
public record PlaySessionId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly PlaySessionId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator PlaySessionId(Guid value) => new(value);

    /// <summary>
    /// The identity follows from when the session started, as the game's clock wrote it, so reading the same log
    /// twice, or reading it live and importing it later, always lands on the same session.
    /// </summary>
    /// <param name="startedAt">The local time in the log.</param>
    /// <returns>The session's identity.</returns>
    public static PlaySessionId For(DateTimeOffset startedAt)
    {
        var text = "play-session:" + startedAt.DateTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        return new(new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16)));
    }
}
