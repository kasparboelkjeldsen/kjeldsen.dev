using kjeldsen.backend.code.engage.Dossiers;
using kjeldsen.backend.code.engage.Models;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Web;
using Umbraco.Engage.Headless.Api.v1;
using Umbraco.Engage.Headless.Common.HeadlessHttpContext;
using Umbraco.Engage.Headless.Common.Requests;
using Umbraco.Engage.Headless.Common.Responses;
using Umbraco.Engage.Headless.Services;
using Umbraco.Engage.Infrastructure.Analytics.Processed;
using Umbraco.Engage.Infrastructure.Permissions.ModulePermissions;
using Umbraco.Engage.Infrastructure.Personalization.AppliedPersonalizations;

namespace kjeldsen.backend.code.engage.Api;

/// <summary>
/// The site's pageview registration. Requests for Engage's stock
/// <c>analytics/pageview/trackpageview/server</c> are rewritten to <c>register</c> here
/// (RedirectExtensions.UseEngageTrackingRewrite), so this is what runs for every pageview. It does
/// what the stock endpoint does, drops the obvious bots first, and adds the alias of the
/// personalization segment that applies to the page to the answer.
/// </summary>
[ApiController]
[Route("umbraco/engageextensions/pageview")]
// Engage 18 dropped the legacy uMarketingSuite naming: MarketingApiControllerBase is now
// EngageApiControllerBase, same namespace.
public class CustomPageViewApiController : EngageApiControllerBase
{
    // The site is single-language; applied personalizations are stored under this culture.
    private const string Culture = "en-US";

    private readonly IHeadlessPageViewService _headlessPageViewService;
    private readonly IUmbracoContextAccessor _umbracoContextAccessor;
    private readonly IDocumentNavigationQueryService _documentNavigationQueryService;
    private readonly IDocumentUrlService _documentUrlService;
    private readonly ModulePermissionsService _modulePermissionsService;
    private readonly IAppliedPersonalizationRepository _appliedPersonalizationRepository;
    private readonly ILatestSegments _latestSegments;

    public CustomPageViewApiController(
        IApiPublishedContentCache apiPublishedContentCache,
        IPublicAccessService publicAccessService,
        IRequestRoutingService requestRoutingService,
        IHeadlessPageViewService headlessPageViewService,
        IUmbracoContextAccessor umbracoContextAccessor,
        IDocumentNavigationQueryService documentNavigationQueryService,
        IDocumentUrlService documentUrlService,
        ModulePermissionsService modulePermissionsService,
        IAppliedPersonalizationRepository appliedPersonalizationRepository,
        ILatestSegments latestSegments)
        : base(apiPublishedContentCache, publicAccessService, requestRoutingService)
    {
        _headlessPageViewService = headlessPageViewService;
        _umbracoContextAccessor = umbracoContextAccessor;
        _documentNavigationQueryService = documentNavigationQueryService;
        _documentUrlService = documentUrlService;
        _modulePermissionsService = modulePermissionsService;
        _appliedPersonalizationRepository = appliedPersonalizationRepository;
        _latestSegments = latestSegments;
    }

    [HttpPost]
    [Route("register")]
    [Tags(new string[] { "External-Visitor-Id" })]
    [ProducesResponseType(typeof(RemotePageViewResponseModel), 200)]
    [ProducesResponseType(typeof(StatusCodeResult), 500)]
    [ProducesResponseType(typeof(NotPermittedDueToLicenseResult), 402)]
    public async Task<IActionResult> TrackPageView(
        [FromBody] RemotePageViewServerRequestModel remotePageViewServer)
    {
        var request = new HeadlessHttpContext(
            HttpContext,
            remotePageViewServer.Url,
            remotePageViewServer.RemoteClientAddress,
            remotePageViewServer.ReferrerUrl,
            remotePageViewServer.Headers,
            remotePageViewServer.BrowserUserAgent,
            remotePageViewServer.UserIdentifier);

        if (!_headlessPageViewService.IsAllowedToRegisterPageview(request))
            return new NotPermittedDueToLicenseResult();

        if (LooksLikeBot(remotePageViewServer))
            return Ok();

        IPageview? pageview = await _headlessPageViewService.RegisterRemotePageView(request);
        if (pageview == null)
            return new StatusCodeResult(500);

        if (pageview.ExternalId is { } visitor)
            _latestSegments.Set(visitor, pageview.PageviewSegments?.Select(s => s.Segment.Id).ToList() ?? []);

        string? activeSegment = null;
        if (pageview.ExternalId != null && FindContent(remotePageViewServer.Url) is { } content)
        {
            HttpContext.Request.Headers.Append("External-Visitor-Id", pageview.ExternalId.ToString());
            var permissions = _modulePermissionsService.GetPermissions(request);

            if (permissions.Personalization && pageview.PageviewSegments is { } segments && segments.Any())
                activeSegment = ActivePersonalizationSegment(content, segments);
        }

        return Ok(new RemotePageViewWithActiveSegmentResponseModel(pageview.ExternalId, pageview.Guid, activeSegment));
    }

    /// <summary>
    /// Crawlers without a real user agent, and requests for assets or probe paths that reach the
    /// tracking call anyway, would otherwise each become a visitor.
    /// </summary>
    private static bool LooksLikeBot(RemotePageViewServerRequestModel pageView)
    {
        if (string.IsNullOrWhiteSpace(pageView.BrowserUserAgent) || pageView.BrowserUserAgent.Length < 20)
            return true;

        var url = pageView.Url ?? string.Empty;
        return url.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            || url.EndsWith(".php", StringComparison.OrdinalIgnoreCase)
            || url.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
            || url.Contains("/assets", StringComparison.OrdinalIgnoreCase)
            || url.Contains("/_fonts", StringComparison.OrdinalIgnoreCase)
            || url.Contains("/modules", StringComparison.OrdinalIgnoreCase);
    }

    private IPublishedContent? FindContent(string? url)
    {
        if (!_umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext) || umbracoContext.Content == null)
            return null;

        if (!_documentNavigationQueryService.TryGetRootKeys(out var rootKeys))
            return null;

        var path = CleanPath(url);
        foreach (var key in rootKeys)
        {
            var root = umbracoContext.Content.GetById(key);
            if (root == null) continue;

            var documentKey = _documentUrlService.GetDocumentKeyByRoute(path, null, root.Id, false);
            if (documentKey == null) continue;

            var content = umbracoContext.Content.GetById(documentKey.Value);
            if (content != null) return content;
        }

        return null;
    }

    // The frontend sends the page's full public URL; routes are stored as a path with a leading '/'.
    private static string CleanPath(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "/";

        if (Uri.TryCreate(raw, UriKind.Absolute, out var absolute))
            return string.IsNullOrWhiteSpace(absolute.AbsolutePath) ? "/" : absolute.AbsolutePath;

        var queryStart = raw.IndexOf('?', StringComparison.Ordinal);
        if (queryStart >= 0) raw = raw[..queryStart];
        return raw.StartsWith('/') ? raw : "/" + raw;
    }

    private string ActivePersonalizationSegment(IPublishedContent content, IEnumerable<PageviewSegment> segments)
    {
        var appliedPersonalization = _appliedPersonalizationRepository.GetActive(
            content.Id,
            Culture,
            content.ContentType.Id,
            segments.Select(pvs => pvs.Segment),
            p => p.Type == AppliedPersonalizationType.SinglePage);

        return appliedPersonalization?.UmbracoSegmentAlias ?? string.Empty;
    }
}
