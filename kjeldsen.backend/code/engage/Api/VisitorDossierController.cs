using kjeldsen.backend.code.engage.Dossiers;
using kjeldsen.backend.code.engage.Models;
using kjeldsen.backend.code.security;
using Microsoft.AspNetCore.Mvc;

namespace kjeldsen.backend.code.engage.Api;

/// <summary>
/// One visitor's dossier. Only for the frontend server, which sends the key and takes the visitor id
/// from the visitor's own signed cookie: the id is all it takes to read somebody's history.
/// </summary>
[ApiController]
[Route("umbraco/engageextensions/dossier")]
public class VisitorDossierController(IVisitorDossierService dossiers, IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(VisitorDossier), 200)]
    [ProducesResponseType(404)]
    public IActionResult Get([FromHeader(Name = "External-Visitor-Id")] Guid visitorId)
    {
        if (!Request.HasDeliveryApiKey(configuration))
            return Unauthorized();

        Response.Headers.CacheControl = "private, no-store";
        return dossiers.Get(visitorId) is { } dossier ? Ok(dossier) : NotFound();
    }
}
