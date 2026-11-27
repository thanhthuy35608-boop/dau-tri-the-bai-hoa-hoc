using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Rules;

public sealed record SynthesisResolutionResult(
    CardInstance SummonedCompound,
    int SlotIndex,
    bool UsedBalance,
    IReadOnlyList<SacrificeItem> SacrificedItems);

/// <summary>
/// Algorithm 1 (TV1): Classifies Simple vs Complex compounds, validates all distinct elements
/// and Balance requirement, then performs an atomic sacrifice + summon transaction.
/// </summary>
public sealed class SynthesisResolver
{
    public SynthesisResolutionResult Resolve(
        PlayerMatchState player,
        string targetCompoundCardId,
        IReadOnlyList<Guid> ingredientInstanceIds,
        Guid? balanceInstanceId,
        RuleConfig rules)
    {
        if (string.IsNullOrWhiteSpace(targetCompoundCardId))
            throw new MatchRuleViolationException("Phải chọn công thức Hợp chất muốn tổng hợp.");

        var compoundInstance = player.FindAvailableExtraDeckCopy(targetCompoundCardId)
            ?? throw new MatchRuleViolationException("Hợp chất này không còn bản sao trong Extra Deck.");

        if (compoundInstance.Definition is not CompoundCard compoundDef)
            throw new MatchRuleViolationException("Thẻ được chọn không phải Hợp chất trong Extra Deck.");

        if (compoundDef.RequiresHeating && !player.HeatingUnlockedThisTurn)
            throw new MatchRuleViolationException($"Tổng hợp {compoundDef.Symbol} yêu cầu kích hoạt lá Đun nóng trong lượt này.");

        if (ingredientInstanceIds is null || ingredientInstanceIds.Count == 0)
            throw new MatchRuleViolationException("Phải chọn nguyên liệu Nguyên tố để tổng hợp.");

        if (ingredientInstanceIds.Distinct().Count() != ingredientInstanceIds.Count)
            throw new MatchRuleViolationException("Danh sách nguyên liệu bị trùng bản sao.");

        var resolvedIngredients = new List<(CardInstance Instance, CardZone OriginZone, int? SlotIndex)>();
        var coveredSymbols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var instId in ingredientInstanceIds)
        {
            var (inst, zone, slotIdx) = FindAllowedIngredient(player, instId, rules.SynthesisSourceZone);
            if (inst.Definition is not ElementCard elemDef)
                throw new MatchRuleViolationException($"Lá '{inst.Definition.Name}' không phải Nguyên tố/đơn chất.");
            if (!compoundDef.Formula.ContainsKey(elemDef.Symbol))
                throw new MatchRuleViolationException($"Nguyên tố {elemDef.Symbol} không có trong công thức {compoundDef.Symbol}.");
            if (!coveredSymbols.Add(elemDef.Symbol))
                throw new MatchRuleViolationException($"Mỗi loại nguyên tố chỉ chọn 1 lá đại diện (trùng {elemDef.Symbol}).");

            resolvedIngredients.Add((inst, zone, slotIdx));
        }

        if (coveredSymbols.Count != compoundDef.Formula.Count)
        {
            var missing = compoundDef.Formula.Keys.Where(k => !coveredSymbols.Contains(k));
            throw new MatchRuleViolationException($"Thiếu nguyên tố bắt buộc: {string.Join(", ", missing)}.");
        }

        // Check free slot (taking into account any ingredient currently occupying a MonsterField slot)
        bool freesFieldSlot = resolvedIngredients.Any(r => r.OriginZone == CardZone.MonsterField);
        if (!player.Board.HasFreeMonsterSlot() && !freesFieldSlot)
            throw new MatchRuleViolationException("Sân đấu đã đầy 5 vị trí Nguyên tố/Hợp chất.");

        bool isComplex = compoundDef.IsComplexCompound();
        CardInstance? balanceCard = null;
        if (isComplex)
        {
            if (balanceInstanceId is null)
                throw new MatchRuleViolationException($"Hợp chất phức tạp {compoundDef.Symbol} bắt buộc hiến tế thêm 1 lá Cân Bằng nguyên tử.");

            balanceCard = player.FindInHand(balanceInstanceId.Value)
                ?? throw new MatchRuleViolationException("Lá Cân Bằng nguyên tử phải nằm trên tay bạn.");
            if (balanceCard.Definition.Category != CardCategory.Balance)
                throw new MatchRuleViolationException("Lá được chọn làm Cân Bằng không hợp lệ.");
        }
        else if (balanceInstanceId is not null)
        {
            throw new MatchRuleViolationException($"Hợp chất đơn giản {compoundDef.Symbol} không sử dụng lá Cân Bằng nguyên tử.");
        }

        // Atomic commit: sacrifice ingredients & Balance, then summon Compound
        var sacrificeItems = new List<SacrificeItem>();
        foreach (var (inst, originZone, slotIdx) in resolvedIngredients)
        {
            if (originZone == CardZone.Hand)
                player.RemoveFromHand(inst);
            else
                player.Board.RemoveMonster(inst.InstanceId);

            player.SendToGraveyard(inst);
            sacrificeItems.Add(new SacrificeItem(inst.InstanceId, inst.Definition.CardId, originZone, slotIdx));
        }

        if (balanceCard is not null)
        {
            player.RemoveFromHand(balanceCard);
            player.SendToGraveyard(balanceCard);
        }

        player.RemoveFromExtraDeck(compoundInstance);
        compoundInstance.MoveTo(CardZone.MonsterField, CardPosition.Attack, isRevealed: true);
        int placedSlot = player.Board.PlaceMonster(compoundInstance);

        player.AddSacrificeRecord(new SacrificeRecord(compoundInstance.InstanceId, compoundDef.CardId, sacrificeItems));

        return new SynthesisResolutionResult(compoundInstance, placedSlot, isComplex, sacrificeItems.AsReadOnly());
    }

    private static (CardInstance Instance, CardZone Zone, int? SlotIndex) FindAllowedIngredient(
        PlayerMatchState player,
        Guid instanceId,
        string sourcePolicy)
    {
        var inHand = player.FindInHand(instanceId);
        if (inHand is not null && !string.Equals(sourcePolicy, "FieldOnly", StringComparison.OrdinalIgnoreCase))
            return (inHand, CardZone.Hand, null);

        var slotIdx = player.Board.FindMonsterSlotIndex(instanceId);
        if (slotIdx is not null && !string.Equals(sourcePolicy, "HandOnly", StringComparison.OrdinalIgnoreCase))
            return (player.Board.MonsterSlots[slotIdx.Value].Occupant!, CardZone.MonsterField, slotIdx.Value);

        throw new MatchRuleViolationException("Không tìm thấy lá nguyên liệu hợp lệ trên tay hoặc sân của bạn.");
    }
}
