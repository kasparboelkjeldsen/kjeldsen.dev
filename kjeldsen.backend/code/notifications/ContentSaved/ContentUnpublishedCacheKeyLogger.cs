using Kraftvaerk.Umbraco.Headless.CacheKeys.Backend.Services.CacheDependencySolver;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace kjeldsen.backend.code.notifications.ContentSaved;

/// <summary>
/// On unpublish and on a move to the recycle bin, tells the Nuxt frontend which cache tags to
/// drop - the same call the publish handler makes, for the same reason: a page that has just
/// gone away must not keep being served from the frontend's query cache until its TTL runs out.
///
/// Deleting published content raises the unpublish notification first, so the recycle-bin
/// handler mostly matters for documents whose children were published.
/// </summary>
public class ContentUnpublishedCacheKeyLogger :
    INotificationAsyncHandler<ContentUnpublishedNotification>,
    INotificationAsyncHandler<ContentMovedToRecycleBinNotification>
{
    private readonly ICacheKeyDependencyResolver _resolver;
    private readonly NuxtCacheInvalidator _invalidator;

    public ContentUnpublishedCacheKeyLogger(ICacheKeyDependencyResolver resolver, NuxtCacheInvalidator invalidator)
    {
        _resolver = resolver;
        _invalidator = invalidator;
    }

    public Task HandleAsync(ContentUnpublishedNotification notification, CancellationToken cancellationToken)
    {
        _invalidator.Queue(notification.UnpublishedEntities.SelectMany(content => _resolver.GetDependencies(content)));
        return Task.CompletedTask;
    }

    public Task HandleAsync(ContentMovedToRecycleBinNotification notification, CancellationToken cancellationToken)
    {
        _invalidator.Queue(notification.MoveInfoCollection.SelectMany(m => _resolver.GetDependencies(m.Entity)));
        return Task.CompletedTask;
    }
}
