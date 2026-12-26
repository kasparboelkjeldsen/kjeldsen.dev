namespace kjeldsen.backend.code.extensions;

public static class RedirectExtensions
{
    public static IApplicationBuilder UseStaticRedirects(this IApplicationBuilder app)
    {
        // The CMS host has no front page of its own. Decided by environment, not by build
        // configuration: a local Release run must not send you to production.
        var environment = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
        var redirectTo = environment.IsDevelopment() ? "/umbraco" : "https://kjeldsen.dev";

        app.Use(async (context, next) =>
        {
            if (context.Request.Path == "/")
            {
                context.Response.Redirect(redirectTo);
                return;
            }
            await next();
        });

        return app;
    }

    /// <summary>
    /// Sends Engage's stock server-side pageview endpoint to the site's own registration
    /// (CustomPageViewApiController), which also answers with the active segment.
    /// An internal rewrite, not a redirect, so the method and body stay intact.
    /// </summary>
    public static IApplicationBuilder UseEngageTrackingRewrite(this IApplicationBuilder app)
    {
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.Equals("/umbraco/engage/api/v1/analytics/pageview/trackpageview/server", StringComparison.OrdinalIgnoreCase))
            {
                context.Request.Path = "/umbraco/engageextensions/pageview/register";
            }
            await next();
        });
        return app;
    }
}
