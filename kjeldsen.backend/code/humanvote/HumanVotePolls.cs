using System.Text.Json;

namespace kjeldsen.backend.code.humanvote;

public record PollSite(string Id, string Model);

/// <summary>
/// One poll: the sites in it and the votes the AI judges cast before any reader did, as [winner, loser].
/// Ids are random and say nothing about the model, since they are in the picture URLs a voter could look at.
/// </summary>
public record Poll(IReadOnlyList<PollSite> Sites, IReadOnlyList<string[]> JudgeVotes);

/// <summary>The polls in code/humanvote/polls, by file name. Embedded, so they deploy with the code.</summary>
public class HumanVotePolls
{
    private const string Prefix = "humanvote.polls.";
    private readonly Dictionary<string, Poll> _polls = new(StringComparer.Ordinal);

    public HumanVotePolls()
    {
        var assembly = typeof(HumanVotePolls).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            var poll = JsonSerializer.Deserialize<Poll>(stream, JsonSerializerOptions.Web)
                ?? throw new InvalidOperationException($"{name} is empty");
            _polls[name[Prefix.Length..^".json".Length]] = poll;
        }
    }

    public Poll? Find(string name) => _polls.GetValueOrDefault(name);
}
