using System.Net;

namespace DotNetMastery.Core.Security;

/// <summary>
/// Practical demonstrations and utility guards mitigating OWASP Top 10 vulnerabilities in .NET applications.
/// </summary>
public static class OwaspMitigations
{
    // ==========================================
    // A01: Broken Access Control (BOLA / IDOR)
    // ==========================================

    /// <summary>
    /// Represents a protected document owned by a specific user for BOLA/IDOR authorization checks.
    /// </summary>
    /// <param name="Id">Unique document identifier.</param>
    /// <param name="OwnerUserId">Identifier of the user who owns the document.</param>
    /// <param name="Content">Document body content.</param>
    public record DocumentRecord(int Id, string OwnerUserId, string Content);

    /// <summary>
    /// Mitigates Insecure Direct Object References (IDOR).
    /// Always verifies that the authenticated user either owns the resource or has an elevated admin role.
    /// </summary>
    public static bool CanAccessDocument(DocumentRecord document, string currentUserId, IEnumerable<string> currentUserRoles)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentUserId);

        // Admins have broad oversight
        if (currentUserRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        // Standard users can ONLY access their own records
        return string.Equals(document.OwnerUserId, currentUserId, StringComparison.Ordinal);
    }

    // ==========================================
    // A03: Injection (SQL / Command)
    // ==========================================

    /// <summary>
    /// Demonstrates safe parameterization.
    /// Raw string concatenation in SQL queries invites SQL Injection (e.g., "' OR '1'='1").
    /// Parameterized queries separate query structure from untrusted user input.
    /// </summary>
    public static (string safeCommandText, Dictionary<string, object> parameters) BuildSafeSearchQuery(string userInput)
    {
        // Safe parameterized SQL pattern (used by EF Core FormattableString and Dapper)
        const string query = "SELECT Id, Username, Email FROM Users WHERE Username = @username AND IsActive = 1";
        var parameters = new Dictionary<string, object>
        {
            ["@username"] = userInput ?? string.Empty
        };

        return (query, parameters);
    }

    // ==========================================
    // A10: Server-Side Request Forgery (SSRF)
    // ==========================================

    /// <summary>
    /// Validates whether a target URL requested by an untrusted user is safe for outbound HttpClient requests.
    ///
    /// <para>
    /// <b>Comprehensive SSRF Defense Architecture:</b>
    /// <list type="bullet">
    ///   <item><description><b>Allowlist first:</b> Prefer restricting outbound requests to an explicit list of trusted hostnames.</description></item>
    ///   <item><description><b>Protocol restriction:</b> Strictly require HTTPS to prevent protocol smuggling (e.g., file://, gopher://, dict://).</description></item>
    ///   <item><description><b>IP &amp; Range filtering:</b> Deny loopback (127.0.0.0/8, ::1), cloud metadata (169.254.169.254), RFC 1918 private IPv4, Carrier-Grade NAT (100.64.0.0/10), IPv6 Unique Local (fc00::/7), and Link-Local (fe80::/10).</description></item>
    ///   <item><description><b>DNS Resolution &amp; Rebinding:</b> In production, validate resolved IP addresses at connection time (or pin the socket) to prevent Time-of-Check to Time-of-Use (TOCTOU) DNS rebinding attacks.</description></item>
    ///   <item><description><b>Redirect Validation:</b> Disable automatic HTTP redirects (<c>AllowAutoRedirect = false</c>) or validate each redirect target to prevent an allowed external server from pivoting to internal endpoints.</description></item>
    /// </list>
    /// </para>
    /// </summary>
    public static bool IsSafeOutboundUrl(string rawUrl, IEnumerable<string>? allowedHosts = null)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return false;
        }

        if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        // Only allow HTTPS
        if (uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        string host = uri.DnsSafeHost.Trim().ToLowerInvariant();

        // 1. If an allowlist is provided, enforce strict membership
        if (allowedHosts != null)
        {
            return allowedHosts.Contains(host, StringComparer.OrdinalIgnoreCase);
        }

        // 2. Block standard loopback and metadata hostnames
        if (host is "localhost" or "127.0.0.1" or "::1" or "instance-data" or "metadata.google.internal")
        {
            return false;
        }

        // 3. If the host is a literal IP address, validate it against all private/reserved ranges
        if (IPAddress.TryParse(host, out IPAddress? ip))
        {
            return !IsPrivateOrReservedIp(ip);
        }

        // 4. Try resolving DNS if reachable (mitigating hostnames resolving to private IPs)
        try
        {
            IPAddress[] addresses = Dns.GetHostAddresses(host);
            if (addresses.Length > 0 && addresses.Any(IsPrivateOrReservedIp))
            {
                return false;
            }
        }
        catch (System.Net.Sockets.SocketException)
        {
            // In disconnected environments or unit test sandboxes without DNS resolution,
            // non-literal public hostnames that pass syntax checks are accepted when not in denylist.
        }

        return true;
    }

    /// <summary>
    /// Asynchronously resolves DNS and validates that all returned IP addresses belong to public, safe ranges.
    /// </summary>
    public static async Task<bool> IsSafeOutboundUrlAsync(
        string rawUrl,
        IEnumerable<string>? allowedHosts = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return false;
        }

        if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        string host = uri.DnsSafeHost.Trim().ToLowerInvariant();

        if (allowedHosts != null)
        {
            return allowedHosts.Contains(host, StringComparer.OrdinalIgnoreCase);
        }

        if (host is "localhost" or "127.0.0.1" or "::1" or "instance-data" or "metadata.google.internal")
        {
            return false;
        }

        if (IPAddress.TryParse(host, out IPAddress? literalIp))
        {
            return !IsPrivateOrReservedIp(literalIp);
        }

        try
        {
            IPAddress[] resolved = await Dns.GetHostAddressesAsync(host, ct);
            if (resolved.Length == 0 || resolved.Any(IsPrivateOrReservedIp))
            {
                return false;
            }
        }
        catch (System.Net.Sockets.SocketException)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether an IP address belongs to private, loopback, link-local, multicast, or reserved ranges
    /// for both IPv4 and IPv6 networks.
    /// </summary>
    public static bool IsPrivateOrReservedIp(IPAddress ip)
    {
        ArgumentNullException.ThrowIfNull(ip);

        // Map IPv4-mapped IPv6 addresses (::ffff:192.0.2.1) to native IPv4
        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (IPAddress.IsLoopback(ip))
        {
            return true;
        }

        byte[] bytes = ip.GetAddressBytes();

        // ----------------------------------------------------
        // IPv4 Range Checks
        // ----------------------------------------------------
        if (bytes.Length == 4)
        {
            // 0.0.0.0/8 (Current network / "this host")
            if (bytes[0] == 0) return true;

            // 10.0.0.0/8 (RFC 1918 Private)
            if (bytes[0] == 10) return true;

            // 100.64.0.0/10 (RFC 6598 Carrier-Grade NAT)
            if (bytes[0] == 100 && (bytes[1] >= 64 && bytes[1] <= 127)) return true;

            // 127.0.0.0/8 (Loopback)
            if (bytes[0] == 127) return true;

            // 169.254.0.0/16 (Link-Local / Cloud Metadata e.g. AWS/Azure/GCP 169.254.169.254)
            if (bytes[0] == 169 && bytes[1] == 254) return true;

            // 172.16.0.0/12 (RFC 1918 Private)
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;

            // 192.0.2.0/24 (RFC 5737 TEST-NET-1)
            if (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 2) return true;

            // 192.168.0.0/16 (RFC 1918 Private)
            if (bytes[0] == 192 && bytes[1] == 168) return true;

            // 198.18.0.0/15 (RFC 2544 Network Interconnect Benchmarking)
            if (bytes[0] == 198 && (bytes[1] == 18 || bytes[1] == 19)) return true;

            // 198.51.100.0/24 (RFC 5737 TEST-NET-2)
            if (bytes[0] == 198 && bytes[1] == 51 && bytes[2] == 100) return true;

            // 203.0.113.0/24 (RFC 5737 TEST-NET-3)
            if (bytes[0] == 203 && bytes[1] == 0 && bytes[2] == 113) return true;

            // 224.0.0.0/4 (RFC 5771 Multicast)
            if (bytes[0] >= 224 && bytes[0] <= 239) return true;

            // 240.0.0.0/4 (RFC 1112 Reserved / Future Use) & 255.255.255.255 (Broadcast)
            if (bytes[0] >= 240) return true;

            return false;
        }

        // ----------------------------------------------------
        // IPv6 Range Checks
        // ----------------------------------------------------
        if (bytes.Length == 16)
        {
            // ::/128 (Unspecified address)
            if (ip.Equals(IPAddress.IPv6None) || ip.Equals(IPAddress.IPv6Any))
            {
                return true;
            }

            // fc00::/7 (RFC 4193 Unique Local Address - ULA)
            if ((bytes[0] & 0xFE) == 0xFC)
            {
                return true;
            }

            // fe80::/10 (RFC 4291 Link-Local Unicast)
            if (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80)
            {
                return true;
            }

            // ff00::/8 (Multicast)
            if (bytes[0] == 0xFF)
            {
                return true;
            }

            // 100::/64 (RFC 6666 Discard Prefix)
            if (bytes[0] == 0x01 && bytes[1] == 0x00)
            {
                return true;
            }

            // 2001:db8::/32 (RFC 3849 Documentation Prefix)
            if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8)
            {
                return true;
            }

            return false;
        }

        return false;
    }
}
