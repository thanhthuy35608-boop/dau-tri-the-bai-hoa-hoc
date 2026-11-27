using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Match;

/// <summary>
/// Aggregate root of an active or completed chemistry card match.
/// Guards turn ownership, phase transitions, action idempotency, and victory conditions.
/// </summary>
public sealed class MatchSession
{
    private readonly HashSet<Guid> _processedActionIds = new();
    private readonly List<ActionLogEntryDto> _actionLogs = new();

    public Guid MatchId { get; }
    public Guid? RoomId { get; }
    public string? RoomCode { get; }
    public MatchMode Mode { get; }
    public MatchStatus Status { get; private set; }
    public MatchEndReason? EndReason { get; private set; }
    public Guid? WinnerPlayerId { get; private set; }

    public DateTimeOffset StartedAtUtc { get; }
    public DateTimeOffset MatchDeadlineUtc { get; }
    public DateTimeOffset TurnDeadlineUtc { get; private set; }

    public Guid FirstPlayerId { get; }
    public Guid ActivePlayerId { get; private set; }
    public TurnPhase CurrentPhase { get; private set; }
    public int TurnNumber { get; private set; }
    public long Version { get; private set; }

    public PlayerMatchState PlayerA { get; }
    public PlayerMatchState PlayerB { get; }
    public ActiveChallengeState? ActiveChallenge { get; private set; }

    public IReadOnlyCollection<Guid> ProcessedActionIds => _processedActionIds;
    public IReadOnlyList<ActionLogEntryDto> ActionLogs => _actionLogs.AsReadOnly();

    public MatchSession(
        Guid matchId,
        Guid? roomId,
        string? roomCode,
        MatchMode mode,
        PlayerMatchState playerA,
        PlayerMatchState playerB,
        Guid firstPlayerId,
        DateTimeOffset startedAtUtc,
        RuleConfig rules)
    {
        MatchId = matchId;
        RoomId = roomId;
        RoomCode = roomCode;
        Mode = mode;
        PlayerA = playerA;
        PlayerB = playerB;
        FirstPlayerId = firstPlayerId;
        ActivePlayerId = firstPlayerId;
        StartedAtUtc = startedAtUtc;
        MatchDeadlineUtc = startedAtUtc.AddSeconds(rules.MatchTimeLimitSeconds);
        TurnDeadlineUtc = startedAtUtc.AddSeconds(rules.TurnTimeLimitSeconds);
        TurnNumber = 1;
        CurrentPhase = TurnPhase.Action;
        Status = MatchStatus.Playing;
        Version = 1;
    }

    public PlayerMatchState GetPlayer(Guid playerId)
    {
        if (PlayerA.PlayerId == playerId) return PlayerA;
        if (PlayerB.PlayerId == playerId) return PlayerB;
        throw new MatchRuleViolationException("Người chơi không thuộc ván đấu này.");
    }

    public PlayerMatchState GetOpponent(Guid playerId)
    {
        if (PlayerA.PlayerId == playerId) return PlayerB;
        if (PlayerB.PlayerId == playerId) return PlayerA;
        throw new MatchRuleViolationException("Người chơi không thuộc ván đấu này.");
    }

    public void EnsureActionAuthorized(Guid actorPlayerId, Guid actionId)
    {
        if (Status != MatchStatus.Playing)
            throw new MatchRuleViolationException("Trận đấu đã kết thúc.");
        if (actorPlayerId != PlayerA.PlayerId && actorPlayerId != PlayerB.PlayerId)
            throw new MatchRuleViolationException("Bạn không có quyền thao tác trong trận này.");
        if (!_processedActionIds.Add(actionId))
            throw new DuplicateActionException("Hành động này đã được xử lý trước đó.");
    }

    public void EnsureActivePlayerTurn(Guid actorPlayerId)
    {
        if (ActivePlayerId != actorPlayerId)
            throw new MatchRuleViolationException("Chưa đến lượt của bạn.");
    }

    public void EnsureNoPendingChallenge()
    {
        if (ActiveChallenge is not null && !ActiveChallenge.IsAnswered)
            throw new MatchRuleViolationException("Hãy hoàn thành câu hỏi Thử Thách trước khi thực hiện thao tác khác.");
    }

    public void SetPhase(TurnPhase phase)
    {
        if (Status != MatchStatus.Playing)
            throw new MatchRuleViolationException("Không thể chuyển pha khi trận đã kết thúc.");
        CurrentPhase = phase;
    }

    public void SetActiveChallenge(ActiveChallengeState? challenge) => ActiveChallenge = challenge;

