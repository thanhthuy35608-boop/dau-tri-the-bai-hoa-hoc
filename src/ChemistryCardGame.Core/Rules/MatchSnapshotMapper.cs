using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Rules;

public sealed class MatchSnapshotMapper
{
    public const string CurrentSchemaVersion = "2.2.0";

    public GameStateSnapshotDto ToSnapshot(MatchSession session, DateTimeOffset savedAtUtc)
    {
        return new GameStateSnapshotDto
        {
            SchemaVersion = CurrentSchemaVersion,
            SavedAtUtc = savedAtUtc,
            MatchId = session.MatchId,
            RoomId = session.RoomId,
            RoomCode = session.RoomCode,
            Mode = session.Mode,
            Status = session.Status,
            EndReason = session.EndReason,
            WinnerPlayerId = session.WinnerPlayerId,
            StartedAtUtc = session.StartedAtUtc,
            MatchDeadlineUtc = session.MatchDeadlineUtc,
            TurnNumber = session.TurnNumber,
            TurnDeadlineUtc = session.TurnDeadlineUtc,
            FirstPlayerId = session.FirstPlayerId,
            ActivePlayerId = session.ActivePlayerId,
            CurrentPhase = session.CurrentPhase,
            Version = session.Version,
            ProcessedActionIds = session.ProcessedActionIds.ToList(),
            Players = new List<PlayerMatchSnapshotDto>
            {
                ToPlayerSnapshot(session.PlayerA),
                ToPlayerSnapshot(session.PlayerB)
            },
            ActiveChallenge = session.ActiveChallenge is null ? null : ToChallengeSnapshot(session.ActiveChallenge),
            ActionLogs = session.ActionLogs.ToList()
        };
    }

    public MatchSession FromSnapshot(GameStateSnapshotDto dto, DeckCatalog catalog)
    {
        if (dto is null)
            throw new SaveCorruptedException("Dữ liệu lưu trận rỗng.");
        if (!string.Equals(dto.SchemaVersion, CurrentSchemaVersion, StringComparison.Ordinal))
            throw new SaveCorruptedException($"Phiên bản dữ liệu lưu '{dto.SchemaVersion}' không khớp chuẩn '{CurrentSchemaVersion}'.");
        if (dto.MatchId == Guid.Empty)
            throw new SaveCorruptedException("MatchId trong dữ liệu lưu không hợp lệ.");
        if (dto.Players is null || dto.Players.Count != 2)
            throw new SaveCorruptedException("Dữ liệu lưu trận phải chứa đúng 2 người chơi.");
        if (dto.TurnNumber <= 0)
            throw new SaveCorruptedException("TurnNumber phải lớn hơn 0.");

        var playerA = RestorePlayer(dto.Players[0], catalog);
        var playerB = RestorePlayer(dto.Players[1], catalog);

        if (dto.ActivePlayerId != playerA.PlayerId && dto.ActivePlayerId != playerB.PlayerId)
            throw new SaveCorruptedException("ActivePlayerId không khớp người chơi trong trận.");

        ActiveChallengeState? challenge = null;
        if (dto.ActiveChallenge is not null)
        {
            var q = catalog.GetRequiredQuestion(dto.ActiveChallenge.QuestionId);
            challenge = new ActiveChallengeState(
                dto.ActiveChallenge.ChallengeInstanceId,
                dto.ActiveChallenge.OwnerPlayerId,
                q,
                dto.ActiveChallenge.ShuffledOptionOrder.ToList().AsReadOnly(),
                dto.ActiveChallenge.CorrectShuffledIndex,
                dto.ActiveChallenge.ExpiresAtUtc);
            challenge.RestoreAnswerState(
                dto.ActiveChallenge.IsAnswered,
                dto.ActiveChallenge.ChosenShuffledIndex,
                dto.ActiveChallenge.WasCorrect);
        }

        var session = new MatchSession(
            dto.MatchId,
            dto.RoomId,
            dto.RoomCode,
            dto.Mode,
            playerA,
            playerB,
            dto.FirstPlayerId,
            dto.StartedAtUtc,
            catalog.Rules);

        session.RestoreMatchMetadata(
            dto.Status,
            dto.EndReason,
            dto.WinnerPlayerId,
            dto.TurnDeadlineUtc,
            dto.ActivePlayerId,
            dto.CurrentPhase,
            dto.TurnNumber,
            dto.Version,
            dto.ProcessedActionIds ?? new List<Guid>(),
            challenge,
            dto.ActionLogs ?? new List<ActionLogEntryDto>());

        return session;
    }

