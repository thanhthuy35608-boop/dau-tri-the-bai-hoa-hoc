using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Application.Services;

public sealed class AuthAndProfileService
{
    private readonly IPlayerRepository _players;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly DeckCatalog _catalog;
    private readonly IClock _clock;

    public AuthAndProfileService(
        IPlayerRepository players,
        IPasswordHasher hasher,
        ITokenService tokens,
        DeckCatalog catalog,
        IClock clock)
    {
        _players = players;
        _hasher = hasher;
        _tokens = tokens;
        _catalog = catalog;
        _clock = clock;
    }

    public async Task<AuthResponseDto> RegisterAsync(string username, string password, string displayName, string? avatarKey = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 3)
            throw new InvalidCardDataException("Tên đăng nhập phải có ít nhất 3 ký tự.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new InvalidCardDataException("Mật khẩu phải có ít nhất 6 ký tự.");

        var normalized = username.Trim().ToLowerInvariant();
        var existing = await _players.GetByUsernameAsync(normalized, ct);
        if (existing is not null)
            throw new RoomAccessDeniedException("Tên đăng nhập đã tồn tại.");

        var now = _clock.UtcNow;
        var mmConfig = _catalog.Balance.Matchmaking;
        var account = new PlayerAccount(
            Guid.NewGuid(),
            normalized,
            _hasher.Hash(password),
            new PlayerProfile(displayName, avatarKey ?? "avatar-player"),
            new PlayerRank(mmConfig.InitialRating, mmConfig.RankTiers),
            new PlayerStats(),
            now,
            now,
            PlayerPresence.Online);

        await _players.AddAsync(account, ct);
        var (token, expires) = _tokens.CreateToken(account);
        return new AuthResponseDto { Token = token, ExpiresAtUtc = expires, Profile = account.ToProfileDto() };
    }

    public async Task<AuthResponseDto> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new RoomAccessDeniedException("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");

        var account = await _players.GetByUsernameAsync(username.Trim().ToLowerInvariant(), ct);
        if (account is null || !_hasher.Verify(password, account.PasswordHash))
            throw new RoomAccessDeniedException("Sai tên đăng nhập hoặc mật khẩu.");

        account.SetPresence(PlayerPresence.Online, _clock.UtcNow);
        await _players.UpdateAsync(account, ct);

        var (token, expires) = _tokens.CreateToken(account);
        return new AuthResponseDto { Token = token, ExpiresAtUtc = expires, Profile = account.ToProfileDto() };
    }

    public async Task<PlayerProfileDto> GetProfileAsync(Guid playerId, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy tài khoản người chơi.");
        return account.ToProfileDto();
    }

    public async Task<PlayerProfileDto> UpdateAudioSettingsAsync(Guid playerId, AudioSettingsDto settings, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy tài khoản người chơi.");
        account.Profile.UpdateAudio(settings);
        await _players.UpdateAsync(account, ct);
        return account.ToProfileDto();
    }

    public async Task<PlayerProfileDto> UpdateDisplayAsync(Guid playerId, string displayName, string avatarKey, CancellationToken ct = default)
    {
        var account = await _players.GetByIdAsync(playerId, ct)
            ?? throw new RoomNotFoundException("Không tìm thấy tài khoản người chơi.");
        account.Profile.UpdateDisplay(displayName, avatarKey);
        await _players.UpdateAsync(account, ct);
        return account.ToProfileDto();
    }

    public Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 20, CancellationToken ct = default)
        => _players.GetLeaderboardAsync(limit, ct);
}
