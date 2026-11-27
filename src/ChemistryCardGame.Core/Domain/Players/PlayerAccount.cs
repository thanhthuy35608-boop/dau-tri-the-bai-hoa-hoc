using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Players;

/// <summary>
/// Value object representing player rank/rating. Strictly used for matchmaking and leaderboard only;
/// never modifies ATK, DEF, LP, or card effects.
/// </summary>
public sealed class PlayerRank
{
    public int Rating { get; private set; }
    public string TierName { get; private set; }

    public PlayerRank(int rating, IReadOnlyList<RankTierConfig> tiers)
    {
        Rating = Math.Max(0, rating);
        TierName = ResolveTier(Rating, tiers);
    }

    public void ApplyMatchOutcome(int delta, IReadOnlyList<RankTierConfig> tiers)
    {
        Rating = Math.Max(0, Rating + delta);
        TierName = ResolveTier(Rating, tiers);
    }

    private static string ResolveTier(int rating, IReadOnlyList<RankTierConfig> tiers)
    {
        var matched = tiers
            .Where(t => rating >= t.MinRating)
            .OrderByDescending(t => t.MinRating)
            .FirstOrDefault();
        return matched?.Name ?? "Đồng III";
    }
}

public sealed class PlayerStats
{
    public int TotalMatches { get; private set; }
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Draws { get; private set; }

    public PlayerStats(int totalMatches = 0, int wins = 0, int losses = 0, int draws = 0)
    {
        if (totalMatches < 0 || wins < 0 || losses < 0 || draws < 0 || totalMatches != wins + losses + draws)
            throw new ArgumentException("PlayerStats invariants violated.");
        TotalMatches = totalMatches;
        Wins = wins;
        Losses = losses;
        Draws = draws;
    }

    public void RecordWin() { TotalMatches++; Wins++; }
    public void RecordLoss() { TotalMatches++; Losses++; }
    public void RecordDraw() { TotalMatches++; Draws++; }
}

public sealed class PlayerProfile
{
    public string DisplayName { get; private set; }
    public string AvatarKey { get; private set; }
    public AudioSettingsDto AudioSettings { get; private set; }

    public PlayerProfile(string displayName, string avatarKey, AudioSettingsDto? audioSettings = null)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length < 2)
            throw new InvalidCardDataException("Tên hiển thị phải có ít nhất 2 ký tự.");

        DisplayName = displayName.Trim();
        AvatarKey = string.IsNullOrWhiteSpace(avatarKey) ? "avatar-player" : avatarKey.Trim();
        AudioSettings = ClampAudio(audioSettings ?? new AudioSettingsDto());
    }

    public void UpdateDisplay(string displayName, string avatarKey)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length < 2)
            throw new InvalidCardDataException("Tên hiển thị phải có ít nhất 2 ký tự.");
        DisplayName = displayName.Trim();
        if (!string.IsNullOrWhiteSpace(avatarKey))
            AvatarKey = avatarKey.Trim();
    }

    public void UpdateAudio(AudioSettingsDto settings)
    {
        AudioSettings = ClampAudio(settings);
    }

    private static AudioSettingsDto ClampAudio(AudioSettingsDto s) => new()
    {
        BgmEnabled = s.BgmEnabled,
        SfxEnabled = s.SfxEnabled,
        BgmVolume = Math.Clamp(s.BgmVolume, 0.0, 1.0),
        SfxVolume = Math.Clamp(s.SfxVolume, 0.0, 1.0)
    };
}

public sealed class PlayerAccount
{
    public Guid PlayerId { get; }
    public string Username { get; }
    public string PasswordHash { get; private set; }
    public PlayerProfile Profile { get; }
    public PlayerRank Rank { get; }
    public PlayerStats Stats { get; }
    public PlayerPresence Presence { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset LastSeenAtUtc { get; private set; }

    public PlayerAccount(
        Guid playerId,
        string username,
        string passwordHash,
        PlayerProfile profile,
        PlayerRank rank,
        PlayerStats stats,
        DateTimeOffset createdAtUtc,
        DateTimeOffset lastSeenAtUtc,
        PlayerPresence presence = PlayerPresence.Online)
    {
        if (playerId == Guid.Empty)
            throw new ArgumentException("PlayerId cannot be empty.");
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 3)
            throw new InvalidCardDataException("Tên đăng nhập phải có ít nhất 3 ký tự.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("PasswordHash cannot be empty.");

        PlayerId = playerId;
        Username = username.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Profile = profile;
        Rank = rank;
        Stats = stats;
        CreatedAtUtc = createdAtUtc;
        LastSeenAtUtc = lastSeenAtUtc;
        Presence = presence;
    }

    public void SetPresence(PlayerPresence presence, DateTimeOffset utcNow)
    {
        Presence = presence;
        LastSeenAtUtc = utcNow;
    }

    public void RecordMatchOutcome(bool? isWin, MatchmakingBalanceConfig config, DateTimeOffset utcNow)
    {
        if (isWin == true)
        {
            Stats.RecordWin();
            Rank.ApplyMatchOutcome(config.WinRatingDelta, config.RankTiers);
        }
        else if (isWin == false)
        {
            Stats.RecordLoss();
            Rank.ApplyMatchOutcome(config.LossRatingDelta, config.RankTiers);
        }
        else
        {
            Stats.RecordDraw();
            Rank.ApplyMatchOutcome(config.DrawRatingDelta, config.RankTiers);
        }

        LastSeenAtUtc = utcNow;
    }

    public PlayerProfileDto ToProfileDto() => new()
    {
        PlayerId = PlayerId,
        Username = Username,
        DisplayName = Profile.DisplayName,
        AvatarKey = Profile.AvatarKey,
        Rating = Rank.Rating,
        RankTier = Rank.TierName,
        TotalMatches = Stats.TotalMatches,
        Wins = Stats.Wins,
        Losses = Stats.Losses,
        Draws = Stats.Draws,
        Presence = Presence,
        AudioSettings = Profile.AudioSettings
    };
}
