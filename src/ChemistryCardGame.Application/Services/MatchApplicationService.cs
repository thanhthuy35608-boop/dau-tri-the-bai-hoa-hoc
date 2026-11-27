using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;

namespace ChemistryCardGame.Application.Services;

public sealed class MatchApplicationService
{
    private readonly IMatchSessionStore _store;
    private readonly IPlayerRepository _players;
    private readonly IMatchRepository _matches;
    private readonly IRuleEngine _ruleEngine;
    private readonly IAiStrategyFactory _aiFactory;
    private readonly DeckCatalog _catalog;
    private readonly MatchViewProjector _projector;
    private readonly MatchSnapshotMapper _snapshotMapper;
    private readonly ISaveStorage _saveStorage;
    private readonly IGameNotifier _notifier;
    private readonly IRandomProvider _random;
    private readonly IClock _clock;

    public MatchApplicationService(
        IMatchSessionStore store,
        IPlayerRepository players,
        IMatchRepository matches,
        IRuleEngine ruleEngine,
        IAiStrategyFactory aiFactory,
        DeckCatalog catalog,
        MatchViewProjector projector,
        MatchSnapshotMapper snapshotMapper,
        ISaveStorage saveStorage,
        IGameNotifier notifier,
        IRandomProvider random,
        IClock clock)
    {
        _store = store;
        _players = players;
        _matches = matches;
        _ruleEngine = ruleEngine;
        _aiFactory = aiFactory;
        _catalog = catalog;
        _projector = projector;
        _snapshotMapper = snapshotMapper;
        _saveStorage = saveStorage;
        _notifier = notifier;
        _random = random;
        _clock = clock;
    }

    public MatchViewDto GetMatchView(Guid matchId, Guid viewerPlayerId)
    {
        var session = _store.GetMatch(matchId)
            ?? throw new RoomNotFoundException("Không tìm thấy ván đấu.");
        _ruleEngine.TickTimeouts(session, _clock.UtcNow);
        return _projector.ProjectFor(session, viewerPlayerId, _catalog.Balance, _clock.UtcNow);
    }

    public MatchViewDto? GetActiveMatchForPlayer(Guid playerId)
    {
        var session = _store.FindActiveMatchForPlayer(playerId);
        if (session is null) return null;
        _ruleEngine.TickTimeouts(session, _clock.UtcNow);
        return _projector.ProjectFor(session, playerId, _catalog.Balance, _clock.UtcNow);
    }

    public async Task<ActionExecutionResultDto> ExecuteActionAsync(Guid actorPlayerId, ActionRequestDto request, CancellationToken ct = default)
    {
        var session = _store.GetMatch(request.MatchId)
            ?? throw new RoomNotFoundException("Không tìm thấy ván đấu.");

        string message;
        lock (session)
        {
            message = _ruleEngine.ExecuteAction(session, actorPlayerId, request, _clock.UtcNow);
            _store.SaveMatch(session);
        }

        if (session.Status == MatchStatus.Completed)
            await FinalizeCompletedMatchAsync(session, ct);
        else
            await RunAiTurnIfNeededAsync(session, ct);

        await BroadcastMatchStateAsync(session);

        var view = _projector.ProjectFor(session, actorPlayerId, _catalog.Balance, _clock.UtcNow);
        return new ActionExecutionResultDto
        {
            Succeeded = true,
            Message = message,
            UpdatedView = view
        };
    }

    public async Task RunAiTurnIfNeededAsync(MatchSession session, CancellationToken ct = default)
    {
        if (session.Status != MatchStatus.Playing)
            return;

        var strategy = _aiFactory.Resolve(session.Mode);
        int safetySteps = 0;

        while (session.Status == MatchStatus.Playing && safetySteps < 20)
        {
            var activePlayer = session.GetPlayer(session.ActivePlayerId);
            if (!activePlayer.IsAi)
                break;

            var aiView = _projector.ProjectFor(session, activePlayer.PlayerId, _catalog.Balance, _clock.UtcNow);
            var nextAction = strategy.ChooseNextAction(aiView, _catalog, _random);
            if (nextAction is null)
                break;

            lock (session)
            {
                _ruleEngine.ExecuteAction(session, activePlayer.PlayerId, nextAction, _clock.UtcNow);
                _store.SaveMatch(session);
            }

            safetySteps++;
            if (session.Status == MatchStatus.Completed)
            {
                await FinalizeCompletedMatchAsync(session, ct);
                break;
            }
        }
    }

    public async Task TickAllActiveMatchesAsync(CancellationToken ct = default)
    {
        foreach (var session in _store.GetActiveMatches())
        {
            long prevVersion = session.Version;
            lock (session)
            {
                _ruleEngine.TickTimeouts(session, _clock.UtcNow);
                _store.SaveMatch(session);
            }

            if (session.Status == MatchStatus.Completed)
                await FinalizeCompletedMatchAsync(session, ct);
            else if (session.Version != prevVersion)
                await RunAiTurnIfNeededAsync(session, ct);

            if (session.Version != prevVersion)
                await BroadcastMatchStateAsync(session);
        }
    }

