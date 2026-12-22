using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;

namespace kjeldsen.backend.code.humanvote;

/// <summary>Rank is null while the site has been met too few times for one to mean anything.</summary>
public record Standing(int? Rank, int Won, int Met);

/// <summary>Rank and Rating are from all votes together; Judges and Readers are each on their own.</summary>
public record ResultRow(string Id, string Model, int Rank, int Rating, Standing Judges, Standing? Readers);

public record Results(int JudgeVotes, int ReaderVotes, int Readers, IReadOnlyList<ResultRow> Rows);

/// <summary>A pair to choose between. The ticket is the pair and the ballot, protected: a vote needs one.</summary>
public record Pair(Guid Ballot, string Ticket, string Left, string Right);

public enum VoteOutcome { Counted, AlreadyVoted, BadTicket }

public class HumanVoteService
{
    /// <summary>A reader this keen has seen a good half of all the pairs there are.</summary>
    private const int MaxVotesPerBallot = 60;
    /// <summary>Before this many meetings a site gets no rank of its own: after one vote it would be first or last.</summary>
    private const int MetForRank = 5;
    private static readonly TimeSpan TicketLasts = TimeSpan.FromHours(6);
    private static readonly TimeSpan ResultsLast = TimeSpan.FromMinutes(1);

    private readonly HumanVotePolls _polls;
    private readonly IScopeProvider _scopes;
    private readonly ITimeLimitedDataProtector _protector;

    // Per poll. One instance serves the site, and a vote clears its poll's entry, so the minute is only for votes
    // that arrive some other way (a local run on the shared database).
    private readonly Dictionary<string, (Results Results, DateTime Until)> _results = [];
    private readonly Lock _lock = new();

    public HumanVoteService(HumanVotePolls polls, IScopeProvider scopes, IDataProtectionProvider protection)
    {
        _polls = polls;
        _scopes = scopes;
        _protector = protection.CreateProtector("kjeldsen.humanvote.ticket").ToTimeLimitedDataProtector();
    }

    private record Ticket(string Poll, Guid Ballot, string Left, string Right);
    private record Cast(string SiteA, string SiteB);
    private class Row { public string SiteA { get; set; } = ""; public string SiteB { get; set; } = ""; public string Winner { get; set; } = ""; public int Count { get; set; } }

    /// <summary>
    /// The next pair for a ballot, or null when it has had its share. The first site is one of those readers have met
    /// least; the second is one it has not been up against on this ballot, more often one of about the same rating:
    /// a close match says more than a walkover, and is more fun to decide. Which side each is on is a coin toss.
    /// </summary>
    public Pair? Next(string poll, Guid? ballot, string? skippedTicket = null)
    {
        var sites = _polls.Find(poll)!.Sites.Select(s => s.Id).ToArray();
        var id = ballot ?? Guid.NewGuid();

        var seen = new HashSet<Cast>();
        string[] last = [];
        if (ballot is not null)
        {
            using var scope = _scopes.CreateScope(autoComplete: true);
            var votes = scope.Database.Fetch<HumanVote>(
                new Sql($"SELECT * FROM {HumanVote.TableName} WHERE Poll = @0 AND Ballot = @1 ORDER BY Id", poll, id));
            if (votes.Count >= MaxVotesPerBallot)
            {
                return null;
            }

            seen = votes.Select(v => new Cast(v.SiteA, v.SiteB)).ToHashSet();
            last = votes.Count > 0 ? [votes[^1].SiteA, votes[^1].SiteB] : [];
        }

        if (Read(skippedTicket) is { } skipped && skipped.Ballot == id)
        {
            seen.Add(Ordered(skipped.Left, skipped.Right));
            last = [skipped.Left, skipped.Right];
        }

        var rows = Results(poll)!.Rows.ToDictionary(r => r.Id);
        // Not the two just shown, so a reader gets something new to look at every time.
        var first = sites.Except(last)
            .Where(a => sites.Any(b => a != b && !seen.Contains(Ordered(a, b))))
            .OrderBy(s => rows[s].Readers?.Met ?? 0).ThenBy(_ => Random.Shared.Next())
            .Take(4).OrderBy(_ => Random.Shared.Next()).FirstOrDefault();
        if (first is null)
        {
            return null;
        }

        var others = sites.Where(s => s != first && !seen.Contains(Ordered(first, s))).ToArray();
        if (others.Except(last).Any())
        {
            others = others.Except(last).ToArray();
        }

        var weights = others.Select(s => Math.Exp(-Math.Abs(rows[s].Rating - rows[first].Rating) / 300d) + 0.05).ToArray();
        var pick = Random.Shared.NextDouble() * weights.Sum();
        var second = others[^1];
        for (var i = 0; i < others.Length; i++)
        {
            pick -= weights[i];
            if (pick <= 0)
            {
                second = others[i];
                break;
            }
        }

        var (left, right) = Random.Shared.Next(2) == 0 ? (first, second) : (second, first);
        var ticket = _protector.Protect(JsonSerializer.Serialize(new Ticket(poll, id, left, right)), TicketLasts);
        return new Pair(id, ticket, left, right);
    }

