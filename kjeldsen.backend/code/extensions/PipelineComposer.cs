using kjeldsen.backend.code.engage.Heatmaps;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace kjeldsen.backend.code.extensions;

/// <summary>
/// The site's own middleware, ahead of everything Umbraco adds. Here and not in Program.cs, which
/// is kept as Umbraco ships it (knowledge/umbracommandments.md, IV).
/// </summary>
public class PipelineComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.Services.Configure<UmbracoPipelineOptions>(options =>
            options.AddFilter(new UmbracoPipelineFilter("KjeldsenDev")
            {
                PrePipeline = app =>
                {
                    app.UseCors(CorsExtension.PolicyName);
                    app.UseStaticRedirects();
                    app.UseEngageTrackingRewrite();
                    app.UseEngageHeatmapRedirect();
                }
            }));
}
