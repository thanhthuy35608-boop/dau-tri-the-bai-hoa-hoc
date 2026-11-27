using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Matchmaking;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;
using System.Text.Json;

namespace ChemistryCardGame.Application.Tests;

public sealed class ApplicationServiceTests
{
    private sealed class FakePlayerRepo : IPlayerRepository
    {
        public Dictionary<Guid, PlayerAccount> ById { get; } = new();
        public Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default)
            => Task.FromResult(ById.TryGetValue(playerId, out var a) ? a : null);
        public Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default)
            => Task.FromResult(ById.Values.FirstOrDefault(a => a.Username == username));
        public Task AddAsync(PlayerAccount account, CancellationToken ct = default) { ById[account.PlayerId] = account; return Task.CompletedTask; }
        public Task UpdateAsync(PlayerAccount account, CancellationToken ct = default) { ById[account.PlayerId] = account; return Task.CompletedTask; }
        public Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 20, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<LeaderboardEntryDto>>(Array.Empty<LeaderboardEntryDto>());
    }

    private sealed class FakeMatchRepo : IMatchRepository
    {
        public List<MatchHistoryDetailDto> Saved { get; } = new();
        public Task SaveHistoryAsync(MatchHistoryDetailDto detail, CancellationToken ct = default) { Saved.Add(detail); return Task.CompletedTask; }
        public Task<IReadOnlyList<MatchHistorySummaryDto>> GetPlayerHistoryAsync(Guid playerId, int limit = 20, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MatchHistorySummaryDto>>(Saved.Select(s => s.Summary).ToList());
        public Task<MatchHistoryDetailDto?> GetHistoryDetailAsync(Guid matchId, CancellationToken ct = default)
            => Task.FromResult(Saved.FirstOrDefault(s => s.Summary.MatchId == matchId));
    }

    private sealed class FakeStore : IMatchSessionStore
    {
        private readonly Dictionary<Guid, MatchRoom> _rooms = new();
        private readonly Dictionary<Guid, MatchSession> _matches = new();
        private readonly List<MatchmakingTicket> _tickets = new();

        public void SaveRoom(MatchRoom room) => _rooms[room.RoomId] = room;
        public MatchRoom? GetRoomById(Guid roomId) => _rooms.TryGetValue(roomId, out var r) ? r : null;
        public MatchRoom? GetRoomByCode(string roomCode) => _rooms.Values.FirstOrDefault(r => r.Code.Value.Equals(roomCode, StringComparison.OrdinalIgnoreCase));
        public MatchRoom? FindActiveRoomForPlayer(Guid playerId) => _rooms.Values.FirstOrDefault(r => r.Status != RoomStatus.Closed && r.Status != RoomStatus.Completed && r.Participants.Any(p => p.PlayerId == playerId));
        public IReadOnlyList<MatchRoom> GetAllRooms() => _rooms.Values.ToList();
        public void SaveMatch(MatchSession session) => _matches[session.MatchId] = session;
        public MatchSession? GetMatch(Guid matchId) => _matches.TryGetValue(matchId, out var m) ? m : null;
        public MatchSession? FindActiveMatchForPlayer(Guid playerId) => _matches.Values.FirstOrDefault(m => m.Status == MatchStatus.Playing && (m.PlayerA.PlayerId == playerId || m.PlayerB.PlayerId == playerId));
        public IReadOnlyList<MatchSession> GetActiveMatches() => _matches.Values.Where(m => m.Status == MatchStatus.Playing).ToList();
        public void RemoveMatch(Guid matchId) => _matches.Remove(matchId);
        public void EnqueueTicket(MatchmakingTicket ticket) => _tickets.Add(ticket);
        public MatchmakingTicket? GetActiveTicketForPlayer(Guid playerId) => _tickets.FirstOrDefault(t => t.PlayerId == playerId && t.Status == TicketStatus.Active);
        public IReadOnlyList<MatchmakingTicket> GetActiveTickets() => _tickets.Where(t => t.Status == TicketStatus.Active).ToList();
    }

    private sealed class FakeNotifier : IGameNotifier
    {
        public int MatchNotifications { get; private set; }
        public int RoomNotifications { get; private set; }
        public int MatchFoundNotifications { get; private set; }
        public Task NotifyMatchUpdatedAsync(Guid matchId, MatchViewDto viewForPlayerA, MatchViewDto viewForPlayerB, MatchDomainEvent? domainEvent = null) { MatchNotifications++; return Task.CompletedTask; }
        public Task NotifyRoomUpdatedAsync(RoomDto room) { RoomNotifications++; return Task.CompletedTask; }
        public Task NotifyMatchFoundAsync(Guid playerAId, Guid playerBId, RoomDto room) { MatchFoundNotifications++; return Task.CompletedTask; }
    }

    private sealed class FakeSaveStorage : ISaveStorage
    {
        public Dictionary<string, GameStateSnapshotDto> Data { get; } = new();
        public Task SaveAsync(string saveKey, GameStateSnapshotDto snapshot, CancellationToken ct = default) { Data[saveKey] = snapshot; return Task.CompletedTask; }
        public Task<GameStateSnapshotDto> LoadAsync(string saveKey, CancellationToken ct = default)
            => Data.TryGetValue(saveKey, out var d) ? Task.FromResult(d) : throw new SaveCorruptedException("Missing save");
        public Task<bool> ExistsAsync(string saveKey, CancellationToken ct = default) => Task.FromResult(Data.ContainsKey(saveKey));
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string rawPassword) => "HASH:" + rawPassword;
        public bool Verify(string rawPassword, string passwordHash) => passwordHash == "HASH:" + rawPassword;
    }

    private sealed class FakeTokenSvc : ITokenService
    {
        public (string Token, DateTimeOffset ExpiresAtUtc) CreateToken(PlayerAccount account) => ("token_" + account.Username, DateTimeOffset.UtcNow.AddHours(1));
    }

    private sealed class TestCatalogProvider : ICardCatalogProvider
    {
        private readonly CardCatalogData _cards;
        private readonly StandardDeckConfig _deck;
        private readonly QuestionBankData _questions;
        private readonly RuleConfig _rules;
        private readonly BalanceConfig _balance;

        public TestCatalogProvider()
        {
            var current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current is not null && !Directory.Exists(Path.Combine(current.FullName, "data")))
                current = current.Parent;
            var dir = Path.Combine(current!.FullName, "data");
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            _cards = JsonSerializer.Deserialize<CardCatalogData>(File.ReadAllText(Path.Combine(dir, "cards.json")), opts)!;
            _deck = JsonSerializer.Deserialize<StandardDeckConfig>(File.ReadAllText(Path.Combine(dir, "standard_deck_v2_2.json")), opts)!;
            _questions = JsonSerializer.Deserialize<QuestionBankData>(File.ReadAllText(Path.Combine(dir, "questions_v2_2.json")), opts)!;
            _rules = JsonSerializer.Deserialize<RuleConfig>(File.ReadAllText(Path.Combine(dir, "rules_v2_2.json")), opts)!;
            _balance = JsonSerializer.Deserialize<BalanceConfig>(File.ReadAllText(Path.Combine(dir, "balance_config.json")), opts)!;
        }
        public IReadOnlyList<CardDataDto> GetAllCards() => _cards.Cards;
        public StandardDeckConfig GetStandardDeckConfig() => _deck;
        public IReadOnlyList<QuestionDataDto> GetQuestions() => _questions.Questions;
        public RuleConfig GetRuleConfig() => _rules;
        public BalanceConfig GetBalanceConfig() => _balance;
    }

    private sealed class FixedRandom : IRandomProvider
    {
        public int NextInt(int minInclusive, int maxExclusive) => minInclusive;
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
    }

    [Fact]
    public async Task AuthService_RegisterAndLogin_EnforcesPasswordValidationAndAudioClamp()
    {
        // Arrange
        var players = new FakePlayerRepo();
        var catalog = new DeckCatalog(new TestCatalogProvider(), new StandardCardFactory());
        var svc = new AuthAndProfileService(players, new FakeHasher(), new FakeTokenSvc(), catalog, new FixedClock());

        // Act
        var reg = await svc.RegisterAsync("hocsinh_a", "secret123", "Học Sinh A");
        var login = await svc.LoginAsync("hocsinh_a", "secret123");
        var audioUpdated = await svc.UpdateAudioSettingsAsync(reg.Profile.PlayerId, new AudioSettingsDto
        {
            BgmEnabled = false,
            SfxEnabled = true,
            BgmVolume = 1.5, // should clamp to 1.0
            SfxVolume = -0.3 // should clamp to 0.0
        });

        // Assert
        Assert.Equal(reg.Profile.PlayerId, login.Profile.PlayerId);
        Assert.False(audioUpdated.AudioSettings.BgmEnabled);
        Assert.Equal(1.0, audioUpdated.AudioSettings.BgmVolume);
        Assert.Equal(0.0, audioUpdated.AudioSettings.SfxVolume);
        await Assert.ThrowsAsync<RoomAccessDeniedException>(() => svc.LoginAsync("hocsinh_a", "wrong_pass"));
    }

    [Fact]
    public async Task RoomAndMatchService_PrivateRoomFlowAndRematch_ResetsMatchIdAndStateCleanly()
    {
        // Arrange
        var players = new FakePlayerRepo();
        var matches = new FakeMatchRepo();
        var store = new FakeStore();
        var notifier = new FakeNotifier();
        var saveStorage = new FakeSaveStorage();
        var clock = new FixedClock();
        var catalog = new DeckCatalog(new TestCatalogProvider(), new StandardCardFactory());
        var publisher = new MatchEventPublisher();
        var ruleEngine = new RuleEngine(catalog, new StandardDeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(new DefaultEffectFactory()), new QuestionResolver(), new TurnManager(), publisher, new FixedRandom());
        var projector = new MatchViewProjector();

        var auth = new AuthAndProfileService(players, new FakeHasher(), new FakeTokenSvc(), catalog, clock);
        var p1 = (await auth.RegisterAsync("player1", "pass123", "Player 1")).Profile;
        var p2 = (await auth.RegisterAsync("player2", "pass123", "Player 2")).Profile;

        var roomSvc = new RoomAndMatchmakingService(store, players, ruleEngine, new MatchmakingEngine(), catalog, projector, notifier, new FixedRandom(), clock);
        var matchSvc = new MatchApplicationService(store, players, matches, ruleEngine, new AiStrategyFactory(), catalog, projector, new MatchSnapshotMapper(), saveStorage, notifier, new FixedRandom(), clock);

        // Act: Create -> Join -> Ready -> Playing -> Forfeit -> Rematch
        var room = await roomSvc.CreatePrivateRoomAsync(p1.PlayerId);
        var joined = await roomSvc.JoinPrivateRoomAsync(p2.PlayerId, room.RoomCode);
        await roomSvc.SetReadyAsync(p1.PlayerId, room.RoomId, true);
        var started = await roomSvc.SetReadyAsync(p2.PlayerId, room.RoomId, true);

        Assert.Equal(RoomStatus.Playing, started.Status);
        var oldMatchId = started.MatchId!.Value;

        await matchSvc.ExecuteActionAsync(p1.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = oldMatchId,
            ActionType = MatchActionType.Forfeit
        });

        Assert.Single(matches.Saved);

        var rematchView = await roomSvc.RematchAsync(p1.PlayerId, oldMatchId);

        // Assert: Rematch creates completely fresh MatchId, LP=4000, Turn 1, Version 1
        Assert.NotEqual(oldMatchId, rematchView.MatchId);
        Assert.Equal(MatchStatus.Playing, rematchView.Status);
        Assert.Equal(4000, rematchView.Self.LifePoints);
        Assert.Equal(4000, rematchView.Opponent.LifePoints);
        Assert.Equal(1, rematchView.TurnNumber);
        Assert.Equal(5, rematchView.Self.MonsterSlots.Count);
        Assert.Equal(2, rematchView.Self.SpellTrapSlots.Count);
    }
}
