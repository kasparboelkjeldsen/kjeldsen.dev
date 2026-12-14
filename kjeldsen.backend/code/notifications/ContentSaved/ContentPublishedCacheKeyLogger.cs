using Kraftvaerk.Umbraco.Headless.CacheKeys.Backend.Services.CacheDependencySolver;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace kjeldsen.backend.code.notifications.ContentSaved;

/// <summary>
/// On publish, tells the Nuxt frontend which cache tags to drop.
///
/// The Azure Front Door purge used to run from here too, and wrote a `lastCdnPurge` timestamp back
/// onto the document afterwards. That write was a *draft* save with notifications suppressed, so
/// every publish left the document dirty again a minute or two later - permanent "pending changes"
/// that republishing could never clear. Both the purge and the timestamp property are gone for now;
/// re-add the purge here if Front Door needs it again, but do not store its result on the content.
///
/// It also used an IUmbracoHelper to build those URLs, and threw when one was not available. That
/// made every publish outside a web request fail - a uSync startup import could not publish a
/// single document. Nothing left here needs a request context: resolving cache dependencies and
/// queueing the purge both work from the notification alone.
/// </summary>
public class ContentPublishedCacheKeyLogger : INotificationAsyncHandler<ContentPublishedNotification>
{
    private readonly ICacheKeyDependencyResolver _resolver;
    private readonly NuxtCacheInvalidator _invalidator;

    public ContentPublishedCacheKeyLogger(ICacheKeyDependencyResolver resolver, NuxtCacheInvalidator invalidator)
    {
        _resolver = resolver;
        _invalidator = invalidator;
    }

    public Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken)
    {
        _invalidator.Queue(notification.PublishedEntities.SelectMany(content => _resolver.GetDependencies(content)));
        return Task.CompletedTask;
    }
}
