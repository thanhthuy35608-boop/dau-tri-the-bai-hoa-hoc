using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Patterns;

public sealed record EffectContext(
    MatchSession Session,
    PlayerMatchState Actor,
    PlayerMatchState Opponent,
    CardInstance SourceCard,
    Guid? TargetCardInstanceId,
    RuleConfig Rules,
    BalanceConfig Balance,
    DateTimeOffset NowUtc);

/// <summary>
/// Strategy Pattern + Cross-Module LSP contract for card effects.
/// New concrete card effects can be registered in IEffectFactory without modifying RuleEngine (OCP).
/// </summary>
public interface ICardEffectStrategy
{
    string TargetCardId { get; }
    string Execute(EffectContext ctx);
}

public interface IEffectFactory
{
    ICardEffectStrategy? Resolve(string cardId);
    void Register(ICardEffectStrategy strategy);
}

public sealed class DefaultEffectFactory : IEffectFactory
{
    private readonly Dictionary<string, ICardEffectStrategy> _strategies = new(StringComparer.OrdinalIgnoreCase);

    public DefaultEffectFactory(IEnumerable<ICardEffectStrategy>? customStrategies = null)
    {
        Register(new OxiBuffEffectStrategy());
        Register(new SulfurFeBuffEffectStrategy());
        Register(new HeatingSpellEffectStrategy());
        Register(new DiluteAcidSpellEffectStrategy());
        Register(new ElectrolysisSpellEffectStrategy());
        Register(new LitmusSpellEffectStrategy());
        Register(new WaterSummonEffectStrategy());
        Register(new SaltSummonEffectStrategy());
        Register(new CarbonDioxideSummonEffectStrategy());
        Register(new MagnesiumOxideSummonEffectStrategy());
        Register(new IronOxideSummonEffectStrategy());
        Register(new SodiumHydroxideEffectStrategy());
        Register(new CopperSulfateSummonEffectStrategy());

        if (customStrategies is not null)
        {
            foreach (var strategy in customStrategies)
                Register(strategy);
        }
    }

    public void Register(ICardEffectStrategy strategy)
    {
        _strategies[strategy.TargetCardId] = strategy;
    }

    public ICardEffectStrategy? Resolve(string cardId)
        => _strategies.TryGetValue(cardId, out var strategy) ? strategy : null;
}

public sealed class OxiBuffEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-002";

    public string Execute(EffectContext ctx)
    {
        if (ctx.TargetCardInstanceId is null)
            throw new MatchRuleViolationException("Hãy chọn 1 lá Nguyên tố/đơn chất ở thế Công để Oxi tăng +200 ATK.");

        var target = ctx.Actor.FindOnBoard(ctx.TargetCardInstanceId.Value)
            ?? throw new MatchRuleViolationException("Mục tiêu của Oxi phải là lá trên sân của bạn.");

        if (target.Definition.Category != CardCategory.Element || target.Position != CardPosition.Attack)
            throw new MatchRuleViolationException("Oxi chỉ tăng ATK cho lá Nguyên tố/đơn chất đang ở thế Công.");

        ctx.SourceCard.MarkEffectActivated();
        int buff = ctx.Balance.CardModifiers.OxiAtkBuff;
        target.AddModifier(new CardModifier("CARD-002", "Oxi hỗ trợ cháy", buff, 0, remainingTurns: 1, stackable: false));
        return $"Oxi truyền +{buff} ATK cho {target.Definition.Name} đến hết lượt.";
    }
}

public sealed class SulfurFeBuffEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-013";

    public string Execute(EffectContext ctx)
    {
        var fe = ctx.Actor.Board.GetActiveMonsters().FirstOrDefault(m => m.Definition.CardId == "CARD-009")
            ?? throw new MatchRuleViolationException("Cần có lá Sắt (Fe) trên sân để Lưu huỳnh kích hoạt hiệu ứng.");

        ctx.SourceCard.MarkEffectActivated();
        int buff = ctx.Balance.CardModifiers.LuuHuynhFeAtkBuff;
        fe.AddModifier(new CardModifier("CARD-013", "S + Fe", buff, 0, remainingTurns: 1, stackable: false));
        return $"Lưu huỳnh kết hợp Sắt: Sắt nhận +{buff} ATK đến hết lượt.";
    }
}

public sealed class HeatingSpellEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-017";

    public string Execute(EffectContext ctx)
    {
        ctx.Actor.UnlockHeatingThisTurn();
        return "Đun nóng đã kích hoạt: mở khóa tổng hợp cần nhiệt độ (MgO) trong lượt này.";
    }
}

