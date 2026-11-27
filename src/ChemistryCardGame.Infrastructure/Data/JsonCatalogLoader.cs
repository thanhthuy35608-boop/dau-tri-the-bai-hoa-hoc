using System.Text.Json;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Infrastructure.Data;

public sealed class JsonCatalogLoader : ICardCatalogProvider
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly CardCatalogData _cards;
    private readonly StandardDeckConfig _deck;
    private readonly QuestionBankData _questions;
    private readonly RuleConfig _rules;
    private readonly BalanceConfig _balance;

    public JsonCatalogLoader(string? dataDirectory = null)
    {
        var dir = ResolveDataDirectory(dataDirectory);
        _cards = LoadFile<CardCatalogData>(Path.Combine(dir, "cards.json"));
        _deck = LoadFile<StandardDeckConfig>(Path.Combine(dir, "standard_deck_v2_2.json"));
        _questions = LoadFile<QuestionBankData>(Path.Combine(dir, "questions_v2_2.json"));
        _rules = LoadFile<RuleConfig>(Path.Combine(dir, "rules_v2_2.json"));
        _balance = LoadFile<BalanceConfig>(Path.Combine(dir, "balance_config.json"));

        ValidateCatalog();
    }

    public IReadOnlyList<CardDataDto> GetAllCards() => _cards.Cards.AsReadOnly();
    public StandardDeckConfig GetStandardDeckConfig() => _deck;
    public IReadOnlyList<QuestionDataDto> GetQuestions() => _questions.Questions.AsReadOnly();
    public RuleConfig GetRuleConfig() => _rules;
    public BalanceConfig GetBalanceConfig() => _balance;

    private static T LoadFile<T>(string path)
    {
        if (!File.Exists(path))
            throw new InvalidCardDataException($"Thiếu tệp cấu hình dữ liệu bắt buộc: {Path.GetFileName(path)}");

        try
        {
            var json = File.ReadAllText(path);
            var parsed = JsonSerializer.Deserialize<T>(json, JsonOpts);
            return parsed ?? throw new InvalidCardDataException($"Không thể đọc nội dung JSON từ {Path.GetFileName(path)}");
        }
        catch (JsonException ex)
        {
            throw new InvalidCardDataException($"Lỗi định dạng JSON trong {Path.GetFileName(path)}: {ex.Message}");
        }
    }

    private void ValidateCatalog()
    {
        if (_cards.SchemaVersion != "2.2.0" || _deck.SchemaVersion != "2.2.0" || _questions.SchemaVersion != "2.2.0")
            throw new InvalidCardDataException("Phiên bản schema dữ liệu không phải 2.2.0.");
        if (_cards.Cards.Count == 0)
            throw new InvalidCardDataException("Danh sách thẻ trong cards.json không được rỗng.");
        if (_deck.MainDeck.Sum(e => e.Quantity) != _rules.MainDeckRequiredCount)
            throw new InvalidDeckException("Tổng số lá Main Deck trong standard_deck_v2_2.json không khớp cấu hình.");
        if (_deck.ExtraDeck.Sum(e => e.Quantity) != _rules.ExtraDeckRequiredCount)
            throw new InvalidDeckException("Tổng số lá Extra Deck trong standard_deck_v2_2.json không khớp cấu hình.");
    }

    public static string ResolveDataDirectory(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            var combined = Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath));
            if (Directory.Exists(combined))
                return combined;
        }

        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "data");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "cards.json")))
                return candidate;
            current = current.Parent;
        }

        current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "data");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "cards.json")))
                return candidate;
            current = current.Parent;
        }

        throw new InvalidCardDataException("Không tìm thấy thư mục dữ liệu tương đối 'data/'.");
    }
}
