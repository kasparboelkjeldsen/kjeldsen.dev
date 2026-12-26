using kjeldsen.backend.code.engage.Setup;
using kjeldsen.backend.code.extensions;

var builder = WebApplication.CreateBuilder(args);

// What is not Umbraco's. Everything that is lives in a composer beside its feature (code/**).
// The order matters: the Engage patch asks the database a question, and the connection string only
// exists once Key Vault has been read.
builder
    .AddSecrets()
    .AddEngageNoColumnStorePatch()
    .AddApplicationInsights()
    .AddCors()
    .RemoveDamagedSearchIndexes();

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddComposers()
    .AddAzureBlobMediaFileSystem()
    .AddAzureBlobImageSharpCache()
    .Build();

var app = builder.Build();

await app.BootUmbracoAsync();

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
