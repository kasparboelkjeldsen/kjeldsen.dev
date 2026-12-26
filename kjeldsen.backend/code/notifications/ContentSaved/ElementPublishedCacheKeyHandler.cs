using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace kjeldsen.backend.code.notifications.ContentSaved;

/// <summary>
/// The same call as the publish handler, for what lives in the Library. A page that picks an element -
/// a blog post its writer - carries the element's values but not its cache key, so the pages are
/// found through Umbraco's own references and dropped by theirs.
/// </summary>
public class ElementPublishedCacheKeyHandler :
    INotificationAsyncHandler<ElementPublishedNotification>,
    INotificationAsyncHandler<ElementUnpublishedNotification>
{
    private const int Most = 500;

    private readonly ITrackedReferencesService _references;
    private readonly NuxtCacheInvalidator _invalidator;

    public ElementPublishedCacheKeyHandler(ITrackedReferencesService references, NuxtCacheInvalidator invalidator)
    {
        _references = references;
        _invalidator = invalidator;
    }

    public Task HandleAsync(ElementPublishedNotification notification, CancellationToken cancellationToken)
        => InvalidateAsync(notification.PublishedEntities);

    public Task HandleAsync(ElementUnpublishedNotification notification, CancellationToken cancellationToken)
        => InvalidateAsync(notification.UnpublishedEntities);

    private async Task InvalidateAsync(IEnumerable<IElement> elements)
    {
        var keys = new HashSet<string>();
        foreach (var element in elements)
        {
            var found = await _references.GetPagedRelationsForItemAsync(element.Key, UmbracoObjectTypes.Element, 0, Most, false);
            if (found.Success) keys.UnionWith(found.Result.Items.Select(page => $"content-{page.NodeKey}"));
        }

        _invalidator.Queue(keys);
    }
}
