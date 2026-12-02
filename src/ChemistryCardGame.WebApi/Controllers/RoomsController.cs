using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

public sealed record SetReadyRequest(bool IsReady);

[ApiController]
[Authorize]
[Route("api")]
public sealed class RoomsController : ControllerBase
{
    private readonly RoomAndMatchmakingService _rooms;

    public RoomsController(RoomAndMatchmakingService rooms) => _rooms = rooms;

    [HttpPost("rooms")]
    public async Task<ActionResult<RoomSnapshotDto>> CreateRoom(CancellationToken ct) =>
        Ok(await _rooms.CreatePrivateRoomAsync(GetPlayerId(), ct));

    [HttpPost("rooms/{code}/join")]
    public async Task<ActionResult<RoomSnapshotDto>> JoinRoom(string code, CancellationToken ct) =>
        Ok(await _rooms.JoinPrivateRoomAsync(GetPlayerId(), code, ct));

    [HttpGet("rooms/{code}")]
    public ActionResult<RoomSnapshotDto> GetRoom(string code) =>
        Ok(_rooms.GetRoom(code));

    [HttpPost("rooms/{code}/ready")]
    public async Task<ActionResult<RoomSnapshotDto>> SetReady(string code, [FromBody] SetReadyRequest req, CancellationToken ct) =>
        Ok(await _rooms.SetReadyAsync(code, GetPlayerId(), req.IsReady, ct));

    [HttpPost("rooms/{code}/leave")]
    public async Task<ActionResult<RoomSnapshotDto?>> LeaveRoom(string code, CancellationToken ct) =>
        Ok(await _rooms.LeaveRoomAsync(code, GetPlayerId(), ct));

    [HttpPost("matchmaking/join")]
    public async Task<ActionResult<MatchmakingStatusDto>> JoinQueue(CancellationToken ct) =>
        Ok(await _rooms.JoinQuickMatchQueueAsync(GetPlayerId(), ct));

    [HttpPost("matchmaking/cancel")]
    public ActionResult<MatchmakingStatusDto> CancelQueue() =>
        Ok(_rooms.CancelQuickMatchQueue(GetPlayerId()));

    [HttpGet("matchmaking/status")]
    public ActionResult<MatchmakingStatusDto> GetQueueStatus() =>
        Ok(_rooms.GetMatchmakingStatus(GetPlayerId()));

    private Guid GetPlayerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedMatchActionException("Phiên đăng nhập không hợp lệ.");
        return id;
    }
}
