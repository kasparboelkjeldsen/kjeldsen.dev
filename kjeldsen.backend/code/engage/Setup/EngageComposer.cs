using Umbraco.Cms.Core.Composing;
using Umbraco.Engage.Headless.Extensions;

namespace kjeldsen.backend.code.engage.Setup;

/// <summary>The OpenAPI document the frontend's Engage client is generated from.</summary>
public class EngageComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) => builder.AddEngageApiDocumentation();
}
