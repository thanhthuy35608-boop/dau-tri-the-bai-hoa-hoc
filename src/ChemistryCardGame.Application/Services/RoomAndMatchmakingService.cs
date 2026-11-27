using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Matchmaking;
using ChemistryCardGame.Core.Rules;

namespace ChemistryCardGame.Application.Services;

public sealed class RoomAndMatchmakingService
{
    private readonly IMatchSessionStore _store;
    private readonly IPlayerRepository _players;
    private readonly IRuleEngine _ruleEngine;
    private readonly IMatchmakingStrategy _matchmaking;
    private readonly DeckCatalog _catalog;
    private readonly MatchViewProjector _projector;
    private readonly IGameNotifier _notifier;
    private readonly IRandomProvider _random;
    private readonly IClock _clock;
    private readonly object _queueLock = new();

    public RoomAndMatchmakingService(
        IMatchSessionStore store,
        IPlayerRepository players,
        IRuleEngine ruleEngine,
        IMatchmakingStrategy matchmaking,
        DeckCatalog catalog,
        MatchViewProjector projector,
        IGameNotifier notifier,
        IRandomProvider random,
        IClock clock)
    {
        _store = store;
        _players = players;
        _ruleEngine = ruleEngine;
        _matchmaking = matchmaking;
        _catalog = catalog;
        _projector = projector;
        _notifier = notifier;
        _random = random;
        _clock = clock;
    }

    public async Task<RoomDto> CreatePrivateRoomAsync(Guid playerId, CancellationToken ct = default)
    {
        EnsurePlayerFree(playerId);
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy người chơi.");

        RoomCode code;
        do
        {
            code = RoomCode.Generate(_random, _catalog.Rules);
        } while (_store.GetRoomByCode(code.Value) is not null);

        var now = _clock.UtcNow;
        var host = new RoomParticipant(account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey, account.Rank.TierName, account.Rank.Rating);
        var room = new MatchRoom(Guid.NewGuid(), code, host, MatchMode.PrivateRoom, now, now.AddMinutes(_catalog.Rules.RoomExpirationMinutes));

        _store.SaveRoom(room);
        account.SetPresence(PlayerPresence.InRoom, now);
        await _players.UpdateAsync(account, ct);

        var dto = room.ToDto();
        await _notifier.NotifyRoomUpdatedAsync(dto);
        return dto;
    }

    public async Task<RoomDto> JoinPrivateRoomAsync(Guid playerId, string rawRoomCode, CancellationToken ct = default)
    {
        EnsurePlayerFree(playerId);
        var parsed = RoomCode.Parse(rawRoomCode, _catalog.Rules);
        var room = _store.GetRoomByCode(parsed.Value)
            ?? throw new RoomNotFoundException($"Không tìm thấy phòng có mã '{parsed.Value}'.");

        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy người chơi.");

        var guest = new RoomParticipant(account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey, account.Rank.TierName, account.Rank.Rating);
        room.Join(guest, _clock.UtcNow);
        _store.SaveRoom(room);

        account.SetPresence(PlayerPresence.InRoom, _clock.UtcNow);
        await _players.UpdateAsync(account, ct);

        var dto = room.ToDto();
        await _notifier.NotifyRoomUpdatedAsync(dto);
        return dto;
    }

    public async Task<RoomDto> SetReadyAsync(Guid playerId, Guid roomId, bool isReady, CancellationToken ct = default)
    {
        var room = _store.GetRoomById(roomId)
            ?? throw new RoomNotFoundException("Không tìm thấy phòng.");

        room.SetPlayerReady(playerId, isReady);

        if (room.CanStartMatch())
        {
            await StartMatchForRoomAsync(room, ct);
        }
        else
        {
            _store.SaveRoom(room);
            await _notifier.NotifyRoomUpdatedAsync(room.ToDto());
        }

        return room.ToDto();
    }

    public async Task LeaveRoomAsync(Guid playerId, Guid roomId, CancellationToken ct = default)
    {
        var room = _store.GetRoomById(roomId)
            ?? throw new RoomNotFoundException("Không tìm thấy phòng.");
        room.Leave(playerId);
        _store.SaveRoom(room);

        var account = await _players.GetByIdAsync(playerId, ct);
        if (account is not null)
        {
            account.SetPresence(PlayerPresence.Online, _clock.UtcNow);
            await _players.UpdateAsync(account, ct);
        }

        await _notifier.NotifyRoomUpdatedAsync(room.ToDto());
    }

    public RoomDto? GetRoomForPlayer(Guid playerId) => _store.FindActiveRoomForPlayer(playerId)?.ToDto();
    public RoomDto? GetRoomByCode(string code) => _store.GetRoomByCode(RoomCode.Parse(code, _catalog.Rules).Value)?.ToDto();

