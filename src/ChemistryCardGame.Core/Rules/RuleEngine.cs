using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Domain.Cards;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;
using ChemistryCardGame.Core.Exceptions;
using ChemistryCardGame.Core.Patterns;

namespace ChemistryCardGame.Core.Rules;

public interface IRuleEngine
{
    MatchSession CreateMatch(
        Guid matchId,
        Guid? roomId,
        string? roomCode,
        MatchMode mode,
        RoomParticipant participantA,
        RoomParticipant participantB,
        DateTimeOffset nowUtc);

    string ExecuteAction(MatchSession session, Guid actorPlayerId, ActionRequestDto request, DateTimeOffset nowUtc);
    void TickTimeouts(MatchSession session, DateTimeOffset nowUtc);
}

public sealed class RuleEngine : IRuleEngine
{
    private readonly DeckCatalog _catalog;
    private readonly StandardDeckValidator _deckValidator;
    private readonly IDeckShuffler _deckShuffler;
    private readonly SynthesisResolver _synthesisResolver;
    private readonly CombatResolver _combatResolver;
    private readonly EffectResolver _effectResolver;
    private readonly QuestionResolver _questionResolver;
    private readonly TurnManager _turnManager;
    private readonly IMatchEventPublisher _eventPublisher;
    private readonly IRandomProvider _random;
    private readonly Dictionary<MatchActionType, IMatchActionCommand> _commands;

    public RuleEngine(
        DeckCatalog catalog,
        StandardDeckValidator deckValidator,
        IDeckShuffler deckShuffler,
        SynthesisResolver synthesisResolver,
        CombatResolver combatResolver,
        EffectResolver effectResolver,
        QuestionResolver questionResolver,
        TurnManager turnManager,
        IMatchEventPublisher eventPublisher,
        IRandomProvider random)
    {
        _catalog = catalog;
        _deckValidator = deckValidator;
        _deckShuffler = deckShuffler;
        _synthesisResolver = synthesisResolver;
        _combatResolver = combatResolver;
        _effectResolver = effectResolver;
        _questionResolver = questionResolver;
        _turnManager = turnManager;
        _eventPublisher = eventPublisher;
        _random = random;

        var commandList = new IMatchActionCommand[]
        {
            new PlaceElementCommand(),
            new ChangePositionCommand(),
            new SynthesizeCompoundCommand(),
            new ActivateSpellCommand(),
            new SetTrapCommand(),
            new ActivateBoardEffectCommand(),
            new ActivateChallengeCommand(),
            new AnswerChallengeCommand(),
            new AttackCommand(),
            new AdvanceToBattleCommand(),
            new EndTurnCommand(),
            new ForfeitCommand()
        };
        _commands = commandList.ToDictionary(c => c.ActionType);
    }

    public MatchSession CreateMatch(
        Guid matchId,
        Guid? roomId,
        string? roomCode,
        MatchMode mode,
        RoomParticipant participantA,
        RoomParticipant participantB,
        DateTimeOffset nowUtc)
    {
        var (mainA, extraA) = _catalog.CreateStandardInstancesForPlayer(participantA.PlayerId);
        var (mainB, extraB) = _catalog.CreateStandardInstancesForPlayer(participantB.PlayerId);

        _deckValidator.Validate(mainA, extraA, _catalog.StandardDeck, _catalog.Rules);
        _deckValidator.Validate(mainB, extraB, _catalog.StandardDeck, _catalog.Rules);

        var shuffledA = _deckShuffler.Shuffle(mainA, _random);
        var shuffledB = _deckShuffler.Shuffle(mainB, _random);

        var stateA = new PlayerMatchState(
            participantA.PlayerId, participantA.DisplayName, participantA.AvatarKey, participantA.RankTier, participantA.Rating, participantA.IsAi,
            _catalog.Rules, shuffledA, extraA);
        var stateB = new PlayerMatchState(
            participantB.PlayerId, participantB.DisplayName, participantB.AvatarKey, participantB.RankTier, participantB.Rating, participantB.IsAi,
            _catalog.Rules, shuffledB, extraB);

        for (int i = 0; i < _catalog.Rules.InitialHandSize; i++)
        {
            stateA.DrawTopCard();
            stateB.DrawTopCard();
        }

        Guid firstPlayerId = _random.NextInt(0, 2) == 0 ? participantA.PlayerId : participantB.PlayerId;
        var session = new MatchSession(matchId, roomId, roomCode, mode, stateA, stateB, firstPlayerId, nowUtc, _catalog.Rules);
        session.AppendLog(firstPlayerId, $"Trận đấu bắt đầu! {(firstPlayerId == stateA.PlayerId ? stateA.DisplayName : stateB.DisplayName)} đi trước (bỏ qua rút bài lượt 1).", nowUtc);

        _eventPublisher.Publish(new MatchStartedEvent(matchId, session.Version, nowUtc, firstPlayerId));
        return session;
    }

    public string ExecuteAction(MatchSession session, Guid actorPlayerId, ActionRequestDto request, DateTimeOffset nowUtc)
    {
        TickTimeouts(session, nowUtc);
        if (session.Status != MatchStatus.Playing)
            throw new MatchRuleViolationException("Trận đấu đã kết thúc.");

        var actionType = request.ActionType == MatchActionType.UseNaohNeutralize
            ? MatchActionType.ActivateBoardEffect
            : request.ActionType;

        session.EnsureActionAuthorized(actorPlayerId, request.ActionId);
        _turnManager.GuardAction(session, actorPlayerId, actionType);

        if (!_commands.TryGetValue(actionType, out var command))
            throw new MatchRuleViolationException($"Hành động {actionType} chưa được hỗ trợ.");

        var ctx = new CommandExecutionContext(
            session,
            actorPlayerId,
            request,
            _catalog,
            _synthesisResolver,
            _combatResolver,
            _effectResolver,
            _questionResolver,
            _turnManager,
            _eventPublisher,
            _random,
            nowUtc);

        string summary = command.Execute(ctx);
        session.AppendLog(actorPlayerId, summary, nowUtc);
        session.IncrementVersion();

        if (session.Status == MatchStatus.Completed && session.EndReason is not null)
        {
            _eventPublisher.Publish(new MatchEndedEvent(
                session.MatchId, session.Version, nowUtc, session.WinnerPlayerId, session.EndReason.Value));
        }

        return summary;
    }

    public void TickTimeouts(MatchSession session, DateTimeOffset nowUtc)
    {
        if (session.Status != MatchStatus.Playing)
            return;

        if (nowUtc >= session.MatchDeadlineUtc)
        {
            session.CompleteByMatchTimeout(nowUtc);
            _eventPublisher.Publish(new MatchEndedEvent(
                session.MatchId, session.Version, nowUtc, session.WinnerPlayerId, MatchEndReason.TimeLimitReached));
            return;
        }

        if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsAnswered && nowUtc >= session.ActiveChallenge.ExpiresAtUtc)
        {
            session.ActiveChallenge.ForceTimeout();
            session.AppendLog(session.ActiveChallenge.OwnerPlayerId, "Hết 20 giây câu hỏi Thử Thách (tính sai, không cộng LP).", nowUtc);
            session.IncrementVersion();
        }

        if (nowUtc >= session.TurnDeadlineUtc)
        {
            if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsAnswered)
                session.ActiveChallenge.ForceTimeout();

            session.AdvanceTurn(nowUtc, _catalog.Rules);
            session.IncrementVersion();
            _eventPublisher.Publish(new TurnChangedEvent(
                session.MatchId, session.Version, nowUtc, session.TurnNumber, session.ActivePlayerId, session.CurrentPhase));
        }
    }
}
