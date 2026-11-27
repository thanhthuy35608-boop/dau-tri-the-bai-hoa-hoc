using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Cards;

namespace ChemistryCardGame.Core.Patterns;

/// <summary>
/// Strategy Pattern (TV2): Computes legal AI actions strictly from public/self MatchViewDto.
/// AI never peeks at opponent's hand, MainDeck order, face-down Spell/Trap, or challenge answers.
/// </summary>
public interface IAiStrategy
{
    string DifficultyKey { get; }
    ActionRequestDto? ChooseNextAction(MatchViewDto view, DeckCatalog catalog, IRandomProvider random);
}

public interface IAiStrategyFactory
{
    IAiStrategy Resolve(MatchMode mode);
    void Register(string difficultyKey, IAiStrategy strategy);
}

public sealed class AiStrategyFactory : IAiStrategyFactory
{
    private readonly Dictionary<string, IAiStrategy> _strategies = new(StringComparer.OrdinalIgnoreCase);

    public AiStrategyFactory(IEnumerable<IAiStrategy>? customStrategies = null)
    {
        Register("Easy", new EasyAiStrategy());
        Register("Hard", new HardAiStrategy());
        if (customStrategies is not null)
        {
            foreach (var s in customStrategies)
                Register(s.DifficultyKey, s);
        }
    }

    public void Register(string difficultyKey, IAiStrategy strategy)
        => _strategies[difficultyKey] = strategy;

    public IAiStrategy Resolve(MatchMode mode)
    {
        string key = mode == MatchMode.PracticeAiHard ? "Hard" : "Easy";
        return _strategies.TryGetValue(key, out var s) ? s : _strategies["Easy"];
    }
}

internal static class AiActionHelper
{
    public static (string CompoundId, List<Guid> Ingredients, Guid? BalanceId)? FindFirstSynthesizable(
        PlayerMatchViewDto self,
        DeckCatalog catalog)
    {
        var candidates = self.Hand
            .Concat(self.MonsterSlots.OfType<CardInstanceViewDto>())
            .Where(c => c.Category == CardCategory.Element)
            .ToList();

        var balanceInHand = self.Hand.FirstOrDefault(c => c.Category == CardCategory.Balance);
        bool hasFreeSlot = self.MonsterSlots.Any(s => s is null);

        var compounds = catalog.GetAllCards()
            .OfType<CompoundCard>()
            .Where(c => self.ExtraDeckRemaining.TryGetValue(c.CardId, out int rem) && rem > 0)
            .OrderByDescending(c => c.BaseAtk);

        foreach (var comp in compounds)
        {
            if (comp.RequiresHeating && !self.HeatingUnlockedThisTurn)
                continue;

            bool isComplex = comp.IsComplexCompound();
            if (isComplex && balanceInHand is null)
                continue;

            var chosenIds = new List<Guid>();
            bool missing = false;
            foreach (var elementSym in comp.Formula.Keys)
            {
                var match = candidates.FirstOrDefault(c => c.Symbol.Equals(elementSym, StringComparison.OrdinalIgnoreCase) && !chosenIds.Contains(c.InstanceId));
                if (match is null)
                {
                    missing = true;
                    break;
                }
                chosenIds.Add(match.InstanceId);
            }

            if (missing) continue;
            bool freesSlot = chosenIds.Any(id => self.MonsterSlots.Any(s => s?.InstanceId == id));
            if (!hasFreeSlot && !freesSlot) continue;

            return (comp.CardId, chosenIds, isComplex ? balanceInHand!.InstanceId : null);
        }

        return null;
    }
}

public sealed class EasyAiStrategy : IAiStrategy
{
    public string DifficultyKey => "Easy";

