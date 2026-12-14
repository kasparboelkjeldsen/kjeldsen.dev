using kjeldsen.backend.code.settings;
using Umbraco.Cms.Core.Composing;

namespace kjeldsen.backend.code.services
{
    public class Services : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Nuxt:Host comes from appsettings, Nuxt:ApiKey from Key Vault (AddSecrets).
            builder.Services.Configure<NuxtSettings>(
                builder.Config.GetSection("Nuxt"));
        }
    }
}
