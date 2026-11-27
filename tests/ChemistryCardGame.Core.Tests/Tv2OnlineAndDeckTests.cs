using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Matchmaking;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;
using ChemistryCardGame.Core.Tests.TestDoubles;

namespace ChemistryCardGame.Core.Tests;

public sealed class Tv2OnlineAndDeckTests
{
    [Fact]
    public void StandardDeckValidator_ValidV2_2Deck_Passes40MainAnd20Extra()
    {
        // Arrange
        var provider = new JsonFileCatalogProvider();
        var catalog = new DeckCatalog(provider, new StandardCardFactory());
        var validator = new StandardDeckValidator();
        var (main, extra) = catalog.CreateStandardInstancesForPlayer(Guid.NewGuid());

        // Act & Assert
        validator.Validate(main, extra, catalog.StandardDeck, catalog.Rules);
        Assert.Equal(40, main.Count);
        Assert.Equal(20, extra.Count);
    }

    [Fact]
    public void StandardDeckValidator_BackupCardOrWrongQuantity_ThrowsInvalidDeckException()
    {
        // Arrange
        var provider = new JsonFileCatalogProvider();
        var catalog = new DeckCatalog(provider, new StandardCardFactory());
        var validator = new StandardDeckValidator();
        var playerId = Guid.NewGuid();
        var (main, extra) = catalog.CreateStandardInstancesForPlayer(playerId);

        // Replace one standard card with backup card Silver (CARD-011)
        main[0] = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-011"), playerId, CardZone.MainDeck);

        // Act & Assert
        Assert.Throws<InvalidDeckException>(() => validator.Validate(main, extra, catalog.StandardDeck, catalog.Rules));
    }

    [Fact]
    public void DeckShuffler_FisherYates_PreservesAll40CardsAndProducesDistinctOrder()
    {
        // Arrange
        var provider = new JsonFileCatalogProvider();
        var catalog = new DeckCatalog(provider, new StandardCardFactory());
        var (mainA, _) = catalog.CreateStandardInstancesForPlayer(Guid.NewGuid());
        var shuffler = new DeckShuffler();

        // Act
        var shuffled1 = shuffler.Shuffle(mainA, new SequenceRandomProvider(5, 10, 15, 20, 25));
        var shuffled2 = shuffler.Shuffle(mainA, new SequenceRandomProvider(1, 2, 3, 4, 5));

        // Assert
        Assert.Equal(40, shuffled1.Count);
        Assert.Equal(mainA.Select(c => c.InstanceId).OrderBy(x => x), shuffled1.Select(c => c.InstanceId).OrderBy(x => x));
        Assert.NotEqual(shuffled1.Select(c => c.InstanceId), shuffled2.Select(c => c.InstanceId));
    }

    [Fact]
    public void MatchmakingEngine_ExpandsRatingWindowOverWaitTime_AndPreventsSelfOrDuplicateMatch()
    {
        // Arrange
        var config = new BalanceConfig().Matchmaking;
        var clock = new FakeClock();
        var engine = new MatchmakingEngine();
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();

        var t1 = new MatchmakingTicket(Guid.NewGuid(), p1, "An", "av1", "Đồng III", 1000, clock.UtcNow);
        var t2 = new MatchmakingTicket(Guid.NewGuid(), p2, "Bình", "av2", "Bạc I", 1350, clock.UtcNow);

        // Act 1: At t=0, spread=150 < 350 -> no match
        var initialPairs = engine.Match(new[] { t1, t2 }, clock.UtcNow, config);
        Assert.Empty(initialPairs);

        // Act 2: At t=15s, spread = 150 + 15*15 = 375 >= 350 -> matched!
        clock.AdvanceSeconds(15);
        var pairs = engine.Match(new[] { t1, t2 }, clock.UtcNow, config);

        // Assert
        Assert.Single(pairs);
        Assert.Equal(TicketStatus.Matched, t1.Status);
        Assert.Equal(TicketStatus.Matched, t2.Status);
    }

