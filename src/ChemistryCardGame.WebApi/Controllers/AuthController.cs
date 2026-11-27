using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthAndProfileService _auth;

    public AuthController(AuthAndProfileService auth) => _auth = auth;

    public sealed record RegisterRequest(string Username, string Password, string DisplayName, string? AvatarKey);
    public sealed record LoginRequest(string Username, string Password);
    public sealed record UpdateProfileRequest(string DisplayName, string AvatarKey);

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterRequest req, CancellationToken ct)
        => Ok(await _auth.RegisterAsync(req.Username, req.Password, req.DisplayName, req.AvatarKey, ct));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequest req, CancellationToken ct)
        => Ok(await _auth.LoginAsync(req.Username, req.Password, ct));

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<PlayerProfileDto>> Me(CancellationToken ct)
        => Ok(await _auth.GetProfileAsync(GetPlayerId(), ct));

    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult<PlayerProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest req, CancellationToken ct)
        => Ok(await _auth.UpdateDisplayAsync(GetPlayerId(), req.DisplayName, req.AvatarKey, ct));

    [Authorize]
    [HttpPut("audio")]
    public async Task<ActionResult<PlayerProfileDto>> UpdateAudio([FromBody] AudioSettingsDto settings, CancellationToken ct)
        => Ok(await _auth.UpdateAudioSettingsAsync(GetPlayerId(), settings, ct));

    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryDto>>> Leaderboard(CancellationToken ct)
        => Ok(await _auth.GetLeaderboardAsync(20, ct));

    private Guid GetPlayerId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
