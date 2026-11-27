using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;
using ChemistryCardGame.Core.Tests.TestDoubles;

namespace ChemistryCardGame.Core.Tests;

public sealed class Tv1GameplayTests
{
    [Fact]
    public void LifePointManager_ApplyDamageAndHeal_RespectsBounds0To5000()
    {
        // Arrange
        var lp = new LifePointManager(4000, 5000);

        // Act
        lp.Heal(1500); // should cap at 5000
        int afterHeal = lp.CurrentLp;
        lp.ApplyDamage(6000); // should clamp at 0
        int afterLethal = lp.CurrentLp;

        // Assert
        Assert.Equal(5000, afterHeal);
        Assert.Equal(0, afterLethal);
        Assert.True(lp.IsDepleted);
        Assert.Throws<MatchRuleViolationException>(() => lp.ApplyDamage(-10));
    }

    [Fact]
    public void DuelBoard_Supports5MonsterSlotsAnd2SpellTrapSlots_RejectsOverflow()
    {
        // Arrange
        var (engine, catalog, _, _, _) = TestMatchBuilder.CreateEngine();
        var board = new DuelBoard(catalog.Rules.MaxElementZones, catalog.Rules.MaxSpellTrapZones);
        var ownerId = Guid.NewGuid();
        var hDef = catalog.GetRequiredCard("CARD-001");
        var spellDef = catalog.GetRequiredCard("CARD-017");

        // Act: fill all 5 Monster slots & 2 Spell/Trap slots
        for (int i = 0; i < 5; i++)
            board.PlaceMonster(new CardInstance(Guid.NewGuid(), hDef, ownerId, CardZone.MonsterField));
        for (int i = 0; i < 2; i++)
            board.PlaceSpellTrap(new CardInstance(Guid.NewGuid(), spellDef, ownerId, CardZone.SpellTrapField));

        // Assert: 6th Monster and 3rd Spell/Trap are rejected
        Assert.False(board.HasFreeMonsterSlot());
        Assert.False(board.HasFreeSpellTrapSlot());
        Assert.Throws<MatchRuleViolationException>(() =>
            board.PlaceMonster(new CardInstance(Guid.NewGuid(), hDef, ownerId, CardZone.MonsterField)));
        Assert.Throws<MatchRuleViolationException>(() =>
            board.PlaceSpellTrap(new CardInstance(Guid.NewGuid(), spellDef, ownerId, CardZone.SpellTrapField)));
    }

    [Fact]
    public void SynthesisResolver_SimpleCompoundH2O_SucceedsWithoutBalanceCard()
    {
        // Arrange
        var (_, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var (engine, _, _, _, _) = TestMatchBuilder.CreateEngine();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var active = session.GetPlayer(session.ActivePlayerId);
        var h = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-001"), active.PlayerId, CardZone.Hand);
        var o = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-002"), active.PlayerId, CardZone.Hand);
        active.ReturnToHand(h);
        active.ReturnToHand(o);
        var resolver = new SynthesisResolver();

        // Act
        var result = resolver.Resolve(active, "CARD-026", new[] { h.InstanceId, o.InstanceId }, null, catalog.Rules);

        // Assert
        Assert.Equal("CARD-026", result.SummonedCompound.Definition.CardId);
        Assert.False(result.UsedBalance);
        Assert.Contains(result.SummonedCompound, active.Board.GetActiveMonsters());
        Assert.Contains(h, active.Graveyard);
        Assert.Contains(o, active.Graveyard);
    }

    [Fact]
    public void SynthesisResolver_ComplexCompoundFe2O3_RequiresBalance_AndRollsBackWhenElementMissing()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var active = session.GetPlayer(session.ActivePlayerId);
        var fe = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-009"), active.PlayerId, CardZone.Hand);
        var o = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-002"), active.PlayerId, CardZone.Hand);
        var bal = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-036"), active.PlayerId, CardZone.Hand);
        active.ReturnToHand(fe);
        active.ReturnToHand(o);
        active.ReturnToHand(bal);
        int handCountBefore = active.Hand.Count;
        var resolver = new SynthesisResolver();

        // Act & Assert 1: Missing Oxygen fails without consuming Fe or Balance (Atomic)
        Assert.Throws<MatchRuleViolationException>(() =>
            resolver.Resolve(active, "CARD-030", new[] { fe.InstanceId }, bal.InstanceId, catalog.Rules));
        Assert.Equal(handCountBefore, active.Hand.Count);

        // Act & Assert 2: Missing Balance for complex Fe2O3 fails
        Assert.Throws<MatchRuleViolationException>(() =>
            resolver.Resolve(active, "CARD-030", new[] { fe.InstanceId, o.InstanceId }, null, catalog.Rules));
        Assert.Equal(handCountBefore, active.Hand.Count);

        // Act 3: Valid Fe + O + Balance succeeds
        var result = resolver.Resolve(active, "CARD-030", new[] { fe.InstanceId, o.InstanceId }, bal.InstanceId, catalog.Rules);
        Assert.True(result.UsedBalance);
        Assert.Equal("CARD-030", result.SummonedCompound.Definition.CardId);
    }

