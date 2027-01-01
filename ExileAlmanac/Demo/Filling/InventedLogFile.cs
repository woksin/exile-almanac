using System.Globalization;

namespace ExileAlmanac.Demo.Filling;

/// <summary>
/// Where the invented log is kept. Its folder is named after the moment it was made for, so the same log can be written
/// again when the machine clears its temporary files.
/// </summary>
internal static class InventedLogFile
{
    const string PointsLog = "1.0-";
    const string MomentFormat = "yyyyMMdd-HHmmss";
    static readonly string _root = Path.Combine(Path.GetTempPath(), DemoMode.EventStore);

    /// <summary>Gives the path of the log for a moment.</summary>
    /// <param name="now">The local time.</param>
    /// <returns>The full path.</returns>
    internal static string PathFor(DateTime now) => PathAt(now, PointsLog);

    internal static bool HasRewardPairs(string path) => Path.GetFileName(Path.GetDirectoryName(path))?.StartsWith(PointsLog, StringComparison.Ordinal) is true;

    static string PathAt(DateTime now, string prefix) => Path.Combine(_root, prefix + now.ToString(MomentFormat, CultureInfo.InvariantCulture), "Client.txt");

    /// <summary>Gives the moment a log was made for.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The local time, or null when this is not an invented log.</returns>
    internal static DateTime? MomentOf(string path)
    {
        var folder = Path.GetFileName(Path.GetDirectoryName(path));
        var prefix = HasRewardPairs(path) ? PointsLog : string.Empty;
        return DateTime.TryParseExact(folder?[prefix.Length..], MomentFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var now)
            && PathAt(now, prefix) == path ? now : null;
    }

    /// <summary>Writes the log, unless it is there.</summary>
    /// <param name="path">The path that was chosen for the invented log.</param>
    /// <param name="now">The moment it is made for.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>Awaitable task.</returns>
    internal static async Task Keep(string path, DateTime now, CancellationToken cancellationToken)
    {
        if (File.Exists(path))
            return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllLinesAsync(path, InventedLog.Write(now, rewardPairs: HasRewardPairs(path)), cancellationToken);
    }
}
