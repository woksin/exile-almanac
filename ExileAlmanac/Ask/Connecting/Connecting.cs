namespace ExileAlmanac.Ask.Connecting;

/// <summary>Where the program that connects an assistant to the almanac lies on this machine.</summary>
/// <param name="Path">Its full path.</param>
/// <param name="Built">Whether it has been built.</param>
[ReadModel]
public record AssistantBridge(string Path, bool Built)
{
    const string Name = "ExileAlmanac.Mcp";

    /// <summary>Finds the newest build, or says where the first one will be.</summary>
    /// <param name="environment">Knows the almanac's own folder.</param>
    /// <returns>The place.</returns>
    public static AssistantBridge FindAssistantBridge(IWebHostEnvironment environment)
    {
        var project = new DirectoryInfo(System.IO.Path.GetFullPath(System.IO.Path.Combine(environment.ContentRootPath, "..", Name)));
        var output = new DirectoryInfo(System.IO.Path.Combine(project.FullName, "bin"));
        var newest = output.Exists
            ? output.EnumerateFiles($"{Name}.dll", SearchOption.AllDirectories).OrderByDescending(file => file.LastWriteTimeUtc).FirstOrDefault()
            : null;
        return newest is null
            ? new(System.IO.Path.Combine(output.FullName, "Debug", $"net{Environment.Version.Major}.0", $"{Name}.dll"), false)
            : new(newest.FullName, true);
    }
}
