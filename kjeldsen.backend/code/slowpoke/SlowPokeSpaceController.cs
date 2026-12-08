using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;

namespace kjeldsen.backend.code.slowpoke;

/// <summary>
/// A team space for SlowPoke (a desktop app a small team runs, each on their own machine): an ordered list of
/// encrypted edits, per space. The server is a dumb list on purpose. It never sees what is in an edit: SlowPoke
/// encrypts every edit with a key only the team has before it is sent. See knowledge/slowpoke-space.md.
///
/// GET  /api/slowpoke/space/me                         { name, space } for the token
/// GET  /api/slowpoke/space/events?after=0&amp;limit=500    { events: [{ seq, id, author, at, blob }] } in order
/// POST /api/slowpoke/space/events  { events: [{ id, blob }] }   adds them; an id already there is skipped
///
/// Every call wants "Authorization: Bearer &lt;token&gt;". The tokens are not stored anywhere on this side: the setting
/// SlowPoke:Space:Members lists "name:space:sha256-of-token" entries, separated by ';' (the hashes of random 256-bit
/// tokens, so not secret, but set outside this public repository all the same). The space and the author come from
/// the token, never from the request.
/// </summary>
[ApiController]
[Route("api/slowpoke/space")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // per token: no cache in front of the site may keep an answer
public partial class SlowPokeSpaceController : ControllerBase
{
    private const int MaxBatch = 200;
    private const int MaxBlob = 96 * 1024;
    private const int MaxPage = 500;

    private readonly IScopeProvider _scopes;
    private readonly IConfiguration _configuration;

    public SlowPokeSpaceController(IScopeProvider scopes, IConfiguration configuration)
    {
        _scopes = scopes;
        _configuration = configuration;
    }

    public record Member(string Name, string Space);
    public record NewEvent(string? Id, string? Blob);
    public record NewEvents(List<NewEvent>? Events);

    [HttpGet("me")]
    public IActionResult Me()
    {
        var who = Caller();
        return who is null ? Refused() : Ok(new { name = who.Name, space = who.Space });
    }

    [HttpGet("events")]
    public IActionResult Events([FromQuery] long after = 0, [FromQuery] int limit = MaxPage)
    {
        var who = Caller();
        if (who is null)
        {
            return Refused();
        }

        limit = Math.Clamp(limit, 1, MaxPage);
        using var scope = _scopes.CreateScope(autoComplete: true);
        var sql = new Sql($"SELECT * FROM {SlowPokeSpaceEvent.TableName} WHERE Space = @0 AND Seq > @1 ORDER BY Seq", who.Space, Math.Max(0, after));
        var rows = scope.Database.SkipTake<SlowPokeSpaceEvent>(0, limit, sql);
        return Ok(new
        {
            events = rows.Select(r => new { seq = r.Seq, id = r.EventId, author = r.Author, at = DateTime.SpecifyKind(r.Received, DateTimeKind.Utc), blob = r.Blob }),
        });
    }

    [HttpPost("events")]
    [RequestSizeLimit(MaxBatch * (MaxBlob + 200) + 1024)]
    public IActionResult Add([FromBody] NewEvents body)
    {
        var who = Caller();
        if (who is null)
        {
            return Refused();
        }

        var events = body?.Events;
        if (events is null || events.Count == 0 || events.Count > MaxBatch)
        {
            return BadRequest(new { message = $"Send {{ events: [{{ id, blob }}] }}, 1 to {MaxBatch} at a time." });
        }

        foreach (var e in events)
        {
            if (e.Id is null || !EventId().IsMatch(e.Id) || string.IsNullOrEmpty(e.Blob) || e.Blob.Length > MaxBlob || !Base64().IsMatch(e.Blob))
            {
                return BadRequest(new { message = "Every edit needs an id (6-40 of a-z, 0-9) and a base64 blob of at most 96 KB." });
            }
        }

        var added = 0;
        using (var scope = _scopes.CreateScope())
        {
            foreach (var e in events)
            {
                var there = scope.Database.ExecuteScalar<int>(
                    $"SELECT COUNT(*) FROM {SlowPokeSpaceEvent.TableName} WHERE Space = @0 AND EventId = @1", who.Space, e.Id);
                if (there > 0)
                {
                    continue; // sent before (a retry): already in the list
                }

                scope.Database.Insert(new SlowPokeSpaceEvent { Space = who.Space, EventId = e.Id!, Author = who.Name, Blob = e.Blob!, Received = DateTime.UtcNow });
                added++;
            }

            scope.Complete();
        }

        return Ok(new { added });
    }

    private IActionResult Refused() => Unauthorized(new { message = "No token, or not one this server knows." });

    /// <summary>The member the bearer token belongs to, or null.</summary>
    private Member? Caller()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal))
        {
            return null;
        }

        var token = header["Bearer ".Length..].Trim();
        if (token.Length < 20 || token.Length > 200)
        {
            return null;
        }

        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        Member? found = null;
        foreach (var entry in (_configuration["SlowPoke:Space:Members"] ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split(':');
            if (parts.Length != 3 || !Name().IsMatch(parts[0]) || !Name().IsMatch(parts[1]) || parts[2].Length != 64)
            {
                continue;
            }

            // Every entry is compared, in constant time, so the answer takes as long whoever asks.
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[2].ToLowerInvariant()), Encoding.ASCII.GetBytes(hash)))
            {
                found ??= new Member(parts[0].ToLowerInvariant(), parts[1].ToLowerInvariant());
            }
        }

        return found;
    }

    [GeneratedRegex("^[0-9a-z]{6,40}$")]
    private static partial Regex EventId();

    [GeneratedRegex("^[A-Za-z0-9-]{1,39}$")]
    private static partial Regex Name();

    [GeneratedRegex("^[A-Za-z0-9+/]+={0,2}$")]
    private static partial Regex Base64();
}
