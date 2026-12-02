using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Decks;

public sealed record DeckEntry(CardDefinition Card, int Quantity);

/// <summary>
/// Định nghĩa bộ bài (Aggregation tới CardDefinition).
/// </summary>
public sealed class DeckDefinition
{
    public string DeckId { get; }
    public string Name { get; }
    public bool IsLockedStandard { get; }
    public IReadOnlyList<DeckEntry> MainDeckEntries { get; }
    public IReadOnlyList<DeckEntry> ExtraDeckEntries { get; }

    public int TotalMainCards => MainDeckEntries.Sum(e => e.Quantity);
    public int TotalExtraCards => ExtraDeckEntries.Sum(e => e.Quantity);

    public DeckDefinition(
        string deckId,
        string name,
        bool isLockedStandard,
        IEnumerable<DeckEntry> mainEntries,
        IEnumerable<DeckEntry> extraEntries)
    {
        if (string.IsNullOrWhiteSpace(deckId))
            throw new InvalidDeckException("DeckId không được rỗng.");

        DeckId = deckId.Trim();
        Name = name.Trim();
        IsLockedStandard = isLockedStandard;
        MainDeckEntries = mainEntries.ToList();
        ExtraDeckEntries = extraEntries.ToList();
    }

    public List<CardInstance> MaterializeMainDeck(Guid ownerPlayerId)
    {
        var list = new List<CardInstance>(TotalMainCards);
        foreach (var entry in MainDeckEntries)
        {
            for (var i = 0; i < entry.Quantity; i++)
                list.Add(new CardInstance(Guid.NewGuid(), ownerPlayerId, entry.Card, CardZone.MainDeck));
        }
        return list;
    }

    public List<CardInstance> MaterializeExtraDeck(Guid ownerPlayerId)
    {
        var list = new List<CardInstance>(TotalExtraCards);
        foreach (var entry in ExtraDeckEntries)
        {
            for (var i = 0; i < entry.Quantity; i++)
                list.Add(new CardInstance(Guid.NewGuid(), ownerPlayerId, entry.Card, CardZone.ExtraDeck));
        }
        return list;
    }
}

public interface IDeckProvider
{
    DeckDefinition GetStandardDeckV22();
    CardDefinition GetCardByCode(string cardCode);
    IReadOnlyList<CardDefinition> GetAllCards();
    QuestionDefinition GetQuestionByCode(string questionCode);
    IReadOnlyList<QuestionDefinition> GetAllQuestions();
}

/// <summary>
/// Kiểm định tính toàn vẹn Bộ bài đầy đủ 93 loại thẻ V2.2 (PA2):
/// 41 Main Deck (28 Nguyên tố [16 loại] + 6 Phép [5 loại] + 4 Bẫy [4 loại] + 3 Cân Bằng)
/// + 1 lá Thử Thách Hóa Học cố định dùng 5 lần/trận + 66 Extra Deck (đủ 66 Hợp chất).
/// </summary>
public sealed class DeckValidator
{
    public const int RequiredMainCount = 41;
    public const int RequiredExtraCount = 66;
    public const int RequiredElements = 28;
    public const int RequiredSpells = 6;
    public const int RequiredTraps = 4;
    public const int RequiredBalances = 3;
    public const int RequiredChallenges = 0;

    public void ValidateStandardDeck(DeckDefinition deck)
    {
        if (deck is null)
            throw new InvalidDeckException("Bộ bài chuẩn không được null.");

        if (deck.MainDeckEntries.Any(e => e.Quantity <= 0) || deck.ExtraDeckEntries.Any(e => e.Quantity <= 0))
            throw new InvalidDeckException("Số lượng bản sao của mỗi lá bài phải lớn hơn 0.");

        if (deck.TotalMainCards != RequiredMainCount)
            throw new InvalidDeckException($"Main Deck chuẩn V2.2 bắt buộc đúng {RequiredMainCount} lá (hiện có {deck.TotalMainCards}).");

        if (deck.TotalExtraCards != RequiredExtraCount)
            throw new InvalidDeckException($"Extra Deck chuẩn V2.2 bắt buộc đúng {RequiredExtraCount} lá (hiện có {deck.TotalExtraCards}).");

        if (deck.MainDeckEntries.Any(e => e.Card.DeckSection != DeckSection.MainDeck || e.Card.Category == CardCategory.Compound))
            throw new InvalidDeckException("Main Deck không được chứa lá Hợp chất (Extra Deck).");

        if (deck.ExtraDeckEntries.Any(e => e.Card.Category != CardCategory.Compound))
            throw new InvalidDeckException("Extra Deck chuẩn chỉ được chứa các lá Hợp chất.");

        var counts = deck.MainDeckEntries
            .GroupBy(e => e.Card.Category)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        AssertCategoryCount(counts, CardCategory.Element, RequiredElements, "Nguyên tố/đơn chất");
        AssertCategoryCount(counts, CardCategory.Spell, RequiredSpells, "Bài phép thường");
        AssertCategoryCount(counts, CardCategory.Trap, RequiredTraps, "Bài bẫy");
        AssertCategoryCount(counts, CardCategory.Balance, RequiredBalances, "Cân Bằng nguyên tử");
        AssertCategoryCount(counts, CardCategory.Challenge, RequiredChallenges, "Thử Thách");
    }

    private static void AssertCategoryCount(Dictionary<CardCategory, int> counts, CardCategory cat, int expected, string labelVi)
    {
        var actual = counts.GetValueOrDefault(cat, 0);
        if (actual != expected)
            throw new InvalidDeckException($"Cơ cấu Main Deck V2.2 sai ở nhóm {labelVi}: yêu cầu {expected}, thực tế {actual}.");
    }
}

/// <summary>
/// Thuật toán cốt lõi #3 (TV2): Fisher–Yates Shuffle O(N) tại server với IRandomProvider tiêm qua DI.
/// Đảm bảo bảo toàn tuyệt đối tập bản sao và xáo độc lập cho từng người chơi.
/// </summary>
public sealed class DeckShuffler
{
    public List<CardInstance> Shuffle(IReadOnlyList<CardInstance> sourceCards, IRandomProvider randomProvider)
    {
        ArgumentNullException.ThrowIfNull(sourceCards);
        ArgumentNullException.ThrowIfNull(randomProvider);

        var result = new List<CardInstance>(sourceCards);
        for (var i = result.Count - 1; i > 0; i--)
        {
            var j = randomProvider.NextInt(0, i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }

        // Bất biến bảo toàn số lượng bản sao sau khi xáo
        if (result.Count != sourceCards.Count)
            throw new InvalidDeckException("Lỗi bảo toàn số lượng thẻ sau khi xáo Fisher–Yates.");

        return result;
    }
}