    private static PlayerMatchSnapshotDto ToPlayerSnapshot(PlayerMatchState p) => new()
    {
        PlayerId = p.PlayerId,
        DisplayName = p.DisplayName,
        AvatarKey = p.AvatarKey,
        RankTier = p.RankTier,
        Rating = p.Rating,
        IsAi = p.IsAi,
        LifePoints = p.LifePoints.CurrentLp,
        MainDeck = p.MainDeck.Select(ToCardSnapshot).ToList(),
        Hand = p.Hand.Select(ToCardSnapshot).ToList(),
        MonsterSlots = p.Board.MonsterSlots.Select(s => s.Occupant is null ? null : ToCardSnapshot(s.Occupant)).ToList(),
        SpellTrapSlots = p.Board.SpellTrapSlots.Select(s => s.Occupant is null ? null : ToCardSnapshot(s.Occupant)).ToList(),
        Graveyard = p.Graveyard.Select(ToCardSnapshot).ToList(),
        ExtraDeck = p.ExtraDeck.Select(ToCardSnapshot).ToList(),
        ElementsPlacedThisTurn = p.ElementsPlacedThisTurn,
        SpellsActivatedThisTurn = p.SpellsActivatedThisTurn,
        ChallengesUsedThisTurn = p.ChallengesUsedThisTurn,
        ChallengesUsedInMatch = p.ChallengesUsedInMatch,
        HeatingUnlockedThisTurn = p.HeatingUnlockedThisTurn,
        SacrificeLogs = p.SacrificeLogs.Select(r => new SacrificeRecordDto
        {
            CompoundInstanceId = r.CompoundInstanceId,
            CompoundCardId = r.CompoundCardId,
            Items = r.Items.Select(i => new SacrificeItemSnapshotDto
            {
                CardInstanceId = i.CardInstanceId,
                CardId = i.CardId,
                OriginalZone = i.OriginalZone,
                OriginalSlotIndex = i.OriginalSlotIndex
            }).ToList()
        }).ToList()
    };

    private static CardInstanceSnapshotDto ToCardSnapshot(CardInstance c) => new()
    {
        InstanceId = c.InstanceId,
        CardId = c.Definition.CardId,
        OwnerId = c.OwnerId,
        Zone = c.Zone,
        Position = c.Position,
        IsRevealed = c.IsRevealed,
        HasAttackedThisTurn = c.HasAttackedThisTurn,
        HasChangedPositionThisTurn = c.HasChangedPositionThisTurn,
        CannotAttackTurnsRemaining = c.CannotAttackTurnsRemaining,
        HeatingProtectionTurnsRemaining = c.HeatingProtectionTurnsRemaining,
        AcidProtectionTurnsRemaining = c.AcidProtectionTurnsRemaining,
        Modifiers = c.Modifiers.Select(m => new ModifierSnapshotDto
        {
            SourceCardId = m.SourceCardId,
            Label = m.Label,
            AtkDelta = m.AtkDelta,
            DefDelta = m.DefDelta,
            RemainingTurns = m.RemainingTurns,
            Stackable = m.Stackable
        }).ToList()
    };

    private static ActiveChallengeSnapshotDto ToChallengeSnapshot(ActiveChallengeState ch) => new()
    {
        ChallengeInstanceId = ch.ChallengeInstanceId,
        OwnerPlayerId = ch.OwnerPlayerId,
        QuestionId = ch.Question.QuestionId,
        ShuffledOptionOrder = ch.ShuffledOptionOrder.ToList(),
        CorrectShuffledIndex = ch.CorrectShuffledIndex,
        ExpiresAtUtc = ch.ExpiresAtUtc,
        IsAnswered = ch.IsAnswered,
        ChosenShuffledIndex = ch.ChosenShuffledIndex,
        WasCorrect = ch.WasCorrect
    };

