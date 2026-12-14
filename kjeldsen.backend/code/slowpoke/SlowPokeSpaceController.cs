using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;

namespace kjeldsen.backend.code.slowpoke;

/// <summary>
/// A team space for SlowPoke (a desktop app a small team runs, each on their own machine): an ordered list of
/// encrypted edits, per space. The server is a dumb list on purpose. It never sees what is in an edit: SlowPoke
/// encrypts every edit with a key only the team has before it is sent. See knowledge/slowpoke-space.md.
///
/// GET    /api/slowpoke/space/me                         { name, space, admin } for the token
/// GET    /api/slowpoke/space/events?after=0&amp;limit=500    { events: [{ seq, id, author, at, blob }] } in order
/// POST   /api/slowpoke/space/events  { events: [{ id, blob }] }   adds them; an id already there is skipped
/// GET    /api/slowpoke/space/members                    { members: [{ id?, name, admin, addedBy?, added?, lastSeen?, expires? }] }
/// POST   /api/slowpoke/space/members { name, hash }     any member adds one (an invite): the hash of the new token
/// DELETE /api/slowpoke/space/members/{id}               an admin takes one out
///
/// Every call wants "Authorization: Bearer &lt;token&gt;". The tokens are not stored anywhere on this side, only their
/// SHA-256. The admins are in the setting SlowPoke:Space:Members: "name:space:sha256-of-token" entries, separated by
/// ';' (hashes of random 256-bit tokens, so not secret, but set outside this public repository all the same). Everyone
/// else is in the members table, added by a member (any member may invite: they all hold the team's key anyway, so
/// letting them add people gives nobody more than they already have). An invite nobody has used in 7 days expires.
/// The space and the author come from the token, never from the request.
/// </summary>
[ApiController]
[Route("api/slowpoke/space")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // per token: no cache in front of the site may keep an answer
public partial class SlowPokeSpaceController : ControllerBase
{
    private const int MaxBatch = 200;
    private const int MaxBlob = 96 * 1024;
    private const int MaxPage = 500;
    private const int MaxMembers = 100;
    private static readonly TimeSpan InviteLasts = TimeSpan.FromDays(7);
    private static readonly TimeSpan SeenEvery = TimeSpan.FromMinutes(10);

    private readonly IScopeProvider _scopes;
    private readonly IConfiguration _configuration;

    public SlowPokeSpaceController(IScopeProvider scopes, IConfiguration configuration)
    {
        _scopes = scopes;
        _configuration = configuration;
    }

    public record Member(string Name, string Space, bool Admin);
    public record NewEvent(string? Id, string? Blob);
    public record NewEvents(List<NewEvent>? Events);
    public record NewMember(string? Name, string? Hash);

    [HttpGet("me")]
    public IActionResult Me()
    {
        var who = Caller();
        return who is null ? Refused() : Ok(new { name = who.Name, space = who.Space, admin = who.Admin });
    }

    [HttpGet("members")]
    public IActionResult Members()
    {
        var who = Caller();
        if (who is null)
        {
            return Refused();
        }

        var admins = Admins().Where(a => a.Space == who.Space).Select(a => a.Name).Distinct()
            .Select(name => new { id = (int?)null, name, admin = true, addedBy = (string?)null, added = (DateTime?)null, lastSeen = (DateTime?)null, expires = (DateTime?)null });
        using var scope = _scopes.CreateScope(autoComplete: true);
        var rows = scope.Database.Fetch<SlowPokeSpaceMember>(
            new Sql($"SELECT * FROM {SlowPokeSpaceMember.TableName} WHERE Space = @0 ORDER BY Added", who.Space));
        var invited = rows.Select(r => new
        {
            id = (int?)r.Id,
            name = r.Name,
            admin = false,
            addedBy = (string?)r.AddedBy,
            added = (DateTime?)Utc(r.Added),
            lastSeen = r.LastSeen is { } seen ? Utc(seen) : (DateTime?)null,
            expires = r.LastSeen is null ? Utc(r.Added + InviteLasts) : (DateTime?)null,
        });
        return Ok(new { members = admins.Concat(invited) });
    }

    [HttpPost("members")]
    public IActionResult AddMember([FromBody] NewMember body)
    {
        var who = Caller();
        if (who is null)
        {
            return Refused();
        }

        var name = body?.Name?.Trim().ToLowerInvariant();
        var hash = body?.Hash?.Trim().ToLowerInvariant();
        if (name is null || !Name().IsMatch(name) || hash is null || !Hash().IsMatch(hash))
        {
            return BadRequest(new { message = "Send { name, hash }: a name of letters, digits and dashes, and the SHA-256 of the new token in hex." });
        }

        using var scope = _scopes.CreateScope();
        var count = scope.Database.ExecuteScalar<int>($"SELECT COUNT(*) FROM {SlowPokeSpaceMember.TableName} WHERE Space = @0", who.Space);
        if (count >= MaxMembers)
        {
            return BadRequest(new { message = $"This space has {MaxMembers} invites already. Take out the ones nobody uses." });
        }

        if (scope.Database.ExecuteScalar<int>($"SELECT COUNT(*) FROM {SlowPokeSpaceMember.TableName} WHERE Hash = @0", hash) > 0
            || Admins().Any(a => a.Hash == hash))
        {
            return Conflict(new { message = "That token is in already." });
        }

        var row = new SlowPokeSpaceMember { Space = who.Space, Name = name, Hash = hash, AddedBy = who.Name, Added = DateTime.UtcNow };
        try
        {
            scope.Database.Insert(row);
        }
        catch (SqlException e) when (IsUniqueViolation(e))
        {
            // The same hash sent twice at once: both pass the check above, the index stops the second.
            return Conflict(new { message = "That token is in already." });
        }

        scope.Complete();
        return Ok(new { id = row.Id, expires = Utc(row.Added + InviteLasts) });
    }

    [HttpDelete("members/{id:int}")]
    public IActionResult RemoveMember(int id)
    {
        var who = Caller();
        if (who is null)
        {
            return Refused();
        }

        if (!who.Admin)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Only an admin of the space can take someone out." });
        }

        using var scope = _scopes.CreateScope();
        var gone = scope.Database.Execute($"DELETE FROM {SlowPokeSpaceMember.TableName} WHERE Id = @0 AND Space = @1", id, who.Space);
        scope.Complete();
        return gone > 0 ? Ok(new { removed = id }) : NotFound(new { message = "No such member in this space." });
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
            // One lookup for the whole batch: a query per edit was up to 200 round trips on a small database.
            var ids = events.Select(e => e.Id!).Distinct().ToArray();
            var there = scope.Database.Fetch<string>(
                new Sql($"SELECT EventId FROM {SlowPokeSpaceEvent.TableName} WHERE Space = @0 AND EventId IN (@1)", who.Space, ids))
                .ToHashSet(StringComparer.Ordinal);

            foreach (var e in events)
            {
                if (!there.Add(e.Id!))
                {
                    continue; // sent before (a retry), or twice in this batch: already in the list
                }

                try
                {
                    scope.Database.Insert(new SlowPokeSpaceEvent { Space = who.Space, EventId = e.Id!, Author = who.Name, Blob = e.Blob!, Received = DateTime.UtcNow });
                    added++;
                }
                catch (SqlException x) when (IsUniqueViolation(x))
                {
                    // The same edit sent twice at once: the other request got it in between the lookup and here.
                    // It is in the list, which is all this call promises, so the rest of the batch goes on.
                }
            }

            scope.Complete();
        }

        return Ok(new { added });
    }

    private IActionResult Refused() => Unauthorized(new { message = "No token, or not one this server knows." });

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    // 2601: duplicate key in a unique index. 2627: unique constraint violated. Both tables have a unique index.
    private static bool IsUniqueViolation(SqlException e) => e.Number is 2601 or 2627;

    private record Admin(string Name, string Space, string Hash);

    /// <summary>The admins: the entries of the setting SlowPoke:Space:Members that look right.</summary>
    private IEnumerable<Admin> Admins()
    {
        foreach (var entry in (_configuration["SlowPoke:Space:Members"] ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split(':');
            if (parts.Length == 3 && Name().IsMatch(parts[0]) && Name().IsMatch(parts[1]) && Hash().IsMatch(parts[2].ToLowerInvariant()))
            {
                yield return new Admin(parts[0].ToLowerInvariant(), parts[1].ToLowerInvariant(), parts[2].ToLowerInvariant());
            }
        }
    }

    /// <summary>The member the bearer token belongs to (an admin from the setting, or one invited), or null.</summary>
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
        foreach (var admin in Admins())
        {
            // Every entry is compared, in constant time, so the answer takes as long whoever asks.
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(admin.Hash), Encoding.ASCII.GetBytes(hash)))
            {
                found ??= new Member(admin.Name, admin.Space, Admin: true);
            }
        }

        if (found is not null)
        {
            return found;
        }

        // Invited members: looked up by the hash (of a random 256-bit token, so the lookup tells nothing useful).
        using var scope = _scopes.CreateScope();
        var row = scope.Database.FirstOrDefault<SlowPokeSpaceMember>(
            new Sql($"SELECT * FROM {SlowPokeSpaceMember.TableName} WHERE Hash = @0", hash));
        if (row is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        if (row.LastSeen is null && row.Added + InviteLasts < now)
        {
            return null; // an invite nobody used in time
        }

        if (row.LastSeen is null || row.LastSeen < now - SeenEvery)
        {
            scope.Database.Execute($"UPDATE {SlowPokeSpaceMember.TableName} SET LastSeen = @0 WHERE Id = @1", now, row.Id);
        }

        scope.Complete();
        return new Member(row.Name, row.Space, Admin: false);
    }

    [GeneratedRegex("^[0-9a-z]{6,40}$")]
    private static partial Regex EventId();

    [GeneratedRegex("^[A-Za-z0-9-]{1,39}$")]
    private static partial Regex Name();

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex Hash();

    [GeneratedRegex("^[A-Za-z0-9+/]+={0,2}$")]
    private static partial Regex Base64();
}
