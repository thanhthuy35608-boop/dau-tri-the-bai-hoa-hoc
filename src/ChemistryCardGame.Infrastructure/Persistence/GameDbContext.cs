using ChemistryCardGame.Contracts;
using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Persistence;

public sealed class PlayerEntity
{
    public Guid PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public PlayerPresenceStatus PresenceStatus { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = "avatar-player";
    public string AudioSettingsJson { get; set; } = string.Empty;
    public int Rating { get; set; } = 1000;
    public string RankTier { get; set; } = "Đồng III";
    public DateTime RankUpdatedAtUtc { get; set; }
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public int ChallengesCorrect { get; set; }
    public int ChallengesTotal { get; set; }
}

public sealed class MatchHistoryEntity
{
    public Guid MatchId { get; set; }
    public MatchMode Mode { get; set; }
    public Guid Player1Id { get; set; }
    public string Player1Name { get; set; } = string.Empty;
    public Guid Player2Id { get; set; }
    public string Player2Name { get; set; } = string.Empty;
    public Guid? WinnerPlayerId { get; set; }
    public string? WinnerName { get; set; }
    public MatchEndReason EndReason { get; set; }
    public int FinalLpP1 { get; set; }
    public int FinalLpP2 { get; set; }
    public int TotalTurns { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndedAtUtc { get; set; }
    public string ActionLogJson { get; set; } = "[]";
}

public sealed class SavedMatchIndexEntity
{
    public Guid SaveId { get; set; }
    public Guid OwnerPlayerId { get; set; }
    public string SaveName { get; set; } = string.Empty;
    public string SchemaVersion { get; set; } = "2.2.0";
    public MatchMode Mode { get; set; }
    public int TurnNumber { get; set; }
    public int ViewerLp { get; set; }
    public int OpponentLp { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateTime SavedAtUtc { get; set; }
}

public sealed class GameDbContext : DbContext
{
    public DbSet<PlayerEntity> Players => Set<PlayerEntity>();
    public DbSet<MatchHistoryEntity> MatchHistories => Set<MatchHistoryEntity>();
    public DbSet<SavedMatchIndexEntity> SavedMatches => Set<SavedMatchIndexEntity>();

    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerEntity>(e =>
        {
            e.HasKey(x => x.PlayerId);
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(64).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(64).IsRequired();
        });

        modelBuilder.Entity<MatchHistoryEntity>(e =>
        {
            e.HasKey(x => x.MatchId);
            e.HasIndex(x => x.Player1Id);
            e.HasIndex(x => x.Player2Id);
            e.HasIndex(x => x.EndedAtUtc);
        });

        modelBuilder.Entity<SavedMatchIndexEntity>(e =>
        {
            e.HasKey(x => x.SaveId);
            e.HasIndex(x => x.OwnerPlayerId);
        });
    }
}
