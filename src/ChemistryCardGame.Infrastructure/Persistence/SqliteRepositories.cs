using System.Text.Json;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Players;
using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Persistence;

public sealed class SqlitePlayerRepository : IPlayerRepository
{
    private readonly AppDbContext _db;
    private readonly DeckCatalog _catalog;

    public SqlitePlayerRepository(AppDbContext db, DeckCatalog catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    public async Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default)
    {
        var entity = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalized = username.Trim().ToLowerInvariant();
        var entity = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Username == normalized, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task AddAsync(PlayerAccount account, CancellationToken ct = default)
    {
        var entity = MapToEntity(account);
        _db.Players.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(PlayerAccount account, CancellationToken ct = default)
    {
        var existing = await _db.Players.FirstOrDefaultAsync(p => p.Id == account.PlayerId, ct);
        if (existing is null) return;

        existing.DisplayName = account.Profile.DisplayName;
        existing.AvatarKey = account.Profile.AvatarKey;
        existing.Rating = account.Rank.Rating;
        existing.RankTier = account.Rank.TierName;
        existing.TotalMatches = account.Stats.TotalMatches;
        existing.Wins = account.Stats.Wins;
        existing.Losses = account.Stats.Losses;
        existing.Draws = account.Stats.Draws;
        existing.BgmEnabled = account.Profile.AudioSettings.BgmEnabled;
        existing.SfxEnabled = account.Profile.AudioSettings.SfxEnabled;
        existing.BgmVolume = account.Profile.AudioSettings.BgmVolume;
        existing.SfxVolume = account.Profile.AudioSettings.SfxVolume;
        existing.LastSeenAtUtc = account.LastSeenAtUtc;

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 20, CancellationToken ct = default)
    {
        var top = await _db.Players
            .AsNoTracking()
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.Wins)
            .Take(limit)
            .ToListAsync(ct);

        return top.Select((p, idx) => new LeaderboardEntryDto
        {
            RankPosition = idx + 1,
            PlayerId = p.Id,
            DisplayName = p.DisplayName,
            AvatarKey = p.AvatarKey,
            RankTier = p.RankTier,
            Rating = p.Rating,
            Wins = p.Wins,
            TotalMatches = p.TotalMatches
        }).ToList().AsReadOnly();
    }

    private PlayerAccount MapToDomain(PlayerEntity e) => new(
        e.Id,
        e.Username,
        e.PasswordHash,
        new PlayerProfile(e.DisplayName, e.AvatarKey, new AudioSettingsDto
        {
            BgmEnabled = e.BgmEnabled,
            SfxEnabled = e.SfxEnabled,
            BgmVolume = e.BgmVolume,
            SfxVolume = e.SfxVolume
        }),
        new PlayerRank(e.Rating, _catalog.Balance.Matchmaking.RankTiers),
        new PlayerStats(e.TotalMatches, e.Wins, e.Losses, e.Draws),
        e.CreatedAtUtc,
        e.LastSeenAtUtc);

    private static PlayerEntity MapToEntity(PlayerAccount a) => new()
    {
        Id = a.PlayerId,
        Username = a.Username,
        DisplayName = a.Profile.DisplayName,
        PasswordHash = a.PasswordHash,
        AvatarKey = a.Profile.AvatarKey,
        Rating = a.Rank.Rating,
        RankTier = a.Rank.TierName,
        TotalMatches = a.Stats.TotalMatches,
        Wins = a.Stats.Wins,
        Losses = a.Stats.Losses,
        Draws = a.Stats.Draws,
        BgmEnabled = a.Profile.AudioSettings.BgmEnabled,
        SfxEnabled = a.Profile.AudioSettings.SfxEnabled,
        BgmVolume = a.Profile.AudioSettings.BgmVolume,
        SfxVolume = a.Profile.AudioSettings.SfxVolume,
        CreatedAtUtc = a.CreatedAtUtc,
        LastSeenAtUtc = a.LastSeenAtUtc
    };
}

public sealed class SqliteMatchRepository : IMatchRepository
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly AppDbContext _db;

    public SqliteMatchRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task SaveHistoryAsync(MatchHistoryDetailDto detail, CancellationToken ct = default)
    {
        var existing = await _db.MatchHistories.AnyAsync(m => m.MatchId == detail.Summary.MatchId, ct);
        if (existing) return;

        var entity = new MatchHistoryEntity
        {
            MatchId = detail.Summary.MatchId,
            Mode = detail.Summary.Mode.ToString(),
            RoomCode = detail.Summary.RoomCode,
            PlayerAName = detail.Summary.PlayerAName,
            PlayerBName = detail.Summary.PlayerBName,
            WinnerPlayerId = detail.Summary.WinnerPlayerId,
            WinnerName = detail.Summary.WinnerName,
            EndReason = detail.Summary.EndReason.ToString(),
            FinalLpA = detail.Summary.FinalLpA,
            FinalLpB = detail.Summary.FinalLpB,
            TotalTurns = detail.Summary.TotalTurns,
            StartedAtUtc = detail.Summary.StartedAtUtc,
            EndedAtUtc = detail.Summary.EndedAtUtc,
            DetailLogJson = JsonSerializer.Serialize(detail.ActionLogs, JsonOpts)
        };

        _db.MatchHistories.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MatchHistorySummaryDto>> GetPlayerHistoryAsync(Guid playerId, int limit = 20, CancellationToken ct = default)
    {
        var list = await _db.MatchHistories
            .AsNoTracking()
            .ToListAsync(ct);

        return list
            .OrderByDescending(m => m.EndedAtUtc)
            .Take(limit)
            .Select(MapSummary)
            .ToList()
            .AsReadOnly();
    }

    public async Task<MatchHistoryDetailDto?> GetHistoryDetailAsync(Guid matchId, CancellationToken ct = default)
    {
        var entity = await _db.MatchHistories.AsNoTracking().FirstOrDefaultAsync(m => m.MatchId == matchId, ct);
        if (entity is null) return null;

        var logs = JsonSerializer.Deserialize<List<ActionLogEntryDto>>(entity.DetailLogJson, JsonOpts) ?? new List<ActionLogEntryDto>();
        return new MatchHistoryDetailDto
        {
            Summary = MapSummary(entity),
            ActionLogs = logs
        };
    }

    private static MatchHistorySummaryDto MapSummary(MatchHistoryEntity e) => new()
    {
        MatchId = e.MatchId,
        Mode = Enum.TryParse<MatchMode>(e.Mode, out var mode) ? mode : MatchMode.PrivateRoom,
        RoomCode = e.RoomCode,
        PlayerAName = e.PlayerAName,
        PlayerBName = e.PlayerBName,
        WinnerPlayerId = e.WinnerPlayerId,
        WinnerName = e.WinnerName,
        EndReason = Enum.TryParse<MatchEndReason>(e.EndReason, out var reason) ? reason : MatchEndReason.LifePointsZero,
        FinalLpA = e.FinalLpA,
        FinalLpB = e.FinalLpB,
        TotalTurns = e.TotalTurns,
        StartedAtUtc = e.StartedAtUtc,
        EndedAtUtc = e.EndedAtUtc
    };
}
