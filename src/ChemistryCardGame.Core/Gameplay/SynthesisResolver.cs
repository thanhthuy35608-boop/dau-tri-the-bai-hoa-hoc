using System.Text.RegularExpressions;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed record SynthesisPlan(
    CardDefinition RecipeCard,
    CardInstance ExtraDeckCopy,
    IReadOnlyList<CardInstance> SacrificedMaterials,
    CardInstance? SacrificedBalanceCard,
    int TargetMonsterSlotIndex);

/// <summary>
/// Thuật toán cốt lõi #1 (TV1): SynthesisResolver O(|F| + |M|).
/// Hỗ trợ kiểm tra theo nguyên liệu người chơi chọn (Material-First Evaluation),
/// nhiều sản phẩm hợp lệ từ cùng nguyên liệu (vd: Fe + O → FeO & Fe₂O₃),
/// báo lỗi chi tiết điều kiện còn thiếu (CB-∞, Đun nóng, ô sân trống) và thanh toán nguyên tử (Atomic).
/// </summary>
public sealed class SynthesisResolver
{
    private static readonly Dictionary<char, char> SubscriptMap = new()
    {
        ['₀'] = '0', ['₁'] = '1', ['₂'] = '2', ['₃'] = '3', ['₄'] = '4',
        ['₅'] = '5', ['₆'] = '6', ['₇'] = '7', ['₈'] = '8', ['₉'] = '9'
    };

    private static readonly Regex TokenRegex = new(@"[A-Z][a-z]?|\(|\)|\d+", RegexOptions.Compiled);

