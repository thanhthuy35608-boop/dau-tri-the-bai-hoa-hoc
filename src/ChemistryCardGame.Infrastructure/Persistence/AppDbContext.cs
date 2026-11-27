using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Persistence;

public sealed class PlayerEntity
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = "avatar-player";
    public int Rating { get; set; }
    public string RankTier { get; set; } = "Đồng III";
    public int TotalMatches { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public bool BgmEnabled { get; set; } = true;
    public bool SfxEnabled { get; set; } = true;
    public double BgmVolume { get; set; } = 0.45;
    public double SfxVolume { get; set; } = 0.75;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset LastSeenAtUtc { get; set; }
}

public sealed class MatchHistoryEntity
{
    public Guid MatchId { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string? RoomCode { get; set; }
    public string PlayerAName { get; set; } = string.Empty;
    public string PlayerBName { get; set; } = string.Empty;
    public Guid? WinnerPlayerId { get; set; }
    public string WinnerName { get; set; } = string.Empty;
    public string EndReason { get; set; } = string.Empty;
    public int FinalLpA { get; set; }
    public int FinalLpB { get; set; }
    public int TotalTurns { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset EndedAtUtc { get; set; }
    public string DetailLogJson { get; set; } = "[]";
}

public sealed class AppDbContext : DbContext
{
    public DbSet<PlayerEntity> Players => Set<PlayerEntity>();
    public DbSet<MatchHistoryEntity> MatchHistories => Set<MatchHistoryEntity>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).IsRequired().HasMaxLength(64);
            e.Property(x => x.DisplayName).IsRequired().HasMaxLength(64);
        });

        modelBuilder.Entity<MatchHistoryEntity>(e =>
        {
            e.HasKey(x => x.MatchId);
            e.HasIndex(x => x.EndedAtUtc);
        });
    }
}
