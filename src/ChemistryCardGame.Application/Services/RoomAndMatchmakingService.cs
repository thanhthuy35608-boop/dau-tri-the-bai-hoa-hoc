using System.Collections.Concurrent;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Rooms;

namespace ChemistryCardGame.Application.Services;

public sealed class RoomAndMatchmakingService
{
    private readonly ConcurrentDictionary<string, MatchRoom> _roomsByCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, (Guid RoomId, string RoomCode, Guid MatchId)> _recentMatches = new();
    private readonly object _roomSync = new();

    private readonly MatchmakingEngine _matchmaking;
    private readonly MatchOrchestratorService _matches;
    private readonly IPlayerRepository _players;
    private readonly IGameDataCatalog _catalog;
    private readonly IRealtimeMatchNotifier _notifier;
    private readonly IRandomProvider _random;
    private readonly IClockProvider _clock;

    public RoomAndMatchmakingService(
        MatchmakingEngine matchmaking,
        MatchOrchestratorService matches,
        IPlayerRepository players,
        IGameDataCatalog catalog,
        IRealtimeMatchNotifier notifier,
        IRandomProvider random,
        IClockProvider clock)
    {
        _matchmaking = matchmaking;
        _matches = matches;
        _players = players;
        _catalog = catalog;
        _notifier = notifier;
        _random = random;
        _clock = clock;
    }

