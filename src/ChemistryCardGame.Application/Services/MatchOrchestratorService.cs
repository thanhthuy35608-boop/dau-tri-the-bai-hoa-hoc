using System.Collections.Concurrent;
using System.Text.Json;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Gameplay;
using ChemistryCardGame.Core.Rooms;

namespace ChemistryCardGame.Application.Services;

public sealed class MatchOrchestratorService
{
    public static readonly Guid AiEasyPlayerId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid AiHardPlayerId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private readonly ConcurrentDictionary<Guid, MatchSession> _activeMatches = new();
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _matchLocks = new();
    private readonly ConcurrentDictionary<Guid, bool> _persistedMatchResults = new();

    private readonly RuleEngine _ruleEngine;
    private readonly IGameDataCatalog _catalog;
    private readonly IPlayerRepository _players;
    private readonly IMatchHistoryRepository _history;
    private readonly ISaveStorage _saveStorage;
    private readonly IRealtimeMatchNotifier _notifier;
    private readonly IAiStrategyFactory _aiFactory;
    private readonly IRandomProvider _random;
    private readonly IClockProvider _clock;
    private readonly int _aiPreAttackDelayMs;

    public MatchOrchestratorService(
        RuleEngine ruleEngine,
        IGameDataCatalog catalog,
        IPlayerRepository players,
        IMatchHistoryRepository history,
        ISaveStorage saveStorage,
        IRealtimeMatchNotifier notifier,
        IAiStrategyFactory aiFactory,
        IRandomProvider random,
        IClockProvider clock,
        int aiPreAttackDelayMs = 0)
    {
        _ruleEngine = ruleEngine;
        _catalog = catalog;
        _players = players;
        _history = history;
        _saveStorage = saveStorage;
        _notifier = notifier;
        _aiFactory = aiFactory;
        _random = random;
        _clock = clock;
        _aiPreAttackDelayMs = Math.Max(0, aiPreAttackDelayMs);
    }

