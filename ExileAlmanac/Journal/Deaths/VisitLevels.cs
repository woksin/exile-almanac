using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Deaths;

/// <summary>Works out a character's level at a moment inside a visit; the visit itself only carries the level when leaving.</summary>
internal static class VisitLevels
{
    /// <summary>The character's level at a moment.</summary>
    /// <param name="visit">The visit.</param>
    /// <param name="at">The moment.</param>
    /// <returns>The level, or 0 when not known.</returns>
    internal static int LevelAt(this Visit visit, DateTimeOffset at) =>
        visit.Levels.LastOrDefault(level => level.At <= at)?.Level ?? (visit.Levels.Length > 0 ? visit.Levels[0].Level - 1 : visit.CharacterLevel);
}
