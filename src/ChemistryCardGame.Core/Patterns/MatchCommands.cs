using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Rules;

namespace ChemistryCardGame.Core.Patterns;

public sealed record CommandExecutionContext(
    MatchSession Session,
    Guid ActorPlayerId,
    ActionRequestDto Request,
    DeckCatalog Catalog,
    SynthesisResolver SynthesisResolver,
    CombatResolver CombatResolver,
    EffectResolver EffectResolver,
    QuestionResolver QuestionResolver,
    TurnManager TurnManager,
    IMatchEventPublisher EventPublisher,
    IRandomProvider Random,
    DateTimeOffset NowUtc);

/// <summary>
/// Command Pattern bridging TV2 (API/SignalR/AI) and TV1 (RuleEngine/MatchSession).
/// Encapsulates player intents for server validation, execution, and audit logging.
/// </summary>
public interface IMatchActionCommand
{
    MatchActionType ActionType { get; }
    string Execute(CommandExecutionContext ctx);
}

public sealed class PlaceElementCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.PlaceElement;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        if (player.ElementsPlacedThisTurn >= ctx.Catalog.Rules.MaxElementsPlacedPerTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được đặt tối đa 1 lá Nguyên tố/đơn chất lên sân.");

        var instId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá Nguyên tố từ tay bài.");
        var card = player.FindInHand(instId)
            ?? throw new MatchRuleViolationException("Lá bài phải nằm trên tay bạn.");

        if (!card.Definition.CanBePlacedOnMonsterZone())
            throw new MatchRuleViolationException("Chỉ lá Nguyên tố/đơn chất mới có thể đặt trực tiếp vào ô sân.");

        var pos = ctx.Request.DesiredPosition ?? CardPosition.Attack;
        if (pos != CardPosition.Attack && pos != CardPosition.Defense)
            throw new MatchRuleViolationException("Thế đặt bài hợp lệ là Công hoặc Thủ.");

        int slot = player.Board.PlaceMonster(card, ctx.Request.TargetSlotIndex);
        player.RemoveFromHand(card);
        card.MoveTo(CardZone.MonsterField, pos, isRevealed: true);
        player.RecordElementPlaced();

        ctx.EventPublisher.Publish(new CardPlacedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, card.InstanceId, card.Definition.CardId, CardZone.MonsterField, slot));

        return $"Đặt {card.Definition.Name} ({card.Definition.Symbol}) ở thế {(pos == CardPosition.Attack ? "Công" : "Thủ")} tại ô #{slot + 1}.";
    }
}

public sealed class ChangePositionCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.ChangePosition;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        var instId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá bài trên sân để đổi thế.");
        var card = player.FindOnBoard(instId)
            ?? throw new MatchRuleViolationException("Lá bài không nằm trên sân của bạn.");

        var desired = ctx.Request.DesiredPosition
            ?? (card.Position == CardPosition.Attack ? CardPosition.Defense : CardPosition.Attack);
        card.ChangeBattlePosition(desired);
        return $"Đổi thế {card.Definition.Name} sang {(desired == CardPosition.Attack ? "Công" : "Thủ")}.";
    }
}

public sealed class SynthesizeCompoundCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.SynthesizeCompound;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        var opponent = ctx.Session.GetOpponent(ctx.ActorPlayerId);
        var targetId = ctx.Request.TargetCompoundCardId
            ?? throw new MatchRuleViolationException("Phải chọn công thức Hợp chất.");

        var res = ctx.SynthesisResolver.Resolve(
            player,
            targetId,
            ctx.Request.IngredientInstanceIds ?? new List<Guid>(),
            ctx.Request.BalanceInstanceId,
            ctx.Catalog.Rules);

        ctx.EventPublisher.Publish(new CompoundSynthesizedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, res.SummonedCompound.Definition.CardId, res.SummonedCompound.Definition.Name, res.UsedBalance));

        var effectLog = ctx.EffectResolver.TryExecuteCardEffect(
            ctx.Session, player, opponent, res.SummonedCompound, ctx.Request.TargetCardInstanceId, ctx.Catalog.Rules, ctx.Catalog.Balance, ctx.NowUtc);

        var trapLog = ctx.EffectResolver.CheckSummonTraps(player, opponent, res.SummonedCompound);
        if (trapLog is not null)
            ctx.EventPublisher.Publish(new EffectTriggeredEvent(ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, opponent.PlayerId, "Kết tủa", trapLog));

        var summary = $"Tổng hợp thành công {res.SummonedCompound.Definition.Name} ({res.SummonedCompound.Definition.Symbol}) tại ô #{res.SlotIndex + 1}.";
        if (!string.IsNullOrEmpty(effectLog)) summary += $" {effectLog}";
        if (!string.IsNullOrEmpty(trapLog)) summary += $" {trapLog}";
        return summary;
    }
}