    [Fact]
    public void SynthesisResolver_MgO_RequiresHeatingSpellUnlockedInTurn()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var active = session.GetPlayer(session.ActivePlayerId);
        var mg = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-006"), active.PlayerId, CardZone.Hand);
        var o = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-002"), active.PlayerId, CardZone.Hand);
        var heat = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-017"), active.PlayerId, CardZone.Hand);
        active.ReturnToHand(mg);
        active.ReturnToHand(o);
        active.ReturnToHand(heat);

        // Act & Assert: Without heating -> blocked
        Assert.Throws<MatchRuleViolationException>(() => engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.SynthesizeCompound,
            TargetCompoundCardId = "CARD-029",
            IngredientInstanceIds = new List<Guid> { mg.InstanceId, o.InstanceId }
        }, clock.UtcNow));

        // Activate Đun nóng, then synthesize MgO
        engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.ActivateSpell,
            PrimaryCardInstanceId = heat.InstanceId
        }, clock.UtcNow);

        engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.SynthesizeCompound,
            TargetCompoundCardId = "CARD-029",
            IngredientInstanceIds = new List<Guid> { mg.InstanceId, o.InstanceId }
        }, clock.UtcNow);

        var mgo = active.Board.GetActiveMonsters().Single(m => m.Definition.CardId == "CARD-029");
        Assert.Equal(1200, mgo.GetEffectiveDef()); // 1000 base + 200 MgO self buff
    }

    [Fact]
    public void CombatResolver_NatriCannotTargetH2O_AndDealsBonusDirectDamageWhenBoardEmpty()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var attacker = session.GetPlayer(session.ActivePlayerId);
        var defender = session.GetOpponent(session.ActivePlayerId);

        var na = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-004"), attacker.PlayerId, CardZone.MonsterField);
        var water = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-026"), defender.PlayerId, CardZone.MonsterField);
        attacker.Board.PlaceMonster(na);
        defender.Board.PlaceMonster(water);

        var combat = new CombatResolver();

        // Act & Assert 1: Natri targeting H2O is blocked
        Assert.Throws<MatchRuleViolationException>(() =>
            combat.Resolve(session, attacker, defender, na.InstanceId, water.InstanceId, catalog.Rules, catalog.Balance, clock.UtcNow));

        // Act & Assert 2: Direct attack when board is empty deals 800 + 300 = 1100
        defender.Board.RemoveMonster(water.InstanceId);
        var res = combat.Resolve(session, attacker, defender, na.InstanceId, null, catalog.Rules, catalog.Balance, clock.UtcNow);
        Assert.True(res.IsDirectAttack);
        Assert.Equal(1100, res.DamageToDefender);
        Assert.Equal(2900, defender.LifePoints.CurrentLp);
    }

    [Fact]
    public void CombatResolver_AttackVsDefense_ReflectsDamageWhenDefExceedsAtk_AndLocksPositionChange()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var attackerOwner = session.GetPlayer(session.ActivePlayerId);
        var defenderOwner = session.GetOpponent(session.ActivePlayerId);

        var h = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-001"), attackerOwner.PlayerId, CardZone.MonsterField); // 300 ATK
        var cu = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-010"), defenderOwner.PlayerId, CardZone.MonsterField); // 900 DEF
        cu.ChangeBattlePosition(CardPosition.Defense);
        cu.ResetForNewTurn(true);
        attackerOwner.Board.PlaceMonster(h);
        defenderOwner.Board.PlaceMonster(cu);

        var combat = new CombatResolver();

        // Act
        var res = combat.Resolve(session, attackerOwner, defenderOwner, h.InstanceId, cu.InstanceId, catalog.Rules, catalog.Balance, clock.UtcNow);

        // Assert
        Assert.Equal(600, res.DamageToAttacker);
        Assert.False(res.DefenderDestroyed);
        Assert.Equal(3400, attackerOwner.LifePoints.CurrentLp);
        Assert.Throws<MatchRuleViolationException>(() => h.ChangeBattlePosition(CardPosition.Defense));
    }

    [Fact]
    public void TurnManager_BlocksActionPhaseMovesInBattlePhase_AndAttacksInActionPhase()
    {
        // Arrange
        var (engine, _, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var turnManager = new TurnManager();

        // Act & Assert: Action phase blocks Attack
        Assert.Throws<MatchRuleViolationException>(() =>
            turnManager.GuardAction(session, session.ActivePlayerId, MatchActionType.Attack));

        // Transition to Battle phase -> blocks PlaceElement & SynthesizeCompound
        turnManager.TransitionToBattle(session);
        Assert.Throws<MatchRuleViolationException>(() =>
            turnManager.GuardAction(session, session.ActivePlayerId, MatchActionType.PlaceElement));
        Assert.Throws<MatchRuleViolationException>(() =>
            turnManager.GuardAction(session, session.ActivePlayerId, MatchActionType.SynthesizeCompound));
    }

    [Fact]
    public void RuleEngine_DiluteAcid_InteractsWithZincReflect_AndNeutralizeTrap()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var actor = session.GetPlayer(session.ActivePlayerId);
        var opp = session.GetOpponent(session.ActivePlayerId);

        var zn = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-008"), opp.PlayerId, CardZone.MonsterField);
        opp.Board.PlaceMonster(zn);
        var acid1 = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-018"), actor.PlayerId, CardZone.Hand);
        actor.ReturnToHand(acid1);

        // Act 1: Dilute acid hits Zn -> Opp -300 LP, Actor reflected -200 LP
        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.ActivateSpell,
            PrimaryCardInstanceId = acid1.InstanceId,
            TargetCardInstanceId = zn.InstanceId
        }, clock.UtcNow);

        Assert.Equal(3700, opp.LifePoints.CurrentLp);
        Assert.Equal(3800, actor.LifePoints.CurrentLp);

        // Arrange 2: Opp has NaOH + face-down Trung hòa trap -> second Dilute acid next turn is negated!
        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.EndTurn }, clock.UtcNow);
        engine.ExecuteAction(session, opp.PlayerId, new ActionRequestDto { ActionId = Guid.NewGuid(), MatchId = session.MatchId, ActionType = MatchActionType.EndTurn }, clock.UtcNow);

        var naoh = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-032"), opp.PlayerId, CardZone.MonsterField);
        var trap = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-022"), opp.PlayerId, CardZone.SpellTrapField);
        opp.Board.PlaceMonster(naoh);
        opp.Board.PlaceSpellTrap(trap);

        var acid2 = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-018"), actor.PlayerId, CardZone.Hand);
        actor.ReturnToHand(acid2);

        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.ActivateSpell,
            PrimaryCardInstanceId = acid2.InstanceId,
            TargetCardInstanceId = zn.InstanceId
        }, clock.UtcNow);

        Assert.Equal(3700, opp.LifePoints.CurrentLp); // Negated!
        Assert.Contains(trap, opp.Graveyard);
    }

    [Fact]
    public void RuleEngine_Electrolysis_ReturnsCompoundToExtraDeck_AndSacrificedIngredientsToHand()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var actor = session.GetPlayer(session.ActivePlayerId);

        var na = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-004"), actor.PlayerId, CardZone.Hand);
        var cl = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-005"), actor.PlayerId, CardZone.Hand);
        var elec = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-019"), actor.PlayerId, CardZone.Hand);
        actor.ReturnToHand(na);
        actor.ReturnToHand(cl);
        actor.ReturnToHand(elec);

        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.SynthesizeCompound,
            TargetCompoundCardId = "CARD-027", // NaCl
            IngredientInstanceIds = new List<Guid> { na.InstanceId, cl.InstanceId }
        }, clock.UtcNow);

        var nacl = actor.Board.GetActiveMonsters().Single(m => m.Definition.CardId == "CARD-027");
        int extraBefore = actor.ExtraDeck.Count;

        // Act
        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.ActivateSpell,
            PrimaryCardInstanceId = elec.InstanceId,
            TargetCardInstanceId = nacl.InstanceId
        }, clock.UtcNow);

        // Assert
        Assert.DoesNotContain(nacl, actor.Board.GetActiveMonsters());
        Assert.Equal(extraBefore + 1, actor.ExtraDeck.Count);
        Assert.Contains(na, actor.Hand);
        Assert.Contains(cl, actor.Hand);
    }

    [Fact]
    public void RuleEngine_Challenge20s_Awards300LpWithinLimit_AndEnforcesTimeoutAndLock()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine(new SequenceRandomProvider(0));
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var actor = session.GetPlayer(session.ActivePlayerId);
        var ch1 = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-037"), actor.PlayerId, CardZone.Hand);
        actor.ReturnToHand(ch1);

        // Act 1: Open challenge
        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.ActivateChallenge,
            PrimaryCardInstanceId = ch1.InstanceId
        }, clock.UtcNow);

        int correctIdx = session.ActiveChallenge!.CorrectShuffledIndex;

        // Act 2: Answer correctly within 20s
        engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.AnswerChallenge,
            SelectedAnswerIndex = correctIdx
        }, clock.UtcNow.AddSeconds(10));

        // Assert
        Assert.Equal(4300, actor.LifePoints.CurrentLp);
        Assert.Throws<MatchRuleViolationException>(() => engine.ExecuteAction(session, actor.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.AnswerChallenge,
            SelectedAnswerIndex = correctIdx
        }, clock.UtcNow.AddSeconds(12)));
    }

    [Fact]
    public void RuleEngine_DuplicateActionId_ThrowsDuplicateActionException()
    {
        // Arrange
        var (engine, _, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var actionId = Guid.NewGuid();

        // Act
        engine.ExecuteAction(session, session.ActivePlayerId, new ActionRequestDto
        {
            ActionId = actionId,
            MatchId = session.MatchId,
            ActionType = MatchActionType.AdvanceToBattle
        }, clock.UtcNow);

        // Assert
        Assert.Throws<DuplicateActionException>(() => engine.ExecuteAction(session, session.ActivePlayerId, new ActionRequestDto
        {
            ActionId = actionId,
            MatchId = session.MatchId,
            ActionType = MatchActionType.AdvanceToBattle
        }, clock.UtcNow));
    }

    [Fact]
    public void CrossModuleLsp_CustomEffectStrategy_ExecutesPolymorphicallyInRuleEngine()
    {
        // Arrange: TV2-supplied concrete ICardEffectStrategy injected through IEffectFactory (OCP + Cross-Module LSP)
        var customEffect = new StubBoostEffectStrategy("CARD-001", 150);
        var (engine, catalog, _, spy, clock) = TestMatchBuilder.CreateEngine(customEffects: new[] { customEffect });
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var resolver = new EffectResolver(new DefaultEffectFactory(new[] { customEffect }));
        var actor = session.GetPlayer(session.ActivePlayerId);
        var opp = session.GetOpponent(session.ActivePlayerId);
        var card = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-001"), actor.PlayerId, CardZone.MonsterField);
        actor.Board.PlaceMonster(card);

        // Act
        var msg = resolver.TryExecuteCardEffect(session, actor, opp, card, null, catalog.Rules, catalog.Balance, clock.UtcNow);

        // Assert
        Assert.Contains("+150", msg);
        Assert.Equal(450, card.GetEffectiveAtk());
        Assert.NotEmpty(spy.Events);
    }

    private sealed class StubBoostEffectStrategy : ICardEffectStrategy
    {
        private readonly int _bonus;
        public string TargetCardId { get; }
        public StubBoostEffectStrategy(string cardId, int bonus) { TargetCardId = cardId; _bonus = bonus; }
        public string Execute(EffectContext ctx)
        {
            ctx.SourceCard.AddModifier(new CardModifier(TargetCardId, "Custom OCP", _bonus, 0, 1));
            return $"Áp dụng hiệu ứng mở rộng +{_bonus} ATK.";
        }
    }
}