    public ActionRequestDto? ChooseNextAction(MatchViewDto view, DeckCatalog catalog, IRandomProvider random)
    {
        if (view.Status != MatchStatus.Playing || view.ActivePlayerId != view.Self.PlayerId)
            return null;

        if (view.ActiveChallenge is not null && !view.ActiveChallenge.IsAnswered && view.ActiveChallenge.OwnerPlayerId == view.Self.PlayerId)
        {
            return new ActionRequestDto
            {
                ActionId = Guid.NewGuid(),
                MatchId = view.MatchId,
                ActionType = MatchActionType.AnswerChallenge,
                SelectedAnswerIndex = random.NextInt(0, view.ActiveChallenge.ShuffledOptions.Count)
            };
        }

        if (view.CurrentPhase == TurnPhase.Action)
        {
            // Place a random element if allowed and slot free
            if (view.Self.ElementsPlacedThisTurn < catalog.Rules.MaxElementsPlacedPerTurn &&
                view.Self.MonsterSlots.Any(s => s is null))
            {
                var elements = view.Self.Hand.Where(c => c.Category == CardCategory.Element).ToList();
                if (elements.Count > 0)
                {
                    var pick = elements[random.NextInt(0, elements.Count)];
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.PlaceElement,
                        PrimaryCardInstanceId = pick.InstanceId,
                        DesiredPosition = pick.BaseAtk >= pick.BaseDef ? CardPosition.Attack : CardPosition.Defense
                    };
                }
            }

            // Try synthesis if available
            var synth = AiActionHelper.FindFirstSynthesizable(view.Self, catalog);
            if (synth is not null)
            {
                return new ActionRequestDto
                {
                    ActionId = Guid.NewGuid(),
                    MatchId = view.MatchId,
                    ActionType = MatchActionType.SynthesizeCompound,
                    TargetCompoundCardId = synth.Value.CompoundId,
                    IngredientInstanceIds = synth.Value.Ingredients,
                    BalanceInstanceId = synth.Value.BalanceId
                };
            }

            // Use a Challenge card if below limit
            if (view.Self.ChallengesUsedThisTurn < catalog.Rules.MaxChallengesPerTurn &&
                view.Self.ChallengesUsedInMatch < catalog.Rules.MaxChallengesPerMatch)
            {
                var ch = view.Self.Hand.FirstOrDefault(c => c.Category == CardCategory.Challenge);
                if (ch is not null)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.ActivateChallenge,
                        PrimaryCardInstanceId = ch.InstanceId
                    };
                }
            }

            if (view.Self.MonsterSlots.Any(s => s is not null && s.Position == CardPosition.Attack && !s.HasAttackedThisTurn && !s.CannotAttackNextTurn))
            {
                return new ActionRequestDto
                {
                    ActionId = Guid.NewGuid(),
                    MatchId = view.MatchId,
                    ActionType = MatchActionType.AdvanceToBattle
                };
            }

            return new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = view.MatchId, ActionType = MatchActionType.EndTurn };
        }

        if (view.CurrentPhase == TurnPhase.Battle)
        {
            var attacker = view.Self.MonsterSlots.FirstOrDefault(s => s is not null && s.Position == CardPosition.Attack && !s.HasAttackedThisTurn && !s.CannotAttackNextTurn);
            if (attacker is not null)
            {
                var oppMonsters = view.Opponent.MonsterSlots.Where(s => s is not null).Cast<CardInstanceViewDto>().ToList();
                if (oppMonsters.Count == 0)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.Attack,
                        PrimaryCardInstanceId = attacker.InstanceId
                    };
                }

                var legalTargets = oppMonsters
                    .Where(t => !(attacker.OriginalCode == 4 && t.OriginalCode == 26))
                    .ToList();
                var target = legalTargets.FirstOrDefault(t => (t.Position == CardPosition.Attack ? t.EffectiveAtk : t.EffectiveDef) <= attacker.EffectiveAtk);
                if (target is not null)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.Attack,
                        PrimaryCardInstanceId = attacker.InstanceId,
                        TargetCardInstanceId = target.InstanceId
                    };
                }
            }

            return new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = view.MatchId, ActionType = MatchActionType.EndTurn };
        }

        return null;
    }
}

public sealed class HardAiStrategy : IAiStrategy
{
    public string DifficultyKey => "Hard";