    public void AdvanceTurn(DateTimeOffset nowUtc, RuleConfig rules)
    {
        if (Status != MatchStatus.Playing)
            return;

        PlayerA.TickBoardEffectsAtTurnEnd();
        PlayerB.TickBoardEffectsAtTurnEnd();

        ActivePlayerId = ActivePlayerId == PlayerA.PlayerId ? PlayerB.PlayerId : PlayerA.PlayerId;
        TurnNumber++;
        TurnDeadlineUtc = nowUtc.AddSeconds(rules.TurnTimeLimitSeconds);
        CurrentPhase = TurnPhase.Draw;

        PlayerA.ResetForNewTurn(ActivePlayerId == PlayerA.PlayerId);
        PlayerB.ResetForNewTurn(ActivePlayerId == PlayerB.PlayerId);

        // Draw 1 card at the start of every turn after Turn 1 (or Turn 1 if player 2)
        var activePlayer = GetPlayer(ActivePlayerId);
        var drawn = activePlayer.DrawTopCard();
        if (drawn is null)
        {
            CompleteByDeckOut(nowUtc);
            return;
        }

        CurrentPhase = TurnPhase.Action;
        AppendLog(ActivePlayerId, $"Bắt đầu lượt {TurnNumber} – rút 1 lá.", nowUtc);
    }

    public void CompleteByDeckOut(DateTimeOffset nowUtc)
    {
        Guid? winner = PlayerA.LifePoints.CurrentLp > PlayerB.LifePoints.CurrentLp
            ? PlayerA.PlayerId
            : PlayerB.LifePoints.CurrentLp > PlayerA.LifePoints.CurrentLp
                ? PlayerB.PlayerId
                : null;
        CompleteMatch(winner, MatchEndReason.DeckOut, nowUtc, "Hết bài Main Deck – phân định theo LP.");
    }

    public void CompleteByMatchTimeout(DateTimeOffset nowUtc)
    {
        Guid? winner = null;
        if (PlayerA.LifePoints.CurrentLp != PlayerB.LifePoints.CurrentLp)
        {
            winner = PlayerA.LifePoints.CurrentLp > PlayerB.LifePoints.CurrentLp ? PlayerA.PlayerId : PlayerB.PlayerId;
        }
        else
        {
            int atkA = PlayerA.Board.GetActiveMonsters().Sum(m => m.GetEffectiveAtk());
            int atkB = PlayerB.Board.GetActiveMonsters().Sum(m => m.GetEffectiveAtk());
            if (atkA != atkB)
                winner = atkA > atkB ? PlayerA.PlayerId : PlayerB.PlayerId;
        }

        CompleteMatch(winner, MatchEndReason.TimeLimitReached, nowUtc, "Hết thời gian 30 phút – phân định theo LP và tổng ATK.");
    }

    public bool CheckLifePointVictory(DateTimeOffset nowUtc)
    {
        if (Status != MatchStatus.Playing) return true;

        bool aDead = PlayerA.LifePoints.IsDepleted;
        bool bDead = PlayerB.LifePoints.IsDepleted;
        if (!aDead && !bDead) return false;

        Guid? winner = (aDead && bDead)
            ? null
            : bDead ? PlayerA.PlayerId : PlayerB.PlayerId;
        CompleteMatch(winner, MatchEndReason.LifePointsZero, nowUtc, "LP về 0 – kết thúc trận.");
        return true;
    }

    public void CompleteMatch(Guid? winnerPlayerId, MatchEndReason reason, DateTimeOffset nowUtc, string summary)
    {
        if (Status == MatchStatus.Completed) return;
        WinnerPlayerId = winnerPlayerId;
        EndReason = reason;
        Status = MatchStatus.Completed;
        CurrentPhase = TurnPhase.Ended;
        ActiveChallenge = null;
        AppendLog(winnerPlayerId ?? Guid.Empty, summary, nowUtc);
        IncrementVersion();
    }

    public void AppendLog(Guid actorPlayerId, string summary, DateTimeOffset nowUtc)
    {
        _actionLogs.Add(new ActionLogEntryDto
        {
            Sequence = _actionLogs.Count + 1,
            TurnNumber = TurnNumber,
            ActorPlayerId = actorPlayerId,
            ActionSummary = summary,
            TimestampUtc = nowUtc,
            LpAfterA = PlayerA.LifePoints.CurrentLp,
            LpAfterB = PlayerB.LifePoints.CurrentLp
        });
    }

    public void IncrementVersion() => Version++;

    public void RestoreMatchMetadata(
        MatchStatus status,
        MatchEndReason? endReason,
        Guid? winnerPlayerId,
        DateTimeOffset turnDeadlineUtc,
        Guid activePlayerId,
        TurnPhase currentPhase,
        int turnNumber,
        long version,
        IEnumerable<Guid> processedActionIds,
        ActiveChallengeState? activeChallenge,
        IEnumerable<ActionLogEntryDto> actionLogs)
    {
        Status = status;
        EndReason = endReason;
        WinnerPlayerId = winnerPlayerId;
        TurnDeadlineUtc = turnDeadlineUtc;
        ActivePlayerId = activePlayerId;
        CurrentPhase = currentPhase;
        TurnNumber = turnNumber;
        Version = version;
        _processedActionIds.Clear();
        foreach (var id in processedActionIds)
            _processedActionIds.Add(id);
        ActiveChallenge = activeChallenge;
        _actionLogs.Clear();
        _actionLogs.AddRange(actionLogs);
    }
}
