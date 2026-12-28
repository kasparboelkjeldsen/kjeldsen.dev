using kjeldsen.backend.code.engage.Dossiers;
using Umbraco.Cms.Core.Composing;

namespace kjeldsen.backend.code.engage.Setup;

/// <summary>What the site can tell a visitor about themselves.</summary>
public class VisitorDossierComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<ILatestSegments, LatestSegments>();
        builder.Services.AddScoped<IVisitorDossierService, VisitorDossierService>();
    }
}
