namespace ChemistryCardGame.Contracts;

public sealed record SynthesisFormulaDto(
    string Formula,
    IReadOnlyDictionary<string, int> ElementCounts,
    IReadOnlyList<string> RequiredElements,
    bool IsComplex,
    bool RequiresBalanceCard,
    bool RequiresHeating);

public sealed record CardDefinitionDto(
    string CardCode,
    int SourceCardId,
    DeckSection DeckSection,
    CardCategory Category,
    string CategoryLabelVi,
    string Name,
    string Formula,
    int BaseAtk,
    int BaseDef,
    int StandardQuantity,
    bool IsInStandardDeck,
    CardGraphicTier GraphicTier,
    string EffectText,
    string KnowledgeText,
    string Topic,
    string SafetyNote,
    string? LinkedQuestionCode,
    SynthesisFormulaDto? Synthesis,
    string ArtworkPath);

public sealed record DeckEntryDto(
    string CardCode,
    int SourceCardId,
    string Name,
    CardCategory Category,
    int Quantity);

public sealed record StandardDeckDto(
    string DeckId,
    string Name,
    bool IsLockedStandard,
    int MainDeckSize,
    int ExtraDeckSize,
    IReadOnlyDictionary<string, int> MainDeckBreakdown,
    IReadOnlyList<DeckEntryDto> MainDeckEntries,
    IReadOnlyList<DeckEntryDto> ExtraDeckEntries);

public sealed record KnowledgeTopicDto(
    string Id,
    string Topic,
    string CoreKnowledgeVi,
    string GameApplicationVi);

public sealed record AudioSettingsDto(
    bool BgmEnabled,
    bool SfxEnabled,
    double BgmVolume,
    double SfxVolume);

public sealed record PlayerProfileDto(
    Guid PlayerId,
    string Username,
    string DisplayName,
    string AvatarKey,
    int Rating,
    string RankTier,
    int MatchesPlayed,
    int Wins,
    int Losses,
    int Draws,
    int ChallengesCorrect,
    int ChallengesTotal,
    AudioSettingsDto AudioSettings);

public sealed record AuthResponseDto(
    string Token,
    DateTime ExpiresAtUtc,
    PlayerProfileDto Profile);

public sealed record LeaderboardEntryDto(
    int Position,
    Guid PlayerId,
    string DisplayName,
    string AvatarKey,
    int Rating,
    string RankTier,
    int MatchesPlayed,
    int Wins,
    int Losses,
    int Draws);

public sealed record RoomPlayerDto(
    Guid PlayerId,
    string DisplayName,
    string AvatarKey,
    int Rating,
    string RankTier,
    bool IsHost,
    bool IsReady,
    bool IsConnected);

public sealed record RoomSnapshotDto(
    Guid RoomId,
    string RoomCode,
    RoomStatus Status,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    Guid? MatchId,
    IReadOnlyList<RoomPlayerDto> Players);

public sealed record MatchmakingStatusDto(
    bool InQueue,
    int WaitSeconds,
    int CurrentSearchRange,
    Guid? MatchedRoomId,
    string? MatchedRoomCode,
    Guid? MatchedMatchId);

public sealed record CardInstanceViewDto(
    Guid InstanceId,
    string CardCode,
    int SourceCardId,
    string Name,
    string Formula,
    CardCategory Category,
    CardGraphicTier GraphicTier,
    int BaseAtk,
    int BaseDef,
    int EffectiveAtk,
    int EffectiveDef,
    BattlePosition Position,
    bool IsFaceDown,
    bool HasAttackedThisTurn,
    bool HasChangedPositionThisTurn,
    bool CannotAttackNextTurn,
    bool IsProtectedFromHeat,
    bool IsProtectedFromAcid,
    bool IsProtectedFromCorrosion,
    string ArtworkPath,
    IReadOnlyList<string> ActiveModifiers);

public sealed record FieldSlotViewDto(
    int SlotIndex,
    CardInstanceViewDto? Card);

/// <summary>
/// Câu hỏi Thử Thách gửi cho client (đáp án A/B/C/D đã xáo; tuyệt đối KHÔNG chứa CorrectOption).
/// </summary>
public sealed record ChallengePromptDto(
    Guid ChallengeInstanceId,
    string QuestionCode,
    string CardTitle,
    string Prompt,
    IReadOnlyList<ChallengeOptionViewDto> ShuffledOptions,
    DateTime ExpiresAtUtc,
    int RemainingSeconds,
    int RewardLp);

public sealed record ChallengeOptionViewDto(
    string DisplayKey,
    string Text);

public sealed record ChallengeOutcomeDto(
    string QuestionCode,
    string SelectedDisplayKey,
    bool IsCorrect,
    bool TimedOut,
    int RewardedLp,
    string CorrectDisplayKey,
    string CorrectText,
    string Explanation);

