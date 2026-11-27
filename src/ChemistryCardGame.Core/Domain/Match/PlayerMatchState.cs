using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Match;

public sealed record SacrificeItem(Guid CardInstanceId, string CardId, CardZone OriginalZone, int? OriginalSlotIndex);

public sealed record SacrificeRecord(Guid CompoundInstanceId, string CompoundCardId, IReadOnlyList<SacrificeItem> Items);

public sealed class ActiveChallengeState
{
    public Guid ChallengeInstanceId { get; }
    public Guid OwnerPlayerId { get; }
    public QuestionDataDto Question { get; }
    public IReadOnlyList<int> ShuffledOptionOrder { get; }
    public int CorrectShuffledIndex { get; }
    public DateTimeOffset ExpiresAtUtc { get; }
    public bool IsAnswered { get; private set; }
    public int? ChosenShuffledIndex { get; private set; }
    public bool? WasCorrect { get; private set; }

    public ActiveChallengeState(
        Guid challengeInstanceId,
        Guid ownerPlayerId,
        QuestionDataDto question,
        IReadOnlyList<int> shuffledOptionOrder,
        int correctShuffledIndex,
        DateTimeOffset expiresAtUtc)
    {
        ChallengeInstanceId = challengeInstanceId;
        OwnerPlayerId = ownerPlayerId;
        Question = question;
        ShuffledOptionOrder = shuffledOptionOrder;
        CorrectShuffledIndex = correctShuffledIndex;
        ExpiresAtUtc = expiresAtUtc;
    }

    public bool LockAnswer(int chosenShuffledIndex, DateTimeOffset nowUtc)
    {
        if (IsAnswered)
            throw new MatchRuleViolationException("Câu hỏi Thử Thách này đã được khóa đáp án trước đó.");
        if (chosenShuffledIndex < 0 || chosenShuffledIndex >= ShuffledOptionOrder.Count)
            throw new MatchRuleViolationException("Lựa chọn đáp án không hợp lệ.");

        IsAnswered = true;
        ChosenShuffledIndex = chosenShuffledIndex;
        WasCorrect = nowUtc <= ExpiresAtUtc && chosenShuffledIndex == CorrectShuffledIndex;
        return WasCorrect.Value;
    }

    public void ForceTimeout()
    {
        if (IsAnswered) return;
        IsAnswered = true;
        ChosenShuffledIndex = null;
        WasCorrect = false;
    }

    public void RestoreAnswerState(bool isAnswered, int? chosenShuffledIndex, bool? wasCorrect)
    {
        IsAnswered = isAnswered;
        ChosenShuffledIndex = chosenShuffledIndex;
        WasCorrect = wasCorrect;
    }
}

public sealed class PlayerMatchState
{
    private readonly List<CardInstance> _mainDeck = new();
    private readonly List<CardInstance> _hand = new();
    private readonly List<CardInstance> _graveyard = new();
    private readonly List<CardInstance> _extraDeck = new();
    private readonly List<SacrificeRecord> _sacrificeLogs = new();

    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public string RankTier { get; }
    public int Rating { get; }
    public bool IsAi { get; }
    public bool IsConnected { get; private set; } = true;
    public LifePointManager LifePoints { get; }
    public DuelBoard Board { get; }

    public IReadOnlyList<CardInstance> MainDeck => _mainDeck.AsReadOnly();
    public IReadOnlyList<CardInstance> Hand => _hand.AsReadOnly();
    public IReadOnlyList<CardInstance> Graveyard => _graveyard.AsReadOnly();
    public IReadOnlyList<CardInstance> ExtraDeck => _extraDeck.AsReadOnly();
    public IReadOnlyList<SacrificeRecord> SacrificeLogs => _sacrificeLogs.AsReadOnly();

    public int ElementsPlacedThisTurn { get; private set; }
    public int SpellsActivatedThisTurn { get; private set; }
    public int ChallengesUsedThisTurn { get; private set; }
    public int ChallengesUsedInMatch { get; private set; }
    public bool HeatingUnlockedThisTurn { get; private set; }

    public PlayerMatchState(
        Guid playerId,
        string displayName,
        string avatarKey,
        string rankTier,
        int rating,
        bool isAi,
        RuleConfig rules,
        IEnumerable<CardInstance> mainDeck,
        IEnumerable<CardInstance> extraDeck)
    {
        PlayerId = playerId;
        DisplayName = displayName;
        AvatarKey = avatarKey;
        RankTier = rankTier;
        Rating = rating;
        IsAi = isAi;
        LifePoints = new LifePointManager(rules.StartingLp, rules.MaxLp);
        Board = new DuelBoard(rules.MaxElementZones, rules.MaxSpellTrapZones);
        _mainDeck.AddRange(mainDeck);
        _extraDeck.AddRange(extraDeck);
    }

    public CardInstance? DrawTopCard()
    {
        if (_mainDeck.Count == 0)
            return null;
        var card = _mainDeck[0];
        _mainDeck.RemoveAt(0);
        card.MoveTo(CardZone.Hand, CardPosition.FaceUp, isRevealed: true);
        _hand.Add(card);
        return card;
    }

    public CardInstance? FindInHand(Guid instanceId) => _hand.FirstOrDefault(c => c.InstanceId == instanceId);
    public CardInstance? FindOnBoard(Guid instanceId) => Board.GetActiveMonsters().FirstOrDefault(c => c.InstanceId == instanceId);
    public CardInstance? FindInSpellTrap(Guid instanceId) => Board.GetActiveSpellsOrTraps().FirstOrDefault(c => c.InstanceId == instanceId);
    public CardInstance? FindAvailableExtraDeckCopy(string cardId) => _extraDeck.FirstOrDefault(c => c.Definition.CardId == cardId);

