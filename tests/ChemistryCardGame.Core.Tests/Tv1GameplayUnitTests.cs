using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Events;
using ChemistryCardGame.Core.Gameplay;
using Xunit;

namespace ChemistryCardGame.Core.Tests;

/// <summary>
/// Fake TV2 IDeckProvider dùng cho Unit Test độc lập phân hệ TV1 (không đọc đĩa / DB).
/// </summary>
public sealed class FakeDeckProvider : IDeckProvider
{
    private readonly Dictionary<string, CardDefinition> _cards = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuestionDefinition> _questions = new(StringComparer.OrdinalIgnoreCase);
    private readonly DeckDefinition _standardDeck;

    public FakeDeckProvider()
    {
        var factory = new CardFactory();
        void Add(RawCardRecord r) => _cards[r.CardCode] = factory.Create(r);

        // 16 Nguyên tố đầy đủ PA2 (tổng 28 lá)
        Add(El(1, "Hiđro", "H", 300, 300, 3));
        Add(El(2, "Oxi", "O", 700, 500, 3));
        Add(El(3, "Cacbon", "C", 500, 700, 2));
        Add(El(4, "Natri", "Na", 800, 300, 2));
        Add(El(5, "Clo", "Cl", 700, 500, 2));
        Add(El(6, "Magiê", "Mg", 700, 500, 2));
        Add(El(7, "Nhôm", "Al", 700, 700, 2));
        Add(El(8, "Kẽm", "Zn", 700, 500, 2));
        Add(El(9, "Sắt", "Fe", 700, 700, 2));
        Add(El(10, "Đồng", "Cu", 500, 900, 2));
        Add(El(11, "Bạc", "Ag", 500, 900, 1));
        Add(El(12, "Vàng", "Au", 500, 1000, 1));
        Add(El(13, "Lưu huỳnh", "S", 500, 400, 1));
        Add(El(14, "Canxi", "Ca", 800, 400, 1));
        Add(El(15, "Nitơ", "N", 400, 700, 1));
        Add(El(16, "Crom", "Cr", 700, 800, 1));

        // 5 Phép đầy đủ (1+2+1+1+1 = 6)
        Add(Sp(17, "Đun nóng", "t°", 1));
        Add(Sp(18, "Axit loãng", "HCl loãng", 2));
        Add(Sp(19, "Điện phân", "Điện phân", 1));
        Add(Sp(20, "Quỳ tím", "Chỉ thị", 1));
        Add(Sp(21, "Sơn bảo vệ", "Sơn", 1));

        // 4 Bẫy (1+1+1+1 = 4)
        Add(Tr(22, "Trung hòa", "Axit + Bazơ", 1));
        Add(Tr(23, "Ngăn gỉ", "O₂ / H₂O", 1));
        Add(Tr(24, "Kết tủa", "↓", 1));
        Add(Tr(25, "Bảo toàn nguyên tử", "Định luật", 1));

        // 3 Cân Bằng
        Add(new RawCardRecord("HC22-036", 36, "MainDeck", "Balance", "Bài phép – Cân Bằng", "Cân Bằng nguyên tử", "CB-∞", 0, 0, 3, true, "III", "Bù nguyên tử", "Kiến thức", "Cân bằng", "", null, null, ""));

        // 1 lá Thử Thách cố định (dùng 5 lần/trận, không nằm trong chồng rút Main Deck)
        Add(Ch(37, "Thử Thách Hóa Học", null, 0));

        // 10 Hợp chất cốt lõi + 56 Hợp chất mở rộng = 66 lá Extra Deck PA2
        Add(Cp(26, "Nước", "H₂O", 900, 1200, 1, new() { ["H"] = 2, ["O"] = 1 }, false));
        Add(Cp(27, "Muối ăn", "NaCl", 1000, 1000, 1, new() { ["Na"] = 1, ["Cl"] = 1 }, false));
        Add(Cp(28, "Khí cacbonic", "CO₂", 800, 1100, 1, new() { ["C"] = 1, ["O"] = 2 }, false));
        Add(Cp(29, "Magiê oxit", "MgO", 1000, 1000, 1, new() { ["Mg"] = 1, ["O"] = 1 }, true));
        Add(Cp(30, "Sắt(III) oxit", "Fe₂O₃", 1000, 1300, 1, new() { ["Fe"] = 2, ["O"] = 3 }, false));
        Add(Cp(31, "Axit clohiđric", "HCl", 1200, 700, 1, new() { ["H"] = 1, ["Cl"] = 1 }, false));
        Add(Cp(32, "Natri hiđroxit", "NaOH", 1100, 900, 1, new() { ["Na"] = 1, ["O"] = 1, ["H"] = 1 }, false));
        Add(Cp(33, "Canxi cacbonat", "CaCO₃", 900, 1300, 1, new() { ["Ca"] = 1, ["C"] = 1, ["O"] = 3 }, false));
        Add(Cp(34, "Đồng(II) sunfat", "CuSO₄", 1000, 1000, 1, new() { ["Cu"] = 1, ["S"] = 1, ["O"] = 4 }, false));
        Add(Cp(35, "Canxi hiđroxit", "Ca(OH)₂", 1000, 1100, 1, new() { ["Ca"] = 1, ["O"] = 2, ["H"] = 2 }, false));
        for (var id = 49; id <= 104; id++)
        {
            Add(Cp(id, $"Hợp chất mở rộng #{id}", "H₂O", 1000, 1000, 1, new() { ["H"] = 2, ["O"] = 1 }, false));
        }

        for (var i = 1; i <= 52; i++)
        {
            var code = $"Q-{i:000}";
            _questions[code] = new QuestionDefinition(
                code, i, $"Thử thách #{i}", $"Câu hỏi thử thách #{i}?",
                new Dictionary<string, string> { ["A"] = "Đáp án đúng", ["B"] = "Sai 1", ["C"] = "Sai 2", ["D"] = "Sai 3" },
                "A", "Giải thích chuẩn THCS.", 20, 300, true, "HC22-037");
        }

        var mainEntries = _cards.Values.Where(c => c.DeckSection == DeckSection.MainDeck && c.StandardQuantity > 0)
            .Select(c => new DeckEntry(c, c.StandardQuantity)).ToList();
        var extraEntries = _cards.Values.Where(c => c.DeckSection == DeckSection.ExtraDeck && c.StandardQuantity > 0)
            .Select(c => new DeckEntry(c, c.StandardQuantity)).ToList();
        _standardDeck = new DeckDefinition("StandardDeckV2_2", "Bộ chuẩn V2.2", true, mainEntries, extraEntries);
    }