    private static PlayerMatchState RestorePlayer(PlayerMatchSnapshotDto s, DeckCatalog catalog)
    {
        if (s.PlayerId == Guid.Empty || string.IsNullOrWhiteSpace(s.DisplayName))
            throw new SaveCorruptedException("Thông tin người chơi trong dữ liệu lưu không hợp lệ.");

        var state = new PlayerMatchState(
            s.PlayerId,
            s.DisplayName,
            s.AvatarKey,
            s.RankTier,
            s.Rating,
            s.IsAi,
            catalog.Rules,
            Array.Empty<CardInstance>(),
            Array.Empty<CardInstance>());

        var main = (s.MainDeck ?? throw new SaveCorruptedException("Thiếu MainDeck")).Select(c => RestoreCard(c, catalog)).ToList();
        var hand = (s.Hand ?? throw new SaveCorruptedException("Thiếu Hand")).Select(c => RestoreCard(c, catalog)).ToList();
        var monsters = (s.MonsterSlots ?? throw new SaveCorruptedException("Thiếu MonsterSlots"))
            .Select(c => c is null ? null : RestoreCard(c, catalog)).ToList();
        var spellTraps = (s.SpellTrapSlots ?? throw new SaveCorruptedException("Thiếu SpellTrapSlots"))
            .Select(c => c is null ? null : RestoreCard(c, catalog)).ToList();
        var graveyard = (s.Graveyard ?? new List<CardInstanceSnapshotDto>()).Select(c => RestoreCard(c, catalog)).ToList();
        var extra = (s.ExtraDeck ?? new List<CardInstanceSnapshotDto>()).Select(c => RestoreCard(c, catalog)).ToList();
        var sacrifices = (s.SacrificeLogs ?? new List<SacrificeRecordDto>()).Select(r =>
            new SacrificeRecord(
                r.CompoundInstanceId,
                r.CompoundCardId,
                r.Items.Select(i => new SacrificeItem(i.CardInstanceId, i.CardId, i.OriginalZone, i.OriginalSlotIndex)).ToList().AsReadOnly()))
            .ToList();

        state.RestoreZonesAndCounters(
            s.LifePoints,
            main,
            hand,
            monsters,
            spellTraps,
            graveyard,
            extra,
            s.ElementsPlacedThisTurn,
            s.SpellsActivatedThisTurn,
            s.ChallengesUsedThisTurn,
            s.ChallengesUsedInMatch,
            s.HeatingUnlockedThisTurn,
            sacrifices);

        return state;
    }

    private static CardInstance RestoreCard(CardInstanceSnapshotDto dto, DeckCatalog catalog)
    {
        if (dto.InstanceId == Guid.Empty)
            throw new SaveCorruptedException("InstanceId của thẻ bị rỗng.");

        CardDefinition def;
        try
        {
            def = catalog.GetRequiredCard(dto.CardId);
        }
        catch (InvalidCardDataException ex)
        {
            throw new SaveCorruptedException($"Thẻ không hợp lệ trong dữ liệu lưu: {dto.CardId}", ex);
        }

        var inst = new CardInstance(dto.InstanceId, def, dto.OwnerId, dto.Zone);
        var mods = (dto.Modifiers ?? new List<ModifierSnapshotDto>())
            .Select(m => new CardModifier(m.SourceCardId, m.Label, m.AtkDelta, m.DefDelta, m.RemainingTurns, m.Stackable));

        inst.RestoreSnapshotFlags(
            dto.Position,
            dto.IsRevealed,
            dto.HasAttackedThisTurn,
            dto.HasChangedPositionThisTurn,
            dto.CannotAttackTurnsRemaining,
            dto.HeatingProtectionTurnsRemaining,
            dto.AcidProtectionTurnsRemaining,
            mods);

        return inst;
    }
}
