using System.Reflection;
using kjeldsen.backend.code.engage.Api;
using Microsoft.AspNetCore.Mvc.Controllers;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Web;
using Umbraco.Engage.Headless.Api.v1;

namespace kjeldsen.backend.code.engage.ContentFinders;

/// <summary>
/// Finds the published document for an Engage headless request by its route, under whichever start
/// page holds it. Limited to those endpoints so every other request is routed exactly as before.
/// </summary>
public class HeadlessContentFinder : IContentFinder
{
    // Engage's own headless controllers all live in the assembly of their base class.
    private static readonly Assembly EngageHeadlessAssembly = typeof(EngageApiControllerBase).Assembly;

    private readonly IUmbracoContextAccessor _umbracoContextAccessor;
    private readonly IDocumentUrlService _documentUrlService;
    private readonly IDocumentNavigationQueryService _documentNavigationQueryService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HeadlessContentFinder(IUmbracoContextAccessor umbracoContextAccessor, IDocumentUrlService documentUrlService, IDocumentNavigationQueryService documentNavigationQueryService, IHttpContextAccessor httpContextAccessor)
    {
        _umbracoContextAccessor = umbracoContextAccessor;
        _documentUrlService = documentUrlService;
        _documentNavigationQueryService = documentNavigationQueryService;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        if (!IsEngageHeadlessRequest(_httpContextAccessor.HttpContext?.GetEndpoint()))
            return Task.FromResult(false);

        if (!_umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext) || umbracoContext.Content == null)
            return Task.FromResult(false);

        // The front page is where a hostname points, and not a root: the root only holds the site
        // (knowledge/umbracommandments.md, IX). The roots come after, for what has no hostname.
        var starts = umbracoContext.Domains.GetAll(false).Select(domain => domain.ContentId).ToList();
        if (_documentNavigationQueryService.TryGetRootKeys(out var rootKeys))
            starts.AddRange(rootKeys.Select(key => umbracoContext.Content.GetById(key)?.Id).OfType<int>());

        foreach (var start in starts.Distinct())
        {
            var documentKey = _documentUrlService.GetDocumentKeyByRoute(request.AbsolutePathDecoded, null, start, false);
            if (documentKey == null) continue;

            var content = umbracoContext.Content.GetById(documentKey.Value);
            if (content == null) continue;

            request.SetPublishedContent(content);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    /// <summary>
    /// Matched on the action behind the endpoint, not on its display name: that name is built from
    /// namespace, type and method, so a rename would have switched this finder off without a word.
    /// </summary>
    private static bool IsEngageHeadlessRequest(Endpoint? endpoint)
    {
        var action = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (action == null)
            return false;

        if (action.ControllerTypeInfo.Assembly == EngageHeadlessAssembly)
            return true;

        // The site's own pageview registration stands in for Engage's (see CustomPageViewApiController).
        return action.ControllerTypeInfo.AsType() == typeof(CustomPageViewApiController)
            && action.MethodInfo.Name == nameof(CustomPageViewApiController.TrackPageView);
    }
}

public class HeadlessContentFinderComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.ContentFinders().InsertBefore<ContentFinderByPageIdQuery, HeadlessContentFinder>();
    }
}
