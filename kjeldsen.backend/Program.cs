using kjeldsen.backend.code.ai;
using kjeldsen.backend.code.engage.Heatmaps;
using kjeldsen.backend.code.engage.Setup;
using kjeldsen.backend.code.extensions;
using kjeldsen.backend.code.mcp;
using kjeldsen.backend.code.services.Background;
using Umbraco.Engage.Headless.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder
.AddSecrets()
// After AddSecrets: the patch asks the database whether it can hold columnstore indexes, and the
// connection string only exists once Key Vault has been read.
.AddEngageNoColumnStorePatch()
.AddApplicationInsights()
.AddCors()
.AddNoteCaptureService()
.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddEngageApiDocumentation()
    .AddComposers()
    .AddAzureBlobMediaFileSystem()
    .AddAzureBlobImageSharpCache()
    .Build()

;

// Local only: use the Anthropic key from user secrets where the shared database's connection
// secret cannot be decrypted on this machine. See code/ai/DevelopmentAiKeyProtector.cs.
builder.AddDevelopmentAiKey();

// MCP server over streamable HTTP, with the capture_note tool
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<NoteTools>();

// background queue
builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
builder.Services.AddHostedService<QueuedHostedService>();
var app = builder.Build();

app.UseCors(CorsExtension.PolicyName);

app.RemoveDamagedSearchIndexes();

await app.BootUmbracoAsync();

// /mcp must be mapped before UseUmbraco so it isn't swallowed by Umbraco routing.
// UseAuthentication/UseAuthorization are also called by Umbraco internally; these calls
// are idempotent and ensure the middleware is present before MapMcp's policy check.
app.UseAuthentication();
app.UseAuthorization();
app.MapMcp("/mcp").RequireAuthorization("McpAccess");

app.UseStaticRedirects();
app.UseEngageTrackingRewrite();
app.UseEngageHeatmapRedirect();

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
