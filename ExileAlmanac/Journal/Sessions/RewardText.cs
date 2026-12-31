using System.Text.RegularExpressions;

namespace ExileAlmanac.Journal.Sessions;

/// <summary>Reads the reward text the game writes, which marks glossary words as <c>[Key|Shown text]</c>.</summary>
public static partial class RewardText
{
    /// <summary>Gives the text as a player reads it in the game.</summary>
    /// <param name="reward">The text from the log.</param>
    /// <returns>The text without glossary marks.</returns>
    public static string Plain(string reward) =>
        Glossary().Replace(reward, match => match.Groups[2].Success ? match.Groups[2].Value : match.Groups[1].Value);

    [GeneratedRegex(@"\[([^\]|]+)(?:\|([^\]]+))?\]")]
    private static partial Regex Glossary();
}