    public void RemoveFromHand(CardInstance card)
    {
        if (!_hand.Remove(card))
            throw new MatchRuleViolationException("Lá bài không nằm trên tay người chơi.");
    }

    public void ReturnToHand(CardInstance card)
    {
        card.MoveTo(CardZone.Hand, CardPosition.FaceUp, isRevealed: true);
        _hand.Add(card);
    }

    public void SendToGraveyard(CardInstance card)
    {
        card.MoveTo(CardZone.Graveyard, CardPosition.FaceUp, isRevealed: true);
        _graveyard.Add(card);
    }

    public void ReturnToExtraDeck(CardInstance compound)
    {
        compound.MoveTo(CardZone.ExtraDeck, CardPosition.FaceUp, isRevealed: true);
        _extraDeck.Add(compound);
    }

    public void RemoveFromExtraDeck(CardInstance compound)
    {
        if (!_extraDeck.Remove(compound))
            throw new MatchRuleViolationException("Hợp chất không có sẵn trong Extra Deck.");
    }

    public void RecordElementPlaced() => ElementsPlacedThisTurn++;
    public void RecordSpellOrTrapUsed() => SpellsActivatedThisTurn++;
    public void UnlockHeatingThisTurn() => HeatingUnlockedThisTurn = true;
    public void SetConnected(bool connected) => IsConnected = connected;

    public void RecordChallengeUsed(RuleConfig rules)
    {
        if (ChallengesUsedThisTurn >= rules.MaxChallengesPerTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được kích hoạt tối đa 1 lá Thử Thách.");
        if (ChallengesUsedInMatch >= rules.MaxChallengesPerMatch)
            throw new MatchRuleViolationException("Mỗi trận chỉ được dùng tối đa 3 lá Thử Thách.");
        ChallengesUsedThisTurn++;
        ChallengesUsedInMatch++;
    }

    public void AddSacrificeRecord(SacrificeRecord record) => _sacrificeLogs.Add(record);

    public SacrificeRecord? PopSacrificeRecord(Guid compoundInstanceId)
    {
        var idx = _sacrificeLogs.FindLastIndex(r => r.CompoundInstanceId == compoundInstanceId);
        if (idx < 0) return null;
        var rec = _sacrificeLogs[idx];
        _sacrificeLogs.RemoveAt(idx);
        return rec;
    }

    public bool TryTakeFromGraveyard(Guid instanceId, out CardInstance? card)
    {
        card = _graveyard.FirstOrDefault(c => c.InstanceId == instanceId);
        if (card is null) return false;
        _graveyard.Remove(card);
        return true;
    }

    public void ResetForNewTurn(bool isMyNewTurn)
    {
        if (isMyNewTurn)
        {
            ElementsPlacedThisTurn = 0;
            SpellsActivatedThisTurn = 0;
            ChallengesUsedThisTurn = 0;
            HeatingUnlockedThisTurn = false;
        }

        foreach (var monster in Board.GetActiveMonsters())
            monster.ResetForNewTurn(isMyNewTurn);
    }

    public void TickBoardEffectsAtTurnEnd()
    {
        foreach (var monster in Board.GetActiveMonsters())
            monster.TickEffectsAtTurnEnd();
    }

    public void RestoreZonesAndCounters(
        int lp,
        IEnumerable<CardInstance> mainDeck,
        IEnumerable<CardInstance> hand,
        IReadOnlyList<CardInstance?> monsterSlots,
        IReadOnlyList<CardInstance?> spellTrapSlots,
        IEnumerable<CardInstance> graveyard,
        IEnumerable<CardInstance> extraDeck,
        int elementsPlacedThisTurn,
        int spellsActivatedThisTurn,
        int challengesUsedThisTurn,
        int challengesUsedInMatch,
        bool heatingUnlockedThisTurn,
        IEnumerable<SacrificeRecord> sacrificeLogs)
    {
        LifePoints.Restore(lp);
        _mainDeck.Clear(); _mainDeck.AddRange(mainDeck);
        _hand.Clear(); _hand.AddRange(hand);
        _graveyard.Clear(); _graveyard.AddRange(graveyard);
        _extraDeck.Clear(); _extraDeck.AddRange(extraDeck);
        _sacrificeLogs.Clear(); _sacrificeLogs.AddRange(sacrificeLogs);

        if (monsterSlots.Count != Board.MonsterSlots.Count)
            throw new SaveCorruptedException($"Số ô Nguyên tố/Hợp chất không khớp ({monsterSlots.Count} != {Board.MonsterSlots.Count}).");
        if (spellTrapSlots.Count != Board.SpellTrapSlots.Count)
            throw new SaveCorruptedException($"Số ô Phép/Bẫy không khớp ({spellTrapSlots.Count} != {Board.SpellTrapSlots.Count}).");

        for (int i = 0; i < monsterSlots.Count; i++)
            Board.MonsterSlots[i].Restore(monsterSlots[i]);
        for (int i = 0; i < spellTrapSlots.Count; i++)
            Board.SpellTrapSlots[i].Restore(spellTrapSlots[i]);

        ElementsPlacedThisTurn = elementsPlacedThisTurn;
        SpellsActivatedThisTurn = spellsActivatedThisTurn;
        ChallengesUsedThisTurn = challengesUsedThisTurn;
        ChallengesUsedInMatch = challengesUsedInMatch;
        HeatingUnlockedThisTurn = heatingUnlockedThisTurn;
    }
}
