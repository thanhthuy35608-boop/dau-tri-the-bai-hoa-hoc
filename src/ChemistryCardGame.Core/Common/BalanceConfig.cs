namespace ChemistryCardGame.Core.Common;

public sealed class RankTierThreshold
{
    public string Name { get; init; } = "Đồng III";
    public int MinRating { get; init; }
}

public sealed class BalanceConfig
{
    public string SchemaVersion { get; init; } = "2.2.0";
    public int DefaultRating { get; init; } = 1000;
    public int EloKFactor { get; init; } = 32;
    public int MatchmakingBaseRange { get; init; } = 100;
    public int MatchmakingExpandStep { get; init; } = 50;
    public int MatchmakingExpandIntervalSeconds { get; init; } = 10;
    public int MatchmakingMaxRange { get; init; } = 600;
    public int RoomCodeLength { get; init; } = 6;
    public string RoomCodeAlphabet { get; init; } = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public int RoomExpireMinutes { get; init; } = 15;
    public int ReconnectGraceSeconds { get; init; } = 45;
    public int AiMaxThinkMs { get; init; } = 50;
    public List<RankTierThreshold> RankTiers { get; init; } =
    [
        new() { Name = "Đồng III", MinRating = 0 },
        new() { Name = "Đồng II", MinRating = 950 },
        new() { Name = "Đồng I", MinRating = 1050 },
        new() { Name = "Bạc III", MinRating = 1150 },
        new() { Name = "Bạc II", MinRating = 1250 },
        new() { Name = "Bạc I", MinRating = 1350 },
        new() { Name = "Vàng II", MinRating = 1500 },
        new() { Name = "Vàng I", MinRating = 1650 },
        new() { Name = "Kim Cương", MinRating = 1850 }
    ];

    public string ResolveRankTier(int rating)
    {
        var tier = "Đồng III";
        foreach (var threshold in RankTiers.OrderBy(t => t.MinRating))
        {
            if (rating >= threshold.MinRating)
                tier = threshold.Name;
        }
        return tier;
    }

    public static BalanceConfig Default() => new();
}
