namespace ExileAlmanac.Journal.LogFile.Following;

/// <summary>Names the time zone this machine is set to.</summary>
static class MachineTimeZone
{
    const string Zones = "zoneinfo/";

    /// <summary>Reads the name the player chose; .NET names the first zone with the same rules, such as Atlantic/Jan_Mayen for Europe/Oslo.</summary>
    /// <returns>The name of the time zone.</returns>
    public static string Name()
    {
        if (OperatingSystem.IsWindows() || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TZ"))) return TimeZoneInfo.Local.Id;
        try
        {
            var target = new FileInfo("/etc/localtime").LinkTarget;
            var start = target?.IndexOf(Zones, StringComparison.Ordinal) ?? -1;
            return start < 0 ? TimeZoneInfo.Local.Id : target![(start + Zones.Length)..];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return TimeZoneInfo.Local.Id;
        }
    }
}
