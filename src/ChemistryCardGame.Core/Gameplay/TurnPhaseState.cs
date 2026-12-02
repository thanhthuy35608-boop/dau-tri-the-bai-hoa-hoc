using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

/// <summary>
/// GoF State Pattern (TV1): quản lý vòng đời pha lượt và Guard chống thao tác sai pha.
/// Draw → Action ↔ ChallengePending → Battle → End / Finished.
/// </summary>
public interface ITurnPhaseState
{
    TurnPhase Phase { get; }
    bool Allows(GameCommandType commandType);
    void EnsureAllowed(GameCommandType commandType);
}

public abstract class TurnPhaseStateBase : ITurnPhaseState
{
    public abstract TurnPhase Phase { get; }
    public abstract bool Allows(GameCommandType commandType);

    public void EnsureAllowed(GameCommandType commandType)
    {
        if (!Allows(commandType))
            throw new MatchRuleViolationException($"Không thể thực hiện hành động '{commandType}' trong pha '{Phase}'.");
    }
}

public sealed class DrawPhaseState : TurnPhaseStateBase
{
    public override TurnPhase Phase => TurnPhase.Draw;
    public override bool Allows(GameCommandType commandType) => commandType == GameCommandType.Surrender;
}

public sealed class ActionPhaseState : TurnPhaseStateBase
{
    public override TurnPhase Phase => TurnPhase.Action;

    public override bool Allows(GameCommandType commandType) => commandType is
        GameCommandType.PlayElement or
        GameCommandType.ActivateSpell or
        GameCommandType.SetTrap or
        GameCommandType.ChangePosition or
        GameCommandType.SynthesizeCompound or
        GameCommandType.ActivateChallenge or
        GameCommandType.ActivateCardEffect or
        GameCommandType.EnterBattlePhase or
        GameCommandType.Attack or
        GameCommandType.EndTurn or
        GameCommandType.Surrender;
}

public sealed class ChallengePendingState : TurnPhaseStateBase
{
    public override TurnPhase Phase => TurnPhase.ChallengePending;

    public override bool Allows(GameCommandType commandType) => commandType is
        GameCommandType.AnswerChallenge or
        GameCommandType.Surrender;
}

public sealed class BattlePhaseState : TurnPhaseStateBase
{
    public override TurnPhase Phase => TurnPhase.Battle;

    public override bool Allows(GameCommandType commandType) => commandType is
        GameCommandType.Attack or
        GameCommandType.EndTurn or
        GameCommandType.Surrender;
}

public sealed class FinishedPhaseState : TurnPhaseStateBase
{
    public override TurnPhase Phase => TurnPhase.Finished;
    public override bool Allows(GameCommandType commandType) => false;
}

public static class TurnPhaseStateFactory
{
    private static readonly DrawPhaseState Draw = new();
    private static readonly ActionPhaseState Action = new();
    private static readonly ChallengePendingState Challenge = new();
    private static readonly BattlePhaseState Battle = new();
    private static readonly FinishedPhaseState Finished = new();

    public static ITurnPhaseState Get(TurnPhase phase) => phase switch
    {
        TurnPhase.Draw => Draw,
        TurnPhase.Action => Action,
        TurnPhase.ChallengePending => Challenge,
        TurnPhase.Battle => Battle,
        TurnPhase.Finished => Finished,
        _ => Action
    };
}

public sealed class TurnManager
{
    public int TurnNumber { get; private set; }
    public Guid ActivePlayerId { get; private set; }
    public Guid FirstPlayerId { get; }
    public ITurnPhaseState CurrentState { get; private set; }
    public DateTime MatchStartedAtUtc { get; }
    public DateTime TurnStartedAtUtc { get; private set; }
    public TimeSpan TotalPausedDuration { get; private set; }
    public DateTime? PausedAtUtc { get; private set; }

    public TurnManager(Guid firstPlayerId, DateTime startedAtUtc)
    {
        FirstPlayerId = firstPlayerId;
        ActivePlayerId = firstPlayerId;
        TurnNumber = 1;
        CurrentState = TurnPhaseStateFactory.Get(TurnPhase.Action);
        MatchStartedAtUtc = startedAtUtc;
        TurnStartedAtUtc = startedAtUtc;
    }

    public void TransitionTo(TurnPhase nextPhase)
    {
        CurrentState = TurnPhaseStateFactory.Get(nextPhase);
    }

    public void AdvanceTurn(Guid nextPlayerId, DateTime utcNow)
    {
        TurnNumber++;
        ActivePlayerId = nextPlayerId;
        TurnStartedAtUtc = utcNow;
        CurrentState = TurnPhaseStateFactory.Get(TurnPhase.Action);
    }

    public void PauseClock(DateTime utcNow)
    {
        PausedAtUtc ??= utcNow;
    }

    public void ResumeClock(DateTime utcNow)
    {
        if (PausedAtUtc is null) return;
        var pausedDelta = utcNow - PausedAtUtc.Value;
        if (pausedDelta > TimeSpan.Zero)
        {
            TotalPausedDuration += pausedDelta;
            TurnStartedAtUtc = TurnStartedAtUtc.Add(pausedDelta);
        }
        PausedAtUtc = null;
    }

    public int GetMatchRemainingSeconds(DateTime utcNow, GameRulesConfig rules)
    {
        var effectiveNow = PausedAtUtc ?? utcNow;
        var elapsed = (effectiveNow - MatchStartedAtUtc) - TotalPausedDuration;
        var remaining = rules.MaxMatchDurationSeconds - (int)Math.Floor(elapsed.TotalSeconds);
        return Math.Max(0, remaining);
    }

    public int GetTurnRemainingSeconds(DateTime utcNow, GameRulesConfig rules)
    {
        var effectiveNow = PausedAtUtc ?? utcNow;
        var elapsed = effectiveNow - TurnStartedAtUtc;
        var remaining = rules.TurnTimeLimitSeconds - (int)Math.Floor(elapsed.TotalSeconds);
        return Math.Max(0, remaining);
    }

    public void Restore(int turnNumber, Guid activePlayerId, TurnPhase phase, DateTime turnStartedAtUtc, TimeSpan totalPausedDuration)
    {
        TurnNumber = Math.Max(1, turnNumber);
        ActivePlayerId = activePlayerId;
        CurrentState = TurnPhaseStateFactory.Get(phase);
        TurnStartedAtUtc = turnStartedAtUtc;
        TotalPausedDuration = totalPausedDuration;
        PausedAtUtc = null;
    }
}
