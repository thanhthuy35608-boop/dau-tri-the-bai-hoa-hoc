using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Domain.Players;

public sealed class MatchmakingTicket
{
    public Guid TicketId { get; }
    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public string RankTier { get; }
    public int Rating { get; }
    public DateTimeOffset EnqueuedAtUtc { get; }
    public TicketStatus Status { get; private set; }

    public MatchmakingTicket(
        Guid ticketId,
        Guid playerId,
        string displayName,
        string avatarKey,
        string rankTier,
        int rating,
        DateTimeOffset enqueuedAtUtc)
    {
        TicketId = ticketId;
        PlayerId = playerId;
        DisplayName = displayName;
        AvatarKey = avatarKey;
        RankTier = rankTier;
        Rating = rating;
        EnqueuedAtUtc = enqueuedAtUtc;
        Status = TicketStatus.Active;
    }

    public double GetAllowedRatingSpread(DateTimeOffset now, MatchmakingBalanceConfig config)
    {
        var waitedSeconds = Math.Max(0, (now - EnqueuedAtUtc).TotalSeconds);
        return Math.Min(config.MaxRatingWindow, config.BaseRatingWindow + waitedSeconds * config.WindowExpansionPerSecond);
    }

    public void MarkMatched() => Status = TicketStatus.Matched;
    public void Cancel() => Status = TicketStatus.Cancelled;
    public void Expire() => Status = TicketStatus.Expired;
}

public sealed record MatchmakingPair(MatchmakingTicket PlayerA, MatchmakingTicket PlayerB);
