using ChemistryCardGame.Contracts;
using ChemistryCardGame.WebApi.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ChemistryCardGame.WebApi.Services;

public sealed class SignalRGameNotifier : IGameNotifier, IMatchEventObserver
{
    private readonly IHubContext<MatchHub> _hubContext;
    private readonly ILogger<SignalRGameNotifier> _logger;

    public SignalRGameNotifier(IHubContext<MatchHub> hubContext, ILogger<SignalRGameNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyMatchUpdatedAsync(
        Guid matchId,
        MatchViewDto viewForPlayerA,
        MatchViewDto viewForPlayerB,
        MatchDomainEvent? domainEvent = null)
    {
        await _hubContext.Clients.User(viewForPlayerA.Self.PlayerId.ToString())
            .SendAsync("MatchUpdated", viewForPlayerA);

        if (!viewForPlayerB.Opponent.PlayerId.Equals(Guid.Empty) && viewForPlayerB.Self.PlayerId != viewForPlayerA.Self.PlayerId)
        {
            await _hubContext.Clients.User(viewForPlayerB.Self.PlayerId.ToString())
                .SendAsync("MatchUpdated", viewForPlayerB);
        }
    }

    public async Task NotifyRoomUpdatedAsync(RoomDto room)
    {
        await _hubContext.Clients.Group($"room:{room.RoomId:N}")
            .SendAsync("RoomUpdated", room);

        foreach (var p in room.Participants.Where(x => !x.IsAi))
        {
            await _hubContext.Clients.User(p.PlayerId.ToString())
                .SendAsync("RoomUpdated", room);
        }
    }

    public async Task NotifyMatchFoundAsync(Guid playerAId, Guid playerBId, RoomDto room)
    {
        await _hubContext.Clients.User(playerAId.ToString()).SendAsync("MatchFound", room);
        await _hubContext.Clients.User(playerBId.ToString()).SendAsync("MatchFound", room);
    }

    public void OnMatchEvent(MatchDomainEvent domainEvent)
    {
        _logger.LogDebug("Domain event {EventType} for match {MatchId} v{Version}", domainEvent.GetType().Name, domainEvent.MatchId, domainEvent.Version);
    }
}
