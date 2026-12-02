using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class EffectExecutionContext
{
    public MatchSession Session { get; }
    public PlayerMatchState Actor { get; }
    public PlayerMatchState Opponent { get; }
    public CardInstance SourceCard { get; }
    public Guid? TargetCardInstanceId { get; }
    public GameRulesConfig Rules { get; }
    public DateTime UtcNow { get; }

    public EffectExecutionContext(
        MatchSession session,
        PlayerMatchState actor,
        PlayerMatchState opponent,
        CardInstance sourceCard,
        Guid? targetCardInstanceId,
        GameRulesConfig rules,
        DateTime utcNow)
    {
        Session = session;
        Actor = actor;
        Opponent = opponent;
        SourceCard = sourceCard;
        TargetCardInstanceId = targetCardInstanceId;
        Rules = rules;
        UtcNow = utcNow;
    }
}

public sealed record EffectExecutionResult(
    bool Succeeded,
    string SummaryVi,
    bool ConsumedByTrap = false);

/// <summary>
/// GoF Strategy Pattern (TV1 — mở rộng hiệu ứng theo OCP không cần sửa RuleEngine).
/// </summary>
public interface ICardEffectHandler
{
    string CardCode { get; }
    EffectExecutionResult Execute(EffectExecutionContext ctx);
}

public sealed class OxygenBoostEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-002";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.Actor.OxygenBoostDisabledThisTurn)
            throw new MatchRuleViolationException("Hiệu ứng tăng ATK của Oxi đang bị vô hiệu hóa trong lượt này do Khí cacbonic (CO₂).");
        if (ctx.SourceCard.Zone != CardZone.FieldMonster)
            throw new MatchRuleViolationException("Lá Oxi (O) phải đang ở trên sân để kích hoạt hiệu ứng.");
        if (ctx.SourceCard.UsedOncePerTurnEffect)
            throw new MatchRuleViolationException("Lá Oxi này đã dùng hiệu ứng trong lượt.");

        var target = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is ElementCard && m.Position == BattlePosition.Attack);

        if (target is null || target.Definition is not ElementCard || target.Position != BattlePosition.Attack)
            throw new MatchRuleViolationException("Cần chọn 1 lá Nguyên tố/đơn chất đang ở thế Công trên sân của bạn.");

        var added = target.AddModifier(new StatModifier("OXI_BOOST", $"+{ctx.Rules.OxygenAtkBonus} ATK (Oxi)", ctx.Rules.OxygenAtkBonus, 0, remainingTurns: 1, allowStacking: false));
        if (!added)
            throw new MatchRuleViolationException("Hiệu ứng Oxi không cộng dồn trên cùng một lá bài.");

        ctx.SourceCard.UsedOncePerTurnEffect = true;
        return new EffectExecutionResult(true, $"Oxi hỗ trợ sự cháy: {target.Definition.Name} nhận +{ctx.Rules.OxygenAtkBonus} ATK đến hết lượt.");
    }
}

public sealed class SulfurBoostIronEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-013";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.SourceCard.Zone != CardZone.FieldMonster)
            throw new MatchRuleViolationException("Lá Lưu huỳnh (S) phải ở trên sân để kích hoạt.");
        if (ctx.SourceCard.UsedOncePerTurnEffect)
            throw new MatchRuleViolationException("Lá Lưu huỳnh này đã dùng hiệu ứng trong lượt.");

        var iron = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition.SourceCardId == 9);

        if (iron is null || iron.Definition.SourceCardId != 9)
            throw new MatchRuleViolationException("Cần có lá Sắt (Fe) trên sân của bạn để kích hoạt hiệu ứng Lưu huỳnh.");

        var added = iron.AddModifier(new StatModifier("SULFUR_FE_BOOST", $"+{ctx.Rules.SulfurIronAtkBonus} ATK (Lưu huỳnh)", ctx.Rules.SulfurIronAtkBonus, 0, remainingTurns: 1, allowStacking: false));
        if (!added)
            throw new MatchRuleViolationException("Lá Sắt này đã nhận hiệu ứng Lưu huỳnh trong lượt này.");

        ctx.SourceCard.UsedOncePerTurnEffect = true;
        return new EffectExecutionResult(true, $"Lưu huỳnh phối hợp Sắt: {iron.Definition.Name} nhận +{ctx.Rules.SulfurIronAtkBonus} ATK đến hết lượt.");
    }
}