    public ActionRequestDto? ChooseNextAction(MatchViewDto view, DeckCatalog catalog, IRandomProvider random)
    {
        if (view.Status != MatchStatus.Playing || view.ActivePlayerId != view.Self.PlayerId)
            return null;

        if (view.ActiveChallenge is not null && !view.ActiveChallenge.IsAnswered && view.ActiveChallenge.OwnerPlayerId == view.Self.PlayerId)
        {
            // Fair play: AI does not know CorrectOptionIndex; uses basic heuristic or uniform choice
            return new ActionRequestDto
            {
                ActionId = Guid.NewGuid(),
                MatchId = view.MatchId,
                ActionType = MatchActionType.AnswerChallenge,
                SelectedAnswerIndex = random.NextInt(0, view.ActiveChallenge.ShuffledOptions.Count)
            };
        }

        if (view.CurrentPhase == TurnPhase.Action)
        {
            // 1. Activate Heating if Mg + O available for MgO synthesis
            if (view.Self.SpellsActivatedThisTurn < catalog.Rules.MaxSpellsOrTrapsPerTurn && !view.Self.HeatingUnlockedThisTurn)
            {
                var heating = view.Self.Hand.FirstOrDefault(c => c.OriginalCode == 17);
                bool hasMgAndO = HasElement(view.Self, "Mg") && HasElement(view.Self, "O") &&
                                 view.Self.ExtraDeckRemaining.GetValueOrDefault("CARD-029", 0) > 0;
                if (heating is not null && hasMgAndO)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.ActivateSpell,
                        PrimaryCardInstanceId = heating.InstanceId
                    };
                }
            }

            // 2. Synthesize strongest available compound first
            var synth = AiActionHelper.FindFirstSynthesizable(view.Self, catalog);
            if (synth is not null)
            {
                var oppFe = view.Opponent.MonsterSlots.FirstOrDefault(m => m is not null && m.OriginalCode == 9);
                return new ActionRequestDto
                {
                    ActionId = Guid.NewGuid(),
                    MatchId = view.MatchId,
                    ActionType = MatchActionType.SynthesizeCompound,
                    TargetCompoundCardId = synth.Value.CompoundId,
                    IngredientInstanceIds = synth.Value.Ingredients,
                    BalanceInstanceId = synth.Value.BalanceId,
                    TargetCardInstanceId = oppFe?.InstanceId
                };
            }

