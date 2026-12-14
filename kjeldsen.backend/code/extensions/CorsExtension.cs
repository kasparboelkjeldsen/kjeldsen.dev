namespace kjeldsen.backend.code.extensions;

public static class CorsExtension
{
    public const string PolicyName = "KjeldsenDev";

    private const string SiteHost = "kjeldsen.dev";

    public static WebApplicationBuilder AddCors(this WebApplicationBuilder builder)
    {
        // A page on localhost is only a caller when the backend itself runs locally.
        var allowLocalhost = builder.Environment.IsDevelopment();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy =>
            {
                // No AllowCredentials: every caller authenticates with a header it sets itself
                // (Api-Key or Authorization), never with a cookie, and the backoffice is
                // same-origin. Without it a page on another origin cannot ride on an editor's
                // backoffice session.
                policy
                    .SetIsOriginAllowed(origin => IsAllowedOrigin(origin, allowLocalhost))
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        return builder;
    }

    /// <summary>
    /// The origin is parsed and its host compared whole. Testing the string's start or end lets
    /// "https://notkjeldsen.dev" and "http://localhost.example.com" through.
    /// </summary>
    internal static bool IsAllowedOrigin(string origin, bool allowLocalhost)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            return false;

        if (allowLocalhost && uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;

        return uri.Scheme == Uri.UriSchemeHttps
            && (uri.Host.Equals(SiteHost, StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith("." + SiteHost, StringComparison.OrdinalIgnoreCase));
    }
}