public sealed class HeatingSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-017";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.Actor.HeatingActiveThisTurn)
            throw new MatchRuleViolationException("Điều kiện Đun nóng (t°) đã được mở khóa trong lượt này.");

        ctx.Actor.HeatingActiveThisTurn = true;
        return new EffectExecutionResult(true, "Đã kích hoạt Đun nóng (t°): mở khóa điều kiện nhiệt độ cho 1 lần tổng hợp trong lượt này.");
    }
}

public sealed class DiluteAcidSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-018";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var target = ctx.TargetCardInstanceId.HasValue
            ? ctx.Opponent.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Opponent.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is ElementCard el && el.IsValidDiluteAcidTarget);

        if (target is null)
            throw new MatchRuleViolationException("Cần chọn 1 lá kim loại đứng trước H trên sân đối thủ (Mg, Al, Zn hoặc Fe).");

        if (target.Definition is not ElementCard elCard || !elCard.IsValidDiluteAcidTarget)
            throw new MatchRuleViolationException("Axit loãng chỉ tác dụng với kim loại đứng trước H (Mg, Al, Zn, Fe); không áp dụng cho Cu, Ag, Au hoặc phi kim.");

        // 1. Kiểm tra bảo vệ từ NaOH Trung hòa trong lượt này
        if (ctx.Opponent.NeutralizeProtectionThisTurn || target.AcidProtectionTurns > 0)
            return new EffectExecutionResult(true, $"Hiệu ứng Axit loãng bị vô hiệu hóa nhờ lớp bảo vệ Trung hòa trên sân {ctx.Opponent.DisplayName}.", ConsumedByTrap: true);

        // 2. Kiểm tra lá bẫy Trung hòa (HC22-022) đang úp trong 5 ô Phép/Bẫy của đối thủ + có NaOH (32) hoặc Ca(OH)2 (35) trên sân
        var oppTrap = ctx.Opponent.Board.FindSpellTrapBySourceId(22);
        var hasBaseOnField = ctx.Opponent.Board.HasMonsterWithSourceId(32) || ctx.Opponent.Board.HasMonsterWithSourceId(35);
        if (oppTrap is not null && hasBaseOnField)
        {
            ctx.Opponent.SendToGraveyard(oppTrap);
            return new EffectExecutionResult(true, $"Bẫy Trung hòa của {ctx.Opponent.DisplayName} tự động kích hoạt (có Bazơ trên sân), hóa giải hoàn toàn Axit loãng!", ConsumedByTrap: true);
        }

        // 3. Áp dụng chế độ V2.2 (gây 300 LP) hoặc V2.1 (-300 ATK) theo rules_v2_2.json
        if (ctx.Rules.DiluteAcidMode.Equals("ReduceAtk", StringComparison.OrdinalIgnoreCase))
        {
            target.AddModifier(new StatModifier("DILUTE_ACID", "-300 ATK (Axit loãng)", -300, 0, remainingTurns: 1, allowStacking: false));
            return new EffectExecutionResult(true, $"Axit loãng tác dụng lên {target.Definition.Name}: giảm 300 ATK đến hết lượt.");
        }

        var damage = ctx.Rules.DiluteAcidDamageLp;
        var extraNotes = new List<string>();

        // Nhôm (Al, STT 7): 1 lần trong lượt đối thủ giảm 200 sát thương LP từ Axit loãng
        if (target.Definition.SourceCardId == 7 && !ctx.Opponent.AluminumAcidReductionUsedThisTurn)
        {
            damage = Math.Max(0, damage - ctx.Rules.AluminumAcidDamageReduction);
            ctx.Opponent.AluminumAcidReductionUsedThisTurn = true;
            extraNotes.Add($"Nhôm (Al) giảm {ctx.Rules.AluminumAcidDamageReduction} sát thương LP");
        }

        var dealt = ctx.Opponent.LifePoints.ApplyDamage(damage);

        // Kẽm (Zn, STT 8): phản hồi 200 sát thương LP 1 lần mỗi lượt
        if (target.Definition.SourceCardId == 8 && !ctx.Opponent.ZincAcidReflectUsedThisTurn)
        {
            var reflected = ctx.Actor.LifePoints.ApplyDamage(ctx.Rules.ZincAcidReflectLp);
            ctx.Opponent.ZincAcidReflectUsedThisTurn = true;
            extraNotes.Add($"Kẽm (Zn) phản hồi {reflected} sát thương LP");
        }

        var suffix = extraNotes.Count > 0 ? $" ({string.Join("; ", extraNotes)})" : "";
        return new EffectExecutionResult(true, $"Axit loãng tác dụng lên {target.Definition.Name}: gây {dealt} sát thương LP cho {ctx.Opponent.DisplayName}{suffix}.");
    }
}

