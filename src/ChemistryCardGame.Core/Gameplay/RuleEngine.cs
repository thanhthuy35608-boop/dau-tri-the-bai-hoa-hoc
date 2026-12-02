using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;

namespace ChemistryCardGame.Core.Gameplay;

/// <summary>
/// Bộ máy Luật chơi Trung tâm (TV1 — Pure C# Core, Authoritative).
/// Điều phối Command → State Guard → Resolvers → Win Condition → Domain Events (Observer).
/// </summary>
public sealed class RuleEngine
{
    private readonly IDeckProvider _deckProvider;
    private readonly DeckValidator _deckValidator;
    private readonly DeckShuffler _deckShuffler;
    private readonly SynthesisResolver _synthesisResolver;
    private readonly CombatResolver _combatResolver;
    private readonly EffectResolver _effectResolver;
    private readonly QuestionResolver _questionResolver;
    private readonly IRandomProvider _random;
    private readonly IGameEventPublisher _events;

    public SynthesisResolver SynthesisResolver => _synthesisResolver;

    public RuleEngine(
        IDeckProvider deckProvider,
        DeckValidator deckValidator,
        DeckShuffler deckShuffler,
        SynthesisResolver synthesisResolver,
        CombatResolver combatResolver,
        EffectResolver effectResolver,
        QuestionResolver questionResolver,
        IRandomProvider random,
        IGameEventPublisher events)
    {
        _deckProvider = deckProvider;
        _deckValidator = deckValidator;
        _deckShuffler = deckShuffler;
        _synthesisResolver = synthesisResolver;
        _combatResolver = combatResolver;
        _effectResolver = effectResolver;
        _questionResolver = questionResolver;
        _random = random;
        _events = events;
    }

    public MatchSession StartStandardMatch(
        Guid matchId,
        Guid? roomId,
        MatchMode mode,
        (Guid Id, string Name, string Avatar, string Rank, int Rating, bool IsAi) p1Info,
        (Guid Id, string Name, string Avatar, string Rank, int Rating, bool IsAi) p2Info,
        GameRulesConfig rules,
        DateTime utcNow,
        Guid? forcedFirstPlayerId = null)
    {
        var standardDeck = _deckProvider.GetStandardDeckV22();
        _deckValidator.ValidateStandardDeck(standardDeck);

        // Xáo Main Deck độc lập cho từng người chơi bằng Fisher-Yates
        var p1Main = _deckShuffler.Shuffle(standardDeck.MaterializeMainDeck(p1Info.Id), _random);
        var p2Main = _deckShuffler.Shuffle(standardDeck.MaterializeMainDeck(p2Info.Id), _random);
        var p1Extra = standardDeck.MaterializeExtraDeck(p1Info.Id);
        var p2Extra = standardDeck.MaterializeExtraDeck(p2Info.Id);

        var p1 = new PlayerMatchState(p1Info.Id, p1Info.Name, p1Info.Avatar, p1Info.Rank, p1Info.Rating, p1Info.IsAi, rules, p1Main, p1Extra);
        var p2 = new PlayerMatchState(p2Info.Id, p2Info.Name, p2Info.Avatar, p2Info.Rank, p2Info.Rating, p2Info.IsAi, rules, p2Main, p2Extra);

        // Mặc định mỗi người luôn có sẵn 1 lá Thử Thách Hóa Học sử dụng tối đa 5 lần/trận
        var challengeDef = _deckProvider.GetAllCards().FirstOrDefault(c => c.Category == CardCategory.Challenge);
        if (challengeDef is not null)
        {
            p1.AttachDedicatedChallengeCard(new CardInstance(Guid.NewGuid(), p1Info.Id, challengeDef, CardZone.Hand));
            p2.AttachDedicatedChallengeCard(new CardInstance(Guid.NewGuid(), p2Info.Id, challengeDef, CardZone.Hand));
        }

        // Mỗi người rút 5 lá đầu trận
        for (var i = 0; i < rules.StartingHandSize; i++)
        {
            p1.DrawTopNonChallengeCard();
            p2.DrawTopNonChallengeCard();
        }

        var firstPlayerId = forcedFirstPlayerId ?? (_random.NextInt(0, 2) == 0 ? p1.PlayerId : p2.PlayerId);
        var session = new MatchSession(matchId, roomId, mode, p1, p2, firstPlayerId, utcNow, rules);
        var firstName = session.GetPlayer(firstPlayerId).DisplayName;
        var summary = $"Bắt đầu trận {mode} (Bộ bài đầy đủ 93 loại thẻ: {standardDeck.TotalMainCards} Main + {standardDeck.TotalExtraCards} Extra + 1 lá Thử Thách 5 lần). {firstName} đi trước.";
        session.AppendLog(Guid.Empty, "MatchStart", summary, utcNow);

        _events.Publish(new MatchStartedEvent(
            Guid.NewGuid(), session.MatchId, p1.PlayerId, p2.PlayerId, firstPlayerId, mode, utcNow, summary));

        return session;
    }

