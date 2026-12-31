using System.Net;

namespace ExileAlmanac.Ask.Answering;

/// <summary>The model the player set up. A plain class, so that printing it never prints the key.</summary>
internal sealed class ChosenModel
{
    internal const string Section = "Ask";

    ChosenModel(Uri endpoint, string name, string key)
    {
        Endpoint = endpoint;
        Name = name;
        Key = key;
    }

    internal Uri Endpoint { get; }

    internal string Name { get; }

    internal string Key { get; }

    /// <summary>Whether the address itself is on this machine. The container's name for its host counts.</summary>
    internal bool OnThisMachine => Endpoint.IdnHost is "localhost" or "host.docker.internal" ||
        (IPAddress.TryParse(Endpoint.IdnHost, out var ip) && IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip));

    // Ollama passes models tagged cloud on to its own servers: https://docs.ollama.com/cloud
    bool RunsInOllamaCloud => Name.EndsWith(":cloud", StringComparison.OrdinalIgnoreCase) || Name.EndsWith("-cloud", StringComparison.OrdinalIgnoreCase);

    /// <summary>Says where a question and its figures go.</summary>
    internal string Destination
    {
        get
        {
            if (!OnThisMachine)
            {
                var open = Endpoint.Scheme == Uri.UriSchemeHttp ? " The address uses http, so they are not encrypted on the way." : string.Empty;
                return $"Your question and the figures the model looks up go to {Endpoint.Authority}, which is not this machine. Whoever runs it can see them and may keep them.{open}";
            }
            return RunsInOllamaCloud
                ? $"Your question and the figures the model looks up go to {Endpoint.Authority} on this machine. The model's name ends in cloud, which Ollama uses for models on its own servers, so they are probably sent on from there."
                : $"Your question and the figures the model looks up go to {Endpoint.Authority}. That stays on this machine.";
        }
    }

    /// <summary>Reads the settings. Without an address and a name, asking is off.</summary>
    /// <param name="configuration">The almanac's settings.</param>
    /// <returns>The model, or what is wrong with the settings; an empty text when there are none.</returns>
    internal static Result<ChosenModel, string> In(IConfiguration configuration)
    {
        var settings = configuration.GetSection(Section);
        var address = settings["Endpoint"]?.Trim() ?? string.Empty;
        var name = settings["Model"]?.Trim() ?? string.Empty;
        if (address.Length == 0 && name.Length == 0)
            return string.Empty;
        if (address.Length == 0)
            return "Ask:Model is set, but Ask:Endpoint is not.";
        // The address itself is not repeated here: a wrong one may hold a password.
        if (!Uri.TryCreate(address, UriKind.Absolute, out var endpoint) || endpoint.Scheme is not ("http" or "https"))
            return "Ask:Endpoint is not an http or https address.";
        if (endpoint.UserInfo.Length > 0 || endpoint.Query.Length > 0 || endpoint.Fragment.Length > 0)
            return "Ask:Endpoint may only hold a host, a port and a path. Put a key in Ask:Key.";
        if (name.Length == 0)
            return "Ask:Endpoint is set, but Ask:Model is not.";
        return new ChosenModel(endpoint, name, settings["Key"]?.Trim() ?? string.Empty);
    }
}
