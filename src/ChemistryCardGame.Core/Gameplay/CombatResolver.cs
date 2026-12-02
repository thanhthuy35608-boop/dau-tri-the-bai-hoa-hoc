using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed record CombatOutcome(
    CardInstance Attacker,
    CardInstance? Defender,
    bool IsDirectAttack,
    int AttackerEffectiveAtk,
    int DefenderEffectiveStat,
    int DamageToAttackerLp,
    int DamageToDefenderLp,
    bool AttackerDestroyed,
    bool DefenderDestroyed,
    string SummaryVi);

/// <summary>
/// Thuật toán cốt lõi #2 (TV1): CombatResolver O(S + M).
/// Giải quyết chiến đấu ATK-vs-ATK, ATK-vs-DEF, Tấn công trực tiếp, ngoại lệ Natri gặp H₂O,
/// thưởng HCl vs kim loại trước H và kẹp biên LP thắng/thua ngay.
/// </summary>
public sealed class CombatResolver
{
    public CombatOutcome ResolveAttack(
        PlayerMatchState attackerOwner,
        PlayerMatchState defenderOwner,
        Guid attackerInstanceId,
        Guid? defenderInstanceId,
        int turnNumber,
        GameRulesConfig rules)
    {
        if (turnNumber == 1 && !rules.AllowFirstTurnAttack)
            throw new MatchRuleViolationException("Không được tấn công ở Lượt 1 (quy tắc cân bằng đi trước).");
        if (attackerOwner.AttacksUsedThisTurn >= rules.MaxAttacksPerTurn)
            throw new MatchRuleViolationException($"Mỗi lượt chỉ được tấn công tối đa {rules.MaxAttacksPerTurn} lần.");

        var attacker = attackerOwner.Board.FindMonster(attackerInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá tấn công trên sân của bạn.");

        if (!attacker.Definition.CanParticipateInCombat())
            throw new MatchRuleViolationException("Lá bài này không thể tấn công.");
        if (attacker.Position != BattlePosition.Attack)
            throw new MatchRuleViolationException($"Lá '{attacker.Definition.Name}' đang ở thế Thủ — cần đổi sang thế Công trước khi tấn công.");
        if (attacker.HasAttackedThisTurn)
            throw new MatchRuleViolationException($"Lá '{attacker.Definition.Name}' đã tấn công trong lượt này.");
        if (attacker.CannotAttackNextTurn)
            throw new MatchRuleViolationException($"Lá '{attacker.Definition.Name}' đang bị khóa tấn công do hiệu ứng Kết tủa.");

        var opponentMonsters = defenderOwner.Board.GetOccupiedMonsters();
        var isSodium = attacker.Definition.SourceCardId == 4; // Natri (Na)
        var opponentOnlyHasWater = opponentMonsters.Count > 0 && opponentMonsters.All(m => m.Definition.SourceCardId == 26);

        // Trường hợp 1: Tấn công trực tiếp
        if (!defenderInstanceId.HasValue)
        {
            if (opponentMonsters.Count > 0 && !(isSodium && opponentOnlyHasWater))
                throw new MatchRuleViolationException("Đối thủ vẫn còn lá Nguyên tố/Hợp chất trên sân — phải chọn mục tiêu tấn công.");

            var bonus = isSodium ? rules.SodiumDirectAttackBonusLp : 0;
            var totalDmg = attacker.GetEffectiveAtk() + bonus;
            var actualDmg = defenderOwner.LifePoints.ApplyDamage(totalDmg);
            attacker.HasAttackedThisTurn = true;
            attackerOwner.AttacksUsedThisTurn++;

            var note = bonus > 0 ? $" (gồm +{bonus} LP hiệu ứng Natri)" : "";
            return new CombatOutcome(
                attacker,
                null,
                IsDirectAttack: true,
                AttackerEffectiveAtk: attacker.GetEffectiveAtk(),
                DefenderEffectiveStat: 0,
                DamageToAttackerLp: 0,
                DamageToDefenderLp: actualDmg,
                AttackerDestroyed: false,
                DefenderDestroyed: false,
                SummaryVi: $"{attackerOwner.DisplayName} dùng {attacker.Definition.Name} tấn công trực tiếp, {defenderOwner.DisplayName} mất {actualDmg} LP{note}.");
        }

        // Trường hợp 2: Tấn công vào 1 lá mục tiêu của đối thủ
        var defender = defenderOwner.Board.FindMonster(defenderInstanceId.Value)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá mục tiêu trên sân đối thủ.");

        // Ngoại lệ Natri (STT 4): cấm chọn H₂O làm mục tiêu tấn công
        if (isSodium && defender.Definition.SourceCardId == 26)
            throw new MatchRuleViolationException("Hiệu ứng Natri (Na): không được chọn Nước (H₂O) của đối thủ làm mục tiêu tấn công.");

        // Nếu lá phòng thủ đang úp -> lật ngửa khi bị tấn công để đối chiếu chỉ số & hiển thị thông báo giao chiến
        var revealedNote = "";
        if (defender.IsFaceDown)
        {
            defender.IsFaceDown = false;
            revealedNote = $" (lật ngửa {defender.Definition.Name})";
        }

        // Tính thưởng chiến đấu ngữ cảnh (HCl STT 31 vs kim loại trước H: Mg, Al, Zn, Fe)
        var battleAtkBonus = 0;
        if (attacker.Definition.SourceCardId == 31 && defender.Definition is ElementCard targetEl && targetEl.IsValidDiluteAcidTarget)
            battleAtkBonus += rules.HclMetalAtkBonus;

        var atkStat = attacker.GetEffectiveAtk(battleAtkBonus);
        var damageToAttacker = 0;
        var damageToDefender = 0;
        var attackerDestroyed = false;
        var defenderDestroyed = false;
        int defenderStat;
        string summary;

        if (defender.Position == BattlePosition.Attack)
        {
            defenderStat = defender.GetEffectiveAtk();
            if (atkStat > defenderStat)
            {
                defenderDestroyed = true;
                damageToDefender = defenderOwner.LifePoints.ApplyDamage(atkStat - defenderStat);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) hạ gục {defender.Definition.Name} (ATK {defenderStat}), {defenderOwner.DisplayName} mất {damageToDefender} LP.";
            }
            else if (atkStat < defenderStat)
            {
                attackerDestroyed = true;
                damageToAttacker = attackerOwner.LifePoints.ApplyDamage(defenderStat - atkStat);
                attackerOwner.SendToGraveyard(attacker);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) bị {defender.Definition.Name} (ATK {defenderStat}) phản công, {attackerOwner.DisplayName} mất {damageToAttacker} LP.";
            }
            else
            {
                attackerDestroyed = true;
                defenderDestroyed = true;
                attackerOwner.SendToGraveyard(attacker);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} hòa chỉ số với {defender.Definition.Name} (ATK {atkStat}): cả hai vào Mộ, 0 sát thương LP.";
            }
        }
        else
        {
            // ATK vs DEF theo nguyên văn sheet Luật chơi nhanh
            var ctxDefBonus = defenderOwner.GetContextualDefBonus(defender, attackerOwner, rules);
            defenderStat = defender.GetEffectiveDef(ctxDefBonus);
            if (atkStat > defenderStat)
            {
                defenderDestroyed = true;
                damageToDefender = defenderOwner.LifePoints.ApplyDamage(atkStat - defenderStat);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) phá vỡ thế Thủ của {defender.Definition.Name}{revealedNote} (DEF {defenderStat}), {defenderOwner.DisplayName} mất {damageToDefender} LP.";
            }
            else if (atkStat < defenderStat)
            {
                damageToAttacker = attackerOwner.LifePoints.ApplyDamage(defenderStat - atkStat);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) không vượt được thế Thủ {defender.Definition.Name}{revealedNote} (DEF {defenderStat}), {attackerOwner.DisplayName} chịu {damageToAttacker} sát thương LP.";
            }
            else
            {
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) bằng DEF {defender.Definition.Name}{revealedNote} ({defenderStat}): không lá nào bị hủy, 0 sát thương LP.";
            }
        }

        if (!attackerDestroyed)
            attacker.HasAttackedThisTurn = true;
        attackerOwner.AttacksUsedThisTurn++;

        return new CombatOutcome(
            attacker,
            defender,
            IsDirectAttack: false,
            AttackerEffectiveAtk: atkStat,
            DefenderEffectiveStat: defenderStat,
            DamageToAttackerLp: damageToAttacker,
            DamageToDefenderLp: damageToDefender,
            AttackerDestroyed: attackerDestroyed,
            DefenderDestroyed: defenderDestroyed,
            SummaryVi: summary);
    }
}
