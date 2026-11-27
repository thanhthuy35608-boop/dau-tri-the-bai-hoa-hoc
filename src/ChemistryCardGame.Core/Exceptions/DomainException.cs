namespace ChemistryCardGame.Core.Exceptions;

/// <summary>
/// Base exception for all domain and rule validation errors across TV1 and TV2.
/// </summary>
public abstract class DomainException : Exception
{
    public string ErrorCode { get; }

    protected DomainException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}

public sealed class InvalidCardDataException : DomainException
{
    public InvalidCardDataException(string message)
        : base("INVALID_CARD_DATA", message) { }
}

public sealed class InvalidDeckException : DomainException
{
    public InvalidDeckException(string message)
        : base("INVALID_DECK", message) { }
}

public sealed class RoomNotFoundException : DomainException
{
    public RoomNotFoundException(string message)
        : base("ROOM_NOT_FOUND", message) { }
}

public sealed class RoomAccessDeniedException : DomainException
{
    public RoomAccessDeniedException(string message)
        : base("ROOM_ACCESS_DENIED", message) { }
}

public sealed class MatchRuleViolationException : DomainException
{
    public MatchRuleViolationException(string message)
        : base("MATCH_RULE_VIOLATION", message) { }
}

public sealed class DuplicateActionException : DomainException
{
    public DuplicateActionException(string message)
        : base("DUPLICATE_ACTION", message) { }
}

public sealed class SaveCorruptedException : DomainException
{
    public SaveCorruptedException(string message, Exception? innerException = null)
        : base("SAVE_CORRUPTED", message, innerException) { }
}
