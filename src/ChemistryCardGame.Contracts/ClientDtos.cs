namespace ChemistryCardGame.Contracts;

public sealed class AudioSettingsDto
{
    public bool BgmEnabled { get; set; } = true;
    public bool SfxEnabled { get; set; } = true;
    public double BgmVolume { get; set; } = 0.45;
    public double SfxVolume { get; set; } = 0.75;
}

public sealed class PlayerProfileDto
{
    public Guid PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = "avatar-player";
    public int Rating { get; set; }
    public string RankTier { get; set; } = "Đồng III";
    public int TotalMatches { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public PlayerPresence Presence { get; set; }
    public AudioSettingsDto AudioSettings { get; set; } = new();
}

public sealed class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public PlayerProfileDto Profile { get; set; } = new();
}

public sealed class RoomDto
{
    public Guid RoomId { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public Guid HostPlayerId { get; set; }
    public RoomStatus Status { get; set; }
    public MatchMode Mode { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public Guid? MatchId { get; set; }
    public List<RoomParticipantDto> Participants { get; set; } = new();
}

public sealed class RoomParticipantDto
{
    public Guid PlayerId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = string.Empty;
    public string RankTier { get; set; } = string.Empty;
    public int Rating { get; set; }
    public bool IsReady { get; set; }
    public bool IsConnected { get; set; }
    public bool IsAi { get; set; }
}

public sealed class MatchViewDto
{
    public Guid MatchId { get; set; }
    public Guid? RoomId { get; set; }
    public string? RoomCode { get; set; }
    public MatchMode Mode { get; set; }
    public MatchStatus Status { get; set; }
    public MatchEndReason? EndReason { get; set; }
    public Guid? WinnerPlayerId { get; set; }
    public Guid FirstPlayerId { get; set; }
    public Guid ActivePlayerId { get; set; }
    public TurnPhase CurrentPhase { get; set; }
    public int TurnNumber { get; set; }
    public long Version { get; set; }
    public DateTimeOffset ServerUtcNow { get; set; }
    public DateTimeOffset MatchDeadlineUtc { get; set; }
    public DateTimeOffset TurnDeadlineUtc { get; set; }
    public PlayerMatchViewDto Self { get; set; } = new();
    public PlayerMatchViewDto Opponent { get; set; } = new();
    public ActiveChallengeViewDto? ActiveChallenge { get; set; }
    public List<ActionLogEntryDto> RecentLogs { get; set; } = new();
}

public sealed class PlayerMatchViewDto
{
    public Guid PlayerId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = string.Empty;
    public string RankTier { get; set; } = string.Empty;
    public int Rating { get; set; }
    public int LifePoints { get; set; }
    public int MaxLifePoints { get; set; } = 5000;
    public int MainDeckCount { get; set; }
    public int HandCount { get; set; }
    public List<CardInstanceViewDto> Hand { get; set; } = new();
    public List<CardInstanceViewDto?> MonsterSlots { get; set; } = new();
    public List<CardInstanceViewDto?> SpellTrapSlots { get; set; } = new();
    public List<CardInstanceViewDto> Graveyard { get; set; } = new();
    public Dictionary<string, int> ExtraDeckRemaining { get; set; } = new();
    public int ExtraDeckTotalCount { get; set; }
    public int ElementsPlacedThisTurn { get; set; }
    public int SpellsActivatedThisTurn { get; set; }
    public int ChallengesUsedThisTurn { get; set; }
    public int ChallengesUsedInMatch { get; set; }
    public bool HeatingUnlockedThisTurn { get; set; }
    public bool IsConnected { get; set; } = true;
}

public sealed class CardInstanceViewDto
{
    public Guid InstanceId { get; set; }
    public string CardId { get; set; } = string.Empty;
    public int OriginalCode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public CardCategory Category { get; set; }
    public int BaseAtk { get; set; }
    public int BaseDef { get; set; }
    public int EffectiveAtk { get; set; }
    public int EffectiveDef { get; set; }
    public CardPosition Position { get; set; }
    public bool IsRevealed { get; set; } = true;
    public bool HasAttackedThisTurn { get; set; }
    public bool HasChangedPositionThisTurn { get; set; }
    public bool CannotAttackNextTurn { get; set; }
    public bool ProtectedFromHeating { get; set; }
    public bool ProtectedFromAcid { get; set; }
    public string ArtworkPath { get; set; } = string.Empty;
    public string BorderTier { get; set; } = "I";
    public List<string> ActiveModifierLabels { get; set; } = new();
}

public sealed class ActiveChallengeViewDto
{
    public Guid ChallengeInstanceId { get; set; }
    public Guid OwnerPlayerId { get; set; }
    public string QuestionId { get; set; } = string.Empty;
    public string CardName { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public List<string> ShuffledOptions { get; set; } = new();
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public bool IsAnswered { get; set; }
    public bool? WasCorrect { get; set; }
    public int? CorrectOptionIndex { get; set; }
    public string? Explanation { get; set; }
}

public sealed class ActionRequestDto
{
    public Guid ActionId { get; set; }
    public Guid MatchId { get; set; }
    public MatchActionType ActionType { get; set; }
    public Guid? PrimaryCardInstanceId { get; set; }
    public Guid? TargetCardInstanceId { get; set; }
    public int? TargetSlotIndex { get; set; }
    public CardPosition? DesiredPosition { get; set; }
    public string? TargetCompoundCardId { get; set; }
    public List<Guid>? IngredientInstanceIds { get; set; }
    public Guid? BalanceInstanceId { get; set; }
    public int? SelectedAnswerIndex { get; set; }
}

public sealed class ActionExecutionResultDto
{
    public bool Succeeded { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public MatchViewDto? UpdatedView { get; set; }
}

public sealed class MatchHistorySummaryDto
{
    public Guid MatchId { get; set; }
    public MatchMode Mode { get; set; }
    public string? RoomCode { get; set; }
    public string PlayerAName { get; set; } = string.Empty;
    public string PlayerBName { get; set; } = string.Empty;
    public Guid? WinnerPlayerId { get; set; }
    public string WinnerName { get; set; } = string.Empty;
    public MatchEndReason EndReason { get; set; }
    public int FinalLpA { get; set; }
    public int FinalLpB { get; set; }
    public int TotalTurns { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset EndedAtUtc { get; set; }
}

public sealed class MatchHistoryDetailDto
{
    public MatchHistorySummaryDto Summary { get; set; } = new();
    public List<ActionLogEntryDto> ActionLogs { get; set; } = new();
}

public sealed class LeaderboardEntryDto
{
    public int RankPosition { get; set; }
    public Guid PlayerId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = string.Empty;
    public string RankTier { get; set; } = string.Empty;
    public int Rating { get; set; }
    public int Wins { get; set; }
    public int TotalMatches { get; set; }
}