    public DeckDefinition GetStandardDeckV22() => _standardDeck;
    public CardDefinition GetCardByCode(string cardCode) => _cards[cardCode];
    public IReadOnlyList<CardDefinition> GetAllCards() => _cards.Values.ToList();
    public QuestionDefinition GetQuestionByCode(string questionCode) => _questions[questionCode];
    public IReadOnlyList<QuestionDefinition> GetAllQuestions() => _questions.Values.ToList();

    private static RawCardRecord El(int id, string name, string sym, int atk, int def, int qty) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Element", "Nguyên tố / đơn chất", name, sym, atk, def, qty, qty > 0, "I", "Hiệu ứng", "Kiến thức", "Nguyên tố", "", null, null, "");
    private static RawCardRecord Sp(int id, string name, string sym, int qty) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Spell", "Bài phép", name, sym, 0, 0, qty, qty > 0, "II", "Hiệu ứng phép", "Kiến thức", "Phép", "", null, null, "");
    private static RawCardRecord Tr(int id, string name, string sym, int qty) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Trap", "Bài bẫy", name, sym, 0, 0, qty, qty > 0, "II", "Hiệu ứng bẫy", "Kiến thức", "Bẫy", "", null, null, "");
    private static RawCardRecord Ch(int id, string name, string? qCode, int qty) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Challenge", "Bài phép – Thử Thách", name, "ABCD", 0, 0, qty, qty > 0, "II", "Câu hỏi 20s", "Kiến thức", "Thử thách", "", qCode, null, "");
    private static RawCardRecord Cp(int id, string name, string formula, int atk, int def, int qty, Dictionary<string, int> counts, bool heat) =>
        new($"HC22-{id:D3}", id, "ExtraDeck", "Compound", "Hợp chất", name, formula, atk, def, qty, qty > 0, "II", "Hiệu ứng hợp chất", "Kiến thức", "Hợp chất", "", null, new RawSynthesisData(formula, counts, heat), "");
}

/// <summary>
/// Spy Observer thay thế TV2 SignalR Notifier khi kiểm thử độc lập TV1.
/// </summary>
public sealed class SpyMatchObserver : IMatchObserver
{
    public List<IGameEvent> Events { get; } = new();
    public void OnGameEvent(IGameEvent gameEvent) => Events.Add(gameEvent);
}

