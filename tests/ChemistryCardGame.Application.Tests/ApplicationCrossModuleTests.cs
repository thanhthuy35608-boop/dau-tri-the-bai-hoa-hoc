using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Events;
using ChemistryCardGame.Core.Gameplay;
using ChemistryCardGame.Core.Players;
using ChemistryCardGame.Core.Rooms;
using Xunit;

namespace ChemistryCardGame.Application.Tests;

internal sealed class FakeCatalog : IGameDataCatalog
{
    private readonly Dictionary<string, CardDefinition> _cards = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuestionDefinition> _questions = new(StringComparer.OrdinalIgnoreCase);
    private readonly DeckDefinition _deck;

    public GameRulesConfig Rules { get; } = GameRulesConfig.DefaultV22();
    public BalanceConfig Balance { get; } = BalanceConfig.Default();
    public StandardDeckDto StandardDeckDto { get; }
    public IReadOnlyList<KnowledgeTopicDto> KnowledgeTopics { get; } = Array.Empty<KnowledgeTopicDto>();

    public FakeCatalog()
    {
        var f = new CardFactory();
        void Add(RawCardRecord r) => _cards[r.CardCode] = f.Create(r);

        var elements = new (int Id, string Name, string Sym, int Atk, int Def, int Qty)[]
        {
            (1,"Hiđro","H",300,300,3),(2,"Oxi","O",700,500,3),(3,"Cacbon","C",500,700,2),(4,"Natri","Na",800,300,2),
            (5,"Clo","Cl",700,500,2),(6,"Magiê","Mg",700,500,2),(7,"Nhôm","Al",700,700,2),(8,"Kẽm","Zn",700,500,2),
            (9,"Sắt","Fe",700,700,2),(10,"Đồng","Cu",500,900,2),(11,"Bạc","Ag",500,900,1),(12,"Vàng","Au",500,1000,1),
            (13,"Lưu huỳnh","S",500,400,1),(14,"Canxi","Ca",800,400,1),(15,"Nitơ","N",400,700,1),(16,"Crom","Cr",700,800,1)
        };
        foreach (var e in elements)
            Add(new RawCardRecord($"HC22-{e.Id:D3}", e.Id, "MainDeck", "Element", "Nguyên tố", e.Name, e.Sym, e.Atk, e.Def, e.Qty, true, "I", "", "", "", "", null, null, ""));

        Add(new RawCardRecord("HC22-017", 17, "MainDeck", "Spell", "Phép", "Đun nóng", "t°", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-018", 18, "MainDeck", "Spell", "Phép", "Axit loãng", "HCl loãng", 0, 0, 2, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-019", 19, "MainDeck", "Spell", "Phép", "Điện phân", "Điện phân", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-020", 20, "MainDeck", "Spell", "Phép", "Quỳ tím", "Chỉ thị", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-021", 21, "MainDeck", "Spell", "Phép", "Sơn bảo vệ", "Sơn", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-022", 22, "MainDeck", "Trap", "Bẫy", "Trung hòa", "A+B", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-023", 23, "MainDeck", "Trap", "Bẫy", "Ngăn gỉ", "O2/H2O", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-024", 24, "MainDeck", "Trap", "Bẫy", "Kết tủa", "↓", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-025", 25, "MainDeck", "Trap", "Bẫy", "Bảo toàn", "ĐL", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        Add(new RawCardRecord("HC22-036", 36, "MainDeck", "Balance", "Cân Bằng", "Cân Bằng", "CB-∞", 0, 0, 3, true, "III", "", "", "", "", null, null, ""));
        for (var i = 1; i <= 52; i++)
        {
            var qCode = $"Q-{i:000}";
            _questions[qCode] = new QuestionDefinition(qCode, i, $"Q{i}", "Hỏi?", new Dictionary<string, string> { ["A"] = "1", ["B"] = "2", ["C"] = "3", ["D"] = "4" }, "A", "Giải thích", 20, 300, true, "HC22-037");
        }
        Add(new RawCardRecord("HC22-037", 37, "MainDeck", "Challenge", "Thử Thách", "Thử Thách Hóa Học", "ABCD", 0, 0, 0, true, "II", "", "", "", "", null, null, ""));

        Add(new RawCardRecord("HC22-026", 26, "ExtraDeck", "Compound", "Hợp chất", "Nước", "H₂O", 900, 1200, 66, true, "II", "", "", "", "", null, new RawSynthesisData("H₂O", new() { ["H"] = 2, ["O"] = 1 }, false), ""));

        var main = _cards.Values.Where(c => c.DeckSection == DeckSection.MainDeck && c.StandardQuantity > 0).Select(c => new DeckEntry(c, c.StandardQuantity)).ToList();
        var extra = _cards.Values.Where(c => c.DeckSection == DeckSection.ExtraDeck && c.StandardQuantity > 0).Select(c => new DeckEntry(c, c.StandardQuantity)).ToList();
        _deck = new DeckDefinition("StandardDeckV2_2", "Chuẩn PA2", true, main, extra);
        StandardDeckDto = new StandardDeckDto("StandardDeckV2_2", "Chuẩn PA2", true, 41, 66, new Dictionary<string, int>(), Array.Empty<DeckEntryDto>(), Array.Empty<DeckEntryDto>());
    }

    public DeckDefinition GetStandardDeckV22() => _deck;
    public CardDefinition GetCardByCode(string cardCode) => _cards[cardCode];
    public IReadOnlyList<CardDefinition> GetAllCards() => _cards.Values.ToList();
    public QuestionDefinition GetQuestionByCode(string questionCode) => _questions[questionCode];
    public IReadOnlyList<QuestionDefinition> GetAllQuestions() => _questions.Values.ToList();
}

internal sealed class InMemoryPlayerRepo : IPlayerRepository
{
    private readonly Dictionary<Guid, PlayerAccount> _store = new();
    public Task AddAsync(PlayerAccount account, CancellationToken ct = default) { _store[account.PlayerId] = account; return Task.CompletedTask; }
    public Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default) => Task.FromResult(_store.GetValueOrDefault(playerId));
    public Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        Task.FromResult(_store.Values.FirstOrDefault(a => a.Username == username.ToLowerInvariant()));
    public Task UpdateAsync(PlayerAccount account, CancellationToken ct = default) { _store[account.PlayerId] = account; return Task.CompletedTask; }
    public Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 50, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LeaderboardEntryDto>>(Array.Empty<LeaderboardEntryDto>());
}

internal sealed class InMemoryHistoryRepo : IMatchHistoryRepository
{
    public List<MatchHistoryEntryDto> Entries { get; } = new();
    public Task AddAsync(MatchHistoryEntryDto entry, string actionLogJson, CancellationToken ct = default) { Entries.Add(entry); return Task.CompletedTask; }
    public Task<IReadOnlyList<MatchHistoryEntryDto>> GetByPlayerIdAsync(Guid playerId, int limit = 30, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<MatchHistoryEntryDto>>(Entries);
    public Task<(MatchHistoryEntryDto Entry, IReadOnlyList<ActionLogEntryDto> Logs)?> GetDetailAsync(Guid matchId, CancellationToken ct = default) => Task.FromResult<(MatchHistoryEntryDto, IReadOnlyList<ActionLogEntryDto>)?>(null);
}

internal sealed class InMemorySaveStorage : ISaveStorage
{
    private readonly Dictionary<Guid, MatchSaveStateDto> _saves = new();
    public Task<SavedMatchSummaryDto> SaveAsync(MatchSaveStateDto saveState, CancellationToken ct = default)
    {
        _saves[saveState.SaveId] = saveState;
        return Task.FromResult(new SavedMatchSummaryDto(saveState.SaveId, saveState.SaveName, saveState.SchemaVersion, saveState.Mode, saveState.TurnNumber, saveState.Player1.LifePoints, saveState.Player2.LifePoints, saveState.SavedAtUtc));
    }
    public Task<MatchSaveStateDto> LoadAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default) => Task.FromResult(_saves[saveId]);
    public Task<IReadOnlyList<SavedMatchSummaryDto>> ListByOwnerAsync(Guid ownerPlayerId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SavedMatchSummaryDto>>(_saves.Values.Select(s => new SavedMatchSummaryDto(s.SaveId, s.SaveName, s.SchemaVersion, s.Mode, s.TurnNumber, s.Player1.LifePoints, s.Player2.LifePoints, s.SavedAtUtc)).ToList());
    public Task DeleteAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default) { _saves.Remove(saveId); return Task.CompletedTask; }
}

internal sealed class SpyNotifier : IRealtimeMatchNotifier
{
    public int MatchBroadcastCount { get; private set; }
    public int RoomBroadcastCount { get; private set; }
    public Task NotifyMatchUpdatedAsync(Guid matchId, Guid p1, Guid p2, MatchSnapshotDto s1, MatchSnapshotDto s2, CancellationToken ct = default) { MatchBroadcastCount++; return Task.CompletedTask; }
    public Task NotifyRoomUpdatedAsync(RoomSnapshotDto room, CancellationToken ct = default) { RoomBroadcastCount++; return Task.CompletedTask; }
    public Task NotifyMatchFoundAsync(Guid playerId, RoomSnapshotDto room, Guid matchId, CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class StubPasswordHasher : IPasswordHasher
{
    public string Hash(string plainPassword) => $"HASH:{plainPassword}";
    public bool Verify(string plainPassword, string storedHash) => storedHash == $"HASH:{plainPassword}";
}

internal sealed class StubTokenGen : ITokenGenerator
{
    public (string Token, DateTime ExpiresAtUtc) Generate(PlayerAccount account) => ($"TOKEN:{account.PlayerId}", DateTime.UtcNow.AddHours(1));
}

public sealed class ApplicationCrossModuleTests
{
    [Fact]
    public async Task AT_TV2_01_AuthAndProfileService_UsesMockedReposForRegisterLoginAndAudio()
    {
        var repo = new InMemoryPlayerRepo();
        var clock = new ManualClockProvider(DateTime.UtcNow);
        var svc = new AuthAndProfileService(repo, new StubPasswordHasher(), new StubTokenGen(), new FakeCatalog(), clock);

        var reg = await svc.RegisterAsync("hocsinh_a", "secret123", "Học sinh A");
        Assert.Equal("Học sinh A", reg.Profile.DisplayName);
        await Assert.ThrowsAsync<RoomStateException>(() => svc.RegisterAsync("hocsinh_a", "secret123", "Dup"));

        var updated = await svc.UpdateAudioSettingsAsync(reg.Profile.PlayerId, new AudioSettingsDto(false, true, 0.25, 0.8));
        Assert.False(updated.AudioSettings.BgmEnabled);
        Assert.Equal(0.25, updated.AudioSettings.BgmVolume);
    }

    [Fact]
    public async Task AT_TV2_02_RoomService_BridgesTv2RoomReadyToTv1MatchStart()
    {
        var catalog = new FakeCatalog();
        var players = new InMemoryPlayerRepo();
        var clock = new ManualClockProvider(DateTime.UtcNow);
        var notifier = new SpyNotifier();
        var rng = new SeededRandomProvider(12);
        var engine = new RuleEngine(catalog, new DeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(), new QuestionResolver(), rng, new MatchEventPublisher());
        var orchestrator = new MatchOrchestratorService(engine, catalog, players, new InMemoryHistoryRepo(), new InMemorySaveStorage(), notifier, new AiStrategyFactory(), rng, clock);
        var roomSvc = new RoomAndMatchmakingService(new MatchmakingEngine(catalog.Balance), orchestrator, players, catalog, notifier, rng, clock);

        var p1 = new PlayerAccount(Guid.NewGuid(), "u1", "h", "An", clock.UtcNow, catalog.Balance);
        var p2 = new PlayerAccount(Guid.NewGuid(), "u2", "h", "Bình", clock.UtcNow, catalog.Balance);
        await players.AddAsync(p1);
        await players.AddAsync(p2);

        var room = await roomSvc.CreatePrivateRoomAsync(p1.PlayerId);
        await roomSvc.JoinPrivateRoomAsync(p2.PlayerId, room.RoomCode);
        await roomSvc.SetReadyAsync(room.RoomCode, p1.PlayerId, true);
        var startedRoom = await roomSvc.SetReadyAsync(room.RoomCode, p2.PlayerId, true);

        Assert.Equal(RoomStatus.Playing, startedRoom.Status);
        Assert.NotNull(startedRoom.MatchId);
        Assert.True(notifier.MatchBroadcastCount >= 1);
    }

    [Fact]
    public async Task AT_TV1_01_MatchOrchestrator_AiTurnExecutesCleanlyAndPauseWorksOnlyForAi()
    {
        var catalog = new FakeCatalog();
        var players = new InMemoryPlayerRepo();
        var clock = new ManualClockProvider(DateTime.UtcNow);
        var rng = new SeededRandomProvider(42);
        var engine = new RuleEngine(catalog, new DeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(), new QuestionResolver(), rng, new MatchEventPublisher());
        var orchestrator = new MatchOrchestratorService(engine, catalog, players, new InMemoryHistoryRepo(), new InMemorySaveStorage(), new SpyNotifier(), new AiStrategyFactory(), rng, clock);

        var p1 = new PlayerAccount(Guid.NewGuid(), "solo", "h", "Minh", clock.UtcNow, catalog.Balance);
        await players.AddAsync(p1);

        var snap = await orchestrator.StartPracticeAiMatchAsync(p1.PlayerId, MatchMode.PracticeAiHard);
        Assert.True(snap.CanPauseClock);

        // Pause AI clock -> advancing wall clock does not reduce turn time
        var paused = await orchestrator.SetPauseAsync(snap.MatchId, p1.PlayerId, true);
        Assert.Equal(MatchStatus.Paused, paused.Status);
        clock.Advance(TimeSpan.FromSeconds(45));
        var resumed = await orchestrator.SetPauseAsync(snap.MatchId, p1.PlayerId, false);
        Assert.Equal(MatchStatus.InProgress, resumed.Status);
        Assert.True(resumed.TurnRemainingSeconds >= 55);

        // Kết thúc lượt 1 -> AI Hard tự đi lượt 2 và trả lượt 3 về cho người chơi
        var afterTurn = await orchestrator.SubmitCommandAsync(snap.MatchId, p1.PlayerId, new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        Assert.Equal(3, afterTurn.TurnNumber);
        Assert.Equal(p1.PlayerId, afterTurn.ActivePlayerId);
    }

    [Fact]
    public async Task AT_TV1_02_Rematch_CreatesFreshMatchWithZeroLeakedState()
    {
        var catalog = new FakeCatalog();
        var players = new InMemoryPlayerRepo();
        var history = new InMemoryHistoryRepo();
        var clock = new ManualClockProvider(DateTime.UtcNow);
        var rng = new SeededRandomProvider(7);
        var engine = new RuleEngine(catalog, new DeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(), new QuestionResolver(), rng, new MatchEventPublisher());
        var orchestrator = new MatchOrchestratorService(engine, catalog, players, history, new InMemorySaveStorage(), new SpyNotifier(), new AiStrategyFactory(), rng, clock);

        var p1 = new PlayerAccount(Guid.NewGuid(), "rematcher", "h", "Lan", clock.UtcNow, catalog.Balance);
        await players.AddAsync(p1);

        var m1 = await orchestrator.StartPracticeAiMatchAsync(p1.PlayerId, MatchMode.PracticeAiEasy);
        await orchestrator.SubmitCommandAsync(m1.MatchId, p1.PlayerId, new CommandRequestDto { CommandType = GameCommandType.Surrender });
        Assert.Single(history.Entries);

        var m2 = await orchestrator.RematchAsync(m1.MatchId, p1.PlayerId);
        Assert.NotEqual(m1.MatchId, m2.MatchId);
        Assert.Equal(1, m2.TurnNumber);
        Assert.Equal(4000, m2.Viewer.LifePoints);
        Assert.Equal(4000, m2.Opponent.LifePoints);
        Assert.Empty(m2.Viewer.Graveyard);
        Assert.Equal(5, m2.Viewer.HandCount);
    }
}
