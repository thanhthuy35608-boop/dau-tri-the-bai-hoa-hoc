using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Patterns;

namespace ChemistryCardGame.Core.Decks;

public sealed class DeckCatalog
{
    private readonly Dictionary<string, CardDefinition> _cardsById;
    private readonly Dictionary<string, QuestionDataDto> _questionsById;

    public StandardDeckConfig StandardDeck { get; }
    public RuleConfig Rules { get; }
    public BalanceConfig Balance { get; }

    public DeckCatalog(
        ICardCatalogProvider provider,
        ICardFactory cardFactory)
    {
        Rules = provider.GetRuleConfig();
        Balance = provider.GetBalanceConfig();
        StandardDeck = provider.GetStandardDeckConfig();

        _cardsById = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var dto in provider.GetAllCards())
        {
            var def = cardFactory.Create(dto);
            _cardsById[def.CardId] = def;
        }

        _questionsById = provider.GetQuestions()
            .ToDictionary(q => q.QuestionId, q => q, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<CardDefinition> GetAllCards() => _cardsById.Values.OrderBy(c => c.OriginalCode).ToList().AsReadOnly();

    public CardDefinition GetRequiredCard(string cardId)
    {
        if (!_cardsById.TryGetValue(cardId, out var def))
            throw new InvalidCardDataException($"Không tìm thấy thẻ '{cardId}' trong danh mục.");
        return def;
    }

    public QuestionDataDto GetRequiredQuestion(string questionId)
    {
        if (!_questionsById.TryGetValue(questionId, out var q))
            throw new InvalidCardDataException($"Không tìm thấy câu hỏi '{questionId}'.");
        return q;
    }

    public (List<CardInstance> MainDeck, List<CardInstance> ExtraDeck) CreateStandardInstancesForPlayer(Guid playerId)
    {
        var main = new List<CardInstance>(Rules.MainDeckRequiredCount);
        foreach (var entry in StandardDeck.MainDeck)
        {
            var def = GetRequiredCard(entry.CardId);
            for (int i = 0; i < entry.Quantity; i++)
                main.Add(new CardInstance(Guid.NewGuid(), def, playerId, CardZone.MainDeck));
        }

        var extra = new List<CardInstance>(Rules.ExtraDeckRequiredCount);
        foreach (var entry in StandardDeck.ExtraDeck)
        {
            var def = GetRequiredCard(entry.CardId);
            for (int i = 0; i < entry.Quantity; i++)
                extra.Add(new CardInstance(Guid.NewGuid(), def, playerId, CardZone.ExtraDeck));
        }

        return (main, extra);
    }
}

public sealed class StandardDeckValidator
{
    public void Validate(
        IReadOnlyList<CardInstance> mainDeck,
        IReadOnlyList<CardInstance> extraDeck,
        StandardDeckConfig expected,
        RuleConfig rules)
    {
        if (mainDeck.Count != rules.MainDeckRequiredCount)
            throw new InvalidDeckException($"Main Deck chuẩn phải có đúng {rules.MainDeckRequiredCount} lá (hiện có {mainDeck.Count}).");
        if (extraDeck.Count != rules.ExtraDeckRequiredCount)
            throw new InvalidDeckException($"Extra Deck chuẩn phải có đúng {rules.ExtraDeckRequiredCount} lá (hiện có {extraDeck.Count}).");

        if (mainDeck.Any(c => !c.Definition.IsStandard) || extraDeck.Any(c => !c.Definition.IsStandard))
            throw new InvalidDeckException("Không được đưa thẻ dự phòng ngoài bộ chuẩn vào trận đấu 1v1.");

        ValidateCounts(mainDeck, expected.MainDeck, "Main Deck");
        ValidateCounts(extraDeck, expected.ExtraDeck, "Extra Deck");
    }

    private static void ValidateCounts(IReadOnlyList<CardInstance> actual, IReadOnlyList<DeckEntryConfig> expected, string label)
    {
        var grouped = actual.GroupBy(c => c.Definition.CardId)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        if (grouped.Count != expected.Count)
            throw new InvalidDeckException($"{label} không khớp số loại thẻ của bộ chuẩn V2.2.");

        foreach (var entry in expected)
        {
            if (!grouped.TryGetValue(entry.CardId, out int count) || count != entry.Quantity)
                throw new InvalidDeckException($"{label}: lá '{entry.Name}' yêu cầu {entry.Quantity} bản sao nhưng nhận {count}.");
        }
    }
}

public interface IDeckShuffler
{
    IReadOnlyList<CardInstance> Shuffle(IReadOnlyList<CardInstance> cards, IRandomProvider random);
}

/// <summary>
/// Server-side Fisher-Yates shuffle O(n). Guarantees uniform independent permutations per player.
/// </summary>
public sealed class DeckShuffler : IDeckShuffler
{
    public IReadOnlyList<CardInstance> Shuffle(IReadOnlyList<CardInstance> cards, IRandomProvider random)
    {
        var copy = cards.ToList();
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = random.NextInt(0, i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }
        return copy.AsReadOnly();
    }
}