public sealed record SynthesisCandidateDto(
    string RecipeCardCode,
    string Name,
    string Formula,
    int BaseAtk,
    int BaseDef,
    int RemainingCopies,
    bool IsComplex,
    bool RequiresBalanceCard,
    bool RequiresHeating,
    bool CanSynthesizeNow,
    string? UnavailableReason,
    IReadOnlyList<string> RequiredElements,
    string ArtworkPath);

public sealed record PlayerMatchViewDto(
    Guid PlayerId,
    string DisplayName,
    string AvatarKey,
    string RankTier,
    int Rating,
    bool IsAi,
    bool IsConnected,
    int LifePoints,
    int MaxLifePoints,
    int MainDeckCount,
    int ExtraDeckCount,
    int HandCount,
    int ChallengesUsedThisMatch,
    int ChallengesUsedThisTurn,
    int MaxChallengesPerMatch,
    int ChallengesRemaining,
    int AttacksUsedThisTurn,
    bool ElementPlayedThisTurn,
    bool SpellOrTrapPlayedThisTurn,
    bool HeatingActiveThisTurn,
    bool NeutralizeProtectionThisTurn,
    IReadOnlyList<CardInstanceViewDto> Hand,
    CardInstanceViewDto? DedicatedChallengeCard,
    IReadOnlyList<FieldSlotViewDto> MonsterSlots,
    IReadOnlyList<FieldSlotViewDto> SpellTrapSlots,
    IReadOnlyList<CardInstanceViewDto> Graveyard,
    IReadOnlyList<CardInstanceViewDto> ExtraDeck);

public sealed record CombatClashCardDto(
    Guid? InstanceId,
    string CardCode,
    string Name,
    string Formula,
    CardCategory Category,
    int EffectiveStat,
    string StatLabel,
    string ArtworkPath,
    bool IsPlayerAvatar);

public sealed record CombatClashDto(
    long EventId,
    int TurnNumber,
    Guid AttackerPlayerId,
    string AttackerPlayerName,
    Guid DefenderPlayerId,
    string DefenderPlayerName,
    bool IsDirectAttack,
    CombatClashCardDto AttackerCard,
    CombatClashCardDto DefenderCard,
    int DamageToDefenderLp,
    int DamageToAttackerLp,
    int DefenderRemainingLp,
    int AttackerRemainingLp,
    bool AttackerDestroyed,
    bool DefenderDestroyed,
    string HeadlineVi,
    string SummaryVi,
    DateTime OccurredAtUtc);

public sealed record ActionLogEntryDto(
    int SequenceNumber,
    int TurnNumber,
    Guid ActorPlayerId,
    string ActorName,
    string ActionType,
    string SummaryVi,
    DateTime TimestampUtc);

public sealed record MatchSnapshotDto(
    Guid MatchId,
    Guid? RoomId,
    long Version,
    MatchMode Mode,
    MatchStatus Status,
    int TurnNumber,
    TurnPhase CurrentPhase,
    Guid ActivePlayerId,
    Guid FirstPlayerId,
    int MatchRemainingSeconds,
    int TurnRemainingSeconds,
    bool CanPauseClock,
    Guid? WinnerPlayerId,
    MatchEndReason EndReason,
    string? EndReasonVi,
    PlayerMatchViewDto Viewer,
    PlayerMatchViewDto Opponent,
    ChallengePromptDto? ActiveChallenge,
    ChallengeOutcomeDto? LastChallengeOutcome,
    CombatClashDto? LastCombatClash,
    bool AiAttackPending,
    int AiAttackDelaySeconds,
    IReadOnlyList<SynthesisCandidateDto> AvailableSyntheses,
    IReadOnlyList<ActionLogEntryDto> RecentLogs);

public sealed record CommandRequestDto
{
    public Guid ActionId { get; init; } = Guid.NewGuid();
    public GameCommandType CommandType { get; init; }
    public Guid? CardInstanceId { get; init; }
    public Guid? TargetCardInstanceId { get; init; }
    public string? RecipeCardCode { get; init; }
    public IReadOnlyList<Guid>? MaterialInstanceIds { get; init; }
    public Guid? BalanceCardInstanceId { get; init; }
    public BattlePosition PreferredPosition { get; init; } = BattlePosition.Attack;
    public int? FieldSlotIndex { get; init; }
    public string? SelectedOptionKey { get; init; }
}

public sealed record MatchHistoryEntryDto(
    Guid MatchId,
    MatchMode Mode,
    Guid Player1Id,
    string Player1Name,
    Guid Player2Id,
    string Player2Name,
    Guid? WinnerPlayerId,
    string? WinnerName,
    MatchEndReason EndReason,
    int FinalLpP1,
    int FinalLpP2,
    int TotalTurns,
    DateTime StartedAtUtc,
    DateTime EndedAtUtc);

public sealed record SavedMatchSummaryDto(
    Guid SaveId,
    string SaveName,
    string SchemaVersion,
    MatchMode Mode,
    int TurnNumber,
    int ViewerLp,
    int OpponentLp,
    DateTime SavedAtUtc);
