namespace ChemistryCardGame.Contracts;

public sealed class RuleConfig
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public int StartingLp { get; set; } = 4000;
    public int MaxLp { get; set; } = 5000;
    public int InitialHandSize { get; set; } = 5;
    public int MainDeckRequiredCount { get; set; } = 40;
    public int ExtraDeckRequiredCount { get; set; } = 20;
    public int MaxElementZones { get; set; } = 5;
    public int MaxSpellTrapZones { get; set; } = 2;
    public int TurnTimeLimitSeconds { get; set; } = 60;
    public int MatchTimeLimitSeconds { get; set; } = 1800;
    public int ChallengeTimeLimitSeconds { get; set; } = 20;
    public int ChallengeCorrectRewardLp { get; set; } = 300;
    public int MaxElementsPlacedPerTurn { get; set; } = 1;
    public int MaxSpellsOrTrapsPerTurn { get; set; } = 1;
    public int MaxChallengesPerTurn { get; set; } = 1;
    public int MaxChallengesPerMatch { get; set; } = 3;
    public bool SkipFirstPlayerTurnOneDraw { get; set; } = true;
    public int RoomCodeLength { get; set; } = 6;
    public string RoomCodeAlphabet { get; set; } = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public int RoomExpirationMinutes { get; set; } = 15;
    public int ReconnectGraceSeconds { get; set; } = 45;
    public string AcidEffectMode { get; set; } = "LpDamage300";
    public bool AllowNatriBypassWater { get; set; } = false;
    public string SynthesisSourceZone { get; set; } = "HandOrField";
    public List<string> DiluteAcidTargetMetals { get; set; } = new() { "Mg", "Al", "Zn", "Fe" };
    public List<string> CorrosionCardIds { get; set; } = new() { "CARD-034" };
}

public sealed class BalanceConfig
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public MatchmakingBalanceConfig Matchmaking { get; set; } = new();
    public AiBalanceConfig Ai { get; set; } = new();
    public CardModifierConfig CardModifiers { get; set; } = new();
}

public sealed class MatchmakingBalanceConfig
{
    public int BaseRatingWindow { get; set; } = 150;
    public double WindowExpansionPerSecond { get; set; } = 15;
    public int MaxRatingWindow { get; set; } = 1000;
    public int InitialRating { get; set; } = 1000;
    public int WinRatingDelta { get; set; } = 25;
    public int LossRatingDelta { get; set; } = -20;
    public int DrawRatingDelta { get; set; } = 5;
    public List<RankTierConfig> RankTiers { get; set; } = new();
}

public sealed class RankTierConfig
{
    public string Name { get; set; } = string.Empty;
    public int MinRating { get; set; }
}

public sealed class AiBalanceConfig
{
    public int EasyThinkDelayMs { get; set; } = 350;
    public int HardThinkDelayMs { get; set; } = 450;
    public int HardMaxSearchMs { get; set; } = 1500;
    public HardAiWeights HardWeights { get; set; } = new();
}

public sealed class HardAiWeights
{
    public double LpAdvantage { get; set; } = 1.2;
    public double BoardAtkTotal { get; set; } = 0.9;
    public double BoardDefTotal { get; set; } = 0.5;
    public double SynthesisBonus { get; set; } = 420;
    public double DirectAttackBonus { get; set; } = 350;
    public double ChallengeBonus { get; set; } = 180;
    public double DestructionBonus { get; set; } = 280;
}

public sealed class CardModifierConfig
{
    public int OxiAtkBuff { get; set; } = 200;
    public int NatriDirectBonusLp { get; set; } = 300;
    public int NhomAcidDamageReduction { get; set; } = 200;
    public int KemAcidReflectLp { get; set; } = 200;
    public int SatRustDefBuff { get; set; } = 200;
    public int DongAcidDefBuff { get; set; } = 200;
    public int LuuHuynhFeAtkBuff { get; set; } = 200;
    public int AxitLoangLpDamage { get; set; } = 300;
    public int MgoSelfDefBuff { get; set; } = 200;
    public int Fe2o3SelfDefBuff { get; set; } = 200;
    public int HclVsMetalAtkBuff { get; set; } = 200;
    public int Caco3DefenseBuff { get; set; } = 200;
    public int Cuso4FeDefDebuff { get; set; } = 200;
}

public sealed class CardCatalogData
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public string Source { get; set; } = string.Empty;
    public List<CardDataDto> Cards { get; set; } = new();
}

public sealed class CardDataDto
{
    public string Id { get; set; } = string.Empty;
    public int OriginalCode { get; set; }
    public string FigmaPrimaryCode { get; set; } = string.Empty;
    public List<string> FigmaCopyCodes { get; set; } = new();
    public string DeckArea { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string GroupLabel { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int Atk { get; set; }
    public int Def { get; set; }
    public int StandardQuantity { get; set; }
    public bool IsStandard { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public string BorderTier { get; set; } = "I";
    public string EffectText { get; set; } = string.Empty;
    public string ChemistryKnowledge { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string ScientificNote { get; set; } = string.Empty;
    public Dictionary<string, int>? Formula { get; set; }
    public bool RequiresHeating { get; set; }
    public string? QuestionId { get; set; }
    public string ArtworkPath { get; set; } = string.Empty;
}

public sealed class StandardDeckConfig
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public string DeckId { get; set; } = "StandardDeckV2_2";
    public string DeckName { get; set; } = string.Empty;
    public int MainDeckCount { get; set; }
    public int ExtraDeckCount { get; set; }
    public List<DeckEntryConfig> MainDeck { get; set; } = new();
    public List<DeckEntryConfig> ExtraDeck { get; set; } = new();
}

public sealed class DeckEntryConfig
{
    public string CardId { get; set; } = string.Empty;
    public int OriginalCode { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public List<string> FigmaCopyCodes { get; set; } = new();
}

public sealed class QuestionBankData
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public List<QuestionDataDto> Questions { get; set; } = new();
}

public sealed class QuestionDataDto
{
    public string QuestionId { get; set; } = string.Empty;
    public string LinkedCardId { get; set; } = string.Empty;
    public string CardName { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectOptionIndex { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public int TimeLimitSeconds { get; set; } = 20;
    public int RewardLp { get; set; } = 300;
    public bool IsStandardDeck { get; set; }
}
