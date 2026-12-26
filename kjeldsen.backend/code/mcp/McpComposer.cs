using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace kjeldsen.backend.code.mcp;

/// <summary>The site's own MCP server at /mcp, over streamable HTTP, with the capture_note tool.</summary>
public class McpComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddNoteCaptureService();

        builder.Services
            .AddMcpServer()
            .WithHttpTransport()
            .WithTools<NoteTools>();

        builder.Services.Configure<UmbracoPipelineOptions>(options =>
            options.AddFilter(new UmbracoPipelineFilter("Mcp")
            {
                // Before Umbraco's own endpoints, whose content route takes any address.
                PreMapEndpoints = endpoints => endpoints.MapMcp("/mcp").RequireAuthorization("McpAccess")
            }));
    }
}
