using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;

namespace ExileAlmanac.Mcp;

/// <summary>An HTTP origin whose connections cannot resolve or route to a remote machine.</summary>
sealed record LoopbackAddress(Uri Origin, IPAddress[] Addresses)
{
    internal const string Default = "http://localhost:5210";

    internal static bool TryParse(string text, [NotNullWhen(true)] out LoopbackAddress? address)
    {
        address = null;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return false;
        if (!IsPlainOrigin(uri))
            return false;

        if (uri.IdnHost == "localhost")
        {
            address = new(uri, [IPAddress.IPv6Loopback, IPAddress.Loopback]);
            return true;
        }

        if (!IPAddress.TryParse(uri.IdnHost, out var ip) || !IsLoopback(ip))
            return false;
        address = new(uri, [ip]);
        return true;
    }

    internal SocketsHttpHandler CreateHandler() => new()
    {
        UseProxy = false,
        UseCookies = false,
        AllowAutoRedirect = false,
        ConnectCallback = Connect
    };

    async ValueTask<Stream> Connect(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        // Do not look up even localhost, and do not reuse this handler for any other origin.
        if (!string.Equals(context.DnsEndPoint.Host.Trim('[', ']'), Origin.IdnHost.Trim('[', ']'), StringComparison.OrdinalIgnoreCase) ||
            context.DnsEndPoint.Port != Origin.Port)
            throw new HttpRequestException("Only the configured loopback origin is allowed.");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(Addresses, Origin.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    static bool IsPlainOrigin(Uri uri) => uri.AbsolutePath == "/" && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.Port > 0;

    static bool IsLoopback(IPAddress ip) => IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);
}
