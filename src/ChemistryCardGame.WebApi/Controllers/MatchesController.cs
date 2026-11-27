using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/matches")]
public sealed class MatchesController : ControllerBase
{
    private readonly MatchApplicationService _matches;
    private readonly RoomAndMatchmakingService _rooms;

    public MatchesController(MatchApplicationService matches, RoomAndMatchmakingService rooms)
    {
        _matches = matches;
        _rooms = rooms;
    }

    [HttpGet("active")]
    public ActionResult<MatchViewDto?> GetActiveMatch()
        => Ok(_matches.GetActiveMatchForPlayer(GetPlayerId()));

    [HttpGet("{matchId:guid}")]
    public ActionResult<MatchViewDto> GetMatchView(Guid matchId)
        => Ok(_matches.GetMatchView(matchId, GetPlayerId()));

    [HttpPost("{matchId:guid}/action")]
    public async Task<ActionResult<ActionExecutionResultDto>> ExecuteAction(Guid matchId, [FromBody] ActionRequestDto req, CancellationToken ct)
    {
        req.MatchId = matchId;
        return Ok(await _matches.ExecuteActionAsync(GetPlayerId(), req, ct));
    }

    [HttpPost("{matchId:guid}/rematch")]
    public async Task<ActionResult<MatchViewDto>> Rematch(Guid matchId, CancellationToken ct)
        => Ok(await _rooms.RematchAsync(GetPlayerId(), matchId, ct));

    [HttpPost("{matchId:guid}/save")]
    public async Task<ActionResult<GameStateSnapshotDto>> SaveMatch(Guid matchId, CancellationToken ct)
        => Ok(await _matches.SaveMatchSnapshotAsync(matchId, GetPlayerId(), ct));

    [HttpPost("load/{saveKey}")]
    public async Task<ActionResult<MatchViewDto>> LoadMatch(string saveKey, CancellationToken ct)
        => Ok(await _matches.LoadMatchSnapshotAsync(saveKey, GetPlayerId(), ct));

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<MatchHistorySummaryDto>>> GetHistory(CancellationToken ct)
        => Ok(await _matches.GetPlayerHistoryAsync(GetPlayerId(), ct));

    [HttpGet("history/{matchId:guid}")]
    public async Task<ActionResult<MatchHistoryDetailDto?>> GetHistoryDetail(Guid matchId, CancellationToken ct)
    {
        var detail = await _matches.GetHistoryDetailAsync(matchId, ct);
        return detail is null ? NotFound() : Ok(detail);
    }

    private Guid GetPlayerId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
