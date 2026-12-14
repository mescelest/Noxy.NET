using System.Buffers.Text;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class StringExtensions
{
    private static readonly string[] LocalSuffixList = [".local", ".lan", ".home.arpa"];

    private const string ExpiresClaim = "exp";
    private const string SubjectClaim = "sub";
    private const string EmailClaim = "email";

    extension(string accessToken)
    {
        // The exp claim of the token's payload as a UTC time, read without validating the token, which is the server's job. Null when the token cannot be read or has no exp claim.
        public DateTime? GetAccessTokenExpires()
        {
            string[] segmentList = accessToken.Split('.');
            if (segmentList.Length != 3) return null;

            try
            {
                using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(segmentList[1]));
                if (payload.RootElement.ValueKind != JsonValueKind.Object || !payload.RootElement.TryGetProperty(ExpiresClaim, out JsonElement expires) || !expires.TryGetInt64(out long seconds)) return null;

                return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
            }
            catch (Exception exception) when (exception is FormatException or JsonException or ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        // The sub claim (the user ID) of the token's payload, read without validating the token. Null when the token cannot be read or its sub is not a user ID.
        public Guid? GetAccessTokenSubject()
        {
            string[] segmentList = accessToken.Split('.');
            if (segmentList.Length != 3) return null;

            try
            {
                using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(segmentList[1]));
                if (payload.RootElement.ValueKind != JsonValueKind.Object || !payload.RootElement.TryGetProperty(SubjectClaim, out JsonElement subject) || subject.ValueKind != JsonValueKind.String) return null;

                return Guid.TryParse(subject.GetString(), out Guid userID) ? userID : null;
            }
            catch (Exception exception) when (exception is FormatException or JsonException or ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        // The email claim of the token's payload, read without validating the token. Null when the token cannot be read or has no email claim.
        public string? GetAccessTokenEmail()
        {
            string[] segmentList = accessToken.Split('.');
            if (segmentList.Length != 3) return null;

            try
            {
                using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(segmentList[1]));
                if (payload.RootElement.ValueKind != JsonValueKind.Object || !payload.RootElement.TryGetProperty(EmailClaim, out JsonElement email) || email.ValueKind != JsonValueKind.String) return null;

                return string.IsNullOrWhiteSpace(email.GetString()) ? null : email.GetString();
            }
            catch (Exception exception) when (exception is FormatException or JsonException or ArgumentOutOfRangeException)
            {
                return null;
            }
        }
    }

    private static bool IsLocalHost(Uri uri)
    {
        string host = uri.DnsSafeHost;
        if (IPAddress.TryParse(host, out IPAddress? ip)) return IsLocalAddress(ip);

        return !host.Contains('.') || LocalSuffixList.Any(x => host.EndsWith(x, StringComparison.OrdinalIgnoreCase));
    }

    // Loopback, the private ranges, link-local, and 100.64.0.0/10, which VPNs such as Tailscale use.
    private static bool IsLocalAddress(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return ip.IsIPv6LinkLocal || ip.IsIPv6UniqueLocal;

        byte[] part = ip.GetAddressBytes();

        return part[0] == 10
               || (part[0] == 172 && part[1] is >= 16 and <= 31)
               || (part[0] == 192 && part[1] == 168)
               || (part[0] == 169 && part[1] == 254)
               || (part[0] == 100 && part[1] is >= 64 and <= 127);
    }

    extension(string address)
    {
        // An absolute http or https address, scheme and host in lower case, without a trailing slash. Throws ArgumentException for anything else, including an address with a query, a fragment or credentials.
        public string NormalizeServerAddress()
        {
            if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0)
            {
                throw new ArgumentException(PresentationTexts.ServerAddressInvalid, nameof(address));
            }

            return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        }

        // The addresses a typed text stands for, the one to prefer first. A text with a scheme is only itself; one without is https, and also http for a host on the home network,
        // so that no password leaves it unencrypted by guess. Throws ArgumentException for a text that is no address.
        public IReadOnlyList<string> ServerAddressCandidates()
        {
            string text = address.Trim();
            if (text.Contains(Uri.SchemeDelimiter, StringComparison.Ordinal)) return [text.NormalizeServerAddress()];

            // A scheme typed halfway, "http:/host", would otherwise read as a host called http.
            if (text.Length == 0 || text.StartsWith("http:", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(PresentationTexts.ServerAddressInvalid, nameof(address));
            }

            string secure = (Uri.UriSchemeHttps + Uri.SchemeDelimiter + text).NormalizeServerAddress();
            Uri uri = new(secure);

            return IsLocalHost(uri) ? [secure, (Uri.UriSchemeHttp + Uri.SchemeDelimiter + text).NormalizeServerAddress()] : [secure];
        }
    }
}
