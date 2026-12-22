namespace kjeldsen.backend.code.humanvote;

/// <summary>How often one site beat another. Any number of votes can share a row.</summary>
public record Tally(string Winner, string Loser, int Count);

/// <summary>
/// Turns "this one over that one" votes into a ranking: a Bradley-Terry fit, the same as the benchmark's own
/// (arena/style.mjs), so the numbers compare. 1000 is an average site and 100 points more wins about 64% of the
/// time. Every site also gets half a win and half a loss against an average one, so an unbeaten site stays finite.
/// Beating a strong site counts for more than beating a weak one, so it does not matter that pairs are not met
/// equally often.
/// </summary>
public static class HumanVoteRanking
{
    private const int MaxRounds = 2000;

    public static Dictionary<string, double> Rate(IReadOnlyList<string> sites, IEnumerable<Tally> votes)
    {
        var n = sites.Count;
        var index = sites.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
        var wins = new double[n];
        var met = new double[n, n];
        foreach (var v in votes)
        {
            if (!index.TryGetValue(v.Winner, out var w) || !index.TryGetValue(v.Loser, out var l) || w == l)
            {
                continue; // a site that has been taken out of the poll
            }

            wins[w] += v.Count;
            met[w, l] += v.Count;
            met[l, w] += v.Count;
        }

        var strength = Enumerable.Repeat(1d, n).ToArray();
        for (var round = 0; round < MaxRounds; round++)
        {
            var next = new double[n];
            var moved = 0d;
            for (var i = 0; i < n; i++)
            {
                var expected = 1 / (strength[i] + 1);
                for (var j = 0; j < n; j++)
                {
                    if (met[i, j] > 0)
                    {
                        expected += met[i, j] / (strength[i] + strength[j]);
                    }
                }

                next[i] = (wins[i] + 0.5) / expected;
                moved = Math.Max(moved, Math.Abs(Math.Log10(next[i] / strength[i])));
            }

            strength = next;
            if (moved < 1e-7)
            {
                break;
            }
        }

        return sites.Select((id, i) => (id, rating: 1000 + (400 * Math.Log10(strength[i])))).ToDictionary(x => x.id, x => x.rating);
    }
}