public sealed class ActivateSpellCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.ActivateSpell;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        var opponent = ctx.Session.GetOpponent(ctx.ActorPlayerId);
        if (player.SpellsActivatedThisTurn >= ctx.Catalog.Rules.MaxSpellsOrTrapsPerTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được kích hoạt/đặt tối đa 1 lá Phép/Bẫy thường.");

        var instId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá Phép.");

        var card = player.FindInHand(instId) ?? player.FindInSpellTrap(instId)
            ?? throw new MatchRuleViolationException("Lá Phép phải nằm trên tay hoặc ô Phép/Bẫy của bạn.");

        if (card.Definition.Category != CardCategory.Spell)
            throw new MatchRuleViolationException("Thẻ được chọn không phải Bài Phép.");

        bool wasOnBoard = card.Zone == CardZone.SpellTrapField;
        if (!wasOnBoard && !player.Board.HasFreeSpellTrapSlot())
            throw new MatchRuleViolationException("Khu vực Phép/Bẫy đã đầy 2 ô.");

        var effectMsg = ctx.EffectResolver.TryExecuteCardEffect(
            ctx.Session, player, opponent, card, ctx.Request.TargetCardInstanceId, ctx.Catalog.Rules, ctx.Catalog.Balance, ctx.NowUtc)
            ?? $"Kích hoạt {card.Definition.Name}.";

        if (wasOnBoard)
            player.Board.RemoveSpellTrap(card.InstanceId);
        else
            player.RemoveFromHand(card);

        player.SendToGraveyard(card);
        player.RecordSpellOrTrapUsed();
        ctx.Session.CheckLifePointVictory(ctx.NowUtc);

        ctx.EventPublisher.Publish(new EffectTriggeredEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, card.Definition.Name, effectMsg));

        return effectMsg;
    }
}

public sealed class SetTrapCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.SetTrap;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        if (player.SpellsActivatedThisTurn >= ctx.Catalog.Rules.MaxSpellsOrTrapsPerTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được kích hoạt/đặt tối đa 1 lá Phép/Bẫy thường.");

        var instId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá Bẫy từ tay.");
        var card = player.FindInHand(instId)
            ?? throw new MatchRuleViolationException("Lá Bẫy phải nằm trên tay bạn.");

        if (card.Definition.Category != CardCategory.Trap && card.Definition.Category != CardCategory.Spell)
            throw new MatchRuleViolationException("Chỉ có thể đặt úp Bài Bẫy hoặc Bài Phép vào ô Phép/Bẫy.");

        int slot = player.Board.PlaceSpellTrap(card, ctx.Request.TargetSlotIndex);
        player.RemoveFromHand(card);
        card.MoveTo(CardZone.SpellTrapField, CardPosition.FaceDown, isRevealed: false);
        player.RecordSpellOrTrapUsed();

        ctx.EventPublisher.Publish(new CardPlacedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, card.InstanceId, card.Definition.CardId, CardZone.SpellTrapField, slot));

        return $"Đặt úp 1 lá tại ô Phép/Bẫy #{slot + 1}.";
    }
}

public sealed class ActivateBoardEffectCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.ActivateBoardEffect;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        var opponent = ctx.Session.GetOpponent(ctx.ActorPlayerId);
        var instId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá bài trên sân.");
        var card = player.FindOnBoard(instId)
            ?? throw new MatchRuleViolationException("Lá bài phải đang ở trên sân của bạn.");

        if (card.Definition.CardId is not ("CARD-002" or "CARD-013" or "CARD-032"))
            throw new MatchRuleViolationException($"Lá {card.Definition.Name} không có hiệu ứng kích hoạt chủ động trên sân.");

        var msg = ctx.EffectResolver.TryExecuteCardEffect(
            ctx.Session, player, opponent, card, ctx.Request.TargetCardInstanceId, ctx.Catalog.Rules, ctx.Catalog.Balance, ctx.NowUtc)
            ?? "Đã kích hoạt hiệu ứng.";

        ctx.EventPublisher.Publish(new EffectTriggeredEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, card.Definition.Name, msg));
        return msg;
    }
}

