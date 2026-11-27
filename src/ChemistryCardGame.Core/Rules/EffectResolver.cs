using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Patterns;

namespace ChemistryCardGame.Core.Rules;

public sealed class EffectResolver
{
    private readonly IEffectFactory _effectFactory;

    public EffectResolver(IEffectFactory effectFactory)
    {
        _effectFactory = effectFactory;
    }

    public string? TryExecuteCardEffect(
        MatchSession session,
        PlayerMatchState actor,
        PlayerMatchState opponent,
        CardInstance sourceCard,
        Guid? targetCardInstanceId,
        RuleConfig rules,
        BalanceConfig balance,
        DateTimeOffset nowUtc)
    {
        var strategy = _effectFactory.Resolve(sourceCard.Definition.CardId);
        if (strategy is null)
            return null;

        var ctx = new EffectContext(session, actor, opponent, sourceCard, targetCardInstanceId, rules, balance, nowUtc);
        return strategy.Execute(ctx);
    }

    public string? CheckSummonTraps(PlayerMatchState summoner, PlayerMatchState opponent, CardInstance summonedCompound)
    {
        if (summonedCompound.Definition.CardId is not ("CARD-033" or "CARD-034"))
            return null;

        var precipitateTrap = opponent.Board.GetActiveSpellsOrTraps()
            .FirstOrDefault(s => s.Definition.CardId == "CARD-024"); // Kết tủa
        if (precipitateTrap is null)
            return null;

        opponent.Board.RemoveSpellTrap(precipitateTrap.InstanceId);
        opponent.SendToGraveyard(precipitateTrap);
        summonedCompound.ApplyCannotAttackForTurns(1);
        return $"Bẫy Kết tủa của đối thủ kích hoạt! {summonedCompound.Definition.Name} không thể tấn công ở lượt kế tiếp.";
    }
}
