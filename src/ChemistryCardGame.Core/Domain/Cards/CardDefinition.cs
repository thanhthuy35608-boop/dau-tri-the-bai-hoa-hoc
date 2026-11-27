using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Cards;

/// <summary>
/// Abstract base entity for all chemistry cards loaded from JSON/Excel V2.2.
/// </summary>
public abstract class CardDefinition
{
    public string CardId { get; }
    public int OriginalCode { get; }
    public string FigmaPrimaryCode { get; }
    public IReadOnlyList<string> FigmaCopyCodes { get; }
    public DeckArea DeckArea { get; }
    public CardCategory Category { get; }
    public string Name { get; }
    public string Symbol { get; }
    public int BaseAtk { get; }
    public int BaseDef { get; }
    public int StandardQuantity { get; }
    public bool IsStandard { get; }
    public string BorderTier { get; }
    public string EffectText { get; }
    public string ChemistryKnowledge { get; }
    public string Topic { get; }
    public string ScientificNote { get; }
    public string ArtworkPath { get; }

    protected CardDefinition(CardDataDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Id))
            throw new InvalidCardDataException("Card Id cannot be empty.");
        if (dto.OriginalCode <= 0)
            throw new InvalidCardDataException($"Card {dto.Id} must have a positive OriginalCode.");
        if (dto.Atk < 0 || dto.Def < 0)
            throw new InvalidCardDataException($"Card {dto.Id} cannot have negative ATK or DEF.");

        CardId = dto.Id;
        OriginalCode = dto.OriginalCode;
        FigmaPrimaryCode = dto.FigmaPrimaryCode;
        FigmaCopyCodes = dto.FigmaCopyCodes.ToList().AsReadOnly();
        DeckArea = Enum.Parse<DeckArea>(dto.DeckArea, ignoreCase: true);
        Category = Enum.Parse<CardCategory>(dto.Category, ignoreCase: true);
        Name = dto.Name;
        Symbol = dto.Symbol;
        BaseAtk = dto.Atk;
        BaseDef = dto.Def;
        StandardQuantity = dto.StandardQuantity;
        IsStandard = dto.IsStandard;
        BorderTier = dto.BorderTier;
        EffectText = dto.EffectText;
        ChemistryKnowledge = dto.ChemistryKnowledge;
        Topic = dto.Topic;
        ScientificNote = dto.ScientificNote;
        ArtworkPath = dto.ArtworkPath;
    }

    public virtual bool CanBePlacedOnMonsterZone() => false;
    public virtual bool CanOccupySpellTrapZone() => false;
    public virtual bool RequiresBattlePosition() => false;
    public abstract string DescribeRole();
}

public sealed class ElementCard : CardDefinition
{
    public bool IsMetal { get; }
    public bool IsBeforeHydrogen { get; }

    private static readonly HashSet<string> MetalsBeforeH = new(StringComparer.OrdinalIgnoreCase)
        { "Na", "Ca", "Mg", "Al", "Zn", "Fe" };

    private static readonly HashSet<string> AllMetals = new(StringComparer.OrdinalIgnoreCase)
        { "Na", "Ca", "Mg", "Al", "Zn", "Fe", "Cu", "Ag", "Au", "Cr" };

    public ElementCard(CardDataDto dto) : base(dto)
    {
        IsMetal = AllMetals.Contains(dto.Symbol);
        IsBeforeHydrogen = MetalsBeforeH.Contains(dto.Symbol);
    }

    public override bool CanBePlacedOnMonsterZone() => true;
    public override bool RequiresBattlePosition() => true;
    public override string DescribeRole() => $"Nguyên tố/Đơn chất ({Symbol}): ATK {BaseAtk} / DEF {BaseDef}";
}

public sealed class CompoundCard : CardDefinition
{
    public IReadOnlyDictionary<string, int> Formula { get; }
    public bool RequiresHeating { get; }

    public CompoundCard(CardDataDto dto) : base(dto)
    {
        if (dto.Formula is null || dto.Formula.Count == 0)
            throw new InvalidCardDataException($"Compound card {dto.Id} must define a Formula.");

        Formula = new Dictionary<string, int>(dto.Formula, StringComparer.OrdinalIgnoreCase);
        RequiresHeating = dto.RequiresHeating;
    }

    /// <summary>
    /// V2.2: Simple compound has at most 2 distinct elements and every subscript <= 2;
    /// Complex compound has >= 3 distinct elements OR any subscript >= 3.
    /// </summary>
    public bool IsComplexCompound()
    {
        return Formula.Count >= 3 || Formula.Values.Any(count => count >= 3);
    }

    public override bool CanBePlacedOnMonsterZone() => true;
    public override bool RequiresBattlePosition() => true;
    public override string DescribeRole() => $"Hợp chất ({Symbol}, {(IsComplexCompound() ? "Phức tạp" : "Đơn giản")}): ATK {BaseAtk} / DEF {BaseDef}";
}

public sealed class SpellCard : CardDefinition
{
    public SpellCard(CardDataDto dto) : base(dto) { }

    public override bool CanOccupySpellTrapZone() => true;
    public override string DescribeRole() => $"Bài phép ({Symbol}): {EffectText}";
}

public sealed class TrapCard : CardDefinition
{
    public TrapCard(CardDataDto dto) : base(dto) { }

    public override bool CanOccupySpellTrapZone() => true;
    public override string DescribeRole() => $"Bài bẫy ({Symbol}): {EffectText}";
}

public sealed class BalanceCard : CardDefinition
{
    public BalanceCard(CardDataDto dto) : base(dto) { }

    public override string DescribeRole() => "Cân Bằng nguyên tử: hỗ trợ tổng hợp hợp chất phức tạp";
}

public sealed class ChallengeCard : CardDefinition
{
    public string QuestionId { get; }

    public ChallengeCard(CardDataDto dto) : base(dto)
    {
        if (string.IsNullOrWhiteSpace(dto.QuestionId))
            throw new InvalidCardDataException($"Challenge card {dto.Id} must define QuestionId.");
        QuestionId = dto.QuestionId;
    }

    public override string DescribeRole() => $"Thử Thách hóa học ({QuestionId}): trả lời 20s nhận +300 LP";
}
