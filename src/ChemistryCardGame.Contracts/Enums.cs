namespace ChemistryCardGame.Contracts;

public enum CardCategory
{
    Element,
    Compound,
    Spell,
    Trap,
    Balance,
    Challenge
}

public enum DeckArea
{
    MainDeck,
    ExtraDeck
}

public enum CardZone
{
    MainDeck,
    Hand,
    MonsterField,
    SpellTrapField,
    Graveyard,
    ExtraDeck
}

public enum CardPosition
{
    Attack,
    Defense,
    FaceDown,
    FaceUp
}

public enum TurnPhase
{
    Draw,
    Action,
    Battle,
    Ended
}

public enum MatchMode
{
    QuickMatch,
    PrivateRoom,
    PracticeAiEasy,
    PracticeAiHard
}

public enum MatchStatus
{
    Preparing,
    Playing,
    Completed,
    Cancelled
}

public enum MatchEndReason
{
    LifePointsZero,
    DeckOut,
    TimeLimitReached,
    Forfeit,
    DisconnectTimeout
}

public enum RoomStatus
{
    Waiting,
    Ready,
    Playing,
    Completed,
    Closed
}

public enum PlayerPresence
{
    Offline,
    Online,
    Queuing,
    InRoom,
    InMatch
}

public enum TicketStatus
{
    Active,
    Matched,
    Cancelled,
    Expired
}

public enum MatchActionType
{
    PlaceElement,
    ChangePosition,
    SynthesizeCompound,
    ActivateSpell,
    SetTrap,
    ActivateChallenge,
    AnswerChallenge,
    Attack,
    AdvanceToBattle,
    EndTurn,
    UseNaohNeutralize,
    ActivateBoardEffect,
    Forfeit
}