    public bool ExecuteCommand(MatchSession session, IGameCommand command, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(command);

        if (session.HasProcessedAction(command.ActionId))
            return false; // Idempotency: bỏ qua lệnh gửi trùng khi retry mạng

        if (!session.IsParticipant(command.ActorPlayerId))
            throw new UnauthorizedMatchActionException("Tài khoản không thuộc trận đấu này.");

        if (session.Status == MatchStatus.Finished)
            throw new MatchRuleViolationException("Trận đấu đã kết thúc.");
        if (session.Status == MatchStatus.Paused && command.CommandType != GameCommandType.Surrender)
            throw new MatchRuleViolationException("Trận đấu đang tạm dừng — hãy tiếp tục trước khi thao tác.");

        // Kiểm tra hết giờ trước khi nhận lệnh
        if (ProcessTimeouts(session, utcNow) && session.Status == MatchStatus.Finished)
            return true;

        if (command.CommandType != GameCommandType.Surrender && session.Turn.ActivePlayerId != command.ActorPlayerId)
            throw new UnauthorizedMatchActionException("Chưa tới lượt của bạn.");

        // State Pattern Guard kiểm tra pha hợp lệ
        session.Turn.CurrentState.EnsureAllowed(command.CommandType);

        command.Execute(session, this, utcNow);
        session.MarkActionProcessed(command.ActionId);
        session.Version++;

        CheckLifePointVictory(session, utcNow);
        return true;
    }