    public async Task<RoomSnapshotDto> CreatePrivateRoomAsync(Guid hostPlayerId, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(hostPlayerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy tài khoản người chơi.");

        MatchRoom room;
        lock (_roomSync)
        {
            RoomCode code;
            do
            {
                code = RoomCode.Generate(_random, _catalog.Balance);
            } while (_roomsByCode.ContainsKey(code.Value));

            var host = new RoomParticipant(
                account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey,
                account.Rank.Rating, account.Rank.RankTier, isHost: true);
            room = new MatchRoom(Guid.NewGuid(), code, host, _clock.UtcNow, TimeSpan.FromMinutes(_catalog.Balance.RoomExpireMinutes));
            _roomsByCode[code.Value] = room;
        }

        var snapshot = room.ToSnapshotDto();
        await _notifier.NotifyRoomUpdatedAsync(snapshot, ct);
        return snapshot;
    }

    public async Task<RoomSnapshotDto> JoinPrivateRoomAsync(Guid playerId, string roomCode, CancellationToken ct = default)
    {
        var normalized = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (!_roomsByCode.TryGetValue(normalized, out var room))
            throw new RoomNotFoundException(normalized);

        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy tài khoản người chơi.");

        RoomSnapshotDto snapshot;
        lock (_roomSync)
        {
            var participant = new RoomParticipant(
                account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey,
                account.Rank.Rating, account.Rank.RankTier, isHost: false);
            room.Join(participant, _clock.UtcNow);
            snapshot = room.ToSnapshotDto();
        }

        await _notifier.NotifyRoomUpdatedAsync(snapshot, ct);
        return snapshot;
    }

    public RoomSnapshotDto GetRoom(string roomCode)
    {
        var normalized = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (!_roomsByCode.TryGetValue(normalized, out var room))
            throw new RoomNotFoundException(normalized);

        lock (_roomSync)
        {
            room.CheckExpiration(_clock.UtcNow);
            return room.ToSnapshotDto();
        }
    }

    public async Task<RoomSnapshotDto> SetReadyAsync(string roomCode, Guid playerId, bool isReady, CancellationToken ct = default)
    {
        var normalized = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (!_roomsByCode.TryGetValue(normalized, out var room))
            throw new RoomNotFoundException(normalized);

        bool shouldStart;
        lock (_roomSync)
        {
            room.SetReady(playerId, isReady, _clock.UtcNow);
            shouldStart = room.CanStartMatch(_clock.UtcNow);
        }

        if (shouldStart)
        {
            await _matches.StartOnlineMatchFromRoomAsync(room, MatchMode.PrivateRoom, ct);
        }

        var snapshot = room.ToSnapshotDto();
        await _notifier.NotifyRoomUpdatedAsync(snapshot, ct);
        return snapshot;
    }

    public async Task<RoomSnapshotDto?> LeaveRoomAsync(string roomCode, Guid playerId, CancellationToken ct = default)
    {
        var normalized = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (!_roomsByCode.TryGetValue(normalized, out var room))
            return null;

        RoomSnapshotDto snapshot;
        lock (_roomSync)
        {
            room.Leave(playerId);
            snapshot = room.ToSnapshotDto();
            if (room.Status == RoomStatus.Expired)
                _roomsByCode.TryRemove(normalized, out _);
        }

        await _notifier.NotifyRoomUpdatedAsync(snapshot, ct);
        return snapshot;
    }

    public async Task<MatchmakingStatusDto> JoinQuickMatchQueueAsync(Guid playerId, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy tài khoản người chơi.");

        _recentMatches.TryRemove(playerId, out _);
        _matchmaking.Enqueue(
            account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey,
            account.Rank.Rating, account.Rank.RankTier, _clock.UtcNow);

        await TryMatchQueuePairsAsync(ct);
        return GetMatchmakingStatus(playerId);
    }

    public MatchmakingStatusDto CancelQuickMatchQueue(Guid playerId)
    {
        _matchmaking.Cancel(playerId);
        return new MatchmakingStatusDto(false, 0, _catalog.Balance.MatchmakingBaseRange, null, null, null);
    }

    public MatchmakingStatusDto GetMatchmakingStatus(Guid playerId)
    {
        if (_recentMatches.TryGetValue(playerId, out var matched))
        {
            return new MatchmakingStatusDto(false, 0, 0, matched.RoomId, matched.RoomCode, matched.MatchId);
        }

        var ticket = _matchmaking.GetTicket(playerId);
        if (ticket is null)
            return new MatchmakingStatusDto(false, 0, _catalog.Balance.MatchmakingBaseRange, null, null, null);

        var now = _clock.UtcNow;
        var waited = Math.Max(0, (int)(now - ticket.EnqueuedAtUtc).TotalSeconds);
        var range = ticket.ComputeAllowedRange(now, _catalog.Balance);
        return new MatchmakingStatusDto(true, waited, range, null, null, null);
    }

    public async Task TryMatchQueuePairsAsync(CancellationToken ct = default)
    {
        var pairs = _matchmaking.TryMatchPairs(_clock.UtcNow);
        foreach (var pair in pairs)
        {
            var code = RoomCode.Generate(_random, _catalog.Balance);
            var host = new RoomParticipant(pair.Player1.PlayerId, pair.Player1.DisplayName, pair.Player1.AvatarKey, pair.Player1.Rating, pair.Player1.RankTier, true);
            var guest = new RoomParticipant(pair.Player2.PlayerId, pair.Player2.DisplayName, pair.Player2.AvatarKey, pair.Player2.Rating, pair.Player2.RankTier, false);

            var room = new MatchRoom(Guid.NewGuid(), code, host, _clock.UtcNow, TimeSpan.FromMinutes(_catalog.Balance.RoomExpireMinutes));
            room.Join(guest, _clock.UtcNow);
            room.SetReady(host.PlayerId, true, _clock.UtcNow);
            room.SetReady(guest.PlayerId, true, _clock.UtcNow);
            _roomsByCode[code.Value] = room;

            var session = await _matches.StartOnlineMatchFromRoomAsync(room, MatchMode.QuickMatch, ct);
            var snap = room.ToSnapshotDto();

            _recentMatches[host.PlayerId] = (room.RoomId, code.Value, session.MatchId);
            _recentMatches[guest.PlayerId] = (room.RoomId, code.Value, session.MatchId);

            await _notifier.NotifyMatchFoundAsync(host.PlayerId, snap, session.MatchId, ct);
            await _notifier.NotifyMatchFoundAsync(guest.PlayerId, snap, session.MatchId, ct);
        }
    }
}
