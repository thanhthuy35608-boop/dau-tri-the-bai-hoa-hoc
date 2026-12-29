using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class PlayerMatchState
{
    private long _handAddSequence = 0;

    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public string RankTier { get; }
    public int Rating { get; }
    public bool IsAi { get; }
    public bool IsConnected { get; set; } = true;
    public DateTime? DisconnectedAtUtc { get; set; }

    private readonly List<CardInstance> _mainDeck;
    private readonly List<CardInstance> _extraDeck;
    private readonly List<CardInstance> _hand = new();
    private readonly List<CardInstance> _graveyard = new();

    public LifePointManager LifePoints { get; }
    public DuelBoard Board { get; }
    public IReadOnlyList<CardInstance> MainDeck => _mainDeck;
    public IReadOnlyList<CardInstance> ExtraDeck => _extraDeck;
    public IReadOnlyList<CardInstance> Hand => _hand;
    public IReadOnlyList<CardInstance> Graveyard => _graveyard;
    public CardInstance? DedicatedChallengeCard { get; private set; }

    public void AttachDedicatedChallengeCard(CardInstance challengeCard)
    {
        DedicatedChallengeCard = challengeCard ?? throw new ArgumentNullException(nameof(challengeCard));
        DedicatedChallengeCard.Zone = CardZone.Hand;
        DedicatedChallengeCard.IsFaceDown = false;
    }

    // Bộ đếm theo lượt & theo trận (Server Authoritative)
    public bool ElementPlayedThisTurn { get; set; }
    public bool SpellOrTrapPlayedThisTurn { get; set; }
    public int ChallengesUsedThisTurn { get; set; }
    public int ChallengesUsedThisMatch { get; set; }
    public int AttacksUsedThisTurn { get; set; }
    public bool HeatingActiveThisTurn { get; set; }
    public bool NeutralizeProtectionThisTurn { get; set; }
    public bool OxygenBoostDisabledThisTurn { get; set; }
    public bool AluminumAcidReductionUsedThisTurn { get; set; }
    public bool ZincAcidReflectUsedThisTurn { get; set; }
    public bool CopperAcidDefUsedThisTurn { get; set; }
    public bool AtomicConservationUsedThisMatch { get; set; }
    public bool NaohNeutralizeUsedThisTurn { get; set; }

    public PlayerMatchState(
        Guid playerId,
        string displayName,
        string avatarKey,
        string rankTier,
        int rating,
        bool isAi,
        GameRulesConfig rules,
        List<CardInstance> mainDeck,
        List<CardInstance> extraDeck)
    {
        PlayerId = playerId;
        DisplayName = displayName;
        AvatarKey = avatarKey;
        RankTier = rankTier;
        Rating = rating;
        IsAi = isAi;

        LifePoints = new LifePointManager(rules.StartingLp, rules.MaxLp, rules.MinLp);
        Board = new DuelBoard(rules.MaxElementFieldSlots, rules.MaxSpellTrapSlots);
        _mainDeck = new List<CardInstance>(mainDeck ?? throw new ArgumentNullException(nameof(mainDeck)));
        _extraDeck = new List<CardInstance>(extraDeck ?? throw new ArgumentNullException(nameof(extraDeck)));
    }

    public void AddCardToHand(CardInstance card)
    {
        card.Zone = CardZone.Hand;
        card.IsFaceDown = false;
        card.AddedToHandOrder = ++_handAddSequence;
        if (!_hand.Contains(card))
            _hand.Add(card);
    }

    public bool RemoveFromHand(CardInstance card) => _hand.Remove(card);

    public void AddToGraveyard(CardInstance card)
    {
        card.Zone = CardZone.Graveyard;
        if (!_graveyard.Contains(card))
            _graveyard.Add(card);
    }

    public bool RemoveFromGraveyard(CardInstance card) => _graveyard.Remove(card);

    public void ReturnCompoundToExtraDeck(CardInstance compound)
    {
        compound.ClearRuntimeBoardState();
        compound.Zone = CardZone.ExtraDeck;
        _extraDeck.RemoveAll(c => c.Definition.CardCode.Equals(compound.Definition.CardCode, StringComparison.OrdinalIgnoreCase));
        _extraDeck.Add(compound);
    }

    public void ClearMainDeck() => _mainDeck.Clear();

    public void MoveFirstNonChallengeToTopOfMainDeck()
    {
        if (_mainDeck.Count <= 1 || !_mainDeck[0].Definition.OpensChallengeModal())
            return;
        var idx = _mainDeck.FindIndex(c => !c.Definition.OpensChallengeModal());
        if (idx > 0)
            (_mainDeck[0], _mainDeck[idx]) = (_mainDeck[idx], _mainDeck[0]);
    }

    public CardInstance? GetOldestHandCard() =>
        _hand.OrderBy(c => c.AddedToHandOrder).FirstOrDefault();

    public CardInstance? DrawTopCard()
    {
        if (_mainDeck.Count == 0)
            return null;

        var top = _mainDeck[0];
        _mainDeck.RemoveAt(0);
        AddCardToHand(top);
        return top;
    }

    public CardInstance? DrawTopNonChallengeCard()
    {
        var idx = _mainDeck.FindIndex(c => !c.Definition.OpensChallengeModal());
        if (idx < 0)
            return DrawTopCard();

        var card = _mainDeck[idx];
        _mainDeck.RemoveAt(idx);
        AddCardToHand(card);
        return card;
    }

    public CardInstance? FindInHand(Guid instanceId) => _hand.FirstOrDefault(c => c.InstanceId == instanceId);

    public CardInstance? FindOwnedCardAnyZone(Guid instanceId) =>
        (DedicatedChallengeCard?.InstanceId == instanceId ? DedicatedChallengeCard : null)
        ?? _hand.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? Board.FindMonster(instanceId)
        ?? Board.FindSpellTrap(instanceId)
        ?? _graveyard.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? _extraDeck.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? _mainDeck.FirstOrDefault(c => c.InstanceId == instanceId);

    public void SendToGraveyard(CardInstance card)
    {
        if (DedicatedChallengeCard is not null && card.InstanceId == DedicatedChallengeCard.InstanceId)
        {
            card.Zone = CardZone.Hand;
            return;
        }

        _hand.Remove(card);
        Board.RemoveMonster(card.InstanceId);
        Board.RemoveSpellTrap(card.InstanceId);
        _extraDeck.Remove(card);
        _mainDeck.Remove(card);

        card.ClearRuntimeBoardState();
        card.Zone = CardZone.Graveyard;
        if (!_graveyard.Contains(card))
            _graveyard.Add(card);
    }

    public void StartNewTurnReset()
    {
        ElementPlayedThisTurn = false;
        SpellOrTrapPlayedThisTurn = false;
        ChallengesUsedThisTurn = 0;
        AttacksUsedThisTurn = 0;
        HeatingActiveThisTurn = false;
        NeutralizeProtectionThisTurn = false;
        OxygenBoostDisabledThisTurn = false;
        NaohNeutralizeUsedThisTurn = false;

        foreach (var monster in Board.GetOccupiedMonsters())
        {
            monster.ResetTurnActionFlags();
        }
    }

    public void ResetOpponentTurnDefenses()
    {
        AluminumAcidReductionUsedThisTurn = false;
        ZincAcidReflectUsedThisTurn = false;
        CopperAcidDefUsedThisTurn = false;
    }

    public void TickEndOfTurn(bool wasActivePlayer)
    {
        foreach (var monster in Board.GetOccupiedMonsters())
        {
            monster.TickEndOfTurnEffects();
            if (wasActivePlayer && monster.CannotAttackNextTurn)
            {
                monster.CannotAttackNextTurn = false;
            }
        }
    }

    public int GetContextualDefBonus(CardInstance card, PlayerMatchState opponent, GameRulesConfig rules)
    {
        var bonus = 0;
        var srcId = card.Definition.SourceCardId;

        // Sắt (Fe, STT 9):
        if (srcId == 9)
        {
            // Có O₂ (O, STT 2) và Nước (H₂O, STT 26) cùng trên sân -> +200 DEF
            var hasO = Board.HasMonsterWithSourceId(2) || opponent.Board.HasMonsterWithSourceId(2);
            var hasH2O = Board.HasMonsterWithSourceId(26) || opponent.Board.HasMonsterWithSourceId(26);
            if (hasO && hasH2O)
                bonus += rules.IronRustDefBonus;

            // Có Mangan (Mn, STT 99) trên sân của bạn -> +100 DEF cho Sắt
            if (Board.HasMonsterWithSourceId(99))
                bonus += 100;
        }

        // Canxi cacbonat (CaCO₃, STT 33) hoặc Crom (Cr, STT 16): +200 DEF khi ở thế Thủ (không cộng dồn bản sao)
        if ((srcId == 33 || srcId == 16) && card.Position == BattlePosition.Defense)
        {
            bonus += rules.CompoundDefBonus;
        }

        // Chì(II) clorua (PbCl₂, STT 134): +200 DEF khi ở thế Thủ trừ lượt đối thủ bật Đun nóng
        if (srcId == 134 && card.Position == BattlePosition.Defense && !opponent.HeatingActiveThisTurn)
        {
            bonus += 200;
        }

        return bonus;
    }

    public int GetTotalFieldAtk(PlayerMatchState opponent, GameRulesConfig rules) =>
        Board.GetOccupiedMonsters().Sum(c => c.GetEffectiveAtk());

    public PlayerMatchViewDto ToViewDto(bool isViewer, PlayerMatchState opponent, GameRulesConfig rules)
    {
        var visibleHand = isViewer
            ? Hand.Select(c => c.ToViewDto(hideSecret: false)).ToList()
            : Hand.Select(c => c.ToViewDto(hideSecret: true)).ToList();

        var monsterSlotDtos = Board.MonsterSlots
            .Select(s =>
            {
                if (s.Occupant is null)
                    return new FieldSlotViewDto(s.SlotIndex, null);
                var hideDefense = !isViewer && s.Occupant.IsFaceDown;
                return new FieldSlotViewDto(
                    s.SlotIndex,
                    s.Occupant.ToViewDto(
                        hideSecret: hideDefense,
                        contextualAtkBonus: 0,
                        contextualDefBonus: hideDefense ? 0 : GetContextualDefBonus(s.Occupant, opponent, rules)));
            })
            .ToList();

        var spellTrapSlotDtos = Board.SpellTrapSlots
            .Select(s => new FieldSlotViewDto(
                s.SlotIndex,
                s.Occupant is null ? null : s.Occupant.ToViewDto(hideSecret: !isViewer && s.Occupant.IsFaceDown)))
            .ToList();

        // Extra Deck không hiển thị trực tiếp trên sân đấu (Mục 2.2) — chỉ truyền đếm hoặc rỗng nếu không cần
        var extraDtos = Array.Empty<CardInstanceViewDto>();

        var remainingChallenges = Math.Max(0, rules.MaxChallengesPerMatch - ChallengesUsedThisMatch);
        var dedicatedChallengeDto = DedicatedChallengeCard?.ToViewDto(hideSecret: false);

        return new PlayerMatchViewDto(
            PlayerId,
            DisplayName,
            AvatarKey,
            RankTier,
            Rating,
            IsAi,
            IsConnected,
            LifePoints.CurrentLp,
            LifePoints.MaxLp,
            MainDeck.Count,
            ExtraDeck.Count,
            Hand.Count,
            ChallengesUsedThisMatch,
            ChallengesUsedThisTurn,
            rules.MaxChallengesPerMatch,
            remainingChallenges,
            AttacksUsedThisTurn,
            ElementPlayedThisTurn,
            SpellOrTrapPlayedThisTurn,
            HeatingActiveThisTurn,
            NeutralizeProtectionThisTurn,
            visibleHand,
            dedicatedChallengeDto,
            monsterSlotDtos,
            spellTrapSlotDtos,
            Graveyard.Select(c => c.ToViewDto()).ToList(),
            extraDtos);
    }
}
