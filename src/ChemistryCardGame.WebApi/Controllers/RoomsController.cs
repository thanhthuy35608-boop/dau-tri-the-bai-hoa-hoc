using ChemistryCardGame.Application.Ports;
using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/rooms")]
public sealed class RoomsController : ControllerBase
{
    private readonly RoomAndMatchmakingService _rooms;
    private readonly MatchApplicationService _matches;
    private readonly IMatchSessionStore _store;

    public RoomsController(
        RoomAndMatchmakingService rooms,
        MatchApplicationService matches,
        IMatchSessionStore store)
    {
        _rooms = rooms;
        _matches = matches;
        _store = store;
    }

    public sealed record JoinRoomRequest(string RoomCode);
    public sealed record ReadyRequest(Guid RoomId, bool IsReady);
    public sealed record LeaveRoomRequest(Guid RoomId);
    public sealed record PracticeAiRequest(MatchMode Mode);

    [HttpPost("create")]
    public async Task<ActionResult<RoomDto>> CreatePrivateRoom(CancellationToken ct)
        => Ok(await _rooms.CreatePrivateRoomAsync(GetPlayerId(), ct));

    [HttpPost("join")]
    public async Task<ActionResult<RoomDto>> JoinPrivateRoom([FromBody] JoinRoomRequest req, CancellationToken ct)
        => Ok(await _rooms.JoinPrivateRoomAsync(GetPlayerId(), req.RoomCode, ct));

    [HttpPost("ready")]
    public async Task<ActionResult<RoomDto>> SetReady([FromBody] ReadyRequest req, CancellationToken ct)
        => Ok(await _rooms.SetReadyAsync(GetPlayerId(), req.RoomId, req.IsReady, ct));

    [HttpPost("leave")]
    public async Task<IActionResult> LeaveRoom([FromBody] LeaveRoomRequest req, CancellationToken ct)
    {
        await _rooms.LeaveRoomAsync(GetPlayerId(), req.RoomId, ct);
        return Ok(new { ok = true });
    }

    [HttpGet("current")]
    public ActionResult<RoomDto?> GetCurrentRoom()
        => Ok(_rooms.GetRoomForPlayer(GetPlayerId()));

    [HttpPost("quick-match")]
    public async Task<IActionResult> EnqueueQuickMatch(CancellationToken ct)
    {
        var ticket = await _rooms.EnqueueQuickMatchAsync(GetPlayerId(), ct);
        return Ok(new { ticketId = ticket.TicketId, status = ticket.Status.ToString() });
    }

    [HttpPost("quick-match/cancel")]
    public async Task<IActionResult> CancelQuickMatch(CancellationToken ct)
    {
        await _rooms.CancelQuickMatchAsync(GetPlayerId(), ct);
        return Ok(new { ok = true });
    }

    [HttpPost("practice-ai")]
    public async Task<ActionResult<MatchViewDto>> StartPracticeAi([FromBody] PracticeAiRequest req, CancellationToken ct)
    {
        var playerId = GetPlayerId();
        var view = await _rooms.StartPracticeAiMatchAsync(playerId, req.Mode, ct);
        if (view.ActivePlayerId != playerId)
        {
            var session = _store.GetMatch(view.MatchId);
            if (session is not null)
            {
                await _matches.RunAiTurnIfNeededAsync(session, ct);
                view = _matches.GetMatchView(view.MatchId, playerId);
            }
        }
        return Ok(view);
    }

    private Guid GetPlayerId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