    public static Dictionary<string, int> ParseChemicalFormula(string formula)
    {
        if (string.IsNullOrWhiteSpace(formula))
            throw new InvalidCardDataException("Công thức hóa học không được để trống.");

        var normalized = new string(formula.Trim().Select(c => SubscriptMap.TryGetValue(c, out var d) ? d : c).ToArray());
        var compact = new string(normalized.Where(c => !char.IsWhiteSpace(c)).ToArray());
        var tokens = TokenRegex.Matches(compact).Select(m => m.Value).ToList();
        if (tokens.Count == 0 || string.Concat(tokens) != compact)
            throw new InvalidCardDataException($"Công thức hóa học '{formula}' chứa ký tự không hợp lệ.");

        var stack = new Stack<Dictionary<string, int>>();
        stack.Push(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        var i = 0;
        while (i < tokens.Count)
        {
            var token = tokens[i];
            if (token == "(")
            {
                stack.Push(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
                i++;
            }
            else if (token == ")")
            {
                if (stack.Count <= 1)
                    throw new InvalidCardDataException($"Dấu ngoặc không cân xứng trong công thức '{formula}'.");
                var group = stack.Pop();
                if (group.Count == 0)
                    throw new InvalidCardDataException($"Nhóm ngoặc rỗng không hợp lệ trong công thức '{formula}'.");

                var mult = 1;
                if (i + 1 < tokens.Count && int.TryParse(tokens[i + 1], out var parsedMult))
                {
                    if (parsedMult <= 0)
                        throw new InvalidCardDataException($"Chỉ số nhóm ngoặc phải > 0 trong công thức '{formula}'.");
                    mult = parsedMult;
                    i += 2;
                }
                else
                {
                    i++;
                }

                var parent = stack.Peek();
                foreach (var kv in group)
                    parent[kv.Key] = parent.GetValueOrDefault(kv.Key, 0) + kv.Value * mult;
            }
            else if (char.IsUpper(token[0]))
            {
                var count = 1;
                if (i + 1 < tokens.Count && int.TryParse(tokens[i + 1], out var parsedCount))
                {
                    if (parsedCount <= 0)
                        throw new InvalidCardDataException($"Chỉ số nguyên tử phải > 0 trong công thức '{formula}'.");
                    count = parsedCount;
                    i += 2;
                }
                else
                {
                    i++;
                }

                var current = stack.Peek();
                current[token] = current.GetValueOrDefault(token, 0) + count;
            }
            else
            {
                throw new InvalidCardDataException($"Token '{token}' không hợp lệ trong công thức '{formula}'.");
            }
        }

        if (stack.Count != 1)
            throw new InvalidCardDataException($"Dấu ngoặc chưa đóng trong công thức '{formula}'.");

        var result = stack.Pop();
        if (result.Count == 0)
            throw new InvalidCardDataException($"Công thức '{formula}' không chứa nguyên tố hợp lệ nào.");

        return result;
    }

    private static int CountSameCompoundOnField(PlayerMatchState actor, string cardCode) =>
        actor.Board.GetOccupiedMonsters()
            .Count(m => m.Definition.CardCode.Equals(cardCode, StringComparison.OrdinalIgnoreCase));

    public static bool IsComplexFormula(IReadOnlyDictionary<string, int> elementCounts)
    {
        if (elementCounts is null || elementCounts.Count == 0)
            return false;
        return elementCounts.Count >= 3 || elementCounts.Values.Any(v => v >= 3);
    }

    /// <summary>
    /// Quy trình Tổng hợp theo nguyên liệu (Mục 5.1):
    /// Đối chiếu danh sách nguyên liệu người chơi tự chọn với toàn bộ dữ liệu hợp chất chính thức.
    /// Trả về danh sách hợp chất hợp lệ (có thể nhiều hơn 1, vd Fe + O -> FeO & Fe2O3)
    /// và danh sách hợp chất bị chặn kèm lý do điều kiện còn thiếu cụ thể.
    /// </summary>
    public SynthesisCheckResponseDto EvaluateMaterials(
        PlayerMatchState actor,
        IReadOnlyList<Guid> materialInstanceIds,
        Guid? balanceCardInstanceId,
        GameRulesConfig rules)
    {
        if (materialInstanceIds is null || materialInstanceIds.Count == 0)
        {
            return new SynthesisCheckResponseDto(
                false, Array.Empty<string>(), false,
                Array.Empty<SynthesisCandidateDto>(), Array.Empty<SynthesisCandidateDto>(),
                "Vui lòng chọn ít nhất 2 lá bài Nguyên tố làm nguyên liệu tổng hợp.");
        }

        if (materialInstanceIds.Distinct().Count() != materialInstanceIds.Count)
        {
            return new SynthesisCheckResponseDto(
                false, Array.Empty<string>(), false,
                Array.Empty<SynthesisCandidateDto>(), Array.Empty<SynthesisCandidateDto>(),
                "Không được chọn trùng cùng một bản sao lá nguyên liệu.");
        }

        var allowHand = !rules.SynthesisMaterialSource.Equals("FieldOnly", StringComparison.OrdinalIgnoreCase);
        var resolved = new List<CardInstance>();
        foreach (var id in materialInstanceIds)
        {
            var card = actor.Board.FindMonster(id) ?? (allowHand ? actor.FindInHand(id) : null);
            if (card is null)
            {
                return new SynthesisCheckResponseDto(
                    false, Array.Empty<string>(), false,
                    Array.Empty<SynthesisCandidateDto>(), Array.Empty<SynthesisCandidateDto>(),
                    "Một số nguyên liệu đã chọn không còn nằm trên sân hoặc trên tay của bạn.");
            }
            if (!card.Definition.CanBeSynthesisMaterial() || string.IsNullOrWhiteSpace(card.Definition.GetElementSymbol()))
            {
                return new SynthesisCheckResponseDto(
                    false, Array.Empty<string>(), false,
                    Array.Empty<SynthesisCandidateDto>(), Array.Empty<SynthesisCandidateDto>(),
                    $"Lá '{card.Definition.Name}' không phải là lá Nguyên tố hợp lệ để tổng hợp.");
            }
            resolved.Add(card);
        }

        CardInstance? balanceCard = null;
        if (balanceCardInstanceId.HasValue)
        {
            balanceCard = actor.FindInHand(balanceCardInstanceId.Value);
            if (balanceCard is null || !balanceCard.Definition.IsBalanceWildcard())
            {
                return new SynthesisCheckResponseDto(
                    false,
                    resolved.Select(r => r.Definition.GetElementSymbol()!).ToList(),
                    false,
                    Array.Empty<SynthesisCandidateDto>(), Array.Empty<SynthesisCandidateDto>(),
                    "Lá Cân Bằng nguyên tử (CB-∞) đã chọn không hợp lệ hoặc không có trên tay.");
            }
        }

        var symbols = resolved.Select(r => r.Definition.GetElementSymbol()!).ToList();
        var uniqueSymbols = symbols.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (uniqueSymbols.Count != symbols.Count)
        {
            return new SynthesisCheckResponseDto(
                false, symbols, balanceCard is not null,
                Array.Empty<SynthesisCandidateDto>(), Array.Empty<SynthesisCandidateDto>(),
                "Theo quy ước game, chỉ cần chọn đúng 1 lá cho mỗi nguyên tố khác nhau (không cần chọn trùng cùng một nguyên tố; hợp chất phức tạp dùng thêm 1 lá CB-∞).");
        }

        var symbolSet = uniqueSymbols.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hasBalanceSelected = balanceCard is not null;
        var hasFreeSlotAfterSacrifice = actor.Board.HasFreeMonsterSlot || resolved.Any(m => m.Zone == CardZone.FieldMonster);

        var grouped = actor.ExtraDeck
            .Where(c => c.Definition.GetSynthesisRecipe() is not null)
            .GroupBy(c => c.Definition.CardCode);

        var validMatches = new List<SynthesisCandidateDto>();
        var blockedMatches = new List<SynthesisCandidateDto>();

        foreach (var group in grouped)
        {
            var compound = group.First().Definition;
            var recipe = compound.GetSynthesisRecipe()!;

            // Đối chiếu chính xác tập nguyên tố thành phần
            if (recipe.RequiredElements.Count != symbolSet.Count)
                continue;
            if (!recipe.RequiredElements.All(req => symbolSet.Contains(req)))
                continue;

            string? reason = null;
            if (rules.MaxSameCompoundOnField > 0 && CountSameCompoundOnField(actor, compound.CardCode) >= rules.MaxSameCompoundOnField)
                reason = $"Giới hạn trên sân: Bạn đã có 1 lá {compound.Name} ({compound.Formula}) trên sân (mỗi người chỉ được có tối đa {rules.MaxSameCompoundOnField} lá cùng tên trên sân tại một thời điểm).";
            else if (!hasFreeSlotAfterSacrifice)
                reason = $"Không còn ô đặt bài trống ({actor.Board.MaxMonsterSlots}/{actor.Board.MaxMonsterSlots} ô đầy) — hãy chọn ít nhất 1 nguyên liệu đang trên sân để giải phóng ô.";
            else if (recipe.RequiresHeating && !actor.HeatingActiveThisTurn)
                reason = $"Thiếu điều kiện phản ứng: cần kích hoạt bài phép Đun nóng (t°) trong lượt này để tổng hợp {compound.Formula}.";
            else if (recipe.RequiresBalanceCard && !hasBalanceSelected)
                reason = $"Hợp chất phức tạp ({compound.Formula}): cần chọn kèm 1 lá Cân Bằng nguyên tử (CB-∞) trên tay.";
            else if (!recipe.RequiresBalanceCard && hasBalanceSelected)
                reason = $"Hợp chất đơn giản / tổng hợp trực tiếp ({compound.Formula}): không cần dùng lá Cân Bằng nguyên tử (CB-∞).";

            var dto = new SynthesisCandidateDto(
                compound.CardCode,
                compound.Name,
                compound.Formula,
                compound.BaseAtk,
                compound.BaseDef,
                group.Count(),
                recipe.IsComplex,
                recipe.RequiresBalanceCard,
                recipe.RequiresHeating,
                reason is null,
                reason,
                recipe.RequiredElements,
                compound.ArtworkPath,
                compound.ChemicalClass,
                compound.EffectText);

            if (reason is null)
                validMatches.Add(dto);
            else
                blockedMatches.Add(dto);
        }

        string? errorMsg = null;
        if (validMatches.Count == 0)
        {
            if (blockedMatches.Count > 0)
            {
                var reasons = blockedMatches.Select(b => $"• {b.Name} ({b.Formula}): {b.UnavailableReason}").Take(4);
                errorMsg = "Nguyên liệu khớp công thức nhưng chưa đủ điều kiện tổng hợp:\n" + string.Join("\n", reasons);
            }
            else
            {
                errorMsg = $"Không có hợp chất hợp lệ nào được tạo từ tổ hợp [{string.Join(" + ", uniqueSymbols)}] trong dữ liệu hóa học chính thức. Vui lòng chọn lại nguyên liệu!";
            }
        }

        return new SynthesisCheckResponseDto(
            CanSynthesize: validMatches.Count > 0,
            SelectedElementSymbols: uniqueSymbols,
            HasBalanceSelected: hasBalanceSelected,
            ValidMatches: validMatches.OrderByDescending(v => v.BaseAtk).ThenBy(v => v.Name).ToList(),
            BlockedMatches: blockedMatches.OrderBy(b => b.IsComplex).ThenBy(b => b.Name).ToList(),
            ErrorMessage: errorMsg);
    }

    public SynthesisPlan ValidateAndPlan(
        PlayerMatchState actor,
        string recipeCardCode,
        IReadOnlyList<Guid> materialInstanceIds,
        Guid? balanceCardInstanceId,
        int? preferredSlotIndex,
        GameRulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(rules);

        if (string.IsNullOrWhiteSpace(recipeCardCode))
            throw new InsufficientSynthesisMaterialsException("Vui lòng chọn hợp chất muốn tổng hợp.");

        var extraCopy = actor.ExtraDeck.FirstOrDefault(c =>
            c.Definition.CardCode.Equals(recipeCardCode, StringComparison.OrdinalIgnoreCase));
        var recipe = extraCopy?.Definition.GetSynthesisRecipe();
        if (extraCopy is null || recipe is null)
            throw new InsufficientSynthesisMaterialsException($"Hợp chất '{recipeCardCode}' không có trong danh mục tổng hợp Extra Deck.");

        var compound = extraCopy.Definition;
        if (rules.MaxSameCompoundOnField > 0 && CountSameCompoundOnField(actor, compound.CardCode) >= rules.MaxSameCompoundOnField)
            throw new MatchRuleViolationException(
                $"Giới hạn trên sân: Bạn đã có 1 lá '{compound.Name} ({compound.Formula})' trên sân. Mỗi người chỉ được có tối đa {rules.MaxSameCompoundOnField} lá cùng tên trên sân tại một thời điểm.");

        if (recipe.RequiresHeating && !actor.HeatingActiveThisTurn)
            throw new InsufficientSynthesisMaterialsException($"Tổng hợp '{compound.Name} ({compound.Formula})' yêu cầu đã kích hoạt bài phép Đun nóng (t°) trong lượt này.");

        if (materialInstanceIds is null || materialInstanceIds.Count == 0)
            throw new InsufficientSynthesisMaterialsException("Cần chọn ít nhất 1 lá Nguyên tố cho mỗi nguyên tố thành phần.");

        if (materialInstanceIds.Distinct().Count() != materialInstanceIds.Count)
            throw new InsufficientSynthesisMaterialsException("Không được chọn trùng cùng một bản sao lá nguyên liệu.");

        var allowHand = !rules.SynthesisMaterialSource.Equals("FieldOnly", StringComparison.OrdinalIgnoreCase);
        var resolvedMaterials = new List<CardInstance>();

        foreach (var matId in materialInstanceIds)
        {
            var onField = actor.Board.FindMonster(matId);
            var inHand = allowHand ? actor.FindInHand(matId) : null;
            var card = onField ?? inHand;

            if (card is null)
                throw new InsufficientSynthesisMaterialsException("Nguyên liệu đã chọn không thuộc sân/tay hợp lệ của bạn.");

            if (!card.Definition.CanBeSynthesisMaterial() || string.IsNullOrWhiteSpace(card.Definition.GetElementSymbol()))
                throw new InsufficientSynthesisMaterialsException($"Lá '{card.Definition.Name}' không phải là lá Nguyên tố hợp lệ để tổng hợp.");

            resolvedMaterials.Add(card);
        }

        var providedSymbols = resolvedMaterials
            .Select(m => m.Definition.GetElementSymbol()!)
            .ToList();

        if (providedSymbols.Distinct(StringComparer.OrdinalIgnoreCase).Count() != providedSymbols.Count)
            throw new InsufficientSynthesisMaterialsException(
                $"Theo quy ước game, tổng hợp {compound.Formula} chỉ hiến tế đúng 1 lá cho mỗi nguyên tố khác nhau (không chọn trùng cùng nguyên tố).");

        var missingElements = recipe.RequiredElements
            .Where(req => !providedSymbols.Any(p => p.Equals(req, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (missingElements.Count > 0)
            throw new InsufficientSynthesisMaterialsException(
                $"Thiếu nguyên tố bắt buộc để tổng hợp {compound.Formula}: {string.Join(", ", missingElements)}. (Cân Bằng nguyên tử không thể thay thế nguyên tố vắng mặt).");

        var unexpectedElements = providedSymbols
            .Where(p => !recipe.RequiredElements.Any(req => req.Equals(p, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (unexpectedElements.Count > 0)
            throw new InsufficientSynthesisMaterialsException(
                $"Nguyên liệu dư thừa không thuộc công thức {compound.Formula}: {string.Join(", ", unexpectedElements)}.");

        if (resolvedMaterials.Count != recipe.RequiredElements.Count)
            throw new InsufficientSynthesisMaterialsException(
                $"Theo luật game, tổng hợp {compound.Formula} chỉ hiến tế đúng 1 lá cho mỗi nguyên tố khác nhau ({string.Join(" + ", recipe.RequiredElements)}).");

        CardInstance? balanceCard = null;
        if (recipe.RequiresBalanceCard)
        {
            if (!balanceCardInstanceId.HasValue)
                throw new InsufficientSynthesisMaterialsException(
                    $"'{compound.Name} ({compound.Formula})' là Hợp chất phức tạp — bắt buộc hiến tế thêm đúng 1 lá Cân Bằng nguyên tử (CB-∞).");

            balanceCard = actor.FindInHand(balanceCardInstanceId.Value);
            if (balanceCard is null || !balanceCard.Definition.IsBalanceWildcard())
                throw new InsufficientSynthesisMaterialsException("Lá Cân Bằng nguyên tử (CB-∞) đã chọn không hợp lệ hoặc không có trên tay.");
        }
        else if (balanceCardInstanceId.HasValue)
        {
            throw new InsufficientSynthesisMaterialsException(
                $"'{compound.Name} ({compound.Formula})' là Hợp chất đơn giản / tổng hợp trực tiếp — không cần dùng lá Cân Bằng nguyên tử (CB-∞).");
        }

        var fieldSlotFreed = resolvedMaterials.FirstOrDefault(m => m.Zone == CardZone.FieldMonster);
        int targetSlot;
        if (preferredSlotIndex.HasValue)
        {
            var idx = preferredSlotIndex.Value;
            if (idx < 0 || idx >= actor.Board.MaxMonsterSlots)
                throw new MatchRuleViolationException("Ô sân chỉ định không hợp lệ.");
            var occupant = actor.Board.MonsterSlots[idx].Occupant;
            if (occupant is not null && !resolvedMaterials.Contains(occupant))
                throw new MatchRuleViolationException($"Ô sân {idx + 1} đang bận và không nằm trong danh sách nguyên liệu hiến tế.");
            targetSlot = idx;
        }
        else if (actor.Board.HasFreeMonsterSlot)
        {
            targetSlot = actor.Board.MonsterSlots.First(s => !s.IsOccupied).SlotIndex;
        }
        else if (fieldSlotFreed is not null)
        {
            targetSlot = actor.Board.FindMonsterSlotIndex(fieldSlotFreed.InstanceId);
        }
        else
        {
            throw new MatchRuleViolationException($"Sân đấu đã đầy {actor.Board.MaxMonsterSlots} ô — cần chọn ít nhất 1 nguyên liệu trên sân để giải phóng vị trí.");
        }

        return new SynthesisPlan(compound, extraCopy, resolvedMaterials, balanceCard, targetSlot);
    }

    /// <summary>
    /// Thanh toán nguyên tử: chỉ trừ nguyên liệu & CB-∞ sau khi toàn bộ ValidateAndPlan thành công.
    /// Luật tổng hợp nhiều lần 1 loại thẻ bài: giữ lại bản mẫu trong Extra Deck để có thể tổng hợp lại sau khi lá cũ rời sân,
    /// đồng thời tạo bản sao thực thể mới lên sân (bị giới hạn tối đa MaxSameCompoundOnField = 1 lá cùng tên trên sân cùng lúc).
    /// </summary>
    public CardInstance ExecuteAtomic(PlayerMatchState actor, SynthesisPlan plan, BattlePosition position)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(plan);

        var recipe = plan.RecipeCard.GetSynthesisRecipe()
            ?? throw new InsufficientSynthesisMaterialsException($"Thẻ '{plan.RecipeCard.Name}' không phải hợp chất có công thức tổng hợp.");

        // Kiểm tra toàn bộ bất biến TRƯỚC khi sửa bất kỳ vùng bài nào (Atomic Precondition Guard -> 0 rollback rò rỉ)
        if (plan.SacrificedMaterials.Count == 0 || plan.SacrificedMaterials.Distinct().Count() != plan.SacrificedMaterials.Count)
            throw new InsufficientSynthesisMaterialsException("Danh sách nguyên liệu hiến tế không hợp lệ.");

        foreach (var mat in plan.SacrificedMaterials)
        {
            var stillOwned = actor.Board.FindMonster(mat.InstanceId) is not null || actor.FindInHand(mat.InstanceId) is not null;
            if (!stillOwned || !mat.Definition.CanBeSynthesisMaterial())
                throw new InsufficientSynthesisMaterialsException($"Nguyên liệu '{mat.Definition.Name}' không còn hợp lệ để hiến tế.");
        }

        if (plan.SacrificedBalanceCard is not null)
        {
            var balOwned = actor.FindInHand(plan.SacrificedBalanceCard.InstanceId);
            if (balOwned is null || !balOwned.Definition.IsBalanceWildcard())
                throw new InsufficientSynthesisMaterialsException("Lá Cân Bằng nguyên tử (CB-∞) không còn trên tay để hiến tế.");
        }

        if (plan.TargetMonsterSlotIndex < 0 || plan.TargetMonsterSlotIndex >= actor.Board.MaxMonsterSlots)
            throw new MatchRuleViolationException("Ô sân chỉ định để triệu hồi hợp chất không hợp lệ.");

        var currentOccupant = actor.Board.MonsterSlots[plan.TargetMonsterSlotIndex].Occupant;
        if (currentOccupant is not null && !plan.SacrificedMaterials.Contains(currentOccupant))
            throw new MatchRuleViolationException($"Ô sân số {plan.TargetMonsterSlotIndex + 1} đang bận và không được giải phóng trong kế hoạch tổng hợp.");

        var materialIds = plan.SacrificedMaterials.Select(m => m.InstanceId).ToList();

        foreach (var mat in plan.SacrificedMaterials)
            actor.SendToGraveyard(mat);

        if (plan.SacrificedBalanceCard is not null)
            actor.SendToGraveyard(plan.SacrificedBalanceCard);

        var summoned = new CardInstance(Guid.NewGuid(), actor.PlayerId, plan.RecipeCard, CardZone.FieldMonster);
        summoned.RecordSynthesisMaterials(materialIds);
        actor.Board.PlaceMonster(summoned, position, plan.TargetMonsterSlotIndex);

        if (recipe.RequiresHeating)
            actor.HeatingActiveThisTurn = false;

        return summoned;
    }

    public IReadOnlyList<SynthesisCandidateDto> ComputeAvailableSyntheses(PlayerMatchState actor, GameRulesConfig rules)
    {
        var allowHand = !rules.SynthesisMaterialSource.Equals("FieldOnly", StringComparison.OrdinalIgnoreCase);
        var availableMaterials = new List<CardInstance>(
            actor.Board.GetOccupiedMonsters().Where(c => c.Definition.CanBeSynthesisMaterial()));
        if (allowHand)
            availableMaterials.AddRange(actor.Hand.Where(c => c.Definition.CanBeSynthesisMaterial()));

        var availableSymbols = availableMaterials
            .Select(c => c.Definition.GetElementSymbol())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var hasBalance = actor.Hand.Any(c => c.Definition.IsBalanceWildcard());
        var fieldFull = !actor.Board.HasFreeMonsterSlot;
        var fieldSymbols = actor.Board.GetOccupiedMonsters()
            .Where(c => c.Definition.CanBeSynthesisMaterial())
            .Select(c => c.Definition.GetElementSymbol())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var grouped = actor.ExtraDeck
            .Where(c => c.Definition.GetSynthesisRecipe() is not null)
            .GroupBy(c => c.Definition.CardCode);

        var list = new List<SynthesisCandidateDto>();
        foreach (var group in grouped)
        {
            var compound = group.First().Definition;
            var recipe = compound.GetSynthesisRecipe()!;

            var missing = recipe.RequiredElements.Where(el => !availableSymbols.Contains(el)).ToList();
            if (missing.Count > 0)
                continue; // Chỉ gợi ý những hợp chất có đủ nguyên tố (tối ưu hiệu năng cho 188 hợp chất!)

            string? reason = null;
            if (rules.MaxSameCompoundOnField > 0 && CountSameCompoundOnField(actor, compound.CardCode) >= rules.MaxSameCompoundOnField)
                reason = $"Giới hạn trên sân: đã có 1 lá {compound.Name} ({compound.Formula}) trên sân (tối đa {rules.MaxSameCompoundOnField} lá cùng tên cùng lúc)";
            else if (recipe.RequiresHeating && !actor.HeatingActiveThisTurn)
                reason = "Cần kích hoạt Đun nóng (t°) trong lượt";
            else if (recipe.RequiresBalanceCard && !hasBalance)
                reason = "Cần 1 lá Cân Bằng nguyên tử (CB-∞) trên tay";
            else if (fieldFull && !recipe.RequiredElements.Any(el => fieldSymbols.Contains(el)))
                reason = $"Sân đầy {actor.Board.MaxMonsterSlots} ô và không có nguyên liệu trên sân để giải phóng";

            list.Add(new SynthesisCandidateDto(
                compound.CardCode,
                compound.Name,
                compound.Formula,
                compound.BaseAtk,
                compound.BaseDef,
                group.Count(),
                recipe.IsComplex,
                recipe.RequiresBalanceCard,
                recipe.RequiresHeating,
                reason is null,
                reason,
                recipe.RequiredElements,
                compound.ArtworkPath,
                compound.ChemicalClass,
                compound.EffectText));
        }

        return list.OrderByDescending(x => x.CanSynthesizeNow).ThenBy(x => x.IsComplex).ThenByDescending(x => x.BaseAtk).ThenBy(x => x.Name).ToList();
    }
}
