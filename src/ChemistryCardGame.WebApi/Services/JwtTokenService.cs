using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Players;
using Microsoft.IdentityModel.Tokens;

namespace ChemistryCardGame.WebApi.Services;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "ChemistryCardGame";
    public string Audience { get; set; } = "ChemistryCardGameClient";
    public string SigningKey { get; set; } = "ChemistryCardGame_MI4090_Dev_Key_32Chars_Min!";
    public int ExpiryHours { get; set; } = 12;
}

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly IClock _clock;

    public JwtTokenService(JwtOptions options, IClock clock)
    {
        _options = options;
        _clock = clock;
    }

    public (string Token, DateTimeOffset ExpiresAtUtc) CreateToken(PlayerAccount account)
    {
        var now = _clock.UtcNow;
        var expires = now.AddHours(_options.ExpiryHours);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, account.PlayerId.ToString()),
            new Claim(ClaimTypes.Name, account.Username),
            new Claim("displayName", account.Profile.DisplayName)
        };

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}
