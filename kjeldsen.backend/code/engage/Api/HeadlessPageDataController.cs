using kjeldsen.backend.code.engage.Models;
using kjeldsen.backend.code.security;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Umbraco.Engage.Data.Analytics.Collection.ClientSide;
using Umbraco.Engage.Data.Analytics.Processed.Visitor;
using Umbraco.Engage.Infrastructure.Analytics.Collection.Extractors;
using Umbraco.Engage.Infrastructure.Analytics.Collection.Visitor;
using Umbraco.Engage.Infrastructure.Analytics.IpFilters;
using Umbraco.Engage.Infrastructure.Analytics.Processing.ClientSideData;
using Umbraco.Engage.Infrastructure.Common;
using Umbraco.Engage.Infrastructure.Events;
using Umbraco.Engage.Infrastructure.Personalization.PersonalizationProfile;
using Umbraco.Engage.Web.Api.Controllers.PageData;

namespace kjeldsen.backend.code.engage.Api;

[ApiController]
[Route("umbraco/engageextensions/pagedata")]
public class HeadlessPageDataController : PageDataControllerBase
{
    private readonly IUmbracoEngageContext _context;
    private readonly IRawClientSideDataRepository _rawClientSideDataRepository;
    private readonly IConfiguration _configuration;

    public HeadlessPageDataController(
        IHttpContextIpAddressExtractor ipAddressExtractor,
        IIpFiltersRepository ipFiltersRepository,
        IUmbracoEngageContext context,
        IAnalyticsVisitorExternalIdHandler externalIdHandler,
        IPersonalizationVisitorProfileAccessor visitorProfileAccessor,
        IRawClientSideDataRepository rawClientSideDataRepository,
        IClientSideDataDeserializer clientSideDataDeserializer,
        IConfiguration configuration)
        : base(ipAddressExtractor, ipFiltersRepository, externalIdHandler, visitorProfileAccessor, clientSideDataDeserializer)
    {
        _context = context;
        _rawClientSideDataRepository = rawClientSideDataRepository;
        _configuration = configuration;
    }

    [HttpPost("collect")]
    [ProducesResponseType(204)]
    public IActionResult Collect([FromBody] ClientCollectDto collection)
    {
        // Only the frontend server relays engagement batches here, and it sends the key. Without
        // the check anyone could write rows into the analytics tables for any visitor id.
        if (!Request.HasDeliveryApiKey(_configuration))
            return Unauthorized();

        if (!_context.IsEnabled || collection.ExternalVisitorId == null || collection.Version == null || collection.PageViewGuid == null)
            return NoContent();

        if (!Guid.TryParse(collection.ExternalVisitorId, out var externalId)
            || !Guid.TryParse(collection.PageViewGuid, out var pageViewId)
            || !int.TryParse(collection.Version, out var version))
            return BadRequest();

        if (IpIsExcluded(HttpContext))
            return NoContent();

        PersonalizationVisitorProfile? personalizationVisitorProfile = VisitorProfileAccessor.EnsureVisitorProfile(externalId);
        if (personalizationVisitorProfile != null && personalizationVisitorProfile.VisitorType == VisitorType.Person)
        {
            // The serializer that read it: another one does not know what a JsonElement is, and files the
            // links and events as empty shells.
            string json = JsonSerializer.Serialize(collection);
            RawClientSideData data = new RawClientSideData(DateTime.UtcNow, json, version, pageViewId, null);
            _rawClientSideDataRepository.Insert(data);

            // Tells the live profile, so an event counts for the segments of the very next page. The base
            // class has a method for this, but it looks for the visitor in this request's cookies.
            if (ClientSideDataDeserializer.Deserialize(json, version) is { } received)
                SystemEventService.Raise(new ClientSideDataReceivedEvent(externalId, personalizationVisitorProfile, received));
        }

        return NoContent();
    }
}