    public (VoteOutcome Outcome, Guid Ballot) Vote(string poll, string? ticket, bool left)
    {
        if (Read(ticket) is not { } t || t.Poll != poll)
        {
            return (VoteOutcome.BadTicket, Guid.Empty);
        }

        var pair = Ordered(t.Left, t.Right);
        try
        {
            using var scope = _scopes.CreateScope();
            scope.Database.Insert(new HumanVote
            {
                Poll = poll,
                Ballot = t.Ballot,
                SiteA = pair.SiteA,
                SiteB = pair.SiteB,
                Winner = left ? t.Left : t.Right,
                Created = DateTime.UtcNow,
            });
            scope.Complete();
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            return (VoteOutcome.AlreadyVoted, t.Ballot); // a double click, or a retry: the first one stands
        }

        lock (_lock)
        {
            _results.Remove(poll);
        }

        return (VoteOutcome.Counted, t.Ballot);
    }

    public Results? Results(string name)
    {
        if (_polls.Find(name) is not { } poll)
        {
            return null;
        }

        // Counting under the lock: when a vote has just cleared the entry, everyone who asks at once waits for one count.
        lock (_lock)
        {
            if (_results.TryGetValue(name, out var kept) && kept.Until > DateTime.UtcNow)
            {
                return kept.Results;
            }

            List<Row> rows;
            int readers;
            using (var scope = _scopes.CreateScope(autoComplete: true))
            {
                rows = scope.Database.Fetch<Row>(new Sql(
                    $"SELECT SiteA, SiteB, Winner, COUNT(*) AS [Count] FROM {HumanVote.TableName} WHERE Poll = @0 GROUP BY SiteA, SiteB, Winner", name));
                readers = scope.Database.ExecuteScalar<int>($"SELECT COUNT(DISTINCT Ballot) FROM {HumanVote.TableName} WHERE Poll = @0", name);
            }

            var results = Count(poll, rows.Select(r => new Tally(r.Winner, r.Winner == r.SiteA ? r.SiteB : r.SiteA, r.Count)).ToList(), readers);
            _results[name] = (results, DateTime.UtcNow + ResultsLast);
            return results;
        }
    }

    /// <summary>One vote is one vote, whoever cast it. The AI judges decide the table until the readers outnumber them.</summary>
    public static Results Count(Poll poll, IReadOnlyList<Tally> readerVotes, int readers)
    {
        var ids = poll.Sites.Select(s => s.Id).ToArray();
        readerVotes = readerVotes.Where(v => ids.Contains(v.Winner) && ids.Contains(v.Loser)).ToList();
        var judgeVotes = poll.JudgeVotes.Select(v => new Tally(v[0], v[1], 1)).ToList();

        var all = HumanVoteRanking.Rate(ids, judgeVotes.Concat(readerVotes));
        var rank = Ranks(all);
        var judges = Standings(ids, judgeVotes);
        var humans = Standings(ids, readerVotes);

        var rows = poll.Sites
            .Select(s => new ResultRow(s.Id, s.Model, rank[s.Id], (int)Math.Round(all[s.Id]), judges[s.Id], humans[s.Id].Met > 0 ? humans[s.Id] : null))
            .OrderBy(r => r.Rank)
            .ToList();
        return new Results(judgeVotes.Count, readerVotes.Sum(v => v.Count), readers, rows);
    }

    private static Dictionary<string, Standing> Standings(string[] ids, IReadOnlyList<Tally> votes)
    {
        var met = ids.ToDictionary(id => id, id => votes.Where(v => v.Winner == id || v.Loser == id).Sum(v => v.Count));
        var rank = Ranks(HumanVoteRanking.Rate(ids, votes).Where(r => met[r.Key] >= MetForRank));
        return ids.ToDictionary(id => id, id => new Standing(
            rank.TryGetValue(id, out var r) ? r : null,
            votes.Where(v => v.Winner == id).Sum(v => v.Count),
            met[id]));
    }

    private static Dictionary<string, int> Ranks(IEnumerable<KeyValuePair<string, double>> ratings) =>
        ratings.OrderByDescending(r => r.Value).ThenBy(r => r.Key, StringComparer.Ordinal).Select((r, i) => (r.Key, i)).ToDictionary(x => x.Key, x => x.i + 1);

    private static Cast Ordered(string a, string b) => string.CompareOrdinal(a, b) < 0 ? new Cast(a, b) : new Cast(b, a);

    private Ticket? Read(string? ticket)
    {
        if (string.IsNullOrEmpty(ticket) || ticket.Length > 2000)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Ticket>(_protector.Unprotect(ticket));
        }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null; // out of time, tampered with, or from before the keys changed
        }
    }
}