    public async Task<MatchSnapshotDto> StartPracticeAiMatchAsync(Guid playerId, MatchMode mode, CancellationToken ct = default)
    {
        if (mode is not (MatchMode.PracticeAiEasy or MatchMode.PracticeAiHard))
            throw new MatchRuleViolationException("Chế độ luyện tập AI chỉ hỗ trợ Easy hoặc Hard.");

        var player = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy tài khoản người chơi.");

        var isHard = mode == MatchMode.PracticeAiHard;
        var aiId = isHard ? AiHardPlayerId : AiEasyPlayerId;
        var aiName = isHard ? "Thử thách AI (Hard)" : "AI Cơ bản (Easy)";
        var aiRank = isHard ? "Vàng I" : "Đồng II";
        var aiRating = isHard ? 1650 : 950;

        var session = _ruleEngine.StartStandardMatch(
            Guid.NewGuid(),
            roomId: null,
            mode,
            (player.PlayerId, player.Profile.DisplayName, player.Profile.AvatarKey, player.Rank.RankTier, player.Rank.Rating, false),
            (aiId, aiName, "avatar-opponent", aiRank, aiRating, true),
            _catalog.Rules,
            _clock.UtcNow,
            forcedFirstPlayerId: player.PlayerId); // Cho người chơi chủ động đi trước ở chế độ luyện AI

        _activeMatches[session.MatchId] = session;
        return session.ToSnapshotFor(player.PlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
    }

    public async Task<MatchSession> StartOnlineMatchFromRoomAsync(MatchRoom room, MatchMode mode, CancellationToken ct = default)
    {
        if (room.Participants.Count != 2)
            throw new RoomStateException("Cần đủ 2 người chơi để khởi tạo trận đấu.");

        var p1 = room.Participants[0];
        var p2 = room.Participants[1];
        var matchId = Guid.NewGuid();
        room.MarkPlaying(matchId, _clock.UtcNow);

        var session = _ruleEngine.StartStandardMatch(
            matchId,
            room.RoomId,
            mode,
            (p1.PlayerId, p1.DisplayName, p1.AvatarKey, p1.RankTier, p1.Rating, false),
            (p2.PlayerId, p2.DisplayName, p2.AvatarKey, p2.RankTier, p2.Rating, false),
            _catalog.Rules,
            _clock.UtcNow);

        _activeMatches[session.MatchId] = session;
        await BroadcastSnapshotAsync(session, ct);
        return session;
    }

    public async Task<MatchSnapshotDto> GetSnapshotAsync(Guid matchId, Guid viewerPlayerId, CancellationToken ct = default)
    {
        var session = GetSessionOrThrow(matchId);
        if (!session.IsParticipant(viewerPlayerId))
            throw new UnauthorizedMatchActionException("Bạn không có quyền xem trận đấu này.");

        var sem = _matchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
        await sem.WaitAsync(ct);
        try
        {
            var timedOutChanged = _ruleEngine.ProcessTimeouts(session, _clock.UtcNow);
            if (timedOutChanged)
            {
                await RunAiTurnIfNeededAsync(session, ct);
                await PersistResultIfFinishedAsync(session, ct);
                await BroadcastSnapshotAsync(session, ct);
            }
            return session.ToSnapshotFor(viewerPlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
        }
        finally
        {
            sem.Release();
        }
    }

    public async Task<MatchSnapshotDto> SubmitCommandAsync(Guid matchId, Guid actorPlayerId, CommandRequestDto request, CancellationToken ct = default)
    {
        var session = GetSessionOrThrow(matchId);
        var sem = _matchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
        await sem.WaitAsync(ct);
        try
        {
            var command = GameCommandFactory.FromDto(actorPlayerId, request);
            _ruleEngine.ExecuteCommand(session, command, _clock.UtcNow);

            if (session.Status == MatchStatus.InProgress)
                await RunAiTurnIfNeededAsync(session, ct);

            await PersistResultIfFinishedAsync(session, ct);
            await BroadcastSnapshotAsync(session, ct);
            return session.ToSnapshotFor(actorPlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
        }
        finally
        {
            sem.Release();
        }
    }

    public async Task<MatchSnapshotDto> SetPauseAsync(Guid matchId, Guid actorPlayerId, bool paused, CancellationToken ct = default)
    {
        var session = GetSessionOrThrow(matchId);
        if (!session.IsParticipant(actorPlayerId))
            throw new UnauthorizedMatchActionException("Bạn không thuộc trận đấu này.");

        var sem = _matchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
        await sem.WaitAsync(ct);
        try
        {
            session.SetPaused(paused, _clock.UtcNow);
            return session.ToSnapshotFor(actorPlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
        }
        finally
        {
            sem.Release();
        }
    }

    /// <summary>
    /// Replay / Rematch sạch: cấp MatchId mới, CardInstanceId mới, dọn hoàn toàn trạng thái cũ của TV1 & TV2.
    /// </summary>
    public async Task<MatchSnapshotDto> RematchAsync(Guid previousMatchId, Guid requesterPlayerId, CancellationToken ct = default)
    {
        var prev = GetSessionOrThrow(previousMatchId);
        if (!prev.IsParticipant(requesterPlayerId))
            throw new UnauthorizedMatchActionException("Bạn không thuộc trận đấu trước đó.");

        if (prev.Mode is MatchMode.PracticeAiEasy or MatchMode.PracticeAiHard)
            return await StartPracticeAiMatchAsync(requesterPlayerId, prev.Mode, ct);

        var p1 = await _players.GetByIdAsync(prev.Player1.PlayerId, ct);
        var p2 = await _players.GetByIdAsync(prev.Player2.PlayerId, ct);

        var session = _ruleEngine.StartStandardMatch(
            Guid.NewGuid(),
            prev.RoomId,
            prev.Mode,
            (prev.Player1.PlayerId, p1?.Profile.DisplayName ?? prev.Player1.DisplayName, p1?.Profile.AvatarKey ?? prev.Player1.AvatarKey, p1?.Rank.RankTier ?? prev.Player1.RankTier, p1?.Rank.Rating ?? prev.Player1.Rating, false),
            (prev.Player2.PlayerId, p2?.Profile.DisplayName ?? prev.Player2.DisplayName, p2?.Profile.AvatarKey ?? prev.Player2.AvatarKey, p2?.Rank.RankTier ?? prev.Player2.RankTier, p2?.Rank.Rating ?? prev.Player2.Rating, false),
            _catalog.Rules,
            _clock.UtcNow);

        _activeMatches[session.MatchId] = session;
        await BroadcastSnapshotAsync(session, ct);
        return session.ToSnapshotFor(requesterPlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
    }

    public async Task<SavedMatchSummaryDto> SaveMatchAsync(Guid matchId, Guid ownerPlayerId, string? saveName, CancellationToken ct = default)
    {
        var session = GetSessionOrThrow(matchId);
        if (!session.IsParticipant(ownerPlayerId))
            throw new UnauthorizedMatchActionException("Chỉ người chơi trong trận mới được lưu trận đấu.");

        var sem = _matchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
        await sem.WaitAsync(ct);
        try
        {
            var saveDto = session.ExportSaveState(Guid.NewGuid(), ownerPlayerId, saveName ?? $"Lượt {session.Turn.TurnNumber}", _clock.UtcNow);
            return await _saveStorage.SaveAsync(saveDto, ct);
        }
        finally
        {
            sem.Release();
        }
    }

    public async Task<MatchSnapshotDto> LoadSavedMatchAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default)
    {
        var saveDto = await _saveStorage.LoadAsync(saveId, ownerPlayerId, ct);
        var restored = MatchSession.RestoreFromSaveState(saveDto, _catalog, _catalog.Rules);
        _activeMatches[restored.MatchId] = restored;
        return restored.ToSnapshotFor(ownerPlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
    }

    public Task<IReadOnlyList<SavedMatchSummaryDto>> ListSavedMatchesAsync(Guid ownerPlayerId, CancellationToken ct = default) =>
        _saveStorage.ListByOwnerAsync(ownerPlayerId, ct);

    public Task DeleteSavedMatchAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default) =>
        _saveStorage.DeleteAsync(saveId, ownerPlayerId, ct);

    public async Task<IReadOnlyList<MatchHistoryEntryDto>> GetHistoryAsync(Guid playerId, CancellationToken ct = default) =>
        await _history.GetByPlayerIdAsync(playerId, 30, ct);

    public Task<(MatchHistoryEntryDto Entry, IReadOnlyList<ActionLogEntryDto> Logs)?> GetHistoryDetailAsync(Guid matchId, CancellationToken ct = default) =>
        _history.GetDetailAsync(matchId, ct);

    public void UpdatePlayerConnection(Guid playerId, bool isConnected)
    {
        var now = _clock.UtcNow;
        foreach (var match in _activeMatches.Values)
        {
            if (match.Status != MatchStatus.InProgress || !match.IsParticipant(playerId))
                continue;

            var p = match.GetPlayer(playerId);
            p.IsConnected = isConnected;
            p.DisconnectedAtUtc = isConnected ? null : now;
        }
    }

    public async Task TickActiveMatchesAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        foreach (var match in _activeMatches.Values.ToList())
        {
            if (match.Status != MatchStatus.InProgress)
                continue;

            var sem = _matchLocks.GetOrAdd(match.MatchId, _ => new SemaphoreSlim(1, 1));
            if (!await sem.WaitAsync(0, ct))
                continue;
            try
            {
                var changed = _ruleEngine.ProcessTimeouts(match, now);

                // Kiểm tra quá hạn reconnect online
                if (match.Status == MatchStatus.InProgress && !match.CanPauseClock)
                {
                    foreach (var p in new[] { match.Player1, match.Player2 })
                    {
                        if (!p.IsConnected && p.DisconnectedAtUtc.HasValue
                            && (now - p.DisconnectedAtUtc.Value).TotalSeconds >= _catalog.Balance.ReconnectGraceSeconds)
                        {
                            _ruleEngine.ForceDisconnectForfeit(match, p.PlayerId, now);
                            changed = true;
                            break;
                        }
                    }
                }

                if (changed)
                {
                    await RunAiTurnIfNeededAsync(match, ct);
                    await PersistResultIfFinishedAsync(match, ct);
                    await BroadcastSnapshotAsync(match, ct);
                }
            }
            finally
            {
                sem.Release();
            }
        }
    }

    private async Task RunAiTurnIfNeededAsync(MatchSession session, CancellationToken ct)
    {
        if (session.Status != MatchStatus.InProgress)
            return;

        var active = session.GetPlayer(session.Turn.ActivePlayerId);
        if (!active.IsAi)
            return;

        var strategy = _aiFactory.Resolve(session.Mode);
        var maxActions = 16;

        for (var step = 0; step < maxActions && session.Status == MatchStatus.InProgress && session.Turn.ActivePlayerId == active.PlayerId; step++)
        {
            ct.ThrowIfCancellationRequested();
            var aiSnapshot = session.ToSnapshotFor(active.PlayerId, _clock.UtcNow, _ruleEngine.SynthesisResolver);
            var decision = strategy.DecideNextAction(aiSnapshot, _random);

            // Yêu cầu: AI đặt bài xong chờ 5 giây rồi mới thực hiện tấn công người chơi!
            if (decision.CommandType == GameCommandType.Attack && _aiPreAttackDelayMs > 0)
            {
                var scheduledAt = _clock.UtcNow.AddMilliseconds(_aiPreAttackDelayMs);
                session.SetAiAttackPending(scheduledAt);
                _ = CompleteDelayedAiAttackAsync(session.MatchId, active.PlayerId, decision);
                return;
            }

            try
            {
                var cmd = GameCommandFactory.FromDto(active.PlayerId, decision);
                _ruleEngine.ExecuteCommand(session, cmd, _clock.UtcNow);
            }
            catch (ChemistryGameException)
            {
                var endCmd = new EndTurnCommand(Guid.NewGuid(), active.PlayerId);
                _ruleEngine.ExecuteCommand(session, endCmd, _clock.UtcNow);
                break;
            }
        }

        if (session.Status == MatchStatus.InProgress && session.Turn.ActivePlayerId == active.PlayerId && !session.AiAttackPending)
        {
            if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved)
            {
                var fallbackAns = new AnswerChallengeCommand(Guid.NewGuid(), active.PlayerId, "A");
                _ruleEngine.ExecuteCommand(session, fallbackAns, _clock.UtcNow);
            }
            _ruleEngine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), active.PlayerId), _clock.UtcNow);
        }