    public async Task<MatchViewDto> StartPracticeAiMatchAsync(Guid playerId, MatchMode aiMode, CancellationToken ct = default)
    {
        if (aiMode != MatchMode.PracticeAiEasy && aiMode != MatchMode.PracticeAiHard)
            throw new MatchRuleViolationException("Chế độ luyện tập AI không hợp lệ.");

        EnsurePlayerFree(playerId);
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy người chơi.");

        var now = _clock.UtcNow;
        var human = new RoomParticipant(account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey, account.Rank.TierName, account.Rank.Rating, isAi: false, isReady: true);
        var botId = Guid.NewGuid();
        var botName = aiMode == MatchMode.PracticeAiHard ? "Bot Hóa Học (Khó)" : "Bot Hóa Học (Dễ)";
        var bot = new RoomParticipant(botId, botName, "avatar-opp", account.Rank.TierName, account.Rank.Rating, isAi: true, isReady: true);

        var session = _ruleEngine.CreateMatch(Guid.NewGuid(), null, null, aiMode, human, bot, now);
        _store.SaveMatch(session);

        account.SetPresence(PlayerPresence.InMatch, now);
        await _players.UpdateAsync(account, ct);

        return _projector.ProjectFor(session, playerId, _catalog.Balance, now);
    }

    public async Task<MatchViewDto> RematchAsync(Guid actorPlayerId, Guid previousMatchId, CancellationToken ct = default)
    {
        var oldSession = _store.GetMatch(previousMatchId)
            ?? throw new RoomNotFoundException("Không tìm thấy ván đấu trước để tái đấu.");
        if (oldSession.Status != MatchStatus.Completed)
            throw new MatchRuleViolationException("Chỉ được tái đấu sau khi trận hiện tại kết thúc.");

        var oldP1 = oldSession.PlayerA;
        var oldP2 = oldSession.PlayerB;
        if (actorPlayerId != oldP1.PlayerId && actorPlayerId != oldP2.PlayerId)
            throw new RoomAccessDeniedException("Bạn không thuộc trận đấu này.");

        // Clean state: new MatchId, new CardInstanceIds, fresh timers and ActionIds
        var pA = new RoomParticipant(oldP1.PlayerId, oldP1.DisplayName, oldP1.AvatarKey, oldP1.RankTier, oldP1.Rating, oldP1.IsAi, isReady: true);
        var pB = new RoomParticipant(oldP2.PlayerId, oldP2.DisplayName, oldP2.AvatarKey, oldP2.RankTier, oldP2.Rating, oldP2.IsAi, isReady: true);

        var now = _clock.UtcNow;
        RoomDto? updatedRoom = null;
        Guid? newRoomId = oldSession.RoomId;
        string? newRoomCode = oldSession.RoomCode;

        if (oldSession.RoomId is not null)
        {
            var oldRoom = _store.GetRoomById(oldSession.RoomId.Value);
            if (oldRoom is not null)
            {
                var freshCode = RoomCode.Generate(_random, _catalog.Rules);
                var freshRoom = new MatchRoom(Guid.NewGuid(), freshCode, pA, oldSession.Mode, now, now.AddMinutes(_catalog.Rules.RoomExpirationMinutes));
                freshRoom.Join(pB, now);
                freshRoom.SetPlayerReady(pA.PlayerId, true);
                freshRoom.SetPlayerReady(pB.PlayerId, true);
                var freshMatch = _ruleEngine.CreateMatch(Guid.NewGuid(), freshRoom.RoomId, freshCode.Value, oldSession.Mode, pA, pB, now);
                freshRoom.MarkMatchStarted(freshMatch.MatchId);
                _store.RemoveMatch(oldSession.MatchId);
                _store.SaveRoom(freshRoom);
                _store.SaveMatch(freshMatch);
                updatedRoom = freshRoom.ToDto();
                await _notifier.NotifyMatchFoundAsync(pA.PlayerId, pB.PlayerId, updatedRoom);
                var viewA = _projector.ProjectFor(freshMatch, pA.PlayerId, _catalog.Balance, now);
                var viewB = _projector.ProjectFor(freshMatch, pB.PlayerId, _catalog.Balance, now);
                await _notifier.NotifyMatchUpdatedAsync(freshMatch.MatchId, viewA, viewB);
                return _projector.ProjectFor(freshMatch, actorPlayerId, _catalog.Balance, now);
            }
        }

        _store.RemoveMatch(oldSession.MatchId);
        var newSession = _ruleEngine.CreateMatch(Guid.NewGuid(), newRoomId, newRoomCode, oldSession.Mode, pA, pB, now);
        _store.SaveMatch(newSession);
        return _projector.ProjectFor(newSession, actorPlayerId, _catalog.Balance, now);
    }

