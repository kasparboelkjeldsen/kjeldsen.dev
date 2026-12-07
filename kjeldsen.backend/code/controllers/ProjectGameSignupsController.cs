using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Umbraco.Cms.Core.Services;

namespace kjeldsen.backend.code.controllers;

/// <summary>
/// Temporary, like ProjectGameSyncController: a tiny piece of state for The Project Game (the
/// theprojectgame repository, tpgame.live). Remove after the party.
///
/// The game's pre-lobby lets colleagues sign a joke NDA before the night, and the host wants to see
/// who has. The game keeps that list here, in Umbraco's own key-value table (no new table, no
/// content): one row per signer, key "tpg.signup.&lt;guid&gt;", value a short JSON object the game
/// writes and reads itself (a first name, two timestamps, a counter). Nothing on this site reads it.
///
/// GET /api/tpg/signups            every row, as { items: { "&lt;guid&gt;": "&lt;value&gt;" } }
/// PUT /api/tpg/signups/{guid}     the request body (plain text, at most 250 characters) is the value
///
/// Both want the Delivery API key in the Api-Key header, for the reason given in
/// ProjectGameSyncController: this repository is public, so a secret path would not be secret.
/// </summary>
[ApiController]
[Route("api/tpg/signups")]
public class ProjectGameSignupsController : Controller
{
    private const string Prefix = "tpg.signup.";
    // umbracoKeyValue.value is nvarchar(255)
    private const int MaxValue = 250;

    private readonly IKeyValueService _keyValues;
    private readonly IConfiguration _configuration;

    public ProjectGameSignupsController(IKeyValueService keyValues, IConfiguration configuration)
    {
        _keyValues = keyValues;
        _configuration = configuration;
    }

    [HttpGet("")]
    public IActionResult All()
    {
        if (!Allowed())
        {
            return Unauthorized(new { message = "Api-Key header missing or wrong." });
        }

        var rows = _keyValues.FindByKeyPrefix(Prefix);
        var items = (rows ?? Enumerable.Empty<System.Collections.Generic.KeyValuePair<string, string?>>())
            .Where(row => !string.IsNullOrEmpty(row.Value))
            .ToDictionary(row => row.Key.Substring(Prefix.Length), row => row.Value!);
        return Ok(new { items });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id)
    {
        if (!Allowed())
        {
            return Unauthorized(new { message = "Api-Key header missing or wrong." });
        }

        if (!Guid.TryParse(id, out var guid))
        {
            return BadRequest(new { message = "The id is not a GUID." });
        }

        string value;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
        {
            var buffer = new char[MaxValue + 1];
            var read = await reader.ReadBlockAsync(buffer, 0, buffer.Length);
            if (read > MaxValue)
            {
                return BadRequest(new { message = $"The value is longer than {MaxValue} characters." });
            }

            value = new string(buffer, 0, read);
        }

        _keyValues.SetValue(Prefix + guid.ToString("D"), value);
        return NoContent();
    }

    private bool Allowed()
    {
        var expected = _configuration["Umbraco:CMS:DeliveryApi:ApiKey"];
        var given = Request.Headers["Api-Key"].ToString();
        return !string.IsNullOrEmpty(expected)
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given ?? string.Empty), Encoding.UTF8.GetBytes(expected));
    }
}
