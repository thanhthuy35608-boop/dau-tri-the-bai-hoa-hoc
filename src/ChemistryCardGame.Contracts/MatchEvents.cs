namespace ChemistryCardGame.Contracts;

public abstract record MatchDomainEvent(Guid MatchId, long Version, DateTimeOffset OccurredAtUtc);

public sealed record MatchStartedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid FirstPlayerId) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record TurnChangedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    int TurnNumber,
    Guid ActivePlayerId,
    TurnPhase Phase) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record CardPlacedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid PlayerId,
    Guid CardInstanceId,
    string CardId,
    CardZone Zone,
    int SlotIndex) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record CompoundSynthesizedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid PlayerId,
    string CompoundCardId,
    string CompoundName,
    bool UsedBalance) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record CombatResolvedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid AttackerPlayerId,
    Guid AttackerInstanceId,
    Guid? TargetInstanceId,
    int DamageToDefender,
    int DamageToAttacker,
    bool IsDirectAttack) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record LifePointsChangedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid PlayerId,
    int OldLp,
    int NewLp,
    string Reason) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record EffectTriggeredEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid SourcePlayerId,
    string SourceCardName,
    string Description) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record ChallengeOpenedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid OwnerPlayerId,
    string QuestionId) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record ChallengeAnsweredEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid OwnerPlayerId,
    bool WasCorrect,
    int RewardLp) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);

public sealed record MatchEndedEvent(
    Guid MatchId,
    long Version,
    DateTimeOffset OccurredAtUtc,
    Guid? WinnerPlayerId,
    MatchEndReason Reason) : MatchDomainEvent(MatchId, Version, OccurredAtUtc);
