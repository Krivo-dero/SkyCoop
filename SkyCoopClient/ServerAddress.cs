using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace SkyCoop
{
    internal static class ServerAddress
    {
        internal static bool TryParse(string address, int defaultPort, out string host, out int port)
        {
            host = (address ?? "").Trim();
            port = defaultPort;
            if (host.Length == 0)
            {
                host = "127.0.0.1";
                return true;
            }

            if (host.StartsWith("["))
            {
                int end = host.IndexOf(']');
                if (end < 0 || !IPAddress.TryParse(host[1..end], out var ipv6) ||
                    ipv6.AddressFamily != AddressFamily.InterNetworkV6)
                    return false;
                string suffix = host[(end + 1)..];
                host = ipv6.ToString();
                return suffix.Length == 0 || (suffix.StartsWith(":") && TryPort(suffix[1..], out port));
            }

            int colon = host.IndexOf(':');
            if (colon >= 0)
            {
                if (host.IndexOf(':', colon + 1) >= 0)
                    return IPAddress.TryParse(host, out var ipv6) && ipv6.AddressFamily == AddressFamily.InterNetworkV6;
                if (!TryPort(host[(colon + 1)..], out port))
                    return false;
                host = host[..colon];
            }
            return Uri.CheckHostName(host) is UriHostNameType.Dns or UriHostNameType.IPv4;
        }

        private static bool TryPort(string value, out int port) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out port) && port > 0 && port <= 65535;
    }
}