public sealed class ElectrolysisSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-019";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var compound = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is CompoundCard && m.SynthesizedFromInstanceIds.Count > 0);

        if (compound is null || compound.Definition is not CompoundCard || compound.SynthesizedFromInstanceIds.Count == 0)
            throw new MatchRuleViolationException("Cần chọn 1 Hợp chất của bạn trên sân đã được tổng hợp hợp lệ để Điện phân.");

        var materialIds = compound.SynthesizedFromInstanceIds.ToList();
        ctx.Actor.Board.RemoveMonster(compound.InstanceId);
        compound.ClearRuntimeBoardState();
        compound.Zone = CardZone.ExtraDeck;
        ctx.Actor.ExtraDeck.Add(compound);

        var returnedNames = new List<string>();
        foreach (var matId in materialIds)
        {
            var matInGrave = ctx.Actor.Graveyard.FirstOrDefault(g => g.InstanceId == matId);
            if (matInGrave is not null)
            {
                ctx.Actor.Graveyard.Remove(matInGrave);
                matInGrave.Zone = CardZone.Hand;
                ctx.Actor.Hand.Add(matInGrave);
                returnedNames.Add(matInGrave.Definition.Formula);
            }
        }

        return new EffectExecutionResult(true, $"Điện phân {compound.Definition.Name}: đưa hợp chất về Extra Deck và hoàn trả [{string.Join(", ", returnedNames)}] về tay.");
    }
}

public sealed class LitmusIndicatorSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-020";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var oppSpellTrap = ctx.TargetCardInstanceId.HasValue
            ? ctx.Opponent.Board.FindSpellTrap(ctx.TargetCardInstanceId.Value)
            : ctx.Opponent.Board.GetOccupiedSpellTraps().FirstOrDefault(c => c.IsFaceDown)
              ?? ctx.Opponent.Board.GetOccupiedSpellTraps().FirstOrDefault();

        if (oppSpellTrap is null)
            throw new MatchRuleViolationException("Đối thủ hiện không có lá Phép/Bẫy nào đang đặt trên 5 ô sân.");

        var isAcidOrBase = oppSpellTrap.Definition.SourceCardId is 18 or 22
            || oppSpellTrap.Definition.Topic.Contains("Axit", StringComparison.OrdinalIgnoreCase);

        if (isAcidOrBase)
        {
            oppSpellTrap.IsFaceDown = false;
            return new EffectExecutionResult(true, $"Quỳ tím đổi màu! Lật ngửa lá úp của đối thủ: {oppSpellTrap.Definition.Name} ({oppSpellTrap.Definition.Formula}).");
        }

        return new EffectExecutionResult(true, $"Quỳ tím kiểm tra lá úp của đối thủ ({oppSpellTrap.Definition.Name}): không phải Axit/Bazơ nên giữ nguyên úp.");
    }
}

