using System.Net;
using System.Net.Sockets;
using HRM.Integrations.Contracts;

namespace HRM.Integrations.Core;

/// <summary>
/// Enforces TLS HTTPS endpoints and blocks SSRF attempts against loopback, link-local,
/// cloud metadata services (169.254.169.254), and unapproved private IP ranges.
/// </summary>
public sealed class EndpointSecurityValidator : IEndpointSecurityValidator
{
    public bool ValidateEndpoint(string url, IntegrationEnvironmentType environmentType, out string? errorMessage)
    {
        errorMessage = null;
        if (string.IsNullOrWhiteSpace(url))
        {
            errorMessage = "Endpoint URL is required.";
            return false;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            errorMessage = "Endpoint URL is not a valid absolute URI.";
            return false;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "Only HTTPS endpoints with valid TLS certificates are permitted for enterprise integrations.";
            return false;
        }

        var host = uri.Host.Trim().ToLowerInvariant();
        if (host is "localhost" or "metadata.google.internal" or "metadata" ||
            host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Endpoint host '{host}' is blocked by SSRF security policy.";
            return false;
        }

        if (IPAddress.TryParse(host, out var ip))
        {
            if (IsBlockedIpAddress(ip))
            {
                errorMessage = $"Endpoint IP address '{ip}' is blocked by SSRF security policy (loopback, link-local/metadata, or private network).";
                return false;
            }
        }

        return true;
    }

    public static bool IsBlockedIpAddress(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            // 0.0.0.0/8, 10.0.0.0/8, 127.0.0.0/8
            if (b[0] is 0 or 10 or 127) return true;
            // 169.254.0.0/16 (AWS/Azure/GCP link-local metadata)
            if (b[0] == 169 && b[1] == 254) return true;
            // 172.16.0.0/12
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
            // 192.168.0.0/16
            if (b[0] == 192 && b[1] == 168) return true;
        }
        else if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast) return true;
            var bytes = ip.GetAddressBytes();
            // fc00::/7 unique local addresses
            if ((bytes[0] & 0xFE) == 0xFC) return true;
        }

        return false;
    }
}
