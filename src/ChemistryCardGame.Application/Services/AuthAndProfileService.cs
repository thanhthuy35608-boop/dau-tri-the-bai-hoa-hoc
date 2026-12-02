using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Players;

namespace ChemistryCardGame.Application.Services;

public sealed class AuthAndProfileService
{
    private readonly IPlayerRepository _players;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenGenerator _tokens;
    private readonly IGameDataCatalog _catalog;
    private readonly IClockProvider _clock;

    public AuthAndProfileService(
        IPlayerRepository players,
        IPasswordHasher hasher,
        ITokenGenerator tokens,
        IGameDataCatalog catalog,
        IClockProvider clock)
    {
        _players = players;
        _hasher = hasher;
        _tokens = tokens;
        _catalog = catalog;
        _clock = clock;
    }

    public async Task<AuthResponseDto> RegisterAsync(string username, string password, string displayName, string? avatarKey = null, CancellationToken ct = default)
    {
        var normalized = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (normalized.Length < 3 || normalized.Length > 24 || !normalized.All(c => char.IsLetterOrDigit(c) || c == '_'))
            throw new MatchRuleViolationException("Tên đăng nhập phải dài 3–24 ký tự (chỉ gồm chữ, số hoặc dấu gạch dưới).");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new MatchRuleViolationException("Mật khẩu phải có ít nhất 6 ký tự.");
        var cleanDisplay = string.IsNullOrWhiteSpace(displayName) ? normalized : displayName.Trim();
        if (cleanDisplay.Length < 2 || cleanDisplay.Length > 32)
            throw new MatchRuleViolationException("Tên hiển thị phải dài từ 2 đến 32 ký tự.");

        var existing = await _players.GetByUsernameAsync(normalized, ct);
        if (existing is not null)
            throw new RoomStateException($"Tên đăng nhập '{normalized}' đã tồn tại.");

        var hash = _hasher.Hash(password);
        var account = new PlayerAccount(
            Guid.NewGuid(),
            normalized,
            hash,
            cleanDisplay,
            _clock.UtcNow,
            _catalog.Balance,
            avatarKey ?? "avatar-player");

        await _players.AddAsync(account, ct);
        var (token, expiresAt) = _tokens.Generate(account);
        return new AuthResponseDto(token, expiresAt, account.ToProfileDto());
    }

    public async Task<AuthResponseDto> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var normalized = (username ?? string.Empty).Trim().ToLowerInvariant();
        var account = await _players.GetByUsernameAsync(normalized, ct);
        if (account is null || !_hasher.Verify(password ?? string.Empty, account.PasswordHash))
            throw new UnauthorizedMatchActionException("Tên đăng nhập hoặc mật khẩu không đúng.");

        account.SetPresence(PlayerPresenceStatus.Online, _clock.UtcNow);
        await _players.UpdateAsync(account, ct);

        var (token, expiresAt) = _tokens.Generate(account);
        return new AuthResponseDto(token, expiresAt, account.ToProfileDto());
    }

    public async Task<PlayerProfileDto> GetProfileAsync(Guid playerId, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy hồ sơ người chơi.");
        return account.ToProfileDto();
    }

    public async Task<PlayerProfileDto> UpdateProfileAsync(Guid playerId, string displayName, string avatarKey, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy hồ sơ người chơi.");

        account.Profile.UpdateProfile(displayName, avatarKey);
        await _players.UpdateAsync(account, ct);
        return account.ToProfileDto();
    }

    public async Task<PlayerProfileDto> UpdateAudioSettingsAsync(Guid playerId, AudioSettingsDto audioSettings, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy hồ sơ người chơi.");

        account.Profile.UpdateAudioSettings(audioSettings);
        await _players.UpdateAsync(account, ct);
        return account.ToProfileDto();
    }

    public Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 50, CancellationToken ct = default) =>
        _players.GetLeaderboardAsync(limit, ct);
}