public sealed class DiluteAcidSpellEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-018";

    public string Execute(EffectContext ctx)
    {
        if (ctx.TargetCardInstanceId is null)
            throw new MatchRuleViolationException("Hãy chọn 1 lá kim loại đứng trước H (Mg, Al, Zn hoặc Fe) của đối thủ.");

        var target = ctx.Opponent.FindOnBoard(ctx.TargetCardInstanceId.Value)
            ?? throw new MatchRuleViolationException("Mục tiêu Axit loãng phải là lá trên sân đối thủ.");

        if (!ctx.Rules.DiluteAcidTargetMetals.Contains(target.Definition.Symbol, StringComparer.OrdinalIgnoreCase))
            throw new MatchRuleViolationException("Axit loãng chỉ tác dụng lên Mg, Al, Zn hoặc Fe (không áp dụng Cu, Ag, Au).");

        // Check Trap: Trung hòa (CARD-022) if opponent controls NaOH (CARD-032) or Ca(OH)2 (CARD-035)
        bool hasBase = ctx.Opponent.Board.GetActiveMonsters()
            .Any(m => m.Definition.CardId is "CARD-032" or "CARD-035");
        var neutralizeTrap = ctx.Opponent.Board.GetActiveSpellsOrTraps()
            .FirstOrDefault(s => s.Definition.CardId == "CARD-022");

        if (hasBase && neutralizeTrap is not null)
        {
            ctx.Opponent.Board.RemoveSpellTrap(neutralizeTrap.InstanceId);
            ctx.Opponent.SendToGraveyard(neutralizeTrap);
            return $"Bẫy Trung hòa của đối thủ kích hoạt cùng Bazơ, vô hiệu hóa hoàn toàn Axit loãng!";
        }

        if (target.AcidProtectionTurnsRemaining > 0)
            return $"{target.Definition.Name} đang được bảo vệ khỏi hiệu ứng Axit loãng trong lượt này.";

        int damage = ctx.Balance.CardModifiers.AxitLoangLpDamage;
        if (target.Definition.CardId == "CARD-007") // Nhôm (Al)
        {
            damage = Math.Max(0, damage - ctx.Balance.CardModifiers.NhomAcidDamageReduction);
        }

        ctx.Opponent.LifePoints.ApplyDamage(damage);

        string extraMsg = string.Empty;
        if (target.Definition.CardId == "CARD-008") // Kẽm (Zn)
        {
            int reflect = ctx.Balance.CardModifiers.KemAcidReflectLp;
            ctx.Actor.LifePoints.ApplyDamage(reflect);
            extraMsg = $" Kẽm phản hồi {reflect} sát thương LP lại cho bạn!";
        }

        return $"Axit loãng tác dụng lên {target.Definition.Name}: đối thủ mất {damage} LP.{extraMsg}";
    }
}

public sealed class ElectrolysisSpellEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-019";

    public string Execute(EffectContext ctx)
    {
        if (ctx.TargetCardInstanceId is null)
            throw new MatchRuleViolationException("Hãy chọn 1 hợp chất của bạn trên sân để Điện phân.");

        var compound = ctx.Actor.FindOnBoard(ctx.TargetCardInstanceId.Value)
            ?? throw new MatchRuleViolationException("Chỉ được Điện phân hợp chất đang nằm trên sân của bạn.");

        if (compound.Definition.Category != CardCategory.Compound)
            throw new MatchRuleViolationException("Điện phân chỉ áp dụng cho lá Hợp chất.");

        var record = ctx.Actor.PopSacrificeRecord(compound.InstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy nhật ký nguyên liệu tổng hợp cho hợp chất này.");

        ctx.Actor.Board.RemoveMonster(compound.InstanceId);
        ctx.Actor.ReturnToExtraDeck(compound);

        int returnedCount = 0;
        foreach (var item in record.Items)
        {
            if (ctx.Actor.TryTakeFromGraveyard(item.CardInstanceId, out var ingredient) && ingredient is not null)
            {
                ctx.Actor.ReturnToHand(ingredient);
                returnedCount++;
            }
        }

        return $"Điện phân {compound.Definition.Name}: đưa về Extra Deck và hoàn trả {returnedCount} lá nguyên liệu về tay.";
    }
}

public sealed class LitmusSpellEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-020";

    public string Execute(EffectContext ctx)
    {
        var hiddenList = ctx.Opponent.Board.GetActiveSpellsOrTraps().Where(s => !s.IsRevealed).ToList();
        if (hiddenList.Count == 0)
            return "Quỳ tím: đối thủ không có lá Phép/Bẫy úp nào trên sân.";

        var target = ctx.TargetCardInstanceId is not null
            ? hiddenList.FirstOrDefault(s => s.InstanceId == ctx.TargetCardInstanceId.Value) ?? hiddenList[0]
            : hiddenList[0];

        target.Reveal();
        bool isAcidOrBaseTrap = target.Definition.CardId is "CARD-018" or "CARD-022";
        return isAcidOrBaseTrap
            ? $"Quỳ tím đổi màu chỉ thị! Lật ngửa lá '{target.Definition.Name}' của đối thủ."
            : $"Quỳ tím kiểm tra lá úp: phát hiện '{target.Definition.Name}'.";
    }
}

public sealed class WaterSummonEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-026";

    public string Execute(EffectContext ctx)
    {
        var target = ctx.TargetCardInstanceId is not null
            ? ctx.Actor.FindOnBoard(ctx.TargetCardInstanceId.Value) ?? ctx.SourceCard
            : ctx.SourceCard;

        target.ApplyHeatingProtection(2);
        return $"Nước (H₂O) bảo vệ {target.Definition.Name} khỏi hiệu ứng Đun nóng đến hết lượt đối thủ kế tiếp.";
    }
}

