using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Patterns;

/// <summary>
/// State Pattern: governs legal actions per TurnPhase with explicit Guards blocking invalid transitions.
/// </summary>
public interface IMatchTurnPhaseState
{
    TurnPhase Phase { get; }
    void EnsureActionAllowed(MatchActionType actionType);
}

public sealed class DrawPhaseState : IMatchTurnPhaseState
{
    public TurnPhase Phase => TurnPhase.Draw;

    public void EnsureActionAllowed(MatchActionType actionType)
    {
        if (actionType != MatchActionType.Forfeit)
            throw new MatchRuleViolationException("Đang ở pha Rút bài, chưa thể thực hiện thao tác này.");
    }
}

public sealed class ActionPhaseState : IMatchTurnPhaseState
{
    public TurnPhase Phase => TurnPhase.Action;

    public void EnsureActionAllowed(MatchActionType actionType)
    {
        switch (actionType)
        {
            case MatchActionType.PlaceElement:
            case MatchActionType.ChangePosition:
            case MatchActionType.SynthesizeCompound:
            case MatchActionType.ActivateSpell:
            case MatchActionType.SetTrap:
            case MatchActionType.ActivateChallenge:
            case MatchActionType.AnswerChallenge:
            case MatchActionType.UseNaohNeutralize:
            case MatchActionType.ActivateBoardEffect:
            case MatchActionType.AdvanceToBattle:
            case MatchActionType.EndTurn:
            case MatchActionType.Forfeit:
                return;
            case MatchActionType.Attack:
                throw new MatchRuleViolationException("Hãy chuyển sang pha Chiến đấu trước khi tấn công.");
            default:
                throw new MatchRuleViolationException($"Hành động {actionType} không hợp lệ ở pha Hành động.");
        }
    }
}

public sealed class BattlePhaseState : IMatchTurnPhaseState
{
    public TurnPhase Phase => TurnPhase.Battle;

    public void EnsureActionAllowed(MatchActionType actionType)
    {
        switch (actionType)
        {
            case MatchActionType.Attack:
            case MatchActionType.EndTurn:
            case MatchActionType.Forfeit:
                return;
            default:
                throw new MatchRuleViolationException("Trong pha Chiến đấu chỉ được Tấn công hoặc Kết thúc lượt (không thể đặt bài/đổi thế/tổng hợp).");
        }
    }
}

public sealed class EndedPhaseState : IMatchTurnPhaseState
{
    public TurnPhase Phase => TurnPhase.Ended;

    public void EnsureActionAllowed(MatchActionType actionType)
    {
        throw new MatchRuleViolationException("Trận đấu đã kết thúc.");
    }
}

public sealed class TurnManager
{
    private readonly Dictionary<TurnPhase, IMatchTurnPhaseState> _states = new()
    {
        [TurnPhase.Draw] = new DrawPhaseState(),
        [TurnPhase.Action] = new ActionPhaseState(),
        [TurnPhase.Battle] = new BattlePhaseState(),
        [TurnPhase.Ended] = new EndedPhaseState()
    };

    public IMatchTurnPhaseState GetState(TurnPhase phase) => _states[phase];

    public void GuardAction(MatchSession session, Guid actorPlayerId, MatchActionType actionType)
    {
        if (actionType == MatchActionType.Forfeit)
        {
            _states[session.CurrentPhase].EnsureActionAllowed(actionType);
            return;
        }

        session.EnsureActivePlayerTurn(actorPlayerId);
        if (actionType != MatchActionType.AnswerChallenge)
            session.EnsureNoPendingChallenge();

        _states[session.CurrentPhase].EnsureActionAllowed(actionType);
    }

    public void TransitionToBattle(MatchSession session)
    {
        if (session.CurrentPhase != TurnPhase.Action)
            throw new MatchRuleViolationException("Chỉ có thể chuyển sang pha Chiến đấu từ pha Hành động.");
        session.SetPhase(TurnPhase.Battle);
    }
}
