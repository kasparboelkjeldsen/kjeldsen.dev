using kjeldsen.backend.code.delivery.Provider;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DeliveryApi;

namespace kjeldsen.backend.code.delivery;

public class Delivery : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // Replaces Umbraco's provider rather than registering a second one beside it.
        builder.Services.AddUnique<IApiMediaUrlProvider, AbsolutePathApiUrlProvider>();
    }
}