using System.Diagnostics;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Ai;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Events;
using ChemistryCardGame.Core.Gameplay;
using ChemistryCardGame.Core.Players;
using ChemistryCardGame.Core.Rooms;
using Xunit;
using Xunit.Abstractions;

namespace ChemistryCardGame.Core.Tests;

public sealed class Tv2DomainUnitTests
{
    private readonly ITestOutputHelper _output;
    private readonly BalanceConfig _balance = BalanceConfig.Default();
    private readonly ManualClockProvider _clock = new(new DateTime(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc));

    public Tv2DomainUnitTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void UT_TV2_01_CardFactory_CreatesAll6PolymorphicSubclasses_AndRejectsUnknown()
    {
        var factory = new CardFactory();
        var el = factory.Create(new RawCardRecord("HC22-001", 1, "MainDeck", "Element", "Nguyên tố", "Hiđro", "H", 300, 300, 3, true, "I", "", "", "", "", null, null, ""));
        var cp = factory.Create(new RawCardRecord("HC22-026", 26, "ExtraDeck", "Compound", "Hợp chất", "Nước", "H₂O", 900, 1200, 3, true, "II", "", "", "", "", null, new RawSynthesisData("H₂O", new() { ["H"] = 2, ["O"] = 1 }, false), ""));
        var sp = factory.Create(new RawCardRecord("HC22-017", 17, "MainDeck", "Spell", "Phép", "Đun nóng", "t°", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        var tr = factory.Create(new RawCardRecord("HC22-022", 22, "MainDeck", "Trap", "Bẫy", "Trung hòa", "A+B", 0, 0, 1, true, "II", "", "", "", "", null, null, ""));
        var ba = factory.Create(new RawCardRecord("HC22-036", 36, "MainDeck", "Balance", "Cân Bằng", "Cân Bằng", "CB-∞", 0, 0, 3, true, "III", "", "", "", "", null, null, ""));
        var ch = factory.Create(new RawCardRecord("HC22-037", 37, "MainDeck", "Challenge", "Thử Thách", "Câu 1", "ABCD", 0, 0, 1, true, "II", "", "", "", "", "Q-001", null, ""));

        Assert.IsType<ElementCard>(el);
        Assert.IsType<CompoundCard>(cp);
        Assert.IsType<SpellCard>(sp);
        Assert.IsType<TrapCard>(tr);
        Assert.IsType<BalanceCard>(ba);
        Assert.IsType<ChallengeCard>(ch);

        Assert.Throws<InvalidCardDataException>(() =>
            factory.Create(new RawCardRecord("X", 999, "MainDeck", "InvalidType", "", "Bad", "X", 0, 0, 0, false, "I", "", "", "", "", null, null, "")));
    }

    [Fact]
    public void UT_TV2_02_DeckValidator_EnforcesExact40MainAnd20ExtraV22Rules()
    {
        var fakeProvider = new FakeDeckProvider();
        var validator = new DeckValidator();

        // Bộ chuẩn 40 + 20 hợp lệ
        validator.ValidateStandardDeck(fakeProvider.GetStandardDeckV22());

        // Thiếu 1 lá ở Main Deck (39 lá) -> ném InvalidDeckException
        var badMain = fakeProvider.GetStandardDeckV22().MainDeckEntries.Skip(1).ToList();
        var brokenDeck = new DeckDefinition("Broken", "Lỗi", true, badMain, fakeProvider.GetStandardDeckV22().ExtraDeckEntries);
        Assert.Throws<InvalidDeckException>(() => validator.ValidateStandardDeck(brokenDeck));
    }

    [Fact]
    public void UT_TV2_03_DeckShuffler_FisherYates_Preserves40CardsAndIsIndependentPerPlayer()
    {
        var provider = new FakeDeckProvider();
        var deck = provider.GetStandardDeckV22();
        var shuffler = new DeckShuffler();

        var p1Raw = deck.MaterializeMainDeck(Guid.NewGuid());
        var p2Raw = deck.MaterializeMainDeck(Guid.NewGuid());

        var p1Shuffled = shuffler.Shuffle(p1Raw, new SeededRandomProvider(101));
        var p2Shuffled = shuffler.Shuffle(p2Raw, new SeededRandomProvider(202));

        Assert.Equal(41, p1Shuffled.Count);
        Assert.Equal(41, p1Shuffled.Select(c => c.InstanceId).Distinct().Count());
        Assert.Equal(p1Raw.Select(c => c.Definition.CardCode).OrderBy(x => x), p1Shuffled.Select(c => c.Definition.CardCode).OrderBy(x => x));
        Assert.False(p1Shuffled.Select(c => c.Definition.CardCode).SequenceEqual(p2Shuffled.Select(c => c.Definition.CardCode)));
    }

    [Fact]
    public void UT_TV2_04_RoomCode_ExcludesAmbiguousCharacters_O0I1()
    {
        var rng = new SeededRandomProvider(777);
        for (var i = 0; i < 50; i++)
        {
            var code = RoomCode.Generate(rng, _balance);
            Assert.Equal(6, code.Value.Length);
            Assert.DoesNotContain('O', code.Value);
            Assert.DoesNotContain('0', code.Value);
            Assert.DoesNotContain('I', code.Value);
            Assert.DoesNotContain('1', code.Value);
        }
    }

    [Fact]
    public void UT_TV2_05_MatchRoomStateMachine_EnforcesCapacity_Expiration_SelfJoinAndReadyGuard()
    {
        var host = new RoomParticipant(Guid.NewGuid(), "An", "avatar-player", 1000, "Đồng II", true);
        var guest = new RoomParticipant(Guid.NewGuid(), "Bình", "avatar-opponent", 1020, "Đồng II", false);
        var intruder = new RoomParticipant(Guid.NewGuid(), "Chi", "avatar-player", 1010, "Đồng II", false);

        var room = new MatchRoom(Guid.NewGuid(), new RoomCode("K7M4P9"), host, _clock.UtcNow, TimeSpan.FromMinutes(15));
        Assert.Equal(RoomStatus.Waiting, room.Status);

        // Chặn tự vào phòng của chính mình
        Assert.Throws<RoomStateException>(() => room.Join(host, _clock.UtcNow));

        // Người 2 vào -> chuyển Ready
        room.Join(guest, _clock.UtcNow);
        Assert.Equal(RoomStatus.Ready, room.Status);

        // Chặn người thứ 3 (phòng đầy)
        Assert.Throws<RoomStateException>(() => room.Join(intruder, _clock.UtcNow));

        // Chỉ 1 người Ready -> chưa được bắt đầu
        room.SetReady(host.PlayerId, true, _clock.UtcNow);
        Assert.False(room.CanStartMatch(_clock.UtcNow));
        Assert.Throws<RoomStateException>(() => room.MarkPlaying(Guid.NewGuid(), _clock.UtcNow));

        // Cả 2 Ready -> chuyển Playing
        room.SetReady(guest.PlayerId, true, _clock.UtcNow);
        Assert.True(room.CanStartMatch(_clock.UtcNow));
        room.MarkPlaying(Guid.NewGuid(), _clock.UtcNow);
        Assert.Equal(RoomStatus.Playing, room.Status);

        // Phòng quá TTL -> chuyển Expired
        var expRoom = new MatchRoom(Guid.NewGuid(), new RoomCode("Q9W8E7"), host, _clock.UtcNow, TimeSpan.FromMinutes(5));
        Assert.Throws<RoomStateException>(() => expRoom.Join(guest, _clock.UtcNow.AddMinutes(6)));
        Assert.Equal(RoomStatus.Expired, expRoom.Status);
    }

    [Fact]
    public void UT_TV2_06_MatchRoomLeave_TransfersHostAndExpiresWhenEmpty()
    {
        var host = new RoomParticipant(Guid.NewGuid(), "Host", "avatar-player", 1000, "Đồng II", true);
        var guest = new RoomParticipant(Guid.NewGuid(), "Guest", "avatar-opponent", 1000, "Đồng II", false);
        var room = new MatchRoom(Guid.NewGuid(), new RoomCode("H2O4FE"), host, _clock.UtcNow, TimeSpan.FromMinutes(15));
        room.Join(guest, _clock.UtcNow);
        room.SetReady(guest.PlayerId, true, _clock.UtcNow);

        room.Leave(host.PlayerId);
        Assert.Equal(RoomStatus.Waiting, room.Status);
        Assert.Single(room.Participants);
        Assert.True(room.Participants[0].IsHost);
        Assert.False(room.Participants[0].IsReady);

        room.Leave(guest.PlayerId);
        Assert.Equal(RoomStatus.Expired, room.Status);
    }

    [Fact]
    public void UT_TV2_07_MatchmakingEngine_PairsCloseRatingsAndExpandsRangeOverTime()
    {
        var engine = new MatchmakingEngine(_balance);
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();

        engine.Enqueue(p1, "P1", "a", 1000, "Đồng II", _clock.UtcNow);
        // Chặn đưa trùng cùng 1 tài khoản vào hàng đợi
        Assert.Throws<RoomStateException>(() => engine.Enqueue(p1, "P1", "a", 1000, "Đồng II", _clock.UtcNow));

        // Lệch 220 MMR > biên ban đầu 100 -> chưa ghép ở t=0
        engine.Enqueue(p2, "P2", "a", 1220, "Bạc III", _clock.UtcNow);
        Assert.Empty(engine.TryMatchPairs(_clock.UtcNow));

        // Sau 30s -> biên mở rộng thành 100 + 3*50 = 250 >= 220 -> ghép thành công!
        var pairs = engine.TryMatchPairs(_clock.UtcNow.AddSeconds(30));
        Assert.Single(pairs);
        Assert.Equal(220, pairs[0].RatingDifference);
        Assert.Equal(0, engine.QueueCount);
    }

    [Fact]
    public void UT_TV2_08_MatchmakingEngine_CancelPreventsMatchingCancelledPlayer()
    {
        var engine = new MatchmakingEngine(_balance);
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        engine.Enqueue(p1, "P1", "a", 1000, "Đồng II", _clock.UtcNow);
        Assert.True(engine.Cancel(p1));
        engine.Enqueue(p2, "P2", "a", 1000, "Đồng II", _clock.UtcNow);

        Assert.Empty(engine.TryMatchPairs(_clock.UtcNow));
        Assert.Equal(1, engine.QueueCount);
    }

    [Fact]
    public void UT_TV2_09_PlayerRankElo_UpdatesRatingAndTierWithoutTouchingCardStats()
    {
        var acc = new PlayerAccount(Guid.NewGuid(), "student1", "hash", "Học sinh 1", _clock.UtcNow, _balance);
        Assert.Equal(1000, acc.Rank.Rating);
        Assert.Equal("Đồng II", acc.Rank.RankTier);

        var delta = acc.Rank.ApplyEloMatchResult(1200, actualScore: 1.0, _balance, _clock.UtcNow);
        Assert.True(delta > 16);
        Assert.True(acc.Rank.Rating > 1016);
    }

    [Fact]
    public void UT_TV2_10_PlayerProfile_ClampsAudioSettingsAndValidatesDisplayName()
    {
        var profile = new PlayerProfile("Học sinh A");
        profile.UpdateAudioSettings(new AudioSettingsDto(false, true, 1.8, -0.5));
        Assert.False(profile.AudioSettings.BgmEnabled);
        Assert.Equal(1.0, profile.AudioSettings.BgmVolume);
        Assert.Equal(0.0, profile.AudioSettings.SfxVolume);

        Assert.Throws<MatchRuleViolationException>(() => profile.UpdateProfile("A", "avatar-player"));
    }

    [Fact]
    public void UT_TV2_11_AiStrategies_EasyAndHard_ProduceLegalActionsWithin50MsWithoutCheating()
    {
        var deck = new FakeDeckProvider();
        var pub = new MatchEventPublisher();
        var engine = new RuleEngine(deck, new DeckValidator(), new DeckShuffler(), new SynthesisResolver(), new CombatResolver(), new EffectResolver(), new QuestionResolver(), new SeededRandomProvider(99), pub);
        var humanId = Guid.NewGuid();
        var aiId = Guid.NewGuid();
        var session = engine.StartStandardMatch(
            Guid.NewGuid(), null, MatchMode.PracticeAiHard,
            (humanId, "Bạn", "avatar-player", "Đồng II", 1000, false),
            (aiId, "AI Hard", "avatar-opponent", "Vàng I", 1650, true),
            GameRulesConfig.DefaultV22(), _clock.UtcNow, forcedFirstPlayerId: aiId);

        var aiView = session.ToSnapshotFor(aiId, _clock.UtcNow, engine.SynthesisResolver);
        // Xác minh dữ liệu đầu vào AI đã che bài tay đối thủ
        Assert.All(aiView.Opponent.Hand, h => Assert.Equal("HIDDEN", h.CardCode));

        var sw = Stopwatch.StartNew();
        var hardCmd = new HardAiStrategy().DecideNextAction(aiView, new SeededRandomProvider(1));
        var easyCmd = new EasyAiStrategy().DecideNextAction(aiView, new SeededRandomProvider(2));
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 50, $"AI vượt ngưỡng 50ms: {sw.ElapsedMilliseconds}ms");
        Assert.NotNull(hardCmd);
        Assert.NotNull(easyCmd);
        // Nước đi của AI Hard phải thực thi hợp lệ trong RuleEngine
        var executed = engine.ExecuteCommand(session, GameCommandFactory.FromDto(aiId, hardCmd), _clock.UtcNow);
        Assert.True(executed);
    }

    [Fact]
    public void UT_TV2_12_MatchEventPublisher_UnsubscribeAndClearStopNotifications()
    {
        var pub = new MatchEventPublisher();
        var spy = new SpyMatchObserver();
        pub.Subscribe(spy);

        var ev = new TurnChangedEvent(Guid.NewGuid(), Guid.NewGuid(), 2, Guid.NewGuid(), TurnPhase.Action, _clock.UtcNow, "Lượt 2");
        pub.Publish(ev);
        Assert.Single(spy.Events);

        pub.Unsubscribe(spy);
        pub.Publish(ev);
        Assert.Single(spy.Events);

        pub.Subscribe(spy);
        pub.ClearSubscribers();
        Assert.Equal(0, pub.SubscriberCount);
    }

    [Fact]
    public void UT_TV2_13_AiWinRateCalibration_EasyNear25Percent_HardNear65Percent()
    {
        var deck = new FakeDeckProvider();
        var rules = GameRulesConfig.DefaultV22();

        double RunSeries(IAiStrategy ai, int games, int seedBase)
        {
            var aiWins = 0;
            var draws = 0;
            for (var g = 0; g < games; g++)
            {
                var rng = new SeededRandomProvider(seedBase + g * 17);
                var engine = new RuleEngine(
                    deck, new DeckValidator(), new DeckShuffler(),
                    new SynthesisResolver(), new CombatResolver(), new EffectResolver(),
                    new QuestionResolver(), rng, new MatchEventPublisher());
                var clock = new ManualClockProvider(new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc));
                var humanId = Guid.NewGuid();
                var aiId = Guid.NewGuid();
                var session = engine.StartStandardMatch(
                    Guid.NewGuid(), null, MatchMode.PracticeAiHard,
                    (humanId, "HS", "avatar-player", "Đồng II", 1000, false),
                    (aiId, ai.DisplayNameVi, "avatar-opponent", "Vàng I", 1500, true),
                    rules, clock.UtcNow, forcedFirstPlayerId: humanId);

                for (var step = 0; step < 320 && session.Status == MatchStatus.InProgress; step++)
                {
                    var activeId = session.Turn.ActivePlayerId;
                    var view = session.ToSnapshotFor(activeId, clock.UtcNow, engine.SynthesisResolver);
                    CommandRequestDto cmd;
                    if (activeId == aiId)
                    {
                        cmd = ai.DecideNextAction(view, rng);
                    }
                    else
                    {
                        cmd = SimulateAverageStudentAction(view, session, rng);
                    }

                    try
                    {
                        engine.ExecuteCommand(session, GameCommandFactory.FromDto(activeId, cmd), clock.UtcNow);
                    }
                    catch (ChemistryGameException)
                    {
                        if (session.ActiveChallenge is { IsResolved: false })
                            engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), activeId, "A"), clock.UtcNow);
                        else
                            engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), activeId), clock.UtcNow);
                    }
                }

                if (session.Status != MatchStatus.Finished)
                {
                    // So LP khi đạt giới hạn lượt
                    if (session.Player2.LifePoints.CurrentLp > session.Player1.LifePoints.CurrentLp) aiWins++;
                    else if (session.Player2.LifePoints.CurrentLp == session.Player1.LifePoints.CurrentLp) draws++;
                }
                else if (session.WinnerPlayerId == aiId)
                {
                    aiWins++;
                }
                else if (session.WinnerPlayerId is null)
                {
                    draws++;
                }
            }
            return (aiWins + draws * 0.5) / games * 100.0;
        }

        var easyWinPct = RunSeries(new EasyAiStrategy(), 80, 1000);
        var hardWinPct = RunSeries(new HardAiStrategy(), 80, 5000);
        _output.WriteLine($"CALIBRATION: EasyAiWinRate={easyWinPct:F1}%, HardAiWinRate={hardWinPct:F1}%");

        Assert.InRange(easyWinPct, 12.0, 38.0);
        Assert.InRange(hardWinPct, 52.0, 78.0);
    }

    private static CommandRequestDto SimulateAverageStudentAction(MatchSnapshotDto view, MatchSession session, IRandomProvider rng)
    {
        if (view.CurrentPhase == TurnPhase.ChallengePending && view.ActiveChallenge is not null)
        {
            // Học sinh THCS trung bình trả lời đúng ~55% câu hỏi hóa học
            var key = rng.NextInt(0, 100) < 55 && session.ActiveChallenge is not null
                ? session.ActiveChallenge.CorrectDisplayKey
                : view.ActiveChallenge.ShuffledOptions[0].DisplayKey;
            return new CommandRequestDto { CommandType = GameCommandType.AnswerChallenge, SelectedOptionKey = key };
        }

        var me = view.Viewer;
        var opp = view.Opponent;
        var oppMonsters = opp.MonsterSlots.Where(s => s.Card is not null).Select(s => s.Card!).ToList();

        if (view.CurrentPhase == TurnPhase.Action)
        {
            if (me.LifePoints <= 4500 && me.ChallengesUsedThisTurn == 0 && me.ChallengesRemaining > 0 && rng.NextInt(0, 100) < 55)
                return new CommandRequestDto { CommandType = GameCommandType.ActivateChallenge, CardInstanceId = me.DedicatedChallengeCard?.InstanceId };

            var synth = view.AvailableSyntheses.Where(s => s.CanSynthesizeNow).OrderByDescending(s => s.BaseAtk).FirstOrDefault();
            if (synth is not null && rng.NextInt(0, 100) < 65)
            {
                var c = EasyAiStrategy.BuildSynthesisCommand(me, synth);
                if (c is not null) return c;
            }

            if (!me.ElementPlayedThisTurn && me.MonsterSlots.Any(s => s.Card is null))
            {
                var bestEl = me.Hand.Where(c => c.Category == CardCategory.Element).OrderByDescending(e => Math.Max(e.BaseAtk, e.BaseDef)).FirstOrDefault();
                if (bestEl is not null)
                {
                    var pos = bestEl.BaseAtk >= bestEl.BaseDef ? BattlePosition.Attack : BattlePosition.Defense;
                    return new CommandRequestDto { CommandType = GameCommandType.PlayElement, CardInstanceId = bestEl.InstanceId, PreferredPosition = pos };
                }
            }
        }

        if (view.TurnNumber >= 2 && me.AttacksUsedThisTurn < 1)
        {
            var atk = me.MonsterSlots.Where(s => s.Card is not null && s.Card.Position == BattlePosition.Attack && !s.Card.CannotAttackNextTurn)
                .Select(s => s.Card!).OrderByDescending(c => c.EffectiveAtk).FirstOrDefault();
            if (atk is not null)
            {
                if (oppMonsters.Count == 0)
                    return new CommandRequestDto { CommandType = GameCommandType.Attack, CardInstanceId = atk.InstanceId };
                var target = oppMonsters.Where(m => !(atk.SourceCardId == 4 && !m.IsFaceDown && m.SourceCardId == 26))
                    .OrderBy(t => t.IsFaceDown ? 600 : (t.Position == BattlePosition.Attack ? t.EffectiveAtk : t.EffectiveDef)).FirstOrDefault();
                if (target is not null)
                {
                    var tStat = target.IsFaceDown ? 600 : (target.Position == BattlePosition.Attack ? target.EffectiveAtk : target.EffectiveDef);
                    if (atk.EffectiveAtk >= tStat)
                        return new CommandRequestDto { CommandType = GameCommandType.Attack, CardInstanceId = atk.InstanceId, TargetCardInstanceId = target.InstanceId };
                }
            }
        }

        return new CommandRequestDto { CommandType = GameCommandType.EndTurn };
    }
}