public sealed class NaohNeutralizeEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-032";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.SourceCard.Zone != CardZone.FieldMonster)
            throw new MatchRuleViolationException("NaOH phải đang ở trên sân để kích hoạt Trung hòa.");
        if (ctx.Actor.NaohNeutralizeUsedThisTurn)
            throw new MatchRuleViolationException("Hiệu ứng Trung hòa của NaOH chỉ dùng một lần mỗi lượt.");

        var targetHcl = ctx.Opponent.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition.SourceCardId == 31);
        if (targetHcl is null)
            throw new MatchRuleViolationException("Cần có lá Axit clohiđric (HCl) trên sân đối thủ để kích hoạt Trung hòa của NaOH.");

        ctx.Opponent.SendToGraveyard(targetHcl);
        ctx.Actor.NeutralizeProtectionThisTurn = true;
        ctx.Actor.NaohNeutralizeUsedThisTurn = true;
        ctx.SourceCard.UsedOncePerTurnEffect = true;

        return new EffectExecutionResult(true, "NaOH kích hoạt Trung hòa: đưa HCl của đối thủ vào Mộ và bảo vệ sân bạn khỏi Axit loãng trong lượt này.");
    }
}

public sealed class ProtectivePaintEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-021";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var target = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is ElementCard);

        if (target is null)
            throw new MatchRuleViolationException("Cần chọn 1 lá kim loại của bạn trên sân để phủ Sơn bảo vệ.");

        target.CorrosionProtectionTurns = 2;
        return new EffectExecutionResult(true, $"Sơn bảo vệ: {target.Definition.Name} miễn nhiễm hiệu ứng Ăn mòn trong 2 lượt đối thủ.");
    }
}

/// <summary>
/// Registry + Resolver trung tâm điều phối Strategy ICardEffectHandler (TV1).
/// Hỗ trợ đăng ký handler mới qua Register() theo đúng Open/Closed Principle (Live OCP).
/// </summary>
public sealed class EffectResolver
{
    private readonly Dictionary<string, ICardEffectHandler> _handlers = new(StringComparer.OrdinalIgnoreCase);

    public EffectResolver(IEnumerable<ICardEffectHandler>? customHandlers = null)
    {
        Register(new OxygenBoostEffectHandler());
        Register(new SulfurBoostIronEffectHandler());
        Register(new HeatingSpellEffectHandler());
        Register(new DiluteAcidSpellEffectHandler());
        Register(new ElectrolysisSpellEffectHandler());
        Register(new LitmusIndicatorSpellEffectHandler());
        Register(new NaohNeutralizeEffectHandler());
        Register(new ProtectivePaintEffectHandler());

        if (customHandlers is not null)
        {
            foreach (var h in customHandlers)
                Register(h);
        }
    }

    public void Register(ICardEffectHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handlers[handler.CardCode] = handler;
    }

    public bool HasHandler(string cardCode) => _handlers.ContainsKey(cardCode);

    public EffectExecutionResult ExecuteActiveEffect(EffectExecutionContext ctx)
    {
        if (!_handlers.TryGetValue(ctx.SourceCard.Definition.CardCode, out var handler))
            throw new MatchRuleViolationException($"Lá '{ctx.SourceCard.Definition.Name}' không có hiệu ứng chủ động để kích hoạt.");

        return handler.Execute(ctx);
    }