    internal void ExecutePlayElement(MatchSession session, PlayElementCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        if (actor.ElementPlayedThisTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được đặt tối đa 1 lá Nguyên tố/đơn chất từ tay.");

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài trong tay của bạn.");
        if (!card.Definition.CanNormalPlayFromHand())
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không thể đặt vào ô Nguyên tố theo cách thông thường.");

        var slotIndex = actor.Board.PlaceMonster(card, cmd.Position, cmd.FieldSlotIndex);
        actor.Hand.Remove(card);
        actor.ElementPlayedThisTurn = true;

        var isFaceDownDefense = cmd.Position == BattlePosition.Defense;
        var summary = isFaceDownDefense
            ? $"{actor.DisplayName} đặt úp 1 lá bài phòng thủ (thế Thủ) vào ô {slotIndex + 1}."
            : $"{actor.DisplayName} đặt {card.Definition.Name} ({card.Definition.Formula}) vào ô {slotIndex + 1} ở thế Công.";
        session.AppendLog(actor.PlayerId, "PlayElement", summary, utcNow);
        _events.Publish(new CardPlayedEvent(
            Guid.NewGuid(),
            session.MatchId,
            actor.PlayerId,
            card.InstanceId,
            isFaceDownDefense ? "HIDDEN" : card.Definition.CardCode,
            isFaceDownDefense ? "Bài phòng thủ úp" : card.Definition.Name,
            CardZone.FieldMonster,
            utcNow,
            summary));
    }

    internal void ExecuteActivateSpell(MatchSession session, ActivateSpellCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        if (actor.SpellOrTrapPlayedThisTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được dùng tối đa 1 lá Phép hoặc úp 1 lá Bẫy.");

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá Phép trong tay của bạn.");
        if (card.Definition is not SpellCard)
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không phải là Bài phép.");

        var oppLpBefore = opponent.LifePoints.CurrentLp;
        var actorLpBefore = actor.LifePoints.CurrentLp;

        var result = _effectResolver.ExecuteActiveEffect(new EffectExecutionContext(
            session, actor, opponent, card, cmd.TargetCardInstanceId, session.Rules, utcNow));

        actor.SendToGraveyard(card);
        actor.SpellOrTrapPlayedThisTurn = true;

        session.AppendLog(actor.PlayerId, "ActivateSpell", result.SummaryVi, utcNow);
        _events.Publish(new EffectTriggeredEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, card.Definition.CardCode, card.Definition.Name, utcNow, result.SummaryVi));
        PublishLpChangeIfNeeded(session, opponent, oppLpBefore, card.Definition.Name, utcNow);
        PublishLpChangeIfNeeded(session, actor, actorLpBefore, card.Definition.Name, utcNow);
    }

    internal void ExecuteSetTrap(MatchSession session, SetTrapCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        if (actor.SpellOrTrapPlayedThisTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được dùng tối đa 1 lá Phép hoặc úp 1 lá Bẫy.");

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá Bẫy trong tay của bạn.");
        if (card.Definition is not TrapCard)
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không phải là Bài bẫy.");

        var trapSlotIdx = actor.Board.PlaceSpellTrap(card, faceDown: true, cmd.FieldSlotIndex);
        actor.Hand.Remove(card);
        actor.SpellOrTrapPlayedThisTurn = true;

        var summary = $"{actor.DisplayName} úp 1 lá Bài bẫy vào ô Phép/Bẫy #{trapSlotIdx + 1}.";
        session.AppendLog(actor.PlayerId, "SetTrap", summary, utcNow);
        _events.Publish(new CardPlayedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, card.InstanceId, "HIDDEN", "Bài bẫy úp", CardZone.FieldSpellTrap, utcNow, summary));
    }

    internal void ExecuteChangePosition(MatchSession session, ChangePositionCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var card = actor.Board.FindMonster(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài trên sân của bạn.");

        if (card.HasAttackedThisTurn)
            throw new MatchRuleViolationException("Không thể đổi thế Công/Thủ sau khi lá bài đã tấn công trong lượt.");
        if (card.HasChangedPositionThisTurn)
            throw new MatchRuleViolationException("Mỗi lá chỉ được đổi thế Công/Thủ tối đa 1 lần trong lượt.");

        card.Position = card.Position == BattlePosition.Attack ? BattlePosition.Defense : BattlePosition.Attack;
        card.IsFaceDown = card.Position == BattlePosition.Defense;
        card.HasChangedPositionThisTurn = true;

        var summary = card.Position == BattlePosition.Attack
            ? $"{actor.DisplayName} lật ngửa {card.Definition.Name} ({card.Definition.Formula}) sang thế Công."
            : $"{actor.DisplayName} úp 1 lá bài sang thế Thủ.";
        session.AppendLog(actor.PlayerId, "ChangePosition", summary, utcNow);
        _events.Publish(new EffectTriggeredEvent(
            Guid.NewGuid(),
            session.MatchId,
            actor.PlayerId,
            card.IsFaceDown ? "HIDDEN" : card.Definition.CardCode,
            card.IsFaceDown ? "Bài phòng thủ úp" : card.Definition.Name,
            utcNow,
            summary));
    }

    internal void ExecuteSynthesize(MatchSession session, SynthesizeCompoundCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);

        // Validate trước 100% — nếu có bất kỳ sai phạm nào thì ném ngoại lệ, 0 lá bị trừ (Atomic)
        var plan = _synthesisResolver.ValidateAndPlan(
            actor, cmd.RecipeCardCode, cmd.MaterialInstanceIds, cmd.BalanceCardInstanceId, cmd.FieldSlotIndex, session.Rules);

        var sacrificedNames = plan.SacrificedMaterials.Select(m => m.Definition.Formula).ToList();
        if (plan.SacrificedBalanceCard is not null)
            sacrificedNames.Add("CB-∞");

        var summoned = _synthesisResolver.ExecuteAtomic(actor, plan, cmd.Position);
        var (triggerNotes, drawnCard) = _effectResolver.ApplyOnSynthesisTriggers(actor, opponent, summoned, session.Rules);

        var summary = $"{actor.DisplayName} tổng hợp thành công {summoned.Definition.Name} ({summoned.Definition.Formula}) từ [{string.Join(" + ", sacrificedNames)}].";
        if (triggerNotes.Count > 0)
            summary += " " + string.Join(" ", triggerNotes);

        session.AppendLog(actor.PlayerId, "Synthesize", summary, utcNow);
        _events.Publish(new CompoundSynthesizedEvent(
            Guid.NewGuid(), session.MatchId, actor.PlayerId, summoned.InstanceId,
            summoned.Definition.CardCode, summoned.Definition.Name, sacrificedNames,
            plan.SacrificedBalanceCard is not null, utcNow, summary));

        // Nếu rút thêm bài (ví dụ từ Muối ăn NaCl) trúng lá Thử Thách -> tự mở 1 trong 52 câu hỏi!
        if (drawnCard is not null)
            TriggerChallengeIfDrawn(session, actor, drawnCard, utcNow);
    }

    internal void ExecuteEnterBattlePhase(MatchSession session, EnterBattlePhaseCommand cmd, DateTime utcNow)
    {
        if (session.Turn.TurnNumber == 1 && !session.Rules.AllowFirstTurnAttack)
            throw new MatchRuleViolationException("Không thể vào pha Chiến đấu ở Lượt 1.");

        session.Turn.TransitionTo(TurnPhase.Battle);
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var summary = $"{actor.DisplayName} chuyển sang pha Chiến đấu.";
        session.AppendLog(actor.PlayerId, "EnterBattle", summary, utcNow);
        _events.Publish(new TurnChangedEvent(Guid.NewGuid(), session.MatchId, session.Turn.TurnNumber, actor.PlayerId, TurnPhase.Battle, utcNow, summary));
    }

    internal void ExecuteAttack(MatchSession session, AttackCommand cmd, DateTime utcNow)
    {
        if (session.Turn.CurrentState.Phase == TurnPhase.Action)
            session.Turn.TransitionTo(TurnPhase.Battle);

        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        var actorLpBefore = actor.LifePoints.CurrentLp;
        var oppLpBefore = opponent.LifePoints.CurrentLp;

        var outcome = _combatResolver.ResolveAttack(
            actor, opponent, cmd.AttackerInstanceId, cmd.DefenderInstanceId, session.Turn.TurnNumber, session.Rules);

        // Ghi nhận dữ liệu giao chiến đầy đủ (2 lá bài + sát thương LP + LP còn lại) để UI hiển thị banner TẤN CÔNG!
        var attackerCardDto = new CombatClashCardDto(
            outcome.Attacker.InstanceId,
            outcome.Attacker.Definition.CardCode,
            outcome.Attacker.Definition.Name,
            outcome.Attacker.Definition.Formula,
            outcome.Attacker.Definition.Category,
            outcome.AttackerEffectiveAtk,
            "ATK",
            outcome.Attacker.Definition.ArtworkPath,
            IsPlayerAvatar: false);

        var defenderCardDto = outcome.Defender is not null
            ? new CombatClashCardDto(
                outcome.Defender.InstanceId,
                outcome.Defender.Definition.CardCode,
                outcome.Defender.Definition.Name,
                outcome.Defender.Definition.Formula,
                outcome.Defender.Definition.Category,
                outcome.DefenderEffectiveStat,
                outcome.Defender.Position == BattlePosition.Attack ? "ATK" : "DEF",
                outcome.Defender.Definition.ArtworkPath,
                IsPlayerAvatar: false)
            : new CombatClashCardDto(
                null,
                "PLAYER",
                opponent.DisplayName,
                "TRỰC TIẾP",
                CardCategory.Element,
                opponent.LifePoints.CurrentLp,
                "LP",
                $"/assets/arena/{(string.IsNullOrWhiteSpace(opponent.AvatarKey) ? "avatar-opponent" : opponent.AvatarKey)}.png",
                IsPlayerAvatar: true);

        var headline = outcome.IsDirectAttack
            ? "TẤN CÔNG TRỰC TIẾP!"
            : outcome.DamageToAttackerLp > 0 && outcome.DamageToDefenderLp == 0
                ? "PHẢN ĐÒN!"
                : outcome.DamageToDefenderLp == 0 && outcome.DamageToAttackerLp == 0 && outcome.AttackerDestroyed && outcome.DefenderDestroyed
                    ? "HÒA CHỈ SỐ!"
                    : "TẤN CÔNG!";

        session.LastCombatClash = new CombatClashDto(
            session.NextCombatEventId(),
            session.Turn.TurnNumber,
            actor.PlayerId,
            actor.DisplayName,
            opponent.PlayerId,
            opponent.DisplayName,
            outcome.IsDirectAttack,
            attackerCardDto,
            defenderCardDto,
            outcome.DamageToDefenderLp,
            outcome.DamageToAttackerLp,
            opponent.LifePoints.CurrentLp,
            actor.LifePoints.CurrentLp,
            outcome.AttackerDestroyed,
            outcome.DefenderDestroyed,
            headline,
            outcome.SummaryVi,
            utcNow);

        session.AppendLog(actor.PlayerId, "Attack", outcome.SummaryVi, utcNow);
        _events.Publish(new CombatResolvedEvent(
            Guid.NewGuid(), session.MatchId, actor.PlayerId, outcome.Attacker.InstanceId,
            outcome.Defender?.InstanceId, outcome.IsDirectAttack, outcome.DamageToAttackerLp,
            outcome.DamageToDefenderLp, outcome.AttackerDestroyed, outcome.DefenderDestroyed,
            utcNow, outcome.SummaryVi));

        PublishLpChangeIfNeeded(session, actor, actorLpBefore, "Chiến đấu", utcNow);
        PublishLpChangeIfNeeded(session, opponent, oppLpBefore, "Chiến đấu", utcNow);
    }

    internal void ExecuteActivateChallenge(MatchSession session, ActivateChallengeCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        CardInstance? card = null;
        if (cmd.CardInstanceId == Guid.Empty || (actor.DedicatedChallengeCard is not null && cmd.CardInstanceId == actor.DedicatedChallengeCard.InstanceId))
        {
            card = actor.DedicatedChallengeCard;
        }
        card ??= actor.FindInHand(cmd.CardInstanceId) ?? actor.DedicatedChallengeCard;

        if (card is null)
            throw new MatchRuleViolationException("Không tìm thấy lá Thử Thách của bạn.");
        if (card.Definition is not ChallengeCard chCard)
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không phải là lá Thử Thách.");

        var question = PickQuestionForChallenge(session, chCard);
        var active = _questionResolver.OpenChallenge(actor, card, question, _random, utcNow, session.Rules, triggeredOnDraw: false);
        session.ActiveChallenge = active;
        session.LastChallengeOutcome = null;
        session.LastChallengeOutcomePlayerId = null;
        session.Turn.TransitionTo(TurnPhase.ChallengePending);

        var remaining = Math.Max(0, session.Rules.MaxChallengesPerMatch - actor.ChallengesUsedThisMatch);
        var summary = $"{actor.DisplayName} kích hoạt {chCard.Name} ({actor.ChallengesUsedThisMatch}/{session.Rules.MaxChallengesPerMatch} lần, còn {remaining}) — mở câu hỏi {question.QuestionCode} (20s).";
        session.AppendLog(actor.PlayerId, "ActivateChallenge", summary, utcNow);
        _events.Publish(new ChallengeOpenedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, question.QuestionCode, utcNow, summary));
    }