public sealed class SaltSummonEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-027";

    public string Execute(EffectContext ctx)
    {
        var drawn = ctx.Actor.DrawTopCard();
        if (drawn is null)
        {
            ctx.Session.CompleteByDeckOut(ctx.NowUtc);
            return "Muối ăn (NaCl) kích hoạt rút bài nhưng Main Deck đã hết!";
        }
        return $"Muối ăn (NaCl) kích hoạt: rút thêm 1 lá ({drawn.Definition.Name}).";
    }
}

public sealed class CarbonDioxideSummonEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-028";

    public string Execute(EffectContext ctx)
    {
        foreach (var monster in ctx.Opponent.Board.GetActiveMonsters())
            monster.RemoveModifiersBySource("CARD-002");

        return "Khí cacbonic (CO₂) dập tắt sự cháy: vô hiệu hóa hiệu ứng tăng ATK của Oxi trên sân đối thủ.";
    }
}

public sealed class MagnesiumOxideSummonEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-029";

    public string Execute(EffectContext ctx)
    {
        int defBuff = ctx.Balance.CardModifiers.MgoSelfDefBuff;
        ctx.SourceCard.AddModifier(new CardModifier("CARD-029", "MgO bền nhiệt", 0, defBuff, remainingTurns: 2, stackable: false));
        return $"Magiê oxit (MgO) nhận +{defBuff} DEF đến hết lượt đối thủ kế tiếp.";
    }
}

public sealed class IronOxideSummonEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-030";

    public string Execute(EffectContext ctx)
    {
        bool hasFe = ctx.Actor.Board.GetActiveMonsters().Any(m => m.Definition.CardId == "CARD-009");
        if (!hasFe)
            return "Sắt(III) oxit (Fe₂O₃) tổng hợp thành công (không có Fe trên sân nên không cộng thêm DEF).";

        int defBuff = ctx.Balance.CardModifiers.Fe2o3SelfDefBuff;
        ctx.SourceCard.AddModifier(new CardModifier("CARD-030", "Fe + Fe₂O₃", 0, defBuff, remainingTurns: 2, stackable: false));
        return $"Có Sắt (Fe) trên sân: Fe₂O₃ nhận +{defBuff} DEF đến hết lượt đối thủ kế tiếp.";
    }
}

public sealed class SodiumHydroxideEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-032";

    public string Execute(EffectContext ctx)
    {
        var oppHcl = ctx.Opponent.Board.GetActiveMonsters().FirstOrDefault(m => m.Definition.CardId == "CARD-031")
            ?? throw new MatchRuleViolationException("Cần có lá HCl trên sân đối thủ để kích hoạt Trung hòa bằng NaOH.");

        ctx.SourceCard.MarkEffectActivated();
        ctx.Opponent.Board.RemoveMonster(oppHcl.InstanceId);
        ctx.Opponent.SendToGraveyard(oppHcl);

        var protectTarget = ctx.TargetCardInstanceId is not null
            ? ctx.Actor.FindOnBoard(ctx.TargetCardInstanceId.Value) ?? ctx.SourceCard
            : ctx.SourceCard;
        protectTarget.ApplyAcidProtection(1);

        return $"NaOH trung hòa đưa HCl đối thủ về Mộ và bảo vệ {protectTarget.Definition.Name} khỏi Axit loãng lượt này.";
    }
}

public sealed class CopperSulfateSummonEffectStrategy : ICardEffectStrategy
{
    public string TargetCardId => "CARD-034";

    public string Execute(EffectContext ctx)
    {
        var oppFe = ctx.Opponent.Board.GetActiveMonsters().FirstOrDefault(m => m.Definition.CardId == "CARD-009");
        if (oppFe is null)
            return "Đồng(II) sunfat (CuSO₄) được tổng hợp (đối thủ không có Fe trên sân).";

        // Check Trap: Ngăn gỉ (CARD-023)
        var rustTrap = ctx.Opponent.Board.GetActiveSpellsOrTraps().FirstOrDefault(s => s.Definition.CardId == "CARD-023");
        if (rustTrap is not null)
        {
            ctx.Opponent.Board.RemoveSpellTrap(rustTrap.InstanceId);
            ctx.Opponent.SendToGraveyard(rustTrap);
            return "Bẫy Ngăn gỉ của đối thủ kích hoạt: vô hiệu hóa hiệu ứng CuSO₄ nhắm vào Sắt!";
        }

        int debuff = ctx.Balance.CardModifiers.Cuso4FeDefDebuff;
        oppFe.AddModifier(new CardModifier("CARD-034", "CuSO₄ tác động Fe", 0, -debuff, remainingTurns: 1, stackable: false));
        return $"CuSO₄ phản ứng thế với Fe đối thủ: Fe bị -{debuff} DEF đến hết lượt hiện tại.";
    }
}
