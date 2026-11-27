using System.Text.Json;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;

namespace ChemistryCardGame.Core.Tests.TestDoubles;

public sealed class SequenceRandomProvider : IRandomProvider
{
    private readonly Queue<int> _values;
    private int _fallback;

    public SequenceRandomProvider(params int[] values)
    {
        _values = new Queue<int>(values);
        _fallback = 0;
    }

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive) return minInclusive;
        if (_values.Count > 0)
        {
            int v = _values.Dequeue();
            return Math.Clamp(v, minInclusive, maxExclusive - 1);
        }
        int res = minInclusive + (_fallback % (maxExclusive - minInclusive));
        _fallback++;
        return res;
    }
}

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);

    public void AdvanceSeconds(double seconds) => UtcNow = UtcNow.AddSeconds(seconds);
}

public sealed class SpyMatchEventObserver : IMatchEventObserver
{
    public List<MatchDomainEvent> Events { get; } = new();

    public void OnMatchEvent(MatchDomainEvent domainEvent) => Events.Add(domainEvent);
}

public sealed class JsonFileCatalogProvider : ICardCatalogProvider
{
    private readonly CardCatalogData _cards;
    private readonly StandardDeckConfig _deck;
    private readonly QuestionBankData _questions;
    private readonly RuleConfig _rules;
    private readonly BalanceConfig _balance;

    public JsonFileCatalogProvider(string? dataDir = null)
    {
        var dir = dataDir ?? LocateDataDirectory();
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        _cards = JsonSerializer.Deserialize<CardCatalogData>(File.ReadAllText(Path.Combine(dir, "cards.json")), opts)!;
        _deck = JsonSerializer.Deserialize<StandardDeckConfig>(File.ReadAllText(Path.Combine(dir, "standard_deck_v2_2.json")), opts)!;
        _questions = JsonSerializer.Deserialize<QuestionBankData>(File.ReadAllText(Path.Combine(dir, "questions_v2_2.json")), opts)!;
        _rules = JsonSerializer.Deserialize<RuleConfig>(File.ReadAllText(Path.Combine(dir, "rules_v2_2.json")), opts)!;
        _balance = JsonSerializer.Deserialize<BalanceConfig>(File.ReadAllText(Path.Combine(dir, "balance_config.json")), opts)!;
    }

    public IReadOnlyList<CardDataDto> GetAllCards() => _cards.Cards.AsReadOnly();
    public StandardDeckConfig GetStandardDeckConfig() => _deck;
    public IReadOnlyList<QuestionDataDto> GetQuestions() => _questions.Questions.AsReadOnly();
    public RuleConfig GetRuleConfig() => _rules;
    public BalanceConfig GetBalanceConfig() => _balance;

    public static string LocateDataDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "data");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "cards.json")))
                return candidate;
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate 'data' directory from test runner path.");
    }
}

public static class TestMatchBuilder
{
    public static (RuleEngine Engine, DeckCatalog Catalog, IMatchEventPublisher Publisher, SpyMatchEventObserver Spy, FakeClock Clock) CreateEngine(
        IRandomProvider? random = null,
        IEnumerable<ICardEffectStrategy>? customEffects = null)
    {
        var provider = new JsonFileCatalogProvider();
        var catalog = new DeckCatalog(provider, new StandardCardFactory());
        var publisher = new MatchEventPublisher();
        var spy = new SpyMatchEventObserver();
        publisher.Subscribe(spy);
        var clock = new FakeClock();
        var effectFactory = new DefaultEffectFactory(customEffects);

        var engine = new RuleEngine(
            catalog,
            new StandardDeckValidator(),
            new DeckShuffler(),
            new SynthesisResolver(),
            new CombatResolver(),
            new EffectResolver(effectFactory),
            new QuestionResolver(),
            new TurnManager(),
            publisher,
            random ?? new SequenceRandomProvider(0));

        return (engine, catalog, publisher, spy, clock);
    }

    public static (RoomParticipant A, RoomParticipant B) CreateParticipants()
    {
        var a = new RoomParticipant(Guid.NewGuid(), "An", "avatar-player", "Đồng III", 1000, isReady: true);
        var b = new RoomParticipant(Guid.NewGuid(), "Bình", "avatar-opp", "Đồng III", 1000, isReady: true);
        return (a, b);
    }
}
