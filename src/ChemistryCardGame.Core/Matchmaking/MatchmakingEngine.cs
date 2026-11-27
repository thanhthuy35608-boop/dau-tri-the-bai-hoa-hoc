using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Players;

namespace ChemistryCardGame.Core.Matchmaking;

public interface IMatchmakingStrategy
{
    IReadOnlyList<MatchmakingPair> Match(
        IReadOnlyList<MatchmakingTicket> activeTickets,
        DateTimeOffset nowUtc,
        MatchmakingBalanceConfig config);
}

/// <summary>
/// Pairs active matchmaking tickets by expanding rating tolerance over wait duration
/// while preventing self-matching or duplicate pairing.
/// </summary>
public sealed class MatchmakingEngine : IMatchmakingStrategy
{
    public IReadOnlyList<MatchmakingPair> Match(
        IReadOnlyList<MatchmakingTicket> activeTickets,
        DateTimeOffset nowUtc,
        MatchmakingBalanceConfig config)
    {
        var ordered = activeTickets
            .Where(t => t.Status == TicketStatus.Active)
            .OrderBy(t => t.EnqueuedAtUtc)
            .ToList();

        var pairedPlayers = new HashSet<Guid>();
        var pairs = new List<MatchmakingPair>();

        for (int i = 0; i < ordered.Count; i++)
        {
            var a = ordered[i];
            if (pairedPlayers.Contains(a.PlayerId))
                continue;

            double spreadA = a.GetAllowedRatingSpread(nowUtc, config);
            int bestIndex = -1;
            int bestDiff = int.MaxValue;

            for (int j = i + 1; j < ordered.Count; j++)
            {
                var b = ordered[j];
                if (pairedPlayers.Contains(b.PlayerId) || b.PlayerId == a.PlayerId)
                    continue;

                double spreadB = b.GetAllowedRatingSpread(nowUtc, config);
                int diff = Math.Abs(a.Rating - b.Rating);
                double allowed = Math.Max(spreadA, spreadB);

                if (diff <= allowed && diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIndex = j;
                }
            }

            if (bestIndex >= 0)
            {
                var b = ordered[bestIndex];
                pairedPlayers.Add(a.PlayerId);
                pairedPlayers.Add(b.PlayerId);
                a.MarkMatched();
                b.MarkMatched();
                pairs.Add(new MatchmakingPair(a, b));
            }
        }

        return pairs.AsReadOnly();
    }
}