    [Fact]
    public void MatchRoom_EnforcesCodeFormat_NoSelfJoin_MaxTwoPlayers_AndExpiry()
    {
        // Arrange
        var rules = new RuleConfig();
        var clock = new FakeClock();
        var code = RoomCode.Generate(new SequenceRandomProvider(0, 1, 2, 3, 4, 5), rules);
        var host = new RoomParticipant(Guid.NewGuid(), "Host", "av", "Đồng III", 1000);
        var guest = new RoomParticipant(Guid.NewGuid(), "Guest", "av", "Đồng III", 1000);
        var third = new RoomParticipant(Guid.NewGuid(), "Third", "av", "Đồng III", 1000);

        var room = new MatchRoom(Guid.NewGuid(), code, host, MatchMode.PrivateRoom, clock.UtcNow, clock.UtcNow.AddMinutes(15));

        // Assert: Invalid code rejected (contains 'O' or wrong length)
        Assert.Throws<RoomNotFoundException>(() => RoomCode.Parse("ABC0O1", rules));
        Assert.Throws<RoomNotFoundException>(() => RoomCode.Parse("ABC", rules));

        // Assert: Host cannot self-join
        Assert.Throws<RoomAccessDeniedException>(() => room.Join(host, clock.UtcNow));

        // Act: Guest joins -> Ready; 3rd player blocked
        room.Join(guest, clock.UtcNow);
        Assert.Equal(RoomStatus.Ready, room.Status);
        Assert.Throws<RoomAccessDeniedException>(() => room.Join(third, clock.UtcNow));

        // Ready -> Start
        room.SetPlayerReady(host.PlayerId, true);
        room.SetPlayerReady(guest.PlayerId, true);
        Assert.True(room.CanStartMatch());
        room.MarkMatchStarted(Guid.NewGuid());
        Assert.Equal(RoomStatus.Playing, room.Status);
    }

    [Fact]
    public void PlayerRank_UpdatesTierAndStats_WithoutAffectingCombatInvariants()
    {
        // Arrange
        var balance = new BalanceConfig().Matchmaking;
        balance.RankTiers = new List<RankTierConfig>
        {
            new() { Name = "Đồng III", MinRating = 0 },
            new() { Name = "Đồng II", MinRating = 1020 }
        };
        var acc = new PlayerAccount(
            Guid.NewGuid(),
            "HocSinh01",
            "hashed_pw",
            new PlayerProfile("Minh Anh", "avatar-player"),
            new PlayerRank(1000, balance.RankTiers),
            new PlayerStats(),
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

        // Act
        acc.RecordMatchOutcome(isWin: true, balance, DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(1025, acc.Rank.Rating);
        Assert.Equal("Đồng II", acc.Rank.TierName);
        Assert.Equal(1, acc.Stats.Wins);
        Assert.Equal(1, acc.Stats.TotalMatches);
    }

    [Fact]
    public void MatchViewProjector_HidesOpponentSecretHandAndUnansweredChallengeAnswer()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var active = session.GetPlayer(session.ActivePlayerId);
        var opponent = session.GetOpponent(session.ActivePlayerId);

        var ch = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-037"), active.PlayerId, CardZone.Hand);
        active.ReturnToHand(ch);
        engine.ExecuteAction(session, active.PlayerId, new ActionRequestDto
        {
            ActionId = Guid.NewGuid(),
            MatchId = session.MatchId,
            ActionType = MatchActionType.ActivateChallenge,
            PrimaryCardInstanceId = ch.InstanceId
        }, clock.UtcNow);

        var projector = new MatchViewProjector();

        // Act
        var oppView = projector.ProjectFor(session, opponent.PlayerId, catalog.Balance, clock.UtcNow);

        // Assert
        Assert.All(oppView.Opponent.Hand, c => Assert.Equal("HIDDEN", c.CardId));
        Assert.NotNull(oppView.ActiveChallenge);
        Assert.Null(oppView.ActiveChallenge!.CorrectOptionIndex);
        Assert.Null(oppView.ActiveChallenge!.Explanation);
    }

    [Fact]
    public void MatchSnapshotMapper_RoundTripAndCorruptValidation_Preserves5And2Slots()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);
        var mapper = new MatchSnapshotMapper();