    public async Task<GameStateSnapshotDto> SaveMatchSnapshotAsync(Guid matchId, Guid requesterId, CancellationToken ct = default)
    {
        var session = _store.GetMatch(matchId)
            ?? throw new RoomNotFoundException("Không tìm thấy ván đấu để lưu.");
        _ = session.GetPlayer(requesterId);

        var snapshot = _snapshotMapper.ToSnapshot(session, _clock.UtcNow);
        await _saveStorage.SaveAsync($"match_{matchId:N}", snapshot, ct);
        return snapshot;
    }

    public async Task<MatchViewDto> LoadMatchSnapshotAsync(string saveKey, Guid requesterId, CancellationToken ct = default)
    {
        var snapshot = await _saveStorage.LoadAsync(saveKey, ct);
        var restored = _snapshotMapper.FromSnapshot(snapshot, _catalog);
        _ = restored.GetPlayer(requesterId);
        _store.SaveMatch(restored);
        return _projector.ProjectFor(restored, requesterId, _catalog.Balance, _clock.UtcNow);
    }

    public Task<IReadOnlyList<MatchHistorySummaryDto>> GetPlayerHistoryAsync(Guid playerId, CancellationToken ct = default)
        => _matches.GetPlayerHistoryAsync(playerId, 20, ct);

    public Task<MatchHistoryDetailDto?> GetHistoryDetailAsync(Guid matchId, CancellationToken ct = default)
        => _matches.GetHistoryDetailAsync(matchId, ct);

    private async Task BroadcastMatchStateAsync(MatchSession session)
    {
        var now = _clock.UtcNow;
        var viewA = _projector.ProjectFor(session, session.PlayerA.PlayerId, _catalog.Balance, now);
        var viewB = _projector.ProjectFor(session, session.PlayerB.PlayerId, _catalog.Balance, now);
        await _notifier.NotifyMatchUpdatedAsync(session.MatchId, viewA, viewB);
    }

    private async Task FinalizeCompletedMatchAsync(MatchSession session, CancellationToken ct)
    {
        if (session.RoomId is not null)
        {
            var room = _store.GetRoomById(session.RoomId.Value);
            if (room is not null)
            {
                room.MarkCompleted();
                _store.SaveRoom(room);
                await _notifier.NotifyRoomUpdatedAsync(room.ToDto());
            }
        }

        string winnerName = session.WinnerPlayerId is null
            ? "Hòa"
            : session.GetPlayer(session.WinnerPlayerId.Value).DisplayName;

        var detail = new MatchHistoryDetailDto
        {
            Summary = new MatchHistorySummaryDto
            {
                MatchId = session.MatchId,
                Mode = session.Mode,
                RoomCode = session.RoomCode,
                PlayerAName = session.PlayerA.DisplayName,
                PlayerBName = session.PlayerB.DisplayName,
                WinnerPlayerId = session.WinnerPlayerId,
                WinnerName = winnerName,
                EndReason = session.EndReason ?? MatchEndReason.LifePointsZero,
                FinalLpA = session.PlayerA.LifePoints.CurrentLp,
                FinalLpB = session.PlayerB.LifePoints.CurrentLp,
                TotalTurns = session.TurnNumber,
                StartedAtUtc = session.StartedAtUtc,
                EndedAtUtc = _clock.UtcNow
            },
            ActionLogs = session.ActionLogs.ToList()
        };

        await _matches.SaveHistoryAsync(detail, ct);

        await UpdatePlayerPostMatchAsync(session.PlayerA, session.WinnerPlayerId, session.Mode, ct);
        await UpdatePlayerPostMatchAsync(session.PlayerB, session.WinnerPlayerId, session.Mode, ct);
    }

    private async Task UpdatePlayerPostMatchAsync(PlayerMatchState p, Guid? winnerId, MatchMode mode, CancellationToken ct)
    {
        if (p.IsAi) return;
        var account = await _players.GetByIdAsync(p.PlayerId, ct);
        if (account is null) return;

        bool? outcome = winnerId is null ? null : winnerId == p.PlayerId;
        // Only adjust ranked rating in PvP modes; Practice AI records stats without inflating ranked rating
        if (mode is MatchMode.QuickMatch or MatchMode.PrivateRoom)
        {
            account.RecordMatchOutcome(outcome, _catalog.Balance.Matchmaking, _clock.UtcNow);
        }
        else
        {
            if (outcome == true) account.Stats.RecordWin();
            else if (outcome == false) account.Stats.RecordLoss();
            else account.Stats.RecordDraw();
        }

        account.SetPresence(PlayerPresence.Online, _clock.UtcNow);
        await _players.UpdateAsync(account, ct);
    }
}
