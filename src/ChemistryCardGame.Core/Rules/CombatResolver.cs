using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Rules;

public sealed record CombatResolutionResult(
    int DamageToDefender,
    int DamageToAttacker,
    bool IsDirectAttack,
    bool DefenderDestroyed,
    bool AttackerDestroyed);

/// <summary>
/// Algorithm 2 (TV1): Validates attack legality, evaluates contextual modifiers (Fe, CaCO3, HCl, Na),
/// resolves ATK-vs-ATK, ATK-vs-DEF, or direct attacks, and updates LP + Graveyard.
/// </summary>
public sealed class CombatResolver
{
    public CombatResolutionResult Resolve(
        MatchSession session,
        PlayerMatchState attackerOwner,
        PlayerMatchState defenderOwner,
        Guid attackerInstanceId,
        Guid? targetInstanceId,
        RuleConfig rules,
        BalanceConfig balance,
        DateTimeOffset nowUtc)
    {
        var attacker = attackerOwner.FindOnBoard(attackerInstanceId)
            ?? throw new MatchRuleViolationException("Lá tấn công không nằm trên sân của bạn.");

        if (attacker.Position != CardPosition.Attack)
            throw new MatchRuleViolationException("Chỉ lá đang ở thế Công mới được tấn công.");
        if (attacker.HasAttackedThisTurn)
            throw new MatchRuleViolationException($"{attacker.Definition.Name} đã tấn công trong lượt này.");
        if (attacker.CannotAttackTurnsRemaining > 0)
            throw new MatchRuleViolationException($"{attacker.Definition.Name} đang bị khóa tấn công bởi hiệu ứng Kết tủa.");

        var defenderMonsters = defenderOwner.Board.GetActiveMonsters();

        // Direct Attack
        if (targetInstanceId is null)
        {
            bool onlyWater = defenderMonsters.Count > 0 && defenderMonsters.All(m => m.Definition.CardId == "CARD-026");
            bool natriBypass = rules.AllowNatriBypassWater && attacker.Definition.CardId == "CARD-004" && onlyWater;

            if (defenderMonsters.Count > 0 && !natriBypass)
                throw new MatchRuleViolationException("Đối thủ vẫn còn lá Nguyên tố/Hợp chất trên sân, phải chọn mục tiêu để tấn công.");

            int directDamage = ComputeEffectiveAtk(attacker, attackerOwner, target: null, balance);
            if (attacker.Definition.CardId == "CARD-004") // Natri direct bonus
                directDamage += balance.CardModifiers.NatriDirectBonusLp;

            defenderOwner.LifePoints.ApplyDamage(directDamage);
            attacker.MarkAttacked();
            session.CheckLifePointVictory(nowUtc);

            return new CombatResolutionResult(directDamage, 0, IsDirectAttack: true, DefenderDestroyed: false, AttackerDestroyed: false);
        }

        // Targeted Attack
        var target = defenderOwner.FindOnBoard(targetInstanceId.Value)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá mục tiêu trên sân đối thủ.");

        if (attacker.Definition.CardId == "CARD-004" && target.Definition.CardId == "CARD-026")
            throw new MatchRuleViolationException("Natri (Na) không được chọn Nước (H₂O) làm mục tiêu tấn công.");

        int atkScore = ComputeEffectiveAtk(attacker, attackerOwner, target, balance);
        int dmgToDefender = 0;
        int dmgToAttacker = 0;
        bool defDestroyed = false;
        bool atkDestroyed = false;

        if (target.Position == CardPosition.Attack)
        {
            int targetAtk = ComputeEffectiveAtk(target, defenderOwner, attacker, balance);
            if (atkScore > targetAtk)
            {
                dmgToDefender = atkScore - targetAtk;
                defenderOwner.LifePoints.ApplyDamage(dmgToDefender);
                DestroyToGraveyard(defenderOwner, target);
                defDestroyed = true;
            }
            else if (atkScore < targetAtk)
            {
                dmgToAttacker = targetAtk - atkScore;
                attackerOwner.LifePoints.ApplyDamage(dmgToAttacker);
                DestroyToGraveyard(attackerOwner, attacker);
                atkDestroyed = true;
            }
            else
            {
                DestroyToGraveyard(defenderOwner, target);
                DestroyToGraveyard(attackerOwner, attacker);
                defDestroyed = true;
                atkDestroyed = true;
            }
        }
        else
        {
            int targetDef = ComputeEffectiveDef(target, defenderOwner, balance);
            if (atkScore > targetDef)
            {
                DestroyToGraveyard(defenderOwner, target);
                defDestroyed = true;
            }
            else if (atkScore < targetDef)
            {
                dmgToAttacker = targetDef - atkScore;
                attackerOwner.LifePoints.ApplyDamage(dmgToAttacker);
            }
        }

        attacker.MarkAttacked();
        session.CheckLifePointVictory(nowUtc);

        return new CombatResolutionResult(dmgToDefender, dmgToAttacker, IsDirectAttack: false, defDestroyed, atkDestroyed);
    }

    public static int ComputeEffectiveAtk(CardInstance card, PlayerMatchState owner, CardInstance? target, BalanceConfig balance)
    {
        int bonus = 0;
        // HCl (CARD-031) gets +200 ATK when attacking Mg, Al, Zn or Fe
        if (card.Definition.CardId == "CARD-031" && target is not null &&
            target.Definition.Symbol is "Mg" or "Al" or "Zn" or "Fe")
        {
            bonus += balance.CardModifiers.HclVsMetalAtkBuff;
        }
        return card.GetEffectiveAtk(bonus);
    }

    public static int ComputeEffectiveDef(CardInstance card, PlayerMatchState owner, BalanceConfig balance)
    {
        int bonus = 0;
        // Fe (CARD-009): +200 DEF if Oxi (CARD-002) and H2O (CARD-026) are on owner's board
        if (card.Definition.CardId == "CARD-009")
        {
            var monsters = owner.Board.GetActiveMonsters();
            bool hasO = monsters.Any(m => m.Definition.CardId == "CARD-002");
            bool hasWater = monsters.Any(m => m.Definition.CardId == "CARD-026");
            if (hasO && hasWater)
                bonus += balance.CardModifiers.SatRustDefBuff;
        }
        // CaCO3 (CARD-033): +200 DEF when in Defense position
        if (card.Definition.CardId == "CARD-033" && card.Position == CardPosition.Defense)
        {
            bonus += balance.CardModifiers.Caco3DefenseBuff;
        }
        return card.GetEffectiveDef(bonus);
    }

    private static void DestroyToGraveyard(PlayerMatchState owner, CardInstance card)
    {
        owner.Board.RemoveMonster(card.InstanceId);
        owner.SendToGraveyard(card);
    }
}
