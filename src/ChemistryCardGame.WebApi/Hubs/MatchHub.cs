using System.Security.Claims;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChemistryCardGame.WebApi.Hubs;

[Authorize]
public sealed class MatchHub : Hub
{
    private readonly MatchApplicationService _matchService;
    private readonly IMatchSessionStore _store;

    public MatchHub(MatchApplicationService matchService, IMatchSessionStore store)
    {
        _matchService = matchService;
        _store = store;
    }

    public async Task JoinRoomChannel(Guid roomId)
    {
        var playerId = GetPlayerId();
        var room = _store.GetRoomById(roomId)
            ?? throw new HubException("Không tìm thấy phòng.");
        if (!room.Participants.Any(p => p.PlayerId == playerId))
            throw new HubException("Bạn không thuộc phòng này.");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"room:{roomId:N}");
        await Clients.Caller.SendAsync("RoomUpdated", room.ToDto());
    }

    public async Task JoinMatchChannel(Guid matchId)
    {
        var playerId = GetPlayerId();
        var view = _matchService.GetMatchView(matchId, playerId);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"match:{matchId:N}");

        var session = _store.GetMatch(matchId);
        session?.GetPlayer(playerId).SetConnected(true);

        await Clients.Caller.SendAsync("MatchUpdated", view);
    }

    public async Task<ActionExecutionResultDto> SubmitAction(ActionRequestDto request)
    {
        var playerId = GetPlayerId();
        try
        {
            return await _matchService.ExecuteActionAsync(playerId, request);
        }
        catch (DomainException ex)
        {
            return new ActionExecutionResultDto
            {
                Succeeded = false,
                ErrorCode = ex.ErrorCode,
                Message = ex.Message
            };
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(raw, out var playerId))
        {
            var match = _store.FindActiveMatchForPlayer(playerId);
            match?.GetPlayer(playerId).SetConnected(false);
        }
        return base.OnDisconnectedAsync(exception);
    }

    private Guid GetPlayerId()
    {
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new HubException("Chưa xác thực người chơi.");
        return Guid.Parse(raw);
    }
}
