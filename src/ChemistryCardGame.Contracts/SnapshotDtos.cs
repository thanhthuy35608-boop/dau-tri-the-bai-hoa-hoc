namespace ChemistryCardGame.Contracts;

public sealed class GameStateSnapshotDto
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public DateTimeOffset SavedAtUtc { get; set; }
    public Guid MatchId { get; set; }
    public Guid? RoomId { get; set; }
    public string? RoomCode { get; set; }
    public MatchMode Mode { get; set; }
    public MatchStatus Status { get; set; }
    public MatchEndReason? EndReason { get; set; }
    public Guid? WinnerPlayerId { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset MatchDeadlineUtc { get; set; }
    public int TurnNumber { get; set; }
    public DateTimeOffset TurnDeadlineUtc { get; set; }
    public Guid FirstPlayerId { get; set; }
    public Guid ActivePlayerId { get; set; }
    public TurnPhase CurrentPhase { get; set; }
    public long Version { get; set; }
    public List<Guid> ProcessedActionIds { get; set; } = new();
    public List<PlayerMatchSnapshotDto> Players { get; set; } = new();
    public ActiveChallengeSnapshotDto? ActiveChallenge { get; set; }
    public List<ActionLogEntryDto> ActionLogs { get; set; } = new();
}

public sealed class PlayerMatchSnapshotDto
{
    public Guid PlayerId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = string.Empty;
    public string RankTier { get; set; } = string.Empty;
    public int Rating { get; set; }
    public bool IsAi { get; set; }
    public int LifePoints { get; set; }
    public List<CardInstanceSnapshotDto> MainDeck { get; set; } = new();
    public List<CardInstanceSnapshotDto> Hand { get; set; } = new();
    public List<CardInstanceSnapshotDto?> MonsterSlots { get; set; } = new();
    public List<CardInstanceSnapshotDto?> SpellTrapSlots { get; set; } = new();
    public List<CardInstanceSnapshotDto> Graveyard { get; set; } = new();
    public List<CardInstanceSnapshotDto> ExtraDeck { get; set; } = new();
    public int ElementsPlacedThisTurn { get; set; }
    public int SpellsActivatedThisTurn { get; set; }
    public int ChallengesUsedThisTurn { get; set; }
    public int ChallengesUsedInMatch { get; set; }
    public bool HeatingUnlockedThisTurn { get; set; }
    public List<SacrificeRecordDto> SacrificeLogs { get; set; } = new();
}

public sealed class CardInstanceSnapshotDto
{
    public Guid InstanceId { get; set; }
    public string CardId { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public CardZone Zone { get; set; }
    public CardPosition Position { get; set; }
    public bool IsRevealed { get; set; }
    public bool HasAttackedThisTurn { get; set; }
    public bool HasChangedPositionThisTurn { get; set; }
    public int CannotAttackTurnsRemaining { get; set; }
    public int HeatingProtectionTurnsRemaining { get; set; }
    public int AcidProtectionTurnsRemaining { get; set; }
    public List<ModifierSnapshotDto> Modifiers { get; set; } = new();
}

public sealed class ModifierSnapshotDto
{
    public string SourceCardId { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int AtkDelta { get; set; }
    public int DefDelta { get; set; }
    public int RemainingTurns { get; set; }
    public bool Stackable { get; set; }
}

public sealed class SacrificeRecordDto
{
    public Guid CompoundInstanceId { get; set; }
    public string CompoundCardId { get; set; } = string.Empty;
    public List<SacrificeItemSnapshotDto> Items { get; set; } = new();
}

public sealed class SacrificeItemSnapshotDto
{
    public Guid CardInstanceId { get; set; }
    public string CardId { get; set; } = string.Empty;
    public CardZone OriginalZone { get; set; }
    public int? OriginalSlotIndex { get; set; }
}

public sealed class ActiveChallengeSnapshotDto
{
    public Guid ChallengeInstanceId { get; set; }
    public Guid OwnerPlayerId { get; set; }
    public string QuestionId { get; set; } = string.Empty;
    public List<int> ShuffledOptionOrder { get; set; } = new();
    public int CorrectShuffledIndex { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public bool IsAnswered { get; set; }
    public int? ChosenShuffledIndex { get; set; }
    public bool? WasCorrect { get; set; }
}

public sealed class ActionLogEntryDto
{
    public long Sequence { get; set; }
    public int TurnNumber { get; set; }
    public Guid ActorPlayerId { get; set; }
    public string ActionSummary { get; set; } = string.Empty;
    public DateTimeOffset TimestampUtc { get; set; }
    public int? LpAfterA { get; set; }
    public int? LpAfterB { get; set; }
}
