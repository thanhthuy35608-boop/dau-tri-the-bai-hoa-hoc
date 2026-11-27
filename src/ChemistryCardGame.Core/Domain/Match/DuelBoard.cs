using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Match;

/// <summary>
/// Protects invariant 0 <= CurrentLp <= MaxLp (4000 start, 5000 max per V2.2).
/// </summary>
public sealed class LifePointManager
{
    public int CurrentLp { get; private set; }
    public int MaxLp { get; }

    public LifePointManager(int startingLp, int maxLp)
    {
        if (maxLp <= 0 || startingLp < 0 || startingLp > maxLp)
            throw new ArgumentException("Invalid LP bounds.");
        CurrentLp = startingLp;
        MaxLp = maxLp;
    }

    public bool IsDepleted => CurrentLp <= 0;

    public (int OldLp, int NewLp) ApplyDamage(int amount)
    {
        if (amount < 0)
            throw new MatchRuleViolationException("Sát thương LP không thể âm.");
        int oldLp = CurrentLp;
        CurrentLp = Math.Max(0, CurrentLp - amount);
        return (oldLp, CurrentLp);
    }

    public (int OldLp, int NewLp) Heal(int amount)
    {
        if (amount < 0)
            throw new MatchRuleViolationException("Lượng hồi LP không thể âm.");
        int oldLp = CurrentLp;
        CurrentLp = Math.Min(MaxLp, CurrentLp + amount);
        return (oldLp, CurrentLp);
    }

    public void Restore(int lp)
    {
        if (lp < 0 || lp > MaxLp)
            throw new SaveCorruptedException($"LP không hợp lệ trong dữ liệu lưu: {lp}");
        CurrentLp = lp;
    }
}

public sealed class FieldSlot
{
    public int SlotIndex { get; }
    public CardInstance? Occupant { get; private set; }
    public bool IsEmpty => Occupant is null;

    public FieldSlot(int slotIndex)
    {
        SlotIndex = slotIndex;
    }

    public void Place(CardInstance card)
    {
        if (Occupant is not null)
            throw new MatchRuleViolationException($"Ô sân #{SlotIndex + 1} đã có lá bài.");
        Occupant = card;
    }

    public CardInstance Remove()
    {
        if (Occupant is null)
            throw new MatchRuleViolationException($"Ô sân #{SlotIndex + 1} đang trống.");
        var removed = Occupant;
        Occupant = null;
        return removed;
    }

    public void Restore(CardInstance? card) => Occupant = card;
}

/// <summary>
/// Composition root for one player's field: 5 Element/Compound slots and 2 Spell/Trap slots.
/// </summary>
public sealed class DuelBoard
{
    private readonly List<FieldSlot> _monsterSlots;
    private readonly List<FieldSlot> _spellTrapSlots;

    public IReadOnlyList<FieldSlot> MonsterSlots => _monsterSlots.AsReadOnly();
    public IReadOnlyList<FieldSlot> SpellTrapSlots => _spellTrapSlots.AsReadOnly();

    public DuelBoard(int maxMonsterSlots = 5, int maxSpellTrapSlots = 2)
    {
        if (maxMonsterSlots <= 0 || maxSpellTrapSlots <= 0)
            throw new ArgumentException("Board slot counts must be positive.");

        _monsterSlots = Enumerable.Range(0, maxMonsterSlots).Select(i => new FieldSlot(i)).ToList();
        _spellTrapSlots = Enumerable.Range(0, maxSpellTrapSlots).Select(i => new FieldSlot(i)).ToList();
    }

    public int PlaceMonster(CardInstance card, int? preferredSlot = null)
    {
        int idx = preferredSlot ?? FindFirstEmptyMonsterSlot();
        if (idx < 0 || idx >= _monsterSlots.Count)
            throw new MatchRuleViolationException("Không còn vị trí trống cho Nguyên tố/Hợp chất (tối đa 5 ô).");
        if (!_monsterSlots[idx].IsEmpty)
            throw new MatchRuleViolationException($"Vị trí Nguyên tố/Hợp chất #{idx + 1} đã có lá bài.");

        _monsterSlots[idx].Place(card);
        return idx;
    }

    public int PlaceSpellTrap(CardInstance card, int? preferredSlot = null)
    {
        int idx = preferredSlot ?? FindFirstEmptySpellTrapSlot();
        if (idx < 0 || idx >= _spellTrapSlots.Count)
            throw new MatchRuleViolationException("Không còn vị trí trống cho Bài Phép/Bẫy (tối đa 2 ô).");
        if (!_spellTrapSlots[idx].IsEmpty)
            throw new MatchRuleViolationException($"Vị trí Phép/Bẫy #{idx + 1} đã có lá bài.");

        _spellTrapSlots[idx].Place(card);
        return idx;
    }

    public int FindFirstEmptyMonsterSlot() => _monsterSlots.FindIndex(s => s.IsEmpty);
    public int FindFirstEmptySpellTrapSlot() => _spellTrapSlots.FindIndex(s => s.IsEmpty);
    public bool HasFreeMonsterSlot() => FindFirstEmptyMonsterSlot() >= 0;
    public bool HasFreeSpellTrapSlot() => FindFirstEmptySpellTrapSlot() >= 0;

    public IReadOnlyList<CardInstance> GetActiveMonsters()
        => _monsterSlots.Where(s => s.Occupant is not null).Select(s => s.Occupant!).ToList().AsReadOnly();

    public IReadOnlyList<CardInstance> GetActiveSpellsOrTraps()
        => _spellTrapSlots.Where(s => s.Occupant is not null).Select(s => s.Occupant!).ToList().AsReadOnly();

    public int? FindMonsterSlotIndex(Guid instanceId)
    {
        var idx = _monsterSlots.FindIndex(s => s.Occupant?.InstanceId == instanceId);
        return idx >= 0 ? idx : null;
    }

    public int? FindSpellTrapSlotIndex(Guid instanceId)
    {
        var idx = _spellTrapSlots.FindIndex(s => s.Occupant?.InstanceId == instanceId);
        return idx >= 0 ? idx : null;
    }

    public CardInstance? RemoveMonster(Guid instanceId)
    {
        var idx = FindMonsterSlotIndex(instanceId);
        return idx is not null ? _monsterSlots[idx.Value].Remove() : null;
    }

    public CardInstance? RemoveSpellTrap(Guid instanceId)
    {
        var idx = FindSpellTrapSlotIndex(instanceId);
        return idx is not null ? _spellTrapSlots[idx.Value].Remove() : null;
    }
}
