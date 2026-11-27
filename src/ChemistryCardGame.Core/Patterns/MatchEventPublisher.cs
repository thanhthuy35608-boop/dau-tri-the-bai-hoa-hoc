using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Patterns;

/// <summary>
/// Observer Pattern Subject bridging TV1 (RuleEngine/MatchSession) to TV2 (SignalR/History/Audio)
/// without Core depending on Infrastructure or UI.
/// </summary>
public sealed class MatchEventPublisher : IMatchEventPublisher
{
    private readonly List<IMatchEventObserver> _observers = new();

    public void Subscribe(IMatchEventObserver observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void Unsubscribe(IMatchEventObserver observer)
    {
        _observers.Remove(observer);
    }

    public void Publish(MatchDomainEvent domainEvent)
    {
        foreach (var observer in _observers.ToList())
        {
            observer.OnMatchEvent(domainEvent);
        }
    }
}
