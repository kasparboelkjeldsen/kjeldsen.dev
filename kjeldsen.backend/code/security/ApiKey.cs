using System.Security.Cryptography;
using System.Text;

namespace kjeldsen.backend.code.security;

/// <summary>
/// The one place a caller's key is compared with the configured one, so every check is the same
/// constant-time comparison and none of them accepts an empty key when the secret is missing.
/// </summary>
public static class ApiKey
{
    public const string HeaderName = "Api-Key";

    // The frontend server holds this key and sends it on every call it makes to the CMS.
    public const string DeliveryApiKeySetting = "Umbraco:CMS:DeliveryApi:ApiKey";

    public static bool Matches(string? provided, string? expected)
    {
        if (string.IsNullOrEmpty(provided) || string.IsNullOrEmpty(expected))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided),
            Encoding.UTF8.GetBytes(expected));
    }

    public static bool HasDeliveryApiKey(this HttpRequest request, IConfiguration configuration)
        => Matches(request.Headers[HeaderName].ToString(), configuration[DeliveryApiKeySetting]);
}
