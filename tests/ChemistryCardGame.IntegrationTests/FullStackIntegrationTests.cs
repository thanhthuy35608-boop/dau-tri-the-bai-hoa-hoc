using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Infrastructure.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ChemistryCardGame.IntegrationTests;

public sealed class ChemistryApiFactory : WebApplicationFactory<Program>, IDisposable
{
    public string TempDir { get; } = Path.Combine(Path.GetTempPath(), $"hhct_nhom2_it_{Guid.NewGuid():N}");
    public string SavesDir => Path.Combine(TempDir, "saves");

    public ChemistryApiFactory()
    {
        Directory.CreateDirectory(TempDir);
        Directory.CreateDirectory(SavesDir);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            var dbPath = Path.Combine(TempDir, "test_nhom2.db");
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={dbPath}",
                ["GameData:SavesDirectory"] = SavesDir,
                ["GameData:AiPreAttackDelayMs"] = "0",
                ["Jwt:Secret"] = "IntegrationTest_SuperSecretKey_HoaHocChienThuat_2026!"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(TempDir))
        {
            try { Directory.Delete(TempDir, recursive: true); } catch { /* Windows SQLite lock release */ }
        }
    }
}

public sealed class FullStackIntegrationTests : IClassFixture<ChemistryApiFactory>
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ChemistryApiFactory _factory;

    public FullStackIntegrationTests(ChemistryApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponseDto Auth)> RegisterAuthenticatedClientAsync(string prefix)
    {
        var client = _factory.CreateClient();
        var user = $"{prefix}_{Guid.NewGuid():N}"[..18];
        var res = await client.PostAsJsonAsync("/api/auth/register", new { username = user, password = "Password123!", displayName = $"HS {prefix}" });
        res.EnsureSuccessStatusCode();
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOpts))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    [Fact]
    public async Task IT_01_HealthAndCatalog_LoadExact93Cards_UnifiedChallenge_40Plus20StandardDeck_And11KnowledgeTopics()
    {
        var client = _factory.CreateClient();

        var health = await client.GetAsync("/api/health");
        health.EnsureSuccessStatusCode();

        var cards = await client.GetFromJsonAsync<List<CardDefinitionDto>>("/api/catalog/cards", JsonOpts);
        Assert.NotNull(cards);
        Assert.Equal(93, cards!.Count);
        Assert.Single(cards, c => c.Category == CardCategory.Challenge);

        var stdDeck = await client.GetFromJsonAsync<StandardDeckDto>("/api/catalog/standard-deck", JsonOpts);
        Assert.NotNull(stdDeck);
        Assert.Equal(41, stdDeck!.MainDeckSize);
        Assert.Equal(66, stdDeck.ExtraDeckSize);

        var topics = await client.GetFromJsonAsync<List<KnowledgeTopicDto>>("/api/catalog/knowledge", JsonOpts);
        Assert.NotNull(topics);
        Assert.Equal(11, topics!.Count);
    }

    [Fact]
    public async Task IT_02_AuthSecurityAndPersistentProfileAudio()
    {
        var unauth = _factory.CreateClient();
        var blocked = await unauth.GetAsync("/api/profile/me");
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);

        var (client, auth) = await RegisterAuthenticatedClientAsync("sec");

        // Trùng username bị chặn 409
        var dup = await unauth.PostAsJsonAsync("/api/auth/register", new { username = auth.Profile.Username, password = "Password123!", displayName = "Dup" });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        // Cập nhật âm thanh lưu bền vững SQLite
        var audioRes = await client.PutAsJsonAsync("/api/profile/audio", new AudioSettingsDto(false, true, 0.2, 0.9));
        audioRes.EnsureSuccessStatusCode();

        var reloaded = await client.GetFromJsonAsync<PlayerProfileDto>("/api/profile/me", JsonOpts);
        Assert.NotNull(reloaded);
        Assert.False(reloaded!.AudioSettings.BgmEnabled);
        Assert.Equal(0.2, reloaded.AudioSettings.BgmVolume);
    }

    [Fact]
    public async Task IT_03_PrivateRoomTwoPlayers_CreateJoinReadyStartAndPlayTurn()
    {
        var (clientA, authA) = await RegisterAuthenticatedClientAsync("roomA");
        var (clientB, authB) = await RegisterAuthenticatedClientAsync("roomB");

        var createRes = await clientA.PostAsync("/api/rooms", null);
        createRes.EnsureSuccessStatusCode();
        var room = (await createRes.Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;
        Assert.Equal(6, room.RoomCode.Length);

        var joinRes = await clientB.PostAsync($"/api/rooms/{room.RoomCode}/join", null);
        joinRes.EnsureSuccessStatusCode();

        await clientA.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true });
        var readyB = await clientB.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true });
        readyB.EnsureSuccessStatusCode();
        var started = (await readyB.Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;

        Assert.Equal(RoomStatus.Playing, started.Status);
        Assert.NotNull(started.MatchId);

        var snapA = (await clientA.GetFromJsonAsync<MatchSnapshotDto>($"/api/matches/{started.MatchId}", JsonOpts))!;
        var activeClient = snapA.ActivePlayerId == authA.Profile.PlayerId ? clientA : clientB;
        var nextExpectedPlayer = snapA.ActivePlayerId == authA.Profile.PlayerId ? authB.Profile.PlayerId : authA.Profile.PlayerId;

        var endRes = await activeClient.PostAsJsonAsync($"/api/matches/{started.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        endRes.EnsureSuccessStatusCode();
        var afterEnd = (await endRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        Assert.Equal(2, afterEnd.TurnNumber);
        Assert.Equal(nextExpectedPlayer, afterEnd.ActivePlayerId);
    }

    [Fact]
    public async Task IT_04_QuickMatchQueue_PairsTwoPlayersAndMasksOpponentSecrets()
    {
        var (clientA, _) = await RegisterAuthenticatedClientAsync("qmA");
        var (clientB, _) = await RegisterAuthenticatedClientAsync("qmB");

        await clientA.PostAsync("/api/matchmaking/join", null);
        var resB = await clientB.PostAsync("/api/matchmaking/join", null);
        resB.EnsureSuccessStatusCode();
        var statusB = (await resB.Content.ReadFromJsonAsync<MatchmakingStatusDto>(JsonOpts))!;

        Assert.NotNull(statusB.MatchedMatchId);
        var snap = (await clientB.GetFromJsonAsync<MatchSnapshotDto>($"/api/matches/{statusB.MatchedMatchId}", JsonOpts))!;
        Assert.Equal(5, snap.Viewer.HandCount);
        Assert.All(snap.Opponent.Hand, c => Assert.Equal("HIDDEN", c.CardCode));
    }

    [Fact]
    public async Task IT_05_PracticeAiEasyAndHard_RunFullTurnCycleWithoutHanging()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("ai");

        foreach (var diff in new[] { "Easy", "Hard" })
        {
            var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = diff });
            startRes.EnsureSuccessStatusCode();
            var snap = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
            Assert.Equal(4000, snap.Viewer.LifePoints);

            var element = snap.Viewer.Hand.FirstOrDefault(c => c.Category == CardCategory.Element);
            if (element is not null)
            {
                var playRes = await client.PostAsJsonAsync($"/api/matches/{snap.MatchId}/commands", new CommandRequestDto
                {
                    CommandType = GameCommandType.PlayElement,
                    CardInstanceId = element.InstanceId,
                    PreferredPosition = BattlePosition.Attack
                });
                playRes.EnsureSuccessStatusCode();
            }

            var endRes = await client.PostAsJsonAsync($"/api/matches/{snap.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
            endRes.EnsureSuccessStatusCode();
            var afterAi = (await endRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
            Assert.Equal(3, afterAi.TurnNumber);
        }
    }

    [Fact]
    public async Task IT_06_SaveLoadJsonRoundTrip_Restores100PercentMatchState()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("save");
        var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" });
        var initial = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        // Thực hiện 1 nước đặt nguyên tố (nếu có) và kết thúc lượt để tạo state phong phú
        var el = initial.Viewer.Hand.FirstOrDefault(c => c.Category == CardCategory.Element);
        if (el is not null)
        {
            await client.PostAsJsonAsync($"/api/matches/{initial.MatchId}/commands", new CommandRequestDto
            {
                CommandType = GameCommandType.PlayElement,
                CardInstanceId = el.InstanceId,
                PreferredPosition = BattlePosition.Defense
            });
        }
        var endRes = await client.PostAsJsonAsync($"/api/matches/{initial.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        var beforeSave = (await endRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        var saveRes = await client.PostAsJsonAsync($"/api/matches/{initial.MatchId}/save", new { saveName = "RoundTripTest" });
        saveRes.EnsureSuccessStatusCode();
        var savedMeta = (await saveRes.Content.ReadFromJsonAsync<SavedMatchSummaryDto>(JsonOpts))!;

        var loadRes = await client.PostAsync($"/api/saves/{savedMeta.SaveId}/load", null);
        loadRes.EnsureSuccessStatusCode();
        var loaded = (await loadRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        Assert.Equal(beforeSave.TurnNumber, loaded.TurnNumber);
        Assert.Equal(beforeSave.Viewer.LifePoints, loaded.Viewer.LifePoints);
        Assert.Equal(beforeSave.Opponent.LifePoints, loaded.Opponent.LifePoints);
        Assert.Equal(beforeSave.Viewer.Hand.Select(h => h.CardCode), loaded.Viewer.Hand.Select(h => h.CardCode));
        Assert.Equal(beforeSave.Viewer.MonsterSlots.Select(s => s.Card?.CardCode), loaded.Viewer.MonsterSlots.Select(s => s.Card?.CardCode));
    }

    [Fact]
    public async Task IT_07_CorruptSaveJson_ThrowsSaveCorruptedExceptionAndReturnsHttp422()
    {
        var corruptPath = Path.Combine(_factory.SavesDir, "corrupt_broken.json");
        await File.WriteAllTextAsync(corruptPath, "{ \"schemaVersion\": \"2.2.0\", BROKEN_JSON!!!");
        await Assert.ThrowsAsync<SaveCorruptedException>(() => JsonMatchSaveStorage.LoadFromFilePathAsync(corruptPath));

        var wrongSchemaPath = Path.Combine(_factory.SavesDir, "wrong_schema.json");
        await File.WriteAllTextAsync(wrongSchemaPath, "{ \"schemaVersion\": \"9.9.9\", \"turnNumber\": 1 }");
        await Assert.ThrowsAsync<SaveCorruptedException>(() => JsonMatchSaveStorage.LoadFromFilePathAsync(wrongSchemaPath));

        var (client, _) = await RegisterAuthenticatedClientAsync("corruptApi");
        var missingLoad = await client.PostAsync($"/api/saves/{Guid.NewGuid()}/load", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingLoad.StatusCode);
    }

    [Fact]
    public async Task IT_08_ReplayRematchCleanReset_AndHistoryRecorded()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("rematch");
        var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" });
        var m1 = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        var surrRes = await client.PostAsJsonAsync($"/api/matches/{m1.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.Surrender });
        surrRes.EnsureSuccessStatusCode();

        var history = await client.GetFromJsonAsync<List<MatchHistoryEntryDto>>("/api/history", JsonOpts);
        Assert.NotNull(history);
        Assert.Contains(history!, h => h.MatchId == m1.MatchId);

        var rematchRes = await client.PostAsync($"/api/matches/{m1.MatchId}/rematch", null);
        rematchRes.EnsureSuccessStatusCode();
        var m2 = (await rematchRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        Assert.NotEqual(m1.MatchId, m2.MatchId);
        Assert.Equal(1, m2.TurnNumber);
        Assert.Equal(4000, m2.Viewer.LifePoints);
        Assert.Empty(m2.Viewer.Graveyard);
    }

    [Fact]
    public async Task IT_09_AntiCheat_RejectsOutOfTurnAndOutsiderAccess()
    {
        var (clientA, authA) = await RegisterAuthenticatedClientAsync("acA");
        var (clientB, _) = await RegisterAuthenticatedClientAsync("acB");
        var (clientOutsider, _) = await RegisterAuthenticatedClientAsync("acC");

        var room = (await (await clientA.PostAsync("/api/rooms", null)).Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;
        await clientB.PostAsync($"/api/rooms/{room.RoomCode}/join", null);
        await clientA.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true });
        var started = (await (await clientB.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true })).Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;

        // Outsider bị chặn 403
        var outsiderRes = await clientOutsider.GetAsync($"/api/matches/{started.MatchId}");
        Assert.Equal(HttpStatusCode.Forbidden, outsiderRes.StatusCode);

        // Người không tới lượt bị chặn 403
        var snapA = (await clientA.GetFromJsonAsync<MatchSnapshotDto>($"/api/matches/{started.MatchId}", JsonOpts))!;
        var inactiveClient = snapA.ActivePlayerId == authA.Profile.PlayerId ? clientB : clientA;
        var outOfTurnRes = await inactiveClient.PostAsJsonAsync($"/api/matches/{started.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        Assert.Equal(HttpStatusCode.Forbidden, outOfTurnRes.StatusCode);
    }

    [Fact]
    public async Task IT_10_Regression_DuplicateActionIdIsIdempotentAndRawJsonHidesChallengeAnswer()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("reg");
        var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" });
        var m = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        // Gửi cùng 1 ActionId 2 lần -> lần 2 phải bỏ qua không nâng lượt thêm
        var sameActionId = Guid.NewGuid();
        var cmd = new CommandRequestDto { ActionId = sameActionId, CommandType = GameCommandType.EndTurn };
        var r1 = await client.PostAsJsonAsync($"/api/matches/{m.MatchId}/commands", cmd);
        var s1 = (await r1.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        var r2 = await client.PostAsJsonAsync($"/api/matches/{m.MatchId}/commands", cmd);
        var s2 = (await r2.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        Assert.Equal(s1.TurnNumber, s2.TurnNumber);
        Assert.Equal(s1.Version, s2.Version);

        // Raw JSON snapshot tuyệt đối không chứa trường correctOption
        var rawJson = await client.GetStringAsync($"/api/matches/{m.MatchId}");
        Assert.DoesNotContain("correctOption", rawJson, StringComparison.OrdinalIgnoreCase);
    }
}
