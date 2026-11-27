using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;

namespace ChemistryCardGame.Core.Rules;

/// <summary>
/// Builds player-scoped projections of MatchSession, hiding opponent secret zones and unanswered challenge answers.
/// </summary>
public sealed class MatchViewProjector
{
    public MatchViewDto ProjectFor(MatchSession session, Guid viewerPlayerId, BalanceConfig balance, DateTimeOffset serverUtcNow)
    {
        var self = session.GetPlayer(viewerPlayerId);
        var opponent = session.GetOpponent(viewerPlayerId);

        return new MatchViewDto
        {
            MatchId = session.MatchId,
            RoomId = session.RoomId,
            RoomCode = session.RoomCode,
            Mode = session.Mode,
            Status = session.Status,
            EndReason = session.EndReason,
            WinnerPlayerId = session.WinnerPlayerId,
            FirstPlayerId = session.FirstPlayerId,
            ActivePlayerId = session.ActivePlayerId,
            CurrentPhase = session.CurrentPhase,
            TurnNumber = session.TurnNumber,
            Version = session.Version,
            ServerUtcNow = serverUtcNow,
            MatchDeadlineUtc = session.MatchDeadlineUtc,
            TurnDeadlineUtc = session.TurnDeadlineUtc,
            Self = ProjectPlayer(self, isSelf: true, balance),
            Opponent = ProjectPlayer(opponent, isSelf: false, balance),
            ActiveChallenge = ProjectChallenge(session.ActiveChallenge),
            RecentLogs = session.ActionLogs.TakeLast(25).ToList()
        };
    }

    private static PlayerMatchViewDto ProjectPlayer(PlayerMatchState p, bool isSelf, BalanceConfig balance)
    {
        return new PlayerMatchViewDto
        {
            PlayerId = p.PlayerId,
            DisplayName = p.DisplayName,
            AvatarKey = p.AvatarKey,
            RankTier = p.RankTier,
            Rating = p.Rating,
            LifePoints = p.LifePoints.CurrentLp,
            MaxLifePoints = p.LifePoints.MaxLp,
            MainDeckCount = p.MainDeck.Count,
            HandCount = p.Hand.Count,
            Hand = isSelf
                ? p.Hand.Select(c => ProjectCard(c, p, hideIdentity: false, balance)).ToList()
                : p.Hand.Select(c => ProjectHiddenCard(c.InstanceId)).ToList(),
            MonsterSlots = p.Board.MonsterSlots
                .Select(s => s.Occupant is null ? null : ProjectCard(s.Occupant, p, hideIdentity: false, balance))
                .ToList(),
            SpellTrapSlots = p.Board.SpellTrapSlots
                .Select(s => s.Occupant is null ? null : ProjectCard(s.Occupant, p, hideIdentity: !isSelf && !s.Occupant.IsRevealed, balance))
                .ToList(),
            Graveyard = p.Graveyard.Select(c => ProjectCard(c, p, hideIdentity: false, balance)).ToList(),
            ExtraDeckRemaining = p.ExtraDeck
                .GroupBy(c => c.Definition.CardId)
                .ToDictionary(g => g.Key, g => g.Count()),
            ExtraDeckTotalCount = p.ExtraDeck.Count,
            ElementsPlacedThisTurn = p.ElementsPlacedThisTurn,
            SpellsActivatedThisTurn = p.SpellsActivatedThisTurn,
            ChallengesUsedThisTurn = p.ChallengesUsedThisTurn,
            ChallengesUsedInMatch = p.ChallengesUsedInMatch,
            HeatingUnlockedThisTurn = p.HeatingUnlockedThisTurn,
            IsConnected = p.IsConnected
        };
    }

    private static CardInstanceViewDto ProjectCard(CardInstance c, PlayerMatchState owner, bool hideIdentity, BalanceConfig balance)
    {
        if (hideIdentity)
            return ProjectHiddenCard(c.InstanceId, c.Position);

        var labels = c.Modifiers.Select(m => m.Label).ToList();
        if (c.CannotAttackTurnsRemaining > 0) labels.Add("Bị Kết tủa khóa công");
        if (c.HeatingProtectionTurnsRemaining > 0) labels.Add("Bảo vệ Đun nóng");
        if (c.AcidProtectionTurnsRemaining > 0) labels.Add("Bảo vệ Axit");

        return new CardInstanceViewDto
        {
            InstanceId = c.InstanceId,
            CardId = c.Definition.CardId,
            OriginalCode = c.Definition.OriginalCode,
            Name = c.Definition.Name,
            Symbol = c.Definition.Symbol,
            Category = c.Definition.Category,
            BaseAtk = c.Definition.BaseAtk,
            BaseDef = c.Definition.BaseDef,
            EffectiveAtk = CombatResolver.ComputeEffectiveAtk(c, owner, null, balance),
            EffectiveDef = CombatResolver.ComputeEffectiveDef(c, owner, balance),
            Position = c.Position,
            IsRevealed = c.IsRevealed,
            HasAttackedThisTurn = c.HasAttackedThisTurn,
            HasChangedPositionThisTurn = c.HasChangedPositionThisTurn,
            CannotAttackNextTurn = c.CannotAttackTurnsRemaining > 0,
            ProtectedFromHeating = c.HeatingProtectionTurnsRemaining > 0,
            ProtectedFromAcid = c.AcidProtectionTurnsRemaining > 0,
            ArtworkPath = c.Definition.ArtworkPath,
            BorderTier = c.Definition.BorderTier,
            ActiveModifierLabels = labels
        };
    }

    private static CardInstanceViewDto ProjectHiddenCard(Guid instanceId, CardPosition pos = CardPosition.FaceDown) => new()
    {
        InstanceId = instanceId,
        CardId = "HIDDEN",
        Name = "Thẻ úp",
        Symbol = "?",
        Position = pos,
        IsRevealed = false
    };

    private static ActiveChallengeViewDto? ProjectChallenge(ActiveChallengeState? ch)
    {
        if (ch is null) return null;

        var shuffledTexts = ch.ShuffledOptionOrder.Select(i => ch.Question.Options[i]).ToList();
        return new ActiveChallengeViewDto
        {
            ChallengeInstanceId = ch.ChallengeInstanceId,
            OwnerPlayerId = ch.OwnerPlayerId,
            QuestionId = ch.Question.QuestionId,
            CardName = ch.Question.CardName,
            Prompt = ch.Question.Prompt,
            ShuffledOptions = shuffledTexts,
            ExpiresAtUtc = ch.ExpiresAtUtc,
            IsAnswered = ch.IsAnswered,
            WasCorrect = ch.WasCorrect,
            // Security rule: never reveal CorrectOptionIndex or Explanation until answered
            CorrectOptionIndex = ch.IsAnswered ? ch.CorrectShuffledIndex : null,
            Explanation = ch.IsAnswered ? ch.Question.Explanation : null
        };
    }
}