public sealed class CustomDemoOcpEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-001";
    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        ctx.SourceCard.AddModifier(new StatModifier("OCP_TEST", "+100 ATK (OCP)", 100, 0, 1));
        return new EffectExecutionResult(true, "Custom OCP Handler đã chạy thành công.");
    }
}

public sealed class Tv1GameplayUnitTests
{
    private readonly FakeDeckProvider _deck = new();
    private readonly GameRulesConfig _rules = GameRulesConfig.DefaultV22();
    private readonly ManualClockProvider _clock = new(new DateTime(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc));

    private (RuleEngine Engine, MatchSession Session, SpyMatchObserver Spy, Guid P1, Guid P2) CreateTestMatch(int seed = 42)
    {
        var publisher = new MatchEventPublisher();
        var spy = new SpyMatchObserver();
        publisher.Subscribe(spy);
        var engine = new RuleEngine(
            _deck, new DeckValidator(), new DeckShuffler(),
            new SynthesisResolver(), new CombatResolver(), new EffectResolver(),
            new QuestionResolver(), new SeededRandomProvider(seed), publisher);

        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var session = engine.StartStandardMatch(
            Guid.NewGuid(), null, MatchMode.PrivateRoom,
            (p1, "Người chơi 1", "avatar-player", "Đồng III", 1000, false),
            (p2, "Người chơi 2", "avatar-opponent", "Đồng III", 1000, false),
            _rules, _clock.UtcNow, forcedFirstPlayerId: p1);
        return (engine, session, spy, p1, p2);
    }

    private CardInstance GiveHandCard(MatchSession s, Guid playerId, string cardCode)
    {
        var inst = new CardInstance(Guid.NewGuid(), playerId, _deck.GetCardByCode(cardCode), CardZone.Hand);
        s.GetPlayer(playerId).Hand.Add(inst);
        return inst;
    }

    private CardInstance PutOnField(MatchSession s, Guid playerId, string cardCode, BattlePosition pos = BattlePosition.Attack)
    {
        var inst = new CardInstance(Guid.NewGuid(), playerId, _deck.GetCardByCode(cardCode), CardZone.FieldMonster);
        s.GetPlayer(playerId).Board.PlaceMonster(inst, pos);
        return inst;
    }

    [Fact]
    public void UT_TV1_01_ParseChemicalFormula_HandlesParenthesesAndClassifiesSimpleVsComplex()
    {
        var water = SynthesisResolver.ParseChemicalFormula("H₂O");
        var caoh2 = SynthesisResolver.ParseChemicalFormula("Ca(OH)₂");
        var al2so43 = SynthesisResolver.ParseChemicalFormula("Al₂(SO₄)₃");

        Assert.Equal(2, water["H"]);
        Assert.Equal(1, water["O"]);
        Assert.False(SynthesisResolver.IsComplexFormula(water));

        Assert.Equal(1, caoh2["Ca"]);
        Assert.Equal(2, caoh2["O"]);
        Assert.Equal(2, caoh2["H"]);
        Assert.True(SynthesisResolver.IsComplexFormula(caoh2));

        Assert.Equal(2, al2so43["Al"]);
        Assert.Equal(3, al2so43["S"]);
        Assert.Equal(12, al2so43["O"]);
        Assert.True(SynthesisResolver.IsComplexFormula(al2so43));
    }

    [Fact]
    public void UT_TV1_02_SimpleSynthesis_H2O_SucceedsWithoutBalance_AndRejectsBalanceCard()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        var h = GiveHandCard(session, p1, "HC22-001");
        var o = GiveHandCard(session, p1, "HC22-002");
        var cb = GiveHandCard(session, p1, "HC22-036");

        // Cấm dùng CB-∞ cho hợp chất đơn giản H2O
        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-026", [h.InstanceId, o.InstanceId], cb.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        // Atomic rollback: 0 lá bị mất sau lỗi
        Assert.Contains(h, session.Player1.Hand);
        Assert.Contains(o, session.Player1.Hand);
        Assert.Contains(cb, session.Player1.Hand);

