using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;
using ChemistryCardGame.Infrastructure.Data;
using ChemistryCardGame.Infrastructure.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ChemistryCardGame.IntegrationTests;

public sealed class CustomApiFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly string _savesDir;

    public CustomApiFactory()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "chem_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "test.db");
        _savesDir = Path.Combine(_tempDir, "saves");
        Directory.CreateDirectory(_savesDir);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var dataDir = JsonCatalogLoader.ResolveDataDirectory(null);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbPath}",
                ["Data:Directory"] = dataDir,
                ["Saves:Directory"] = _savesDir
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); }
            catch (IOException) { /* SQLite file handle may linger briefly on Windows */ }
        }
    }
}

public sealed class EndToEndIntegrationTests : IClassFixture<CustomApiFactory>
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomApiFactory _factory;

    public EndToEndIntegrationTests(CustomApiFactory factory) => _factory = factory;

    private async Task<(HttpClient Client, AuthResponseDto Auth)> RegisterAndAuthClientAsync(string username, string displayName)
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username,
            password = "password123",
            displayName,
            avatarKey = "avatar-player"
        });
        resp.EnsureSuccessStatusCode();
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOpts))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    [Fact]
    public async Task SaveLoad_RoundTrip_Preserves5MonsterSlots2SpellTrapSlotsAndFullState()
    {
        // Arrange
        var tempSaves = Path.Combine(Path.GetTempPath(), "chem_saves_" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new JsonSaveStorage(tempSaves);
            var catalog = new DeckCatalog(new JsonCatalogLoader(), new StandardCardFactory());
            var mapper = new MatchSnapshotMapper();
            var publisher = new MatchEventPublisher();
            var engine = new RuleEngine(
                catalog,
                new StandardDeckValidator(),
                new DeckShuffler(),
                new SynthesisResolver(),
                new CombatResolver(),
                new EffectResolver(new DefaultEffectFactory()),
                new QuestionResolver(),
                new TurnManager(),
                publisher,
                new Infrastructure.Runtime.CryptoRandomProvider());

            var pA = new Core.Domain.Players.RoomParticipant(Guid.NewGuid(), "An", "av", "Đồng III", 1000);
            var pB = new Core.Domain.Players.RoomParticipant(Guid.NewGuid(), "Bình", "av", "Đồng III", 1000);
            var now = DateTimeOffset.UtcNow;
            var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, now);

            var active = session.GetPlayer(session.ActivePlayerId);
            var elem = active.Hand.FirstOrDefault(c => c.Definition.Category == CardCategory.Element);
            if (elem is not null)
            {
                engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto
                {
                    ActionId = Guid.NewGuid(),
                    MatchId = session.MatchId,
                    ActionType = MatchActionType.PlaceElement,
                    PrimaryCardInstanceId = elem.InstanceId,
                    DesiredPosition = CardPosition.Defense
                }, now);
            }

            // Act
            var snap = mapper.ToSnapshot(session, now);
            await storage.SaveAsync("slot_test", snap);
            var loadedDto = await storage.LoadAsync("slot_test");
            var restored = mapper.FromSnapshot(loadedDto, catalog);

            // Assert
            Assert.Equal(session.MatchId, restored.MatchId);
            Assert.Equal(5, restored.PlayerA.Board.MonsterSlots.Count);
            Assert.Equal(2, restored.PlayerA.Board.SpellTrapSlots.Count);
            Assert.Equal(session.Version, restored.Version);
            Assert.Equal(session.GetPlayer(session.ActivePlayerId).Board.GetActiveMonsters().Count,
                restored.GetPlayer(restored.ActivePlayerId).Board.GetActiveMonsters().Count);
        }
        finally
        {
            if (Directory.Exists(tempSaves)) Directory.Delete(tempSaves, true);
        }
    }

    [Fact]
    public async Task SaveLoad_CorruptedJsonOrMissingFields_ThrowsSaveCorruptedExceptionSafely()
    {
        // Arrange
        var tempSaves = Path.Combine(Path.GetTempPath(), "chem_corrupt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempSaves);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(tempSaves, "bad_json.json"), "{ invalid-json ");
            await File.WriteAllTextAsync(Path.Combine(tempSaves, "missing_players.json"), "{\"schemaVersion\":\"2.2.0\",\"matchId\":\"11111111-1111-1111-1111-111111111111\"}");

            var storage = new JsonSaveStorage(tempSaves);
            var catalog = new DeckCatalog(new JsonCatalogLoader(), new StandardCardFactory());
            var mapper = new MatchSnapshotMapper();

            // Act & Assert
            await Assert.ThrowsAsync<SaveCorruptedException>(() => storage.LoadAsync("bad_json"));
            var missingPlayersDto = await storage.LoadAsync("missing_players");
            Assert.Throws<SaveCorruptedException>(() => mapper.FromSnapshot(missingPlayersDto, catalog));
        }
        finally
        {
            if (Directory.Exists(tempSaves)) Directory.Delete(tempSaves, true);
        }
    }

    [Fact]
    public async Task CrossSubsystem_PrivateRoomFlow_RegisterJoinReadyPlayEndTurn_WorksEndToEnd()
    {
        // Arrange
        var (clientA, authA) = await RegisterAndAuthClientAsync("tv1_user_" + Guid.NewGuid().ToString("N")[..6], "Minh");
        var (clientB, authB) = await RegisterAndAuthClientAsync("tv2_user_" + Guid.NewGuid().ToString("N")[..6], "Lan");

        // Act: Create -> Join -> Ready -> Start
        var createResp = await clientA.PostAsync("/api/rooms/create", null);
        createResp.EnsureSuccessStatusCode();
        var room = (await createResp.Content.ReadFromJsonAsync<RoomDto>(JsonOpts))!;
        Assert.Equal(6, room.RoomCode.Length);

        var joinResp = await clientB.PostAsJsonAsync("/api/rooms/join", new { roomCode = room.RoomCode });
        joinResp.EnsureSuccessStatusCode();

        await clientA.PostAsJsonAsync("/api/rooms/ready", new { roomId = room.RoomId, isReady = true });
        var readyB = await clientB.PostAsJsonAsync("/api/rooms/ready", new { roomId = room.RoomId, isReady = true });
        var startedRoom = (await readyB.Content.ReadFromJsonAsync<RoomDto>(JsonOpts))!;

        Assert.Equal(RoomStatus.Playing, startedRoom.Status);
        var matchId = startedRoom.MatchId!.Value;

        var viewA = (await clientA.GetFromJsonAsync<MatchViewDto>($"/api/matches/{matchId}", JsonOpts))!;
        Assert.Equal(40, viewA.Self.MainDeckCount + viewA.Self.HandCount);
        Assert.Equal(5, viewA.Self.HandCount);
        Assert.Equal(20, viewA.Self.ExtraDeckTotalCount);
        Assert.Equal(5, viewA.Self.MonsterSlots.Count);
        Assert.Equal(2, viewA.Self.SpellTrapSlots.Count);

        // Active player ends turn; verify turn advances and opponent draws 1 card
        var activeClient = viewA.ActivePlayerId == authA.Profile.PlayerId ? clientA : clientB;
        var passiveClient = viewA.ActivePlayerId == authA.Profile.PlayerId ? clientB : clientA;

        var endTurnResp = await activeClient.PostAsJsonAsync($"/api/matches/{matchId}/action", new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = matchId,
            ActionType = MatchActionType.EndTurn
        });
        endTurnResp.EnsureSuccessStatusCode();
        var result = (await endTurnResp.Content.ReadFromJsonAsync<ActionExecutionResultDto>(JsonOpts))!;
        Assert.True(result.Succeeded);
        Assert.Equal(2, result.UpdatedView!.TurnNumber);
        Assert.Equal(6, result.UpdatedView.Opponent.HandCount); // Next player drew 1 card!

        // Cleanup forfeit so players are free
        await passiveClient.PostAsJsonAsync($"/api/matches/{matchId}/action", new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = matchId,
            ActionType = MatchActionType.Forfeit
        });
    }

    [Fact]
    public async Task CrossSubsystem_QuickMatchQueue_PairsTwoPlayersAndCreatesPlayingSession()
    {
        // Arrange
        var (clientA, authA) = await RegisterAndAuthClientAsync("qm_a_" + Guid.NewGuid().ToString("N")[..6], "QM A");
        var (clientB, authB) = await RegisterAndAuthClientAsync("qm_b_" + Guid.NewGuid().ToString("N")[..6], "QM B");

        // Act
        var q1 = await clientA.PostAsync("/api/rooms/quick-match", null);
        q1.EnsureSuccessStatusCode();
        var q2 = await clientB.PostAsync("/api/rooms/quick-match", null);
        q2.EnsureSuccessStatusCode();

        // Assert: Both players now have active match
        var matchA = await clientA.GetFromJsonAsync<MatchViewDto>("/api/matches/active", JsonOpts);
        var matchB = await clientB.GetFromJsonAsync<MatchViewDto>("/api/matches/active", JsonOpts);

        Assert.NotNull(matchA);
        Assert.NotNull(matchB);
        Assert.Equal(matchA!.MatchId, matchB!.MatchId);
        Assert.Equal(MatchMode.QuickMatch, matchA.Mode);

        // Cleanup
        await clientA.PostAsJsonAsync($"/api/matches/{matchA.MatchId}/action", new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = matchA.MatchId,
            ActionType = MatchActionType.Forfeit
        });
    }

    [Fact]
    public async Task CrossSubsystem_PracticeAiHard_ExecutesAiTurnAndSavesHistoryOnForfeit()
    {
        // Arrange
        var (client, auth) = await RegisterAndAuthClientAsync("ai_user_" + Guid.NewGuid().ToString("N")[..6], "AI Tester");

        // Act: Start AI Hard
        var startResp = await client.PostAsJsonAsync("/api/rooms/practice-ai", new { mode = MatchMode.PracticeAiHard });
        startResp.EnsureSuccessStatusCode();
        var view = (await startResp.Content.ReadFromJsonAsync<MatchViewDto>(JsonOpts))!;

        // If human went first, end turn so AI takes its turn automatically
        if (view.ActivePlayerId == auth.Profile.PlayerId)
        {
            var endResp = await client.PostAsJsonAsync($"/api/matches/{view.MatchId}/action", new ActionRequestDto
            {
                ActionId = Guid.NewGuid(),
                MatchId = view.MatchId,
                ActionType = MatchActionType.EndTurn
            });
            endResp.EnsureSuccessStatusCode();
            view = (await endResp.Content.ReadFromJsonAsync<ActionExecutionResultDto>(JsonOpts))!.UpdatedView!;
        }

        // Forfeit and check history persisted in SQLite
        await client.PostAsJsonAsync($"/api/matches/{view.MatchId}/action", new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = view.MatchId,
            ActionType = MatchActionType.Forfeit
        });

        var history = await client.GetFromJsonAsync<List<MatchHistorySummaryDto>>("/api/matches/history", JsonOpts);
        Assert.NotNull(history);
        Assert.Contains(history!, h => h.MatchId == view.MatchId);
    }

    // --- REGRESSION TESTS MAPPED TO docs/BUG_LOG.md ---

    [Fact]
    public async Task Regression_BUG001_UnauthorizedThirdPlayerCannotSubmitActionToMatch()
    {
        // BUG-001: Ensure a third authenticated player cannot inject commands into someone else's match
        var (clientA, _) = await RegisterAndAuthClientAsync("reg1_a_" + Guid.NewGuid().ToString("N")[..6], "R1 A");
        var (clientIntruder, _) = await RegisterAndAuthClientAsync("reg1_c_" + Guid.NewGuid().ToString("N")[..6], "Intruder");

        var startResp = await clientA.PostAsJsonAsync("/api/rooms/practice-ai", new { mode = MatchMode.PracticeAiEasy });
        var view = (await startResp.Content.ReadFromJsonAsync<MatchViewDto>(JsonOpts))!;

        var attackResp = await clientIntruder.PostAsJsonAsync($"/api/matches/{view.MatchId}/action", new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = view.MatchId,
            ActionType = MatchActionType.Forfeit
        });

        Assert.Equal(HttpStatusCode.BadRequest, attackResp.StatusCode);

        await clientA.PostAsJsonAsync($"/api/matches/{view.MatchId}/action", new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = view.MatchId,
            ActionType = MatchActionType.Forfeit
        });
    }

    [Fact]
    public async Task Regression_BUG002_SpellTrapSlot2_AllowsSecondTrapInSameMatchAcrossTurns()
    {
        // BUG-002: After updating board to 2 Spell/Trap slots, setting a 2nd trap on Turn 3 must succeed (not overwrite slot 1)
        var catalog = new DeckCatalog(new JsonCatalogLoader(), new StandardCardFactory());
        var publisher = new MatchEventPublisher();
        var engine = new RuleEngine(catalog, new StandardDeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(new DefaultEffectFactory()), new QuestionResolver(), new TurnManager(), publisher, new Infrastructure.Runtime.CryptoRandomProvider());
        var pA = new Core.Domain.Players.RoomParticipant(Guid.NewGuid(), "A", "av", "Đồng III", 1000);
        var pB = new Core.Domain.Players.RoomParticipant(Guid.NewGuid(), "B", "av", "Đồng III", 1000);
        var now = DateTimeOffset.UtcNow;
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, now);
        var active = session.GetPlayer(session.ActivePlayerId);
        var other = session.GetOpponent(session.ActivePlayerId);

        var t1 = new Core.Domain.Cards.CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-022"), active.PlayerId, CardZone.Hand);
        var t2 = new Core.Domain.Cards.CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-023"), active.PlayerId, CardZone.Hand);
        active.ReturnToHand(t1);
        active.ReturnToHand(t2);

        engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.SetTrap, PrimaryCardInstanceId = t1.InstanceId }, now);
        engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.EndTurn }, now);
        engine.ExecuteAction(session, other.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.EndTurn }, now);
        engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.SetTrap, PrimaryCardInstanceId = t2.InstanceId }, now);

        Assert.Equal(2, active.Board.GetActiveSpellsOrTraps().Count);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Regression_BUG003_DirectAttackBlockedWhenOnlySlot5HasMonster()
    {
        // BUG-003: Ensure direct attack check scans all 5 Monster slots (including slot index 4), not just first 3!
        var catalog = new DeckCatalog(new JsonCatalogLoader(), new StandardCardFactory());
        var publisher = new MatchEventPublisher();
        var engine = new RuleEngine(catalog, new StandardDeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(new DefaultEffectFactory()), new QuestionResolver(), new TurnManager(), publisher, new Infrastructure.Runtime.CryptoRandomProvider());
        var pA = new Core.Domain.Players.RoomParticipant(Guid.NewGuid(), "A", "av", "Đồng III", 1000);
        var pB = new Core.Domain.Players.RoomParticipant(Guid.NewGuid(), "B", "av", "Đồng III", 1000);
        var now = DateTimeOffset.UtcNow;
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, now);
        var attackerOwner = session.GetPlayer(session.ActivePlayerId);
        var defenderOwner = session.GetOpponent(session.ActivePlayerId);

        var attacker = new Core.Domain.Cards.CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-004"), attackerOwner.PlayerId, CardZone.MonsterField);
        var defenderAtSlot5 = new Core.Domain.Cards.CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-001"), defenderOwner.PlayerId, CardZone.MonsterField);
        attackerOwner.Board.PlaceMonster(attacker, preferredSlot: 0);
        defenderOwner.Board.PlaceMonster(defenderAtSlot5, preferredSlot: 4); // 5th slot!

        engine.ExecuteAction(session, attackerOwner.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.AdvanceToBattle }, now);

        Assert.Throws<MatchRuleViolationException>(() => engine.ExecuteAction(session, attackerOwner.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.Attack,
            PrimaryCardInstanceId = attacker.InstanceId
        }, now));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Api_RulesAndStandardDeckEndpoints_Return5Plus2SlotsAnd40Plus20Deck()
    {
        var client = _factory.CreateClient();
        var rules = (await client.GetFromJsonAsync<RuleConfig>("/api/decks/rules", JsonOpts))!;
        var deck = (await client.GetFromJsonAsync<StandardDeckConfig>("/api/decks/standard", JsonOpts))!;

        Assert.Equal(5, rules.MaxElementZones);
        Assert.Equal(2, rules.MaxSpellTrapZones);
        Assert.Equal(40, deck.MainDeckCount);
        Assert.Equal(20, deck.ExtraDeckCount);
    }
}
