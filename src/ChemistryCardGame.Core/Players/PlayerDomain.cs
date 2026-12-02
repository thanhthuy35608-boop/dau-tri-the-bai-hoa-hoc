using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Players;

public sealed class PlayerProfile
{
    public string DisplayName { get; private set; }
    public string AvatarKey { get; private set; }
    public AudioSettingsDto AudioSettings { get; private set; }

    public PlayerProfile(string displayName, string avatarKey = "avatar-player", AudioSettingsDto? audioSettings = null)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Tên hiển thị không được rỗng.", nameof(displayName));

        DisplayName = displayName.Trim();
        AvatarKey = string.IsNullOrWhiteSpace(avatarKey) ? "avatar-player" : avatarKey.Trim();
        AudioSettings = audioSettings ?? new AudioSettingsDto(true, true, 0.35, 0.70);
    }

    public void UpdateProfile(string displayName, string avatarKey)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length < 2 || displayName.Trim().Length > 32)
            throw new MatchRuleViolationException("Tên hiển thị phải dài từ 2 đến 32 ký tự.");

        DisplayName = displayName.Trim();
        if (!string.IsNullOrWhiteSpace(avatarKey))
            AvatarKey = avatarKey.Trim();
    }

    public void UpdateAudioSettings(AudioSettingsDto settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        AudioSettings = new AudioSettingsDto(
            settings.BgmEnabled,
            settings.SfxEnabled,
            Math.Clamp(settings.BgmVolume, 0.0, 1.0),
            Math.Clamp(settings.SfxVolume, 0.0, 1.0));
    }
}

/// <summary>
/// Cấp bậc người chơi (chỉ dùng ghép trận & thành tích; tuyệt đối không cộng ATK/DEF/LP).
/// </summary>
public sealed class PlayerRank
{
    public int Rating { get; private set; }
    public string RankTier { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public PlayerRank(int rating, string rankTier, DateTime updatedAtUtc)
    {
        Rating = Math.Max(0, rating);
        RankTier = string.IsNullOrWhiteSpace(rankTier) ? "Đồng III" : rankTier;
        UpdatedAtUtc = updatedAtUtc;
    }

    public int ApplyEloMatchResult(int opponentRating, double actualScore, BalanceConfig balance, DateTime utcNow)
    {
        var expectedScore = 1.0 / (1.0 + Math.Pow(10.0, (opponentRating - Rating) / 400.0));
        var delta = (int)Math.Round(balance.EloKFactor * (actualScore - expectedScore));
        Rating = Math.Max(0, Rating + delta);
        RankTier = balance.ResolveRankTier(Rating);
        UpdatedAtUtc = utcNow;
        return delta;
    }
}

public sealed class PlayerStats
{
    public int MatchesPlayed { get; private set; }
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Draws { get; private set; }
    public int ChallengesCorrect { get; private set; }
    public int ChallengesTotal { get; private set; }

    public PlayerStats(int matchesPlayed = 0, int wins = 0, int losses = 0, int draws = 0, int challengesCorrect = 0, int challengesTotal = 0)
    {
        MatchesPlayed = Math.Max(0, matchesPlayed);
        Wins = Math.Max(0, wins);
        Losses = Math.Max(0, losses);
        Draws = Math.Max(0, draws);
        ChallengesCorrect = Math.Max(0, challengesCorrect);
        ChallengesTotal = Math.Max(0, challengesTotal);
    }

    public void RecordMatchOutcome(bool? won)
    {
        MatchesPlayed++;
        if (won is true) Wins++;
        else if (won is false) Losses++;
        else Draws++;
    }

    public void RecordChallengeAnswer(bool isCorrect)
    {
        ChallengesTotal++;
        if (isCorrect) ChallengesCorrect++;
    }
}

/// <summary>
/// Thực thể gốc Tài khoản Người chơi (Composition sở hữu Profile, Rank, Stats).
/// </summary>
public sealed class PlayerAccount
{
    public Guid PlayerId { get; }
    public string Username { get; }
    public string PasswordHash { get; }
    public DateTime CreatedAtUtc { get; }
    public DateTime LastSeenAtUtc { get; private set; }
    public PlayerPresenceStatus PresenceStatus { get; private set; }

    public PlayerProfile Profile { get; }
    public PlayerRank Rank { get; }
    public PlayerStats Stats { get; }

    public PlayerAccount(
        Guid playerId,
        string username,
        string passwordHash,
        string displayName,
        DateTime createdAtUtc,
        BalanceConfig balance,
        string avatarKey = "avatar-player",
        PlayerProfile? profile = null,
        PlayerRank? rank = null,
        PlayerStats? stats = null)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username không được rỗng.", nameof(username));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("PasswordHash không được rỗng.", nameof(passwordHash));

        PlayerId = playerId == Guid.Empty ? Guid.NewGuid() : playerId;
        Username = username.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        CreatedAtUtc = createdAtUtc;
        LastSeenAtUtc = createdAtUtc;
        PresenceStatus = PlayerPresenceStatus.Online;

        Profile = profile ?? new PlayerProfile(displayName, avatarKey);
        Rank = rank ?? new PlayerRank(balance.DefaultRating, balance.ResolveRankTier(balance.DefaultRating), createdAtUtc);
        Stats = stats ?? new PlayerStats();
    }

    public void SetPresence(PlayerPresenceStatus status, DateTime utcNow)
    {
        PresenceStatus = status;
        LastSeenAtUtc = utcNow;
    }

    public PlayerProfileDto ToProfileDto() => new(
        PlayerId,
        Username,
        Profile.DisplayName,
        Profile.AvatarKey,
        Rank.Rating,
        Rank.RankTier,
        Stats.MatchesPlayed,
        Stats.Wins,
        Stats.Losses,
        Stats.Draws,
        Stats.ChallengesCorrect,
        Stats.ChallengesTotal,
        Profile.AudioSettings);
}
