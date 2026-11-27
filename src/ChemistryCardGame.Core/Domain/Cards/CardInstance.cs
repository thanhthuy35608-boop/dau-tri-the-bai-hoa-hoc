using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Cards;

public sealed class CardModifier
{
    public string SourceCardId { get; }
    public string Label { get; }
    public int AtkDelta { get; }
    public int DefDelta { get; }
    public int RemainingTurns { get; private set; }
    public bool Stackable { get; }

    public CardModifier(string sourceCardId, string label, int atkDelta, int defDelta, int remainingTurns, bool stackable = false)
    {
        SourceCardId = sourceCardId;
        Label = label;
        AtkDelta = atkDelta;
        DefDelta = defDelta;
        RemainingTurns = Math.Max(0, remainingTurns);
        Stackable = stackable;
    }

    public void DecrementTurn()
    {
        if (RemainingTurns > 0)
            RemainingTurns--;
    }

    public bool IsExpired => RemainingTurns <= 0;
}

/// <summary>
/// Runtime instance of a card inside a match with unique InstanceId and mutable combat/zone state.
/// </summary>
public sealed class CardInstance
{
    private readonly List<CardModifier> _modifiers = new();

    public Guid InstanceId { get; }
    public CardDefinition Definition { get; }
    public Guid OwnerId { get; }
    public CardZone Zone { get; private set; }
    public CardPosition Position { get; private set; }
    public bool IsRevealed { get; private set; }
    public bool HasAttackedThisTurn { get; private set; }
    public bool HasChangedPositionThisTurn { get; private set; }
    public bool HasActivatedEffectThisTurn { get; private set; }
    public int CannotAttackTurnsRemaining { get; private set; }
    public int HeatingProtectionTurnsRemaining { get; private set; }
    public int AcidProtectionTurnsRemaining { get; private set; }
    public IReadOnlyList<CardModifier> Modifiers => _modifiers.AsReadOnly();

    public CardInstance(Guid instanceId, CardDefinition definition, Guid ownerId, CardZone initialZone)
    {
        InstanceId = instanceId;
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        OwnerId = ownerId;
        Zone = initialZone;
        Position = definition.RequiresBattlePosition() ? CardPosition.Attack : CardPosition.FaceUp;
        IsRevealed = initialZone != CardZone.MainDeck;
    }

    public void MoveTo(CardZone zone, CardPosition position, bool isRevealed = true)
    {
        Zone = zone;
        Position = position;
        IsRevealed = isRevealed;

        if (zone != CardZone.MonsterField)
        {
            _modifiers.Clear();
            HasAttackedThisTurn = false;
            HasChangedPositionThisTurn = false;
            HasActivatedEffectThisTurn = false;
            CannotAttackTurnsRemaining = 0;
            HeatingProtectionTurnsRemaining = 0;
            AcidProtectionTurnsRemaining = 0;
        }
    }

    public void ChangeBattlePosition(CardPosition newPosition)
    {
        if (Zone != CardZone.MonsterField)
            throw new MatchRuleViolationException("Chỉ được đổi thế lá bài đang nằm trên sân.");
        if (HasAttackedThisTurn)
            throw new MatchRuleViolationException("Đã khóa đổi thế sau khi lá bài tấn công trong lượt này.");
        if (HasChangedPositionThisTurn)
            throw new MatchRuleViolationException("Mỗi lá chỉ được đổi thế Công/Thủ tối đa 1 lần trong lượt.");
        if (newPosition != CardPosition.Attack && newPosition != CardPosition.Defense)
            throw new MatchRuleViolationException("Thế hợp lệ trên sân chỉ là Công hoặc Thủ.");
        if (Position == newPosition)
            throw new MatchRuleViolationException("Lá bài đã ở trạng thái này.");

        Position = newPosition;
        HasChangedPositionThisTurn = true;
    }

    public void MarkAttacked()
    {
        HasAttackedThisTurn = true;
    }

    public void MarkEffectActivated()
    {
        if (HasActivatedEffectThisTurn)
            throw new MatchRuleViolationException($"{Definition.Name} chỉ được kích hoạt hiệu ứng tối đa 1 lần trong lượt này.");
        HasActivatedEffectThisTurn = true;
    }

    public void Reveal()
    {
        IsRevealed = true;
        if (Zone == CardZone.SpellTrapField && Position == CardPosition.FaceDown)
            Position = CardPosition.FaceUp;
    }

    public void ApplyCannotAttackForTurns(int turns)
    {
        CannotAttackTurnsRemaining = Math.Max(CannotAttackTurnsRemaining, turns);
    }

    public void ApplyHeatingProtection(int turns)
    {
        HeatingProtectionTurnsRemaining = Math.Max(HeatingProtectionTurnsRemaining, turns);
    }

    public void ApplyAcidProtection(int turns)
    {
        AcidProtectionTurnsRemaining = Math.Max(AcidProtectionTurnsRemaining, turns);
    }

    public void AddModifier(CardModifier modifier)
    {
        if (!modifier.Stackable && _modifiers.Any(m => m.SourceCardId == modifier.SourceCardId))
            return;
        _modifiers.Add(modifier);
    }

    public void RemoveModifiersBySource(string sourceCardId)
    {
        _modifiers.RemoveAll(m => m.SourceCardId == sourceCardId);
    }

    public void ResetForNewTurn(bool isOwnersNewTurn)
    {
        HasAttackedThisTurn = false;
        HasChangedPositionThisTurn = false;
        HasActivatedEffectThisTurn = false;
        if (isOwnersNewTurn && CannotAttackTurnsRemaining > 0)
            CannotAttackTurnsRemaining--;
    }

    public void TickEffectsAtTurnEnd()
    {
        foreach (var mod in _modifiers)
            mod.DecrementTurn();
        _modifiers.RemoveAll(m => m.IsExpired);

        if (HeatingProtectionTurnsRemaining > 0)
            HeatingProtectionTurnsRemaining--;
        if (AcidProtectionTurnsRemaining > 0)
            AcidProtectionTurnsRemaining--;
    }

    public int GetEffectiveAtk(int contextualBonus = 0)
    {
        var sum = Definition.BaseAtk + _modifiers.Sum(m => m.AtkDelta) + contextualBonus;
        return Math.Max(0, sum);
    }

    public int GetEffectiveDef(int contextualBonus = 0)
    {
        var sum = Definition.BaseDef + _modifiers.Sum(m => m.DefDelta) + contextualBonus;
        return Math.Max(0, sum);
    }

    public void RestoreSnapshotFlags(
        CardPosition position,
        bool isRevealed,
        bool hasAttackedThisTurn,
        bool hasChangedPositionThisTurn,
        int cannotAttackTurnsRemaining,
        int heatingProtectionTurnsRemaining,
        int acidProtectionTurnsRemaining,
        IEnumerable<CardModifier> modifiers)
    {
        Position = position;
        IsRevealed = isRevealed;
        HasAttackedThisTurn = hasAttackedThisTurn;
        HasChangedPositionThisTurn = hasChangedPositionThisTurn;
        CannotAttackTurnsRemaining = cannotAttackTurnsRemaining;
        HeatingProtectionTurnsRemaining = heatingProtectionTurnsRemaining;
        AcidProtectionTurnsRemaining = acidProtectionTurnsRemaining;
        _modifiers.Clear();
        _modifiers.AddRange(modifiers);
    }
}