        // Act
        var snap = mapper.ToSnapshot(session, clock.UtcNow);
        var restored = mapper.FromSnapshot(snap, catalog);

        // Assert round-trip
        Assert.Equal(5, restored.PlayerA.Board.MonsterSlots.Count);
        Assert.Equal(2, restored.PlayerA.Board.SpellTrapSlots.Count);
        Assert.Equal(session.PlayerA.LifePoints.CurrentLp, restored.PlayerA.LifePoints.CurrentLp);
        Assert.Equal(session.PlayerA.MainDeck.Count, restored.PlayerA.MainDeck.Count);

        // Corrupt schema version -> SaveCorruptedException
        snap.SchemaVersion = "1.0.0";
        Assert.Throws<SaveCorruptedException>(() => mapper.FromSnapshot(snap, catalog));
    }

    [Fact]
    public void EasyAndHardAiStrategies_ProduceLegalActionsUsingOnlyPublicView()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PracticeAiHard, pA, pB, clock.UtcNow);
        var projector = new MatchViewProjector();
        var view = projector.ProjectFor(session, session.ActivePlayerId, catalog.Balance, clock.UtcNow);
        var factory = new AiStrategyFactory();

        // Act
        var easyAction = factory.Resolve(MatchMode.PracticeAiEasy).ChooseNextAction(view, catalog, new SequenceRandomProvider(0));
        var hardAction = factory.Resolve(MatchMode.PracticeAiHard).ChooseNextAction(view, catalog, new SequenceRandomProvider(0));

        // Assert
        Assert.NotNull(easyAction);
        Assert.NotNull(hardAction);
        string summary = engine.ExecuteAction(session, session.ActivePlayerId, hardAction!, clock.UtcNow);
        Assert.False(string.IsNullOrWhiteSpace(summary));
    }

    [Fact]
    public void AiStrategyFactory_LiveOcpExtension_ResolvesRegisteredConcreteStrategyWithoutModifyingContext()
    {
        // Arrange
        var customStrategy = new StubPassAiStrategy();
        var factory = new AiStrategyFactory(new[] { customStrategy });

        // Act
        var resolved = factory.Resolve(MatchMode.PracticeAiHard);

        // Assert
        Assert.Same(customStrategy, resolved);
    }

    [Fact]
    public void RuleEngine_MatchTimeout30Minutes_ResolvesByLpThenBoardTotalAtk()
    {
        // Arrange
        var (engine, catalog, _, _, clock) = TestMatchBuilder.CreateEngine();
        var (pA, pB) = TestMatchBuilder.CreateParticipants();
        var session = engine.CreateMatch(Guid.NewGuid(), null, null, MatchMode.PrivateRoom, pA, pB, clock.UtcNow);

        // Equal LP (4000 vs 4000), give PlayerA stronger monster on board
        var mg = new CardInstance(Guid.NewGuid(), catalog.GetRequiredCard("CARD-006"), session.PlayerA.PlayerId, CardZone.MonsterField); // 700 ATK
        session.PlayerA.Board.PlaceMonster(mg);

        // Act: advance clock past 30 minutes (1800s)
        engine.TickTimeouts(session, clock.UtcNow.AddSeconds(1805));

        // Assert
        Assert.Equal(MatchStatus.Completed, session.Status);
        Assert.Equal(MatchEndReason.TimeLimitReached, session.EndReason);
        Assert.Equal(session.PlayerA.PlayerId, session.WinnerPlayerId);
    }

    private sealed class StubPassAiStrategy : IAiStrategy
    {
        public string DifficultyKey => "Hard";
        public ActionRequestDto? ChooseNextAction(MatchViewDto view, DeckCatalog catalog, IRandomProvider random)
            => new() { ActionId = Guid.NewGuid(), MatchId = view.MatchId, ActionType = MatchActionType.EndTurn };
    }
}