        await Task.CompletedTask;
    }

    private async Task CompleteDelayedAiAttackAsync(Guid matchId, Guid aiPlayerId, CommandRequestDto attackDecision)
    {
        try
        {
            var remainingMs = _aiPreAttackDelayMs;
            while (remainingMs > 0)
            {
                var slice = Math.Min(250, remainingMs);
                await Task.Delay(slice);
                if (!_activeMatches.TryGetValue(matchId, out var check) || check.Status == MatchStatus.Finished)
                    return;
                if (check.Status == MatchStatus.Paused)
                    continue;
                remainingMs -= slice;
            }

            if (!_activeMatches.TryGetValue(matchId, out var session))
                return;

            var sem = _matchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
            await sem.WaitAsync();
            try
            {
                session.SetAiAttackPending(null);
                if (session.Status != MatchStatus.InProgress || session.Turn.ActivePlayerId != aiPlayerId)
                    return;

                try
                {
                    var attackCmd = GameCommandFactory.FromDto(aiPlayerId, attackDecision);
                    _ruleEngine.ExecuteCommand(session, attackCmd, _clock.UtcNow);
                }
                catch (ChemistryGameException)
                {
                    // Bỏ qua an toàn nếu mục tiêu không còn hợp lệ
                }

                if (session.Status == MatchStatus.InProgress && session.Turn.ActivePlayerId == aiPlayerId)
                {
                    _ruleEngine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), aiPlayerId), _clock.UtcNow);
                }

                await PersistResultIfFinishedAsync(session, CancellationToken.None);
                await BroadcastSnapshotAsync(session, CancellationToken.None);
            }
            finally
            {
                sem.Release();
            }
        }
        catch
        {
            // Background AI continuation guard
        }
    }

    private async Task PersistResultIfFinishedAsync(MatchSession session, CancellationToken ct)
    {
        if (session.Status != MatchStatus.Finished)
            return;
        if (!_persistedMatchResults.TryAdd(session.MatchId, true))
            return;

        var p1 = session.Player1;
        var p2 = session.Player2;
        var winnerName = session.WinnerPlayerId.HasValue
            ? session.GetPlayer(session.WinnerPlayerId.Value).DisplayName
            : null;

        var entry = new MatchHistoryEntryDto(
            session.MatchId,
            session.Mode,
            p1.PlayerId,
            p1.DisplayName,
            p2.PlayerId,
            p2.DisplayName,
            session.WinnerPlayerId,
            winnerName,
            session.EndReason,
            p1.LifePoints.CurrentLp,
            p2.LifePoints.CurrentLp,
            session.Turn.TurnNumber,
            session.Turn.MatchStartedAtUtc,
            session.EndedAtUtc ?? _clock.UtcNow);

        var logsJson = JsonSerializer.Serialize(session.ActionLogs);
        await _history.AddAsync(entry, logsJson, ct);

        // Cập nhật Stats & ELO Rating (chỉ ghép trận & thành tích, không cộng chỉ số thẻ)
        if (!p1.IsAi)
        {
            var acc1 = await _players.GetByIdAsync(p1.PlayerId, ct);
            if (acc1 is not null)
            {
                bool? won = session.WinnerPlayerId is null ? null : session.WinnerPlayerId == p1.PlayerId;
                acc1.Stats.RecordMatchOutcome(won);
                if (session.Mode is MatchMode.QuickMatch or MatchMode.PrivateRoom)
                {
                    var score = won is true ? 1.0 : (won is false ? 0.0 : 0.5);
                    acc1.Rank.ApplyEloMatchResult(p2.Rating, score, _catalog.Balance, _clock.UtcNow);
                }
                await _players.UpdateAsync(acc1, ct);
            }
        }

        if (!p2.IsAi)
        {
            var acc2 = await _players.GetByIdAsync(p2.PlayerId, ct);
            if (acc2 is not null)
            {
                bool? won = session.WinnerPlayerId is null ? null : session.WinnerPlayerId == p2.PlayerId;
                acc2.Stats.RecordMatchOutcome(won);
                if (session.Mode is MatchMode.QuickMatch or MatchMode.PrivateRoom)
                {
                    var score = won is true ? 1.0 : (won is false ? 0.0 : 0.5);
                    acc2.Rank.ApplyEloMatchResult(p1.Rating, score, _catalog.Balance, _clock.UtcNow);
                }
                await _players.UpdateAsync(acc2, ct);
            }
        }
    }

    private async Task BroadcastSnapshotAsync(MatchSession session, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var p1Snap = session.ToSnapshotFor(session.Player1.PlayerId, now, _ruleEngine.SynthesisResolver);
        var p2Snap = session.ToSnapshotFor(session.Player2.PlayerId, now, _ruleEngine.SynthesisResolver);
        await _notifier.NotifyMatchUpdatedAsync(session.MatchId, session.Player1.PlayerId, session.Player2.PlayerId, p1Snap, p2Snap, ct);
    }

    private MatchSession GetSessionOrThrow(Guid matchId)
    {
        if (!_activeMatches.TryGetValue(matchId, out var session))
            throw new MatchRuleViolationException("Không tìm thấy trận đấu đang hoạt động (có thể đã kết thúc hoặc chưa nạp).");
        return session;
    }
}
