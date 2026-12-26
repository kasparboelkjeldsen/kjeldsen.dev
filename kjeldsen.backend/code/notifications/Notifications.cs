using kjeldsen.backend.code.notifications.ContentSaved;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace kjeldsen.backend.code.notifications;

public class Notifications : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<NuxtCacheInvalidator>();

        builder.AddNotificationAsyncHandler<ContentPublishedNotification, ContentPublishedCacheKeyLogger>();
        builder.AddNotificationAsyncHandler<ContentUnpublishedNotification, ContentUnpublishedCacheKeyLogger>();
        builder.AddNotificationAsyncHandler<ContentMovedToRecycleBinNotification, ContentUnpublishedCacheKeyLogger>();
        builder.AddNotificationAsyncHandler<ElementPublishedNotification, ElementPublishedCacheKeyHandler>();
        builder.AddNotificationAsyncHandler<ElementUnpublishedNotification, ElementPublishedCacheKeyHandler>();
    }
}