    public async Task<MatchmakingTicket> EnqueueQuickMatchAsync(Guid playerId, CancellationToken ct = default)
    {
        EnsurePlayerFree(playerId);
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy người chơi.");

        MatchmakingTicket ticket;
        lock (_queueLock)
        {
            if (_store.GetActiveTicketForPlayer(playerId) is not null)
                throw new RoomAccessDeniedException("Bạn đã nằm trong hàng đợi tìm trận.");

            var now = _clock.UtcNow;
            ticket = new MatchmakingTicket(Guid.NewGuid(), account.PlayerId, account.Profile.DisplayName, account.Profile.AvatarKey, account.Rank.TierName, account.Rank.Rating, now);
            _store.EnqueueTicket(ticket);
        }

        account.SetPresence(PlayerPresence.Queuing, _clock.UtcNow);
        await _players.UpdateAsync(account, ct);
        await TryProcessMatchmakingQueueAsync(ct);
        return ticket;
    }

    public async Task CancelQuickMatchAsync(Guid playerId, CancellationToken ct = default)
    {
        lock (_queueLock)
        {
            var ticket = _store.GetActiveTicketForPlayer(playerId);
            ticket?.Cancel();
        }

        var account = await _players.GetByIdAsync(playerId, ct);
        if (account is not null && account.Presence == PlayerPresence.Queuing)
        {
            account.SetPresence(PlayerPresence.Online, _clock.UtcNow);
            await _players.UpdateAsync(account, ct);
        }
    }

    public async Task<int> TryProcessMatchmakingQueueAsync(CancellationToken ct = default)
    {
        IReadOnlyList<MatchmakingPair> pairs;
        lock (_queueLock)
        {
            var active = _store.GetActiveTickets();
            pairs = _matchmaking.Match(active, _clock.UtcNow, _catalog.Balance.Matchmaking);
        }

        foreach (var pair in pairs)
        {
            var now = _clock.UtcNow;
            RoomCode code;
            do
            {
                code = RoomCode.Generate(_random, _catalog.Rules);
            } while (_store.GetRoomByCode(code.Value) is not null);

            var pA = new RoomParticipant(pair.PlayerA.PlayerId, pair.PlayerA.DisplayName, pair.PlayerA.AvatarKey, pair.PlayerA.RankTier, pair.PlayerA.Rating, isReady: true);
            var pB = new RoomParticipant(pair.PlayerB.PlayerId, pair.PlayerB.DisplayName, pair.PlayerB.AvatarKey, pair.PlayerB.RankTier, pair.PlayerB.Rating, isReady: true);

            var room = new MatchRoom(Guid.NewGuid(), code, pA, MatchMode.QuickMatch, now, now.AddMinutes(_catalog.Rules.RoomExpirationMinutes));
            room.Join(pB, now);
            room.SetPlayerReady(pA.PlayerId, true);
            room.SetPlayerReady(pB.PlayerId, true);

            await StartMatchForRoomAsync(room, ct);
            await _notifier.NotifyMatchFoundAsync(pA.PlayerId, pB.PlayerId, room.ToDto());
        }

        return pairs.Count;
    }

    private async Task StartMatchForRoomAsync(MatchRoom room, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var session = _ruleEngine.CreateMatch(
            Guid.NewGuid(),
            room.RoomId,
            room.Code.Value,
            room.Mode,
            room.Participants[0],
            room.Participants[1],
            now);

        room.MarkMatchStarted(session.MatchId);
        _store.SaveRoom(room);
        _store.SaveMatch(session);

        foreach (var p in room.Participants)
        {
            var acc = await _players.GetByIdAsync(p.PlayerId, ct);
            if (acc is not null)
            {
                acc.SetPresence(PlayerPresence.InMatch, now);
                await _players.UpdateAsync(acc, ct);
            }
        }

        var dto = room.ToDto();
        await _notifier.NotifyRoomUpdatedAsync(dto);
        var viewA = _projector.ProjectFor(session, session.PlayerA.PlayerId, _catalog.Balance, now);
        var viewB = _projector.ProjectFor(session, session.PlayerB.PlayerId, _catalog.Balance, now);
        await _notifier.NotifyMatchUpdatedAsync(session.MatchId, viewA, viewB);
    }

    private void EnsurePlayerFree(Guid playerId)
    {
        var activeMatch = _store.FindActiveMatchForPlayer(playerId);
        if (activeMatch is not null)
            throw new RoomAccessDeniedException("Bạn đang trong một trận đấu chưa kết thúc.");

        var activeRoom = _store.FindActiveRoomForPlayer(playerId);
        if (activeRoom is not null)
            throw new RoomAccessDeniedException($"Bạn đang ở trong phòng '{activeRoom.Code.Value}'. Hãy rời phòng trước.");
    }
}
