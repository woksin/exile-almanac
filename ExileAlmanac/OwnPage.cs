using System.Net;

namespace ExileAlmanac;

/// <summary>Tells the almanac's own page, open on this machine, from anything else that sends a request.</summary>
internal static class OwnPage
{
    /// <summary>Whether a request came from a page the almanac itself served to this machine.</summary>
    /// <param name="request">The request. A browser always names its page's origin with a POST.</param>
    /// <returns>True when it did.</returns>
    internal static bool Sent(HttpRequest request) => Sent(
        request.Headers.Origin.ToString(),
        $"{request.Scheme}://{request.Host}",
        request.HttpContext.Connection.RemoteIpAddress,
        request.HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue("DOTNET_RUNNING_IN_CONTAINER", false));

    /// <summary>Whether a request came from a page the almanac itself served to this machine.</summary>
    /// <param name="origin">The page's origin.</param>
    /// <param name="own">The almanac's own origin.</param>
    /// <param name="from">Where the connection came from.</param>
    /// <param name="inContainer">In a container this machine's browser arrives through a gateway, so its address says nothing.</param>
    /// <returns>True when it did.</returns>
    internal static bool Sent(string origin, string own, IPAddress? from, bool inContainer) =>
        string.Equals(origin, own, StringComparison.OrdinalIgnoreCase) &&
        (inContainer || (from is not null && IPAddress.IsLoopback(from.IsIPv4MappedToIPv6 ? from.MapToIPv4() : from)));
}
