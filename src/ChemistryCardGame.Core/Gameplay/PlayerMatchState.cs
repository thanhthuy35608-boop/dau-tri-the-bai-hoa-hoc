using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class PlayerMatchState
{
    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public string RankTier { get; }
    public int Rating { get; }
    public bool IsAi { get; }
    public bool IsConnected { get; set; } = true;
    public DateTime? DisconnectedAtUtc { get; set; }

    public LifePointManager LifePoints { get; }
    public DuelBoard Board { get; }
    public List<CardInstance> MainDeck { get; }
    public List<CardInstance> ExtraDeck { get; }
    public List<CardInstance> Hand { get; }
    public List<CardInstance> Graveyard { get; }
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
        MainDeck = mainDeck;
        ExtraDeck = extraDeck;
        Hand = new List<CardInstance>();
        Graveyard = new List<CardInstance>();
    }

    public CardInstance? DrawTopCard()
    {
        if (MainDeck.Count == 0)
            return null;

        var top = MainDeck[0];
        MainDeck.RemoveAt(0);
        top.Zone = CardZone.Hand;
        top.IsFaceDown = false;
        Hand.Add(top);
        return top;
    }

    public CardInstance? DrawTopNonChallengeCard()
    {
        var idx = MainDeck.FindIndex(c => c.Definition is not ChallengeCard);
        if (idx < 0)
            return DrawTopCard();

        var card = MainDeck[idx];
        MainDeck.RemoveAt(idx);
        card.Zone = CardZone.Hand;
        card.IsFaceDown = false;
        Hand.Add(card);
        return card;
    }

    public CardInstance? FindInHand(Guid instanceId) => Hand.FirstOrDefault(c => c.InstanceId == instanceId);

    public CardInstance? FindOwnedCardAnyZone(Guid instanceId) =>
        (DedicatedChallengeCard?.InstanceId == instanceId ? DedicatedChallengeCard : null)
        ?? Hand.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? Board.FindMonster(instanceId)
        ?? Board.FindSpellTrap(instanceId)
        ?? Graveyard.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? ExtraDeck.FirstOrDefault(c => c.InstanceId == instanceId)
        ?? MainDeck.FirstOrDefault(c => c.InstanceId == instanceId);

    public void SendToGraveyard(CardInstance card)
    {
        // Lá Thử Thách Hóa Học cố định dùng 5 lần/trận KHÔNG đưa vào Mộ sau khi trả lời
        if (DedicatedChallengeCard is not null && card.InstanceId == DedicatedChallengeCard.InstanceId)
        {
            card.Zone = CardZone.Hand;
            return;
        }

        Hand.Remove(card);
        Board.RemoveMonster(card.InstanceId);
        Board.RemoveSpellTrap(card.InstanceId);
        ExtraDeck.Remove(card);
        MainDeck.Remove(card);

        card.ClearRuntimeBoardState();
        card.Zone = CardZone.Graveyard;
        if (!Graveyard.Contains(card))
            Graveyard.Add(card);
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
                // Khóa tấn công 1 lượt của chủ sở hữu vừa trôi qua
                monster.CannotAttackNextTurn = false;
            }
        }
    }

    public int GetContextualDefBonus(CardInstance card, PlayerMatchState opponent, GameRulesConfig rules)
    {
        var bonus = 0;

        // Sắt (Fe, STT 9): Nếu có O₂ (O, STT 2) và Nước (H₂O, STT 26) cùng trên sân (bất kỳ bên nào), nhận +200 DEF
        if (card.Definition.SourceCardId == 9)
        {
            var hasO = Board.HasMonsterWithSourceId(2) || opponent.Board.HasMonsterWithSourceId(2);
            var hasH2O = Board.HasMonsterWithSourceId(26) || opponent.Board.HasMonsterWithSourceId(26);
            if (hasO && hasH2O)
                bonus += rules.IronRustDefBonus;
        }

        // Canxi cacbonat (CaCO₃, STT 33) hoặc Crom (Cr, STT 16): +200 DEF khi ở thế Thủ (không cộng dồn bản sao)
        if ((card.Definition.SourceCardId == 33 || card.Definition.SourceCardId == 16) && card.Position == BattlePosition.Defense)
        {
            bonus += rules.CompoundDefBonus;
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

        var extraDtos = isViewer
            ? ExtraDeck.Select(c => c.ToViewDto()).ToList()
            : new List<CardInstanceViewDto>();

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
