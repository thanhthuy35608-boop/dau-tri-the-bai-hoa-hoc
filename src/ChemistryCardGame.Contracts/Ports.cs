namespace ChemistryCardGame.Contracts;

public interface IRandomProvider
{
    int NextInt(int minInclusive, int maxExclusive);
}

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IMatchEventObserver
{
    void OnMatchEvent(MatchDomainEvent domainEvent);
}

public interface IMatchEventPublisher
{
    void Subscribe(IMatchEventObserver observer);
    void Unsubscribe(IMatchEventObserver observer);
    void Publish(MatchDomainEvent domainEvent);
}

public interface ISaveStorage
{
    Task SaveAsync(string saveKey, GameStateSnapshotDto snapshot, CancellationToken cancellationToken = default);
    Task<GameStateSnapshotDto> LoadAsync(string saveKey, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string saveKey, CancellationToken cancellationToken = default);
}

public interface ICardCatalogProvider
{
    IReadOnlyList<CardDataDto> GetAllCards();
    StandardDeckConfig GetStandardDeckConfig();
    IReadOnlyList<QuestionDataDto> GetQuestions();
    RuleConfig GetRuleConfig();
    BalanceConfig GetBalanceConfig();
}

public interface IGameNotifier
{
    Task NotifyMatchUpdatedAsync(Guid matchId, MatchViewDto viewForPlayerA, MatchViewDto viewForPlayerB, MatchDomainEvent? domainEvent = null);
    Task NotifyRoomUpdatedAsync(RoomDto room);
    Task NotifyMatchFoundAsync(Guid playerAId, Guid playerBId, RoomDto room);
}