    private QuestionDefinition PickQuestionForChallenge(MatchSession session, ChallengeCard chCard)
    {
        // Nếu lá Thử Thách có mã câu hỏi cố định (tương thích ngược) thì dùng, ngược lại rút ngẫu nhiên 1 trong 52 câu hỏi
        if (!string.IsNullOrWhiteSpace(chCard.LinkedQuestionCode))
        {
            var fixedQ = _deckProvider.GetQuestionByCode(chCard.LinkedQuestionCode);
            session.MarkQuestionUsed(fixedQ.QuestionCode);
            return fixedQ;
        }

        var allQuestions = _deckProvider.GetAllQuestions();
        if (allQuestions.Count == 0)
            throw new InvalidCardDataException("Ngân hàng câu hỏi đang trống.");

        var available = allQuestions.Where(q => !session.HasUsedQuestion(q.QuestionCode)).ToList();
        if (available.Count == 0)
        {
            session.ResetUsedQuestions();
            available = allQuestions.ToList();
        }

        var chosen = available[_random.NextInt(0, available.Count)];
        session.MarkQuestionUsed(chosen.QuestionCode);
        return chosen;
    }

    private void TriggerChallengeIfDrawn(MatchSession session, PlayerMatchState actor, CardInstance drawn, DateTime utcNow)
    {
        if (drawn.Definition is not ChallengeCard chCard)
            return;
        if (session.Status != MatchStatus.InProgress || session.ActiveChallenge is { IsResolved: false })
            return;

        var question = PickQuestionForChallenge(session, chCard);
        var active = _questionResolver.OpenChallenge(actor, drawn, question, _random, utcNow, session.Rules, triggeredOnDraw: true);
        session.ActiveChallenge = active;
        session.LastChallengeOutcome = null;
        session.LastChallengeOutcomePlayerId = null;
        session.Turn.TransitionTo(TurnPhase.ChallengePending);

        var summary = $"{actor.DisplayName} rút trúng lá {chCard.Name}! Tự động mở câu hỏi {question.QuestionCode} (1 trong {_deckProvider.GetAllQuestions().Count} câu hỏi, trả lời đúng +{question.RewardLp} LP).";
        session.AppendLog(actor.PlayerId, "ChallengeDrawn", summary, utcNow);
        _events.Publish(new ChallengeOpenedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, question.QuestionCode, utcNow, summary));
    }

    internal void ExecuteAnswerChallenge(MatchSession session, AnswerChallengeCommand cmd, DateTime utcNow)
    {
        var active = session.ActiveChallenge
            ?? throw new MatchRuleViolationException("Hiện không có câu hỏi Thử Thách nào đang mở.");
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var lpBefore = actor.LifePoints.CurrentLp;

        var outcome = _questionResolver.ResolveAnswer(actor, active, cmd.SelectedOptionKey, utcNow, session.Rules);
        session.LastChallengeOutcome = outcome;
        session.LastChallengeOutcomePlayerId = actor.PlayerId;
        session.ActiveChallenge = null;
        session.Turn.TransitionTo(TurnPhase.Action);

        var summary = outcome.IsCorrect
            ? $"{actor.DisplayName} trả lời ĐÚNG câu hỏi {outcome.QuestionCode}: hồi +{outcome.RewardedLp} LP!"
            : outcome.TimedOut
                ? $"{actor.DisplayName} hết 20 giây câu hỏi {outcome.QuestionCode}: 0 LP thưởng."
                : $"{actor.DisplayName} trả lời sai câu hỏi {outcome.QuestionCode}: 0 LP thưởng.";

        session.AppendLog(actor.PlayerId, "AnswerChallenge", summary, utcNow);
        _events.Publish(new ChallengeResolvedEvent(
            Guid.NewGuid(), session.MatchId, actor.PlayerId, outcome.QuestionCode,
            outcome.IsCorrect, outcome.TimedOut, outcome.RewardedLp, utcNow, summary));

        PublishLpChangeIfNeeded(session, actor, lpBefore, "Thử Thách Hóa học", utcNow);
    }

    internal void ExecuteActivateCardEffect(MatchSession session, ActivateCardEffectCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        var card = actor.Board.FindMonster(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài trên sân của bạn để kích hoạt hiệu ứng.");

        var result = _effectResolver.ExecuteActiveEffect(new EffectExecutionContext(
            session, actor, opponent, card, cmd.TargetCardInstanceId, session.Rules, utcNow));

        session.AppendLog(actor.PlayerId, "CardEffect", result.SummaryVi, utcNow);
        _events.Publish(new EffectTriggeredEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, card.Definition.CardCode, card.Definition.Name, utcNow, result.SummaryVi));
    }

    internal void ExecuteEndTurn(MatchSession session, EndTurnCommand cmd, DateTime utcNow)
    {
        session.LastChallengeOutcome = null;
        session.LastChallengeOutcomePlayerId = null;
        FinishCurrentTurnAndAdvance(session, utcNow, timedOut: false);
    }

    internal void ExecuteSurrender(MatchSession session, SurrenderCommand cmd, DateTime utcNow)
    {
        var loser = session.GetPlayer(cmd.ActorPlayerId);
        var winner = session.GetOpponent(cmd.ActorPlayerId);
        FinishMatch(session, winner.PlayerId, MatchEndReason.Surrender, utcNow, $"{loser.DisplayName} đã đầu hàng. {winner.DisplayName} giành chiến thắng!");
    }

    public void ForceDisconnectForfeit(MatchSession session, Guid disconnectedPlayerId, DateTime utcNow)
    {
        if (session.Status == MatchStatus.Finished) return;
        var winner = session.GetOpponent(disconnectedPlayerId);
        var loser = session.GetPlayer(disconnectedPlayerId);
        FinishMatch(session, winner.PlayerId, MatchEndReason.DisconnectForfeit, utcNow, $"{loser.DisplayName} mất kết nối quá thời gian cho phép. {winner.DisplayName} thắng.");
    }

    /// <summary>
    /// Kiểm tra & xử lý đồng hồ 30 phút trận, 20 giây câu hỏi và 60 giây lượt phía Server.
    /// </summary>
    public bool ProcessTimeouts(MatchSession session, DateTime utcNow)
    {
        if (session.Status != MatchStatus.InProgress)
            return false;

        var changed = false;

        // 1. Hết 30 phút giới hạn trận đấu
        if (session.Turn.GetMatchRemainingSeconds(utcNow, session.Rules) <= 0)
        {
            ResolveMatchTimeLimitWinner(session, utcNow);
            return true;
        }

        // 2. Hết 20 giây câu hỏi Thử Thách
        if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved && utcNow >= session.ActiveChallenge.ExpiresAtUtc)
        {
            var actor = session.GetPlayer(session.ActiveChallenge.PlayerId);
            var outcome = _questionResolver.ResolveAnswer(actor, session.ActiveChallenge, null, utcNow, session.Rules);
            session.LastChallengeOutcome = outcome;
            session.LastChallengeOutcomePlayerId = actor.PlayerId;
            session.ActiveChallenge = null;
            session.Turn.TransitionTo(TurnPhase.Action);
            session.Version++;
            var summary = $"{actor.DisplayName} hết 20 giây câu hỏi Thử Thách: 0 LP thưởng.";
            session.AppendLog(actor.PlayerId, "ChallengeTimeout", summary, utcNow);
            _events.Publish(new ChallengeResolvedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, outcome.QuestionCode, false, true, 0, utcNow, summary));
            changed = true;
        }

        // 3. Hết 60 giây lượt → tự động kết thúc lượt và hoàn nguyên thao tác chưa xác nhận
        if (session.Turn.GetTurnRemainingSeconds(utcNow, session.Rules) <= 0)
        {
            if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved)
            {
                var actor = session.GetPlayer(session.ActiveChallenge.PlayerId);
                session.LastChallengeOutcome = _questionResolver.ResolveAnswer(actor, session.ActiveChallenge, null, utcNow, session.Rules);
                session.LastChallengeOutcomePlayerId = actor.PlayerId;
                session.ActiveChallenge = null;
            }
            FinishCurrentTurnAndAdvance(session, utcNow, timedOut: true);
            session.Version++;
            changed = true;
        }

        return changed;
    }

    private void FinishCurrentTurnAndAdvance(MatchSession session, DateTime utcNow, bool timedOut)
    {
        var current = session.GetPlayer(session.Turn.ActivePlayerId);
        var next = session.GetOpponent(session.Turn.ActivePlayerId);

        current.TickEndOfTurn(wasActivePlayer: true);
        next.TickEndOfTurn(wasActivePlayer: false);

        session.Turn.AdvanceTurn(next.PlayerId, utcNow);
        next.StartNewTurnReset();
        current.ResetOpponentTurnDefenses();

        // Bước 1 của lượt mới: rút 1 lá (người đi trước chỉ bỏ qua bước rút ở Lượt 1)
        var drawn = next.DrawTopCard();
        if (drawn is null)
        {
            ResolveDeckOutWinner(session, next, utcNow);
            return;
        }

        var prefix = timedOut ? "Hết 60 giây — tự động chuyển lượt. " : "";
        var summary = $"{prefix}Bắt đầu Lượt {session.Turn.TurnNumber}: lượt của {next.DisplayName} (đã rút 1 lá).";
        session.AppendLog(next.PlayerId, timedOut ? "TurnTimeout" : "EndTurn", summary, utcNow);
        _events.Publish(new TurnChangedEvent(Guid.NewGuid(), session.MatchId, session.Turn.TurnNumber, next.PlayerId, TurnPhase.Action, utcNow, summary));

        // Nếu rút trúng lá Thử Thách Hóa Học -> tự động mở ngẫu nhiên 1 trong 52 câu hỏi!
        TriggerChallengeIfDrawn(session, next, drawn, utcNow);
    }

    private void CheckLifePointVictory(MatchSession session, DateTime utcNow)
    {
        if (session.Status == MatchStatus.Finished) return;

        var p1Zero = session.Player1.LifePoints.IsDepleted;
        var p2Zero = session.Player2.LifePoints.IsDepleted;

        if (p1Zero && p2Zero)
            FinishMatch(session, null, MatchEndReason.LifePointsZero, utcNow, "Cả hai người chơi cùng về 0 LP — Kết quả HÒA!");
        else if (p1Zero)
            FinishMatch(session, session.Player2.PlayerId, MatchEndReason.LifePointsZero, utcNow, $"{session.Player1.DisplayName} về 0 LP. {session.Player2.DisplayName} chiến thắng!");
        else if (p2Zero)
            FinishMatch(session, session.Player1.PlayerId, MatchEndReason.LifePointsZero, utcNow, $"{session.Player2.DisplayName} về 0 LP. {session.Player1.DisplayName} chiến thắng!");
    }

    private void ResolveDeckOutWinner(MatchSession session, PlayerMatchState emptyDeckPlayer, DateTime utcNow)
    {
        // Đúng luật Excel: Nếu hết Main Deck, người còn LP cao hơn thắng; bằng LP thì hòa
        var p1Lp = session.Player1.LifePoints.CurrentLp;
        var p2Lp = session.Player2.LifePoints.CurrentLp;
        Guid? winner = p1Lp > p2Lp ? session.Player1.PlayerId : (p2Lp > p1Lp ? session.Player2.PlayerId : null);
        var winnerText = winner is null ? "HÒA (LP bằng nhau)" : $"{session.GetPlayer(winner.Value).DisplayName} thắng theo LP cao hơn";
        FinishMatch(session, winner, MatchEndReason.DeckOut, utcNow, $"{emptyDeckPlayer.DisplayName} hết Main Deck — {winnerText}.");
    }

    private void ResolveMatchTimeLimitWinner(MatchSession session, DateTime utcNow)
    {
        // Đúng luật Excel: Hết 30 phút → so LP → nếu bằng so tổng ATK sân → vẫn bằng thì hòa
        var p1Lp = session.Player1.LifePoints.CurrentLp;
        var p2Lp = session.Player2.LifePoints.CurrentLp;
        Guid? winner;
        string detail;

        if (p1Lp != p2Lp)
        {
            winner = p1Lp > p2Lp ? session.Player1.PlayerId : session.Player2.PlayerId;
            detail = $"Hết 30 phút: {session.GetPlayer(winner.Value).DisplayName} thắng theo LP ({p1Lp} vs {p2Lp}).";
        }
        else
        {
            var p1Atk = session.Player1.GetTotalFieldAtk(session.Player2, session.Rules);
            var p2Atk = session.Player2.GetTotalFieldAtk(session.Player1, session.Rules);
            if (p1Atk != p2Atk)
            {
                winner = p1Atk > p2Atk ? session.Player1.PlayerId : session.Player2.PlayerId;
                detail = $"Hết 30 phút (hòa LP {p1Lp}): {session.GetPlayer(winner.Value).DisplayName} thắng theo tổng ATK sân ({p1Atk} vs {p2Atk}).";
            }
            else
            {
                winner = null;
                detail = $"Hết 30 phút: hòa cả LP ({p1Lp}) và tổng ATK sân ({p1Atk}) — Kết quả HÒA!";
            }
        }

        FinishMatch(session, winner, MatchEndReason.MatchTimeLimit, utcNow, detail);
    }

    private void FinishMatch(MatchSession session, Guid? winnerId, MatchEndReason reason, DateTime utcNow, string summaryVi)
    {
        session.Status = MatchStatus.Finished;
        session.WinnerPlayerId = winnerId;
        session.EndReason = reason;
        session.EndedAtUtc = utcNow;
        session.Turn.TransitionTo(TurnPhase.Finished);
        session.Version++;
        session.AppendLog(Guid.Empty, "MatchEnd", summaryVi, utcNow);

        _events.Publish(new MatchEndedEvent(
            Guid.NewGuid(), session.MatchId, winnerId, reason,
            session.Player1.LifePoints.CurrentLp, session.Player2.LifePoints.CurrentLp,
            session.Turn.TurnNumber, utcNow, summaryVi));
    }

    private void PublishLpChangeIfNeeded(MatchSession session, PlayerMatchState player, int beforeLp, string reasonVi, DateTime utcNow)
    {
        var afterLp = player.LifePoints.CurrentLp;
        if (afterLp == beforeLp) return;
        var delta = afterLp - beforeLp;
        var sign = delta > 0 ? "+" : "";
        _events.Publish(new LifePointsChangedEvent(
            Guid.NewGuid(), session.MatchId, player.PlayerId, beforeLp, afterLp, delta, reasonVi, utcNow,
            $"{player.DisplayName}: {sign}{delta} LP ({beforeLp} → {afterLp})."));
    }
}
