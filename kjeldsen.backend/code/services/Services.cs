using kjeldsen.backend.code.services.Background;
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

            // What an editor's save must not wait for: cache purges, generated graphics and charts.
            builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
            builder.Services.AddHostedService<QueuedHostedService>();
        }
    }
}
