using System.Text.Json;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Players;
using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Persistence;

public sealed class EfPlayerRepository : IPlayerRepository
{
    private readonly IDbContextFactory<GameDbContext> _factory;
    private readonly BalanceConfig _balance;

    public EfPlayerRepository(IDbContextFactory<GameDbContext> factory, IGameDataCatalog catalog)
    {
        _factory = factory;
        _balance = catalog.Balance;
    }

    public async Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.PlayerId == playerId, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalized = username.Trim().ToLowerInvariant();
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Username == normalized, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task AddAsync(PlayerAccount account, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Players.Add(MapToEntity(account));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(PlayerAccount account, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Players.FirstOrDefaultAsync(p => p.PlayerId == account.PlayerId, ct);
        if (entity is null)
        {
            db.Players.Add(MapToEntity(account));
        }
        else
        {
            entity.LastSeenAtUtc = account.LastSeenAtUtc;
            entity.PresenceStatus = account.PresenceStatus;
            entity.DisplayName = account.Profile.DisplayName;
            entity.AvatarKey = account.Profile.AvatarKey;
            entity.AudioSettingsJson = JsonSerializer.Serialize(account.Profile.AudioSettings);
            entity.Rating = account.Rank.Rating;
            entity.RankTier = account.Rank.RankTier;
            entity.RankUpdatedAtUtc = account.Rank.UpdatedAtUtc;
            entity.MatchesPlayed = account.Stats.MatchesPlayed;
            entity.Wins = account.Stats.Wins;
            entity.Losses = account.Stats.Losses;
            entity.Draws = account.Stats.Draws;
            entity.ChallengesCorrect = account.Stats.ChallengesCorrect;
            entity.ChallengesTotal = account.Stats.ChallengesTotal;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 50, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var list = await db.Players.AsNoTracking()
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.Wins)
            .Take(Math.Clamp(limit, 1, 100))
            .ToListAsync(ct);

        return list.Select((p, idx) => new LeaderboardEntryDto(
            idx + 1, p.PlayerId, p.DisplayName, p.AvatarKey, p.Rating, p.RankTier,
            p.MatchesPlayed, p.Wins, p.Losses, p.Draws)).ToList();
    }

    private PlayerAccount MapToDomain(PlayerEntity e)
    {
        AudioSettingsDto? audio = null;
        if (!string.IsNullOrWhiteSpace(e.AudioSettingsJson))
        {
            try { audio = JsonSerializer.Deserialize<AudioSettingsDto>(e.AudioSettingsJson); }
            catch (JsonException) { audio = null; }
        }

        var profile = new PlayerProfile(e.DisplayName, e.AvatarKey, audio);
        var rank = new PlayerRank(e.Rating, e.RankTier, e.RankUpdatedAtUtc);
        var stats = new PlayerStats(e.MatchesPlayed, e.Wins, e.Losses, e.Draws, e.ChallengesCorrect, e.ChallengesTotal);
        return new PlayerAccount(e.PlayerId, e.Username, e.PasswordHash, e.DisplayName, e.CreatedAtUtc, _balance, e.AvatarKey, profile, rank, stats);
    }

    private static PlayerEntity MapToEntity(PlayerAccount a) => new()
    {
        PlayerId = a.PlayerId,
        Username = a.Username,
        PasswordHash = a.PasswordHash,
        CreatedAtUtc = a.CreatedAtUtc,
        LastSeenAtUtc = a.LastSeenAtUtc,
        PresenceStatus = a.PresenceStatus,
        DisplayName = a.Profile.DisplayName,
        AvatarKey = a.Profile.AvatarKey,
        AudioSettingsJson = JsonSerializer.Serialize(a.Profile.AudioSettings),
        Rating = a.Rank.Rating,
        RankTier = a.Rank.RankTier,
        RankUpdatedAtUtc = a.Rank.UpdatedAtUtc,
        MatchesPlayed = a.Stats.MatchesPlayed,
        Wins = a.Stats.Wins,
        Losses = a.Stats.Losses,
        Draws = a.Stats.Draws,
        ChallengesCorrect = a.Stats.ChallengesCorrect,
        ChallengesTotal = a.Stats.ChallengesTotal
    };
}

public sealed class EfMatchHistoryRepository : IMatchHistoryRepository
{
    private readonly IDbContextFactory<GameDbContext> _factory;

    public EfMatchHistoryRepository(IDbContextFactory<GameDbContext> factory)
    {
        _factory = factory;
    }

    public async Task AddAsync(MatchHistoryEntryDto entry, string actionLogJson, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        if (await db.MatchHistories.AnyAsync(h => h.MatchId == entry.MatchId, ct))
            return;

        db.MatchHistories.Add(new MatchHistoryEntity
        {
            MatchId = entry.MatchId,
            Mode = entry.Mode,
            Player1Id = entry.Player1Id,
            Player1Name = entry.Player1Name,
            Player2Id = entry.Player2Id,
            Player2Name = entry.Player2Name,
            WinnerPlayerId = entry.WinnerPlayerId,
            WinnerName = entry.WinnerName,
            EndReason = entry.EndReason,
            FinalLpP1 = entry.FinalLpP1,
            FinalLpP2 = entry.FinalLpP2,
            TotalTurns = entry.TotalTurns,
            StartedAtUtc = entry.StartedAtUtc,
            EndedAtUtc = entry.EndedAtUtc,
            ActionLogJson = actionLogJson
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MatchHistoryEntryDto>> GetByPlayerIdAsync(Guid playerId, int limit = 30, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.MatchHistories.AsNoTracking()
            .Where(h => h.Player1Id == playerId || h.Player2Id == playerId)
            .OrderByDescending(h => h.EndedAtUtc)
            .Take(Math.Clamp(limit, 1, 100))
            .ToListAsync(ct);

        return rows.Select(MapDto).ToList();
    }

    public async Task<(MatchHistoryEntryDto Entry, IReadOnlyList<ActionLogEntryDto> Logs)?> GetDetailAsync(Guid matchId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var row = await db.MatchHistories.AsNoTracking().FirstOrDefaultAsync(h => h.MatchId == matchId, ct);
        if (row is null) return null;

        IReadOnlyList<ActionLogEntryDto> logs;
        try
        {
            logs = JsonSerializer.Deserialize<List<ActionLogEntryDto>>(row.ActionLogJson) ?? new List<ActionLogEntryDto>();
        }
        catch (JsonException)
        {
            logs = Array.Empty<ActionLogEntryDto>();
        }

        return (MapDto(row), logs);
    }

    private static MatchHistoryEntryDto MapDto(MatchHistoryEntity h) => new(
        h.MatchId, h.Mode, h.Player1Id, h.Player1Name, h.Player2Id, h.Player2Name,
        h.WinnerPlayerId, h.WinnerName, h.EndReason, h.FinalLpP1, h.FinalLpP2,
        h.TotalTurns, h.StartedAtUtc, h.EndedAtUtc);
}