    /// <summary>
    /// Xử lý các hiệu ứng tự kích hoạt ngay khi tổng hợp thành công Hợp chất (và bẫy Kết tủa của đối thủ).
    /// Trả về ghi chú và lá bài vừa được rút thêm (nếu tổng hợp Muối ăn NaCl) để kiểm tra kích hoạt Thử Thách.
    /// </summary>
    public (List<string> Notes, CardInstance? DrawnCard) ApplyOnSynthesisTriggers(
        PlayerMatchState actor,
        PlayerMatchState opponent,
        CardInstance summonedCompound,
        GameRulesConfig rules)
    {
        var notes = new List<string>();
        CardInstance? drawnCard = null;
        var srcId = summonedCompound.Definition.SourceCardId;

        switch (srcId)
        {
            case 26: // Nước (H2O)
                summonedCompound.HeatProtectionTurns = 2;
                notes.Add("Nước (H₂O) tạo lớp bảo vệ khỏi hiệu ứng Đun nóng đến hết lượt đối thủ kế tiếp.");
                break;

            case 27: // Muối ăn (NaCl)
                drawnCard = actor.DrawTopCard();
                if (drawnCard is not null)
                    notes.Add($"Muối ăn (NaCl) kích hoạt: rút thêm 1 lá Main Deck ({drawnCard.Definition.Name}).");
                break;

            case 28: // Khí cacbonic (CO2)
                opponent.OxygenBoostDisabledThisTurn = true;
                foreach (var m in opponent.Board.GetOccupiedMonsters())
                    m.RemoveModifiersBySource("OXI_BOOST");
                notes.Add("Khí cacbonic (CO₂) vô hiệu hóa hiệu ứng tăng ATK của Oxi trên sân đối thủ đến hết lượt.");
                break;

            case 29: // Magiê oxit (MgO)
                if (summonedCompound.AddModifier(new StatModifier("MGO_DEF", $"+{rules.CompoundDefBonus} DEF (MgO)", 0, rules.CompoundDefBonus, remainingTurns: 2, allowStacking: false)))
                    notes.Add($"Magiê oxit (MgO) nhận +{rules.CompoundDefBonus} DEF đến hết lượt đối thủ kế tiếp.");
                break;

            case 30: // Sắt(III) oxit (Fe2O3)
                if (actor.Board.HasMonsterWithSourceId(9))
                {
                    summonedCompound.AddModifier(new StatModifier("FE2O3_DEF", $"+{rules.CompoundDefBonus} DEF (có Fe)", 0, rules.CompoundDefBonus, remainingTurns: 2, allowStacking: false));
                    notes.Add($"Sắt(III) oxit (Fe₂O₃) có Fe hỗ trợ: nhận +{rules.CompoundDefBonus} DEF đến hết lượt đối thủ kế tiếp.");
                }
                break;

            case 34: // Đồng(II) sunfat (CuSO4)
                var oppIron = opponent.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition.SourceCardId == 9);
                if (oppIron is not null)
                {
                    oppIron.AddModifier(new StatModifier("CUSO4_FE_DEBUFF", $"-{rules.Cuso4IronDefPenalty} DEF (CuSO₄)", 0, -rules.Cuso4IronDefPenalty, remainingTurns: 1, allowStacking: false));
                    notes.Add($"CuSO₄ tương tác phản ứng thế: Sắt (Fe) của đối thủ bị -{rules.Cuso4IronDefPenalty} DEF đến hết lượt.");
                }
                break;
        }

        // Bẫy Kết tủa (HC22-024): kiểm tra trên cả 5 ô Phép/Bẫy của đối thủ khi tổng hợp CaCO3 (33) hoặc CuSO4 (34)
        var oppTrap = opponent.Board.FindSpellTrapBySourceId(24);
        if (oppTrap is not null && (srcId == 33 || srcId == 34))
        {
            summonedCompound.CannotAttackNextTurn = true;
            opponent.SendToGraveyard(oppTrap);
            notes.Add($"Bẫy Kết tủa của {opponent.DisplayName} kích hoạt! {summonedCompound.Definition.Name} bị khóa tấn công trong lượt kế tiếp.");
        }

        return (notes, drawnCard);
    }
}