public sealed class ActivateChallengeCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.ActivateChallenge;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        var instId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá Thử Thách từ tay.");
        var card = player.FindInHand(instId)
            ?? throw new MatchRuleViolationException("Lá Thử Thách phải nằm trên tay bạn.");

        if (card.Definition is not ChallengeCard challengeDef)
            throw new MatchRuleViolationException("Thẻ được chọn không phải lá Thử Thách.");

        var question = ctx.Catalog.GetRequiredQuestion(challengeDef.QuestionId);
        var active = ctx.QuestionResolver.OpenChallenge(player, challengeDef, card.InstanceId, question, ctx.Random, ctx.Catalog.Rules, ctx.NowUtc);

        player.RemoveFromHand(card);
        player.SendToGraveyard(card);
        ctx.Session.SetActiveChallenge(active);

        ctx.EventPublisher.Publish(new ChallengeOpenedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, question.QuestionId));

        return $"Mở câu hỏi Thử Thách '{challengeDef.Name}' (20 giây).";
    }
}

public sealed class AnswerChallengeCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.AnswerChallenge;

    public string Execute(CommandExecutionContext ctx)
    {
        var player = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        int chosen = ctx.Request.SelectedAnswerIndex
            ?? throw new MatchRuleViolationException("Phải chọn 1 đáp án A/B/C/D.");

        var res = ctx.QuestionResolver.SubmitAnswer(ctx.Session, player, chosen, ctx.Catalog.Rules, ctx.NowUtc);
        ctx.EventPublisher.Publish(new ChallengeAnsweredEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, player.PlayerId, res.WasCorrect, res.RewardLp));

        return res.WasCorrect
            ? $"Trả lời đúng Thử Thách! Nhận +{res.RewardLp} LP."
            : "Trả lời sai hoặc hết giờ Thử Thách (không thưởng/trừ LP).";
    }
}

public sealed class AttackCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.Attack;

    public string Execute(CommandExecutionContext ctx)
    {
        var attackerOwner = ctx.Session.GetPlayer(ctx.ActorPlayerId);
        var defenderOwner = ctx.Session.GetOpponent(ctx.ActorPlayerId);
        var attackerId = ctx.Request.PrimaryCardInstanceId
            ?? throw new MatchRuleViolationException("Phải chọn lá tấn công.");

        var res = ctx.CombatResolver.Resolve(
            ctx.Session,
            attackerOwner,
            defenderOwner,
            attackerId,
            ctx.Request.TargetCardInstanceId,
            ctx.Catalog.Rules,
            ctx.Catalog.Balance,
            ctx.NowUtc);

        ctx.EventPublisher.Publish(new CombatResolvedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, attackerOwner.PlayerId, attackerId,
            ctx.Request.TargetCardInstanceId, res.DamageToDefender, res.DamageToAttacker, res.IsDirectAttack));

        if (res.IsDirectAttack)
            return $"Tấn công trực tiếp gây {res.DamageToDefender} sát thương LP!";
        return $"Chiến đấu kết thúc: đối thủ -{res.DamageToDefender} LP, bạn -{res.DamageToAttacker} LP.";
    }
}

public sealed class AdvanceToBattleCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.AdvanceToBattle;

    public string Execute(CommandExecutionContext ctx)
    {
        ctx.TurnManager.TransitionToBattle(ctx.Session);
        ctx.EventPublisher.Publish(new TurnChangedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, ctx.Session.TurnNumber, ctx.Session.ActivePlayerId, ctx.Session.CurrentPhase));
        return "Chuyển sang pha Chiến đấu.";
    }
}

public sealed class EndTurnCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.EndTurn;

    public string Execute(CommandExecutionContext ctx)
    {
        ctx.Session.AdvanceTurn(ctx.NowUtc, ctx.Catalog.Rules);
        ctx.EventPublisher.Publish(new TurnChangedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, ctx.Session.TurnNumber, ctx.Session.ActivePlayerId, ctx.Session.CurrentPhase));
        if (ctx.Session.Status == MatchStatus.Completed)
        {
            ctx.EventPublisher.Publish(new MatchEndedEvent(
                ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, ctx.Session.WinnerPlayerId, ctx.Session.EndReason!.Value));
        }
        return $"Kết thúc lượt, chuyển lượt cho đối thủ (Lượt {ctx.Session.TurnNumber}).";
    }
}

public sealed class ForfeitCommand : IMatchActionCommand
{
    public MatchActionType ActionType => MatchActionType.Forfeit;

    public string Execute(CommandExecutionContext ctx)
    {
        var opponent = ctx.Session.GetOpponent(ctx.ActorPlayerId);
        ctx.Session.CompleteMatch(opponent.PlayerId, MatchEndReason.Forfeit, ctx.NowUtc, "Người chơi đầu hàng.");
        ctx.EventPublisher.Publish(new MatchEndedEvent(
            ctx.Session.MatchId, ctx.Session.Version, ctx.NowUtc, opponent.PlayerId, MatchEndReason.Forfeit));
        return "Bạn đã đầu hàng.";
    }
}