        // Không dùng CB-∞ -> thành công
        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-026", [h.InstanceId, o.InstanceId], null, BattlePosition.Defense, null), _clock.UtcNow);
        Assert.True(session.Player1.Board.HasMonsterWithSourceId(26));
        Assert.Contains(h, session.Player1.Graveyard);
        Assert.Contains(o, session.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_03_ComplexSynthesis_Fe2O3_RequiresBalance_AndCannotReplaceMissingElement()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        var fe = GiveHandCard(session, p1, "HC22-009");
        var o = GiveHandCard(session, p1, "HC22-002");
        var cb = GiveHandCard(session, p1, "HC22-036");

        // Thiếu CB-∞ -> thất bại
        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-030", [fe.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow));

        // Có CB-∞ nhưng thiếu O -> thất bại (CB-∞ không thay thế nguyên tố vắng mặt!)
        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-030", [fe.InstanceId], cb.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        // Đủ Fe + O + CB-∞ -> thành công
        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-030", [fe.InstanceId, o.InstanceId], cb.InstanceId, BattlePosition.Defense, null), _clock.UtcNow);
        Assert.True(session.Player1.Board.HasMonsterWithSourceId(30));
        Assert.Contains(cb, session.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_04_MgOSynthesis_RequiresHeatingSpellActiveInCurrentTurn()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        var mg = GiveHandCard(session, p1, "HC22-006");
        var o = GiveHandCard(session, p1, "HC22-002");
        var heat = GiveHandCard(session, p1, "HC22-017");

        // Chưa bật Đun nóng -> lỗi
        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-029", [mg.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow));

        // Bật Đun nóng rồi tổng hợp MgO -> thành công + tiêu hao cờ Đun nóng
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, heat.InstanceId, null), _clock.UtcNow);
        Assert.True(session.Player1.HeatingActiveThisTurn);

        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-029", [mg.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow);
        Assert.True(session.Player1.Board.HasMonsterWithSourceId(29));
        Assert.False(session.Player1.HeatingActiveThisTurn);
    }

    private void AdvanceTurnClean(RuleEngine engine, MatchSession session, Guid currentPlayerId)
    {
        // Đảm bảo lượt test kế tiếp rút lá thường khi test các cơ chế không phải Thử Thách
        var nextPlayer = session.GetOpponent(currentPlayerId);
        if (nextPlayer.MainDeck.Count > 1 && nextPlayer.MainDeck[0].Definition is ChallengeCard)
        {
            var nonChallengeIdx = nextPlayer.MainDeck.FindIndex(c => c.Definition is not ChallengeCard);
            if (nonChallengeIdx > 0)
            {
                (nextPlayer.MainDeck[0], nextPlayer.MainDeck[nonChallengeIdx]) =
                    (nextPlayer.MainDeck[nonChallengeIdx], nextPlayer.MainDeck[0]);
            }
        }
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), currentPlayerId), _clock.UtcNow);
        if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved)
        {
            var wrongKey = session.ActiveChallenge.CorrectDisplayKey == "A" ? "B" : "A";
            engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), session.ActiveChallenge.PlayerId, wrongKey), _clock.UtcNow);
        }
    }

    [Fact]
    public void UT_TV1_05_CombatResolver_AtkVsAtk_HigherWinsAndEqualDestroysBoth()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1); // Lượt 2 (P2)
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack); // 800 ATK
        var p1H = PutOnField(session, p1, "HC22-001", BattlePosition.Attack);  // 300 ATK

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1H.InstanceId), _clock.UtcNow);
        Assert.Equal(3500, session.Player1.LifePoints.CurrentLp);
        Assert.Contains(p1H, session.Player1.Graveyard);

        // Quy định tấn công 1 lần/lượt -> chuyển vòng lượt mới cho P2 để test tình huống hòa chỉ số
        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // Hòa ATK (700 vs 700) -> hủy cả 2, 0 sát thương
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        var p1Al = PutOnField(session, p1, "HC22-007", BattlePosition.Attack);
        var lp1Before = session.Player1.LifePoints.CurrentLp;
        var lp2Before = session.Player2.LifePoints.CurrentLp;

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, p1Al.InstanceId), _clock.UtcNow);
        Assert.Equal(lp1Before, session.Player1.LifePoints.CurrentLp);
        Assert.Equal(lp2Before, session.Player2.LifePoints.CurrentLp);
        Assert.Contains(p2Fe, session.Player2.Graveyard);
        Assert.Contains(p1Al, session.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_06_CombatResolver_AtkVsDef_PierceAndReflectDamage()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1); // Lượt 2 (P2)

        // ATK 800 > DEF 300 -> hủy lá Thủ và trừ 500 LP đối thủ
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack);
        var p1H = PutOnField(session, p1, "HC22-001", BattlePosition.Defense);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1H.InstanceId), _clock.UtcNow);
        Assert.Equal(3500, session.Player1.LifePoints.CurrentLp);
        Assert.Contains(p1H, session.Player1.Graveyard);

        // Sang lượt kế tiếp của P2 (vì quy định tối đa 1 lần tấn công / lượt)
        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // ATK 300 < DEF 900 -> phản 600 LP vào người tấn công, lật ngửa lá Thủ, không hủy lá nào
        var p2H = PutOnField(session, p2, "HC22-001", BattlePosition.Attack);
        var p1Cu = PutOnField(session, p1, "HC22-010", BattlePosition.Defense);
        Assert.True(p1Cu.IsFaceDown);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2H.InstanceId, p1Cu.InstanceId), _clock.UtcNow);
        Assert.Equal(3400, session.Player2.LifePoints.CurrentLp);
        Assert.False(p1Cu.IsFaceDown); // Đã bị lật ngửa sau khi bị tấn công!
        Assert.NotNull(session.Player2.Board.FindMonster(p2H.InstanceId));
        Assert.NotNull(session.Player1.Board.FindMonster(p1Cu.InstanceId));
    }

    [Fact]
    public void UT_TV1_07_SodiumRule_CannotTargetWater_AndGets300BonusOnDirectAttack()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1); // Lượt 2 (P2)
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack); // 800 ATK
        var p1Water = PutOnField(session, p1, "HC22-026", BattlePosition.Defense); // H2O

        // Cấm chọn H2O làm mục tiêu
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1Water.InstanceId), _clock.UtcNow));

        // Khi đối thủ chỉ có H2O -> Natri được tấn công trực tiếp (800 + 300 = 1100 LP)
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, null), _clock.UtcNow);
        Assert.Equal(2900, session.Player1.LifePoints.CurrentLp);
    }

    [Fact]
    public void UT_TV1_08_DiluteAcid_AluminumReduction_ZincReflect_NobleRejected_NeutralizeTrapBlocks()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        var p2Cu = PutOnField(session, p2, "HC22-010"); // Đồng đứng sau H
        var p2Al = PutOnField(session, p2, "HC22-007"); // Nhôm giảm 200 LP
        var p2Zn = PutOnField(session, p2, "HC22-008"); // Kẽm phản 200 LP
        var acid1 = GiveHandCard(session, p1, "HC22-018");

        // Cấm dùng Axit loãng lên Đồng (Cu)
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid1.InstanceId, p2Cu.InstanceId), _clock.UtcNow));

        // Dùng lên Nhôm -> chỉ mất 300 - 200 = 100 LP
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid1.InstanceId, p2Al.InstanceId), _clock.UtcNow);
        Assert.Equal(3900, session.Player2.LifePoints.CurrentLp);

        // Sang lượt P1 tiếp theo: dùng lên Kẽm -> P2 mất 300 LP và P1 chịu 200 LP phản hồi
        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        var acid2 = GiveHandCard(session, p1, "HC22-018");
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid2.InstanceId, p2Zn.InstanceId), _clock.UtcNow);
        Assert.Equal(3600, session.Player2.LifePoints.CurrentLp);
        Assert.Equal(3800, session.Player1.LifePoints.CurrentLp);

        // Kiểm tra Bẫy Trung hòa (HC22-022) + NaOH trên sân P2 hóa giải Axit loãng
        AdvanceTurnClean(engine, session, p1);
        session.Player2.Board.RemoveMonster(p2Cu.InstanceId);
        PutOnField(session, p2, "HC22-032"); // NaOH
        var trap = GiveHandCard(session, p2, "HC22-022");
        engine.ExecuteCommand(session, new SetTrapCommand(Guid.NewGuid(), p2, trap.InstanceId), _clock.UtcNow);
        AdvanceTurnClean(engine, session, p2);

        var acid3 = GiveHandCard(session, p1, "HC22-018");
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid3.InstanceId, p2Zn.InstanceId), _clock.UtcNow);
        Assert.Equal(3600, session.Player2.LifePoints.CurrentLp); // Không mất thêm LP!
        Assert.Empty(session.Player2.Board.GetOccupiedSpellTraps());
    }

    [Fact]
    public void UT_TV1_09_Electrolysis_ReturnsCompoundToExtraAndExactMaterialsToHand()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        var h = GiveHandCard(session, p1, "HC22-001");
        var o = GiveHandCard(session, p1, "HC22-002");
        var elec = GiveHandCard(session, p1, "HC22-019");

        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-026", [h.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow);
        var water = session.Player1.Board.GetOccupiedMonsters().Single(c => c.Definition.SourceCardId == 26);

        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, elec.InstanceId, water.InstanceId), _clock.UtcNow);
        Assert.Null(session.Player1.Board.FindMonster(water.InstanceId));
        Assert.Contains(water, session.Player1.ExtraDeck);
        Assert.Contains(h, session.Player1.Hand);
        Assert.Contains(o, session.Player1.Hand);
    }

    [Fact]
    public void UT_TV1_10_ChallengeQuestion_ShufflesAndHidesAnswer_Caps5000Lp_Enforces20sAndLimits()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        session.Player1.LifePoints.Restore(4850);
        var ch1 = GiveHandCard(session, p1, "HC22-037");

        engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, ch1.InstanceId), _clock.UtcNow);
        Assert.Equal(TurnPhase.ChallengePending, session.Turn.CurrentState.Phase);
        var snap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        Assert.NotNull(snap.ActiveChallenge);
        Assert.Equal(4, snap.ActiveChallenge!.ShuffledOptions.Count);

        // Chặn đánh bài khi đang chờ trả lời câu hỏi (State Pattern Guard)
        var el = GiveHandCard(session, p1, "HC22-001");
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new PlayElementCommand(Guid.NewGuid(), p1, el.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        // Trả lời đúng -> hồi LP nhưng kẹp trần 5.000 LP
        var correctKey = session.ActiveChallenge!.CorrectDisplayKey;
        engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), p1, correctKey), _clock.UtcNow);
        Assert.Equal(5000, session.Player1.LifePoints.CurrentLp);
        Assert.Equal(TurnPhase.Action, session.Turn.CurrentState.Phase);

        // Giới hạn tối đa 1 lá Thử Thách mỗi lượt khi kích hoạt tay
        var ch2 = GiveHandCard(session, p1, "HC22-037");
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, ch2.InstanceId), _clock.UtcNow));

        // Sang lượt sau và quá 20s -> 0 thưởng, không trừ LP
        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, ch2.InstanceId), _clock.UtcNow);
        _clock.Advance(TimeSpan.FromSeconds(21));
        engine.ProcessTimeouts(session, _clock.UtcNow);
        Assert.Null(session.ActiveChallenge);
        Assert.True(session.LastChallengeOutcome!.TimedOut);
        Assert.Equal(5000, session.Player1.LifePoints.CurrentLp);
    }

    [Fact]
    public void UT_TV1_15_MaxOneAttackPerTurn_RejectsSecondAttackAndPopulatesCombatClash()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1); // Lượt 2 (P2)
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack); // 800 ATK
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack); // 700 ATK
        var p1H = PutOnField(session, p1, "HC22-001", BattlePosition.Attack);  // 300 ATK

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1H.InstanceId), _clock.UtcNow);
        Assert.Equal(1, session.Player2.AttacksUsedThisTurn);
        Assert.NotNull(session.LastCombatClash);
        Assert.Equal("HC22-004", session.LastCombatClash!.AttackerCard.CardCode);
        Assert.Equal("HC22-001", session.LastCombatClash.DefenderCard.CardCode);
        Assert.Equal(500, session.LastCombatClash.DamageToDefenderLp);
        Assert.Equal(3500, session.LastCombatClash.DefenderRemainingLp);

        // Lá thứ 2 trên sân cũng bị chặn vì quy định tấn công 1 lần/lượt
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, null), _clock.UtcNow));
    }

    [Fact]
    public void UT_TV1_16_FaceDownDefense_HidesCardFromOpponentUntilAttackedOrFlipped()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        var cu = GiveHandCard(session, p1, "HC22-010");
        engine.ExecuteCommand(session, new PlayElementCommand(Guid.NewGuid(), p1, cu.InstanceId, BattlePosition.Defense, 0), _clock.UtcNow);

        Assert.True(cu.IsFaceDown);
        // Đối thủ nhìn thấy bài úp HIDDEN (không biết tên, công thức hay chỉ số)
        var oppSnap = session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver);
        var oppSeenCard = oppSnap.Opponent.MonsterSlots[0].Card!;
        Assert.True(oppSeenCard.IsFaceDown);
        Assert.Equal("HIDDEN", oppSeenCard.CardCode);
        Assert.Equal(0, oppSeenCard.EffectiveDef);

        // Chủ sở hữu vẫn nhìn thấy bài của mình kèm cờ IsFaceDown = true
        var mySnap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        var mySeenCard = mySnap.Viewer.MonsterSlots[0].Card!;
        Assert.True(mySeenCard.IsFaceDown);
        Assert.Equal("HC22-010", mySeenCard.CardCode);
        Assert.Equal(900, mySeenCard.EffectiveDef);

        // Lật sang thế Công -> IsFaceDown = false, đối thủ nhìn thấy rõ
        engine.ExecuteCommand(session, new ChangePositionCommand(Guid.NewGuid(), p1, cu.InstanceId), _clock.UtcNow);
        Assert.False(cu.IsFaceDown);
        var oppSnapAfter = session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver);
        Assert.Equal("HC22-010", oppSnapAfter.Opponent.MonsterSlots[0].Card!.CardCode);
    }

    [Fact]
    public void UT_TV1_17_FiveSpellTrapSlots_AllowUpToFiveTrapsAndRejectSixth()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        Assert.Equal(5, session.Player1.Board.MaxSpellTrapSlots);
        Assert.Equal(5, session.Player1.Board.SpellTrapSlots.Count);

        for (var i = 0; i < 5; i++)
        {
            var trap = GiveHandCard(session, p1, "HC22-022");
            session.Player1.Board.PlaceSpellTrap(trap, faceDown: true, i);
        }

        Assert.Equal(5, session.Player1.Board.OccupiedSpellTrapCount);
        Assert.False(session.Player1.Board.HasFreeSpellTrapSlot);
        var sixth = GiveHandCard(session, p1, "HC22-023");
        Assert.Throws<MatchRuleViolationException>(() => session.Player1.Board.PlaceSpellTrap(sixth, faceDown: true));
    }

    [Fact]
    public void UT_TV1_18_DedicatedChallengeCard_AlwaysAvailableFor5UsesPerMatchAndRewardsLp()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        Assert.NotNull(session.Player1.DedicatedChallengeCard);
        Assert.NotNull(session.Player2.DedicatedChallengeCard);

        // Dùng lá Thử Thách cố định đủ 5 lần qua 5 lượt của P1, không đưa vào Mộ, lần 6 bị chặn!
        for (var use = 1; use <= 5; use++)
        {
            session.Player1.LifePoints.Restore(4000);
            engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, Guid.Empty), _clock.UtcNow);
            Assert.Equal(TurnPhase.ChallengePending, session.Turn.CurrentState.Phase);
            Assert.NotNull(session.ActiveChallenge);
            Assert.StartsWith("Q-", session.ActiveChallenge!.Question.QuestionCode);

            var correctKey = session.ActiveChallenge.CorrectDisplayKey;
            engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), p1, correctKey), _clock.UtcNow);
            Assert.Equal(4300, session.Player1.LifePoints.CurrentLp);
            Assert.Equal(use, session.Player1.ChallengesUsedThisMatch);
            Assert.DoesNotContain(session.Player1.DedicatedChallengeCard!, session.Player1.Graveyard);

            if (use < 5)
            {
                AdvanceTurnClean(engine, session, p1);
                AdvanceTurnClean(engine, session, p2);
            }
        }

        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        // Lần thứ 6 vượt mức 5 lần/trận -> bị chặn
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, Guid.Empty), _clock.UtcNow));
    }

    [Fact]
    public void UT_TV1_11_TurnPhaseGuards_BlockTurn1Attack_AndPostAttackPositionChange()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        var na = PutOnField(session, p1, "HC22-004", BattlePosition.Attack);

        // Cấm tấn công Lượt 1
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p1, na.InstanceId, null), _clock.UtcNow));

        // Sang Lượt 2 (P2) -> tấn công trực tiếp rồi thử đổi thế -> bị Guard chặn
        AdvanceTurnClean(engine, session, p1);
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, na.InstanceId), _clock.UtcNow);
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ChangePositionCommand(Guid.NewGuid(), p2, p2Fe.InstanceId), _clock.UtcNow));
    }

    [Fact]
    public void UT_TV1_12_WinConditions_LpZero_DeckOut_And30MinTieBreak()
    {
        // Case A: Hết 30 phút -> hòa LP so tổng ATK trên sân
        var (engine, session, _, p1, p2) = CreateTestMatch();
        PutOnField(session, p1, "HC22-004", BattlePosition.Attack); // 800 ATK
        PutOnField(session, p2, "HC22-001", BattlePosition.Attack); // 300 ATK
        _clock.Advance(TimeSpan.FromMinutes(30));

        var changed = engine.ProcessTimeouts(session, _clock.UtcNow);
        Assert.True(changed);
        Assert.Equal(MatchStatus.Finished, session.Status);
        Assert.Equal(MatchEndReason.MatchTimeLimit, session.EndReason);
        Assert.Equal(p1, session.WinnerPlayerId);

        // Case B: Deck-out -> người có LP cao hơn thắng
        var (e2, s2, _, a, b) = CreateTestMatch();
        s2.Player2.MainDeck.Clear();
        s2.Player2.LifePoints.ApplyDamage(500); // P1: 4000 vs P2: 3500
        e2.ExecuteCommand(s2, new EndTurnCommand(Guid.NewGuid(), a), _clock.UtcNow);
        Assert.Equal(MatchStatus.Finished, s2.Status);
        Assert.Equal(MatchEndReason.DeckOut, s2.EndReason);
        Assert.Equal(a, s2.WinnerPlayerId);
    }

    [Fact]
    public void UT_TV1_13_OpenClosedPrinciple_RegisteringNewEffectHandlerRequiresZeroEngineEdits()
    {
        var resolver = new EffectResolver([new CustomDemoOcpEffectHandler()]);
        var (_, session, _, p1, _) = CreateTestMatch();
        var h = PutOnField(session, p1, "HC22-001");

        var res = resolver.ExecuteActiveEffect(new EffectExecutionContext(session, session.Player1, session.Player2, h, null, _rules, _clock.UtcNow));
        Assert.True(res.Succeeded);
        Assert.Equal(400, h.GetEffectiveAtk());
    }

    [Fact]
    public void UT_TV1_14_CommandIdempotencyAndObserverEvents_FireCleanlyWithoutDuplicates()
    {
        var (engine, session, spy, p1, _) = CreateTestMatch();
        var card = GiveHandCard(session, p1, "HC22-001");
        var actionId = Guid.NewGuid();
        var cmd = new PlayElementCommand(actionId, p1, card.InstanceId, BattlePosition.Attack, 0);

        var applied1 = engine.ExecuteCommand(session, cmd, _clock.UtcNow);
        var versionAfterFirst = session.Version;
        var applied2 = engine.ExecuteCommand(session, cmd, _clock.UtcNow);

        Assert.True(applied1);
        Assert.False(applied2);
        Assert.Equal(versionAfterFirst, session.Version);
        Assert.Contains(spy.Events, e => e is MatchStartedEvent);
        Assert.Contains(spy.Events, e => e is CardPlayedEvent);
    }

    [Fact]
    public void UT_TV1_19_ChallengeOutcomeScopedToOwner_AndCombatSummaryUsesPlayerNames()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();

        // 1. Khi P1 trả lời Thử Thách -> chỉ P1 thấy LastChallengeOutcome, P2 (đối thủ) phải thấy null
        engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, Guid.Empty), _clock.UtcNow);
        var wrongKey = session.ActiveChallenge!.ShuffledOptions.First(o => o.DisplayKey != session.ActiveChallenge.CorrectDisplayKey).DisplayKey;
        engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), p1, wrongKey), _clock.UtcNow);

        var p1Snap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        var p2Snap = session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver);
        Assert.NotNull(p1Snap.LastChallengeOutcome);
        Assert.Null(p2Snap.LastChallengeOutcome);

        // Kết thúc lượt P1 -> dọn sạch kết quả Thử Thách cũ
        AdvanceTurnClean(engine, session, p1);
        Assert.Null(session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver).LastChallengeOutcome);

        // 2. P2 lấy Natri (ATK 800) đánh vào Vàng úp thế Thủ (DEF 1000) của P1 -> summary ghi rõ tên người chịu phản sát thương, không ghi "bạn chịu"
        var p1Au = PutOnField(session, p1, "HC22-012", BattlePosition.Defense);
        p1Au.IsFaceDown = true;
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack);

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1Au.InstanceId), _clock.UtcNow);
        Assert.NotNull(session.LastCombatClash);
        Assert.Equal(200, session.LastCombatClash!.DamageToAttackerLp);
        Assert.Contains(session.Player2.DisplayName, session.LastCombatClash.SummaryVi);
        Assert.DoesNotContain("bạn chịu", session.LastCombatClash.SummaryVi);
    }
}