            // 3. Activate Dilute Acid on opponent Mg/Al/Zn/Fe if available
            if (view.Self.SpellsActivatedThisTurn < catalog.Rules.MaxSpellsOrTrapsPerTurn)
            {
                var acid = view.Self.Hand.FirstOrDefault(c => c.OriginalCode == 18);
                var acidTarget = view.Opponent.MonsterSlots
                    .Where(m => m is not null && catalog.Rules.DiluteAcidTargetMetals.Contains(m.Symbol, StringComparer.OrdinalIgnoreCase))
                    .OrderBy(m => m!.OriginalCode == 7 ? 1 : 0) // avoid Al reduction if better target
                    .FirstOrDefault();
                if (acid is not null && acidTarget is not null)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.ActivateSpell,
                        PrimaryCardInstanceId = acid.InstanceId,
                        TargetCardInstanceId = acidTarget.InstanceId
                    };
                }
            }

            // 4. Place best Element maximizing board score
            if (view.Self.ElementsPlacedThisTurn < catalog.Rules.MaxElementsPlacedPerTurn &&
                view.Self.MonsterSlots.Any(s => s is null))
            {
                var bestElem = view.Self.Hand
                    .Where(c => c.Category == CardCategory.Element)
                    .OrderByDescending(c => Math.Max(c.BaseAtk, c.BaseDef))
                    .FirstOrDefault();
                if (bestElem is not null)
                {
                    var oppMaxAtk = view.Opponent.MonsterSlots.Where(m => m is not null).Select(m => m!.EffectiveAtk).DefaultIfEmpty(0).Max();
                    var pos = bestElem.BaseAtk >= oppMaxAtk || bestElem.BaseAtk >= bestElem.BaseDef
                        ? CardPosition.Attack
                        : CardPosition.Defense;
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.PlaceElement,
                        PrimaryCardInstanceId = bestElem.InstanceId,
                        DesiredPosition = pos
                    };
                }
            }

            // 5. Buff strongest Attack element with Oxi if on field
            var oxi = view.Self.MonsterSlots.FirstOrDefault(m => m is not null && m.OriginalCode == 2);
            var buffTarget = view.Self.MonsterSlots
                .Where(m => m is not null && m.Category == CardCategory.Element && m.Position == CardPosition.Attack && !m.ActiveModifierLabels.Contains("Oxi hỗ trợ cháy"))
                .OrderByDescending(m => m!.EffectiveAtk)
                .FirstOrDefault();
            if (oxi is not null && buffTarget is not null)
            {
                return new ActionRequestDto
                {
                    ActionId = Guid.NewGuid(),
                    MatchId = view.MatchId,
                    ActionType = MatchActionType.ActivateBoardEffect,
                    PrimaryCardInstanceId = oxi.InstanceId,
                    TargetCardInstanceId = buffTarget.InstanceId
                };
            }

            // 6. Set Trap if Spell/Trap slot free
            if (view.Self.SpellsActivatedThisTurn < catalog.Rules.MaxSpellsOrTrapsPerTurn &&
                view.Self.SpellTrapSlots.Any(s => s is null))
            {
                var trap = view.Self.Hand.FirstOrDefault(c => c.Category == CardCategory.Trap);
                if (trap is not null)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.SetTrap,
                        PrimaryCardInstanceId = trap.InstanceId
                    };
                }
            }

            // 7. Use Challenge if LP < MaxLp
            if (view.Self.LifePoints < view.Self.MaxLifePoints &&
                view.Self.ChallengesUsedThisTurn < catalog.Rules.MaxChallengesPerTurn &&
                view.Self.ChallengesUsedInMatch < catalog.Rules.MaxChallengesPerMatch)
            {
                var ch = view.Self.Hand.FirstOrDefault(c => c.Category == CardCategory.Challenge);
                if (ch is not null)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.ActivateChallenge,
                        PrimaryCardInstanceId = ch.InstanceId
                    };
                }
            }

            if (view.Self.MonsterSlots.Any(s => s is not null && s.Position == CardPosition.Attack && !s.HasAttackedThisTurn && !s.CannotAttackNextTurn))
            {
                return new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = view.MatchId, ActionType = MatchActionType.AdvanceToBattle };
            }

            return new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = view.MatchId, ActionType = MatchActionType.EndTurn };
        }

        if (view.CurrentPhase == TurnPhase.Battle)
        {
            var attackers = view.Self.MonsterSlots
                .Where(s => s is not null && s.Position == CardPosition.Attack && !s.HasAttackedThisTurn && !s.CannotAttackNextTurn)
                .Cast<CardInstanceViewDto>()
                .OrderByDescending(a => a.EffectiveAtk)
                .ToList();

            var oppMonsters = view.Opponent.MonsterSlots.Where(s => s is not null).Cast<CardInstanceViewDto>().ToList();
            foreach (var atk in attackers)
            {
                if (oppMonsters.Count == 0)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.Attack,
                        PrimaryCardInstanceId = atk.InstanceId
                    };
                }

                // Score legal targets by expected LP damage + destruction value
                var bestTarget = oppMonsters
                    .Where(t => !(atk.OriginalCode == 4 && t.OriginalCode == 26))
                    .Select(t => new { Target = t, Score = EvaluateAttackScore(atk, t, catalog.Balance) })
                    .Where(x => x.Score > 0)
                    .OrderByDescending(x => x.Score)
                    .FirstOrDefault();

                if (bestTarget is not null)
                {
                    return new ActionRequestDto
                    {
                        ActionId = Guid.NewGuid(),
                        MatchId = view.MatchId,
                        ActionType = MatchActionType.Attack,
                        PrimaryCardInstanceId = atk.InstanceId,
                        TargetCardInstanceId = bestTarget.Target.InstanceId
                    };
                }
            }

            return new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = view.MatchId, ActionType = MatchActionType.EndTurn };
        }

        return null;
    }

    private static bool HasElement(PlayerMatchViewDto self, string symbol)
        => self.Hand.Concat(self.MonsterSlots.OfType<CardInstanceViewDto>())
            .Any(c => c.Category == CardCategory.Element && c.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));

    private static double EvaluateAttackScore(CardInstanceViewDto atk, CardInstanceViewDto target, BalanceConfig balance)
    {
        int atkPower = atk.EffectiveAtk;
        if (atk.OriginalCode == 31 && target.Symbol is "Mg" or "Al" or "Zn" or "Fe")
            atkPower += balance.CardModifiers.HclVsMetalAtkBuff;

        if (target.Position == CardPosition.Attack)
        {
            if (atkPower > target.EffectiveAtk)
                return (atkPower - target.EffectiveAtk) + balance.Ai.HardWeights.DestructionBonus;
            return -1000;
        }
        else
        {
            if (atkPower > target.EffectiveDef)
                return balance.Ai.HardWeights.DestructionBonus;
            return -1000;
        }
    }
}
