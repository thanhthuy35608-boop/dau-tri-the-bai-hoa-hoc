using System.Collections.Concurrent;
using System.Security.Cryptography;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;

namespace ChemistryCardGame.Infrastructure.Runtime;

public sealed class InMemoryMatchSessionStore : IMatchSessionStore
{
    private readonly ConcurrentDictionary<Guid, MatchRoom> _roomsById = new();
    private readonly ConcurrentDictionary<string, Guid> _roomIdByCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, MatchSession> _matches = new();
    private readonly ConcurrentDictionary<Guid, MatchmakingTicket> _tickets = new();

    public void SaveRoom(MatchRoom room)
    {
        _roomsById[room.RoomId] = room;
        _roomIdByCode[room.Code.Value] = room.RoomId;
    }

    public MatchRoom? GetRoomById(Guid roomId) => _roomsById.TryGetValue(roomId, out var r) ? r : null;

    public MatchRoom? GetRoomByCode(string roomCode)
    {
        if (!_roomIdByCode.TryGetValue(roomCode.Trim().ToUpperInvariant(), out var id))
            return null;
        return GetRoomById(id);
    }

    public MatchRoom? FindActiveRoomForPlayer(Guid playerId)
        => _roomsById.Values.FirstOrDefault(r =>
            r.Status is RoomStatus.Waiting or RoomStatus.Ready or RoomStatus.Playing &&
            r.Participants.Any(p => p.PlayerId == playerId));

    public IReadOnlyList<MatchRoom> GetAllRooms() => _roomsById.Values.ToList().AsReadOnly();

    public void SaveMatch(MatchSession session) => _matches[session.MatchId] = session;

    public MatchSession? GetMatch(Guid matchId) => _matches.TryGetValue(matchId, out var m) ? m : null;

    public MatchSession? FindActiveMatchForPlayer(Guid playerId)
        => _matches.Values.FirstOrDefault(m =>
            m.Status == MatchStatus.Playing &&
            (m.PlayerA.PlayerId == playerId || m.PlayerB.PlayerId == playerId));

    public IReadOnlyList<MatchSession> GetActiveMatches()
        => _matches.Values.Where(m => m.Status == MatchStatus.Playing).ToList().AsReadOnly();

    public void RemoveMatch(Guid matchId) => _matches.TryRemove(matchId, out _);

    public void EnqueueTicket(MatchmakingTicket ticket) => _tickets[ticket.TicketId] = ticket;

    public MatchmakingTicket? GetActiveTicketForPlayer(Guid playerId)
        => _tickets.Values.FirstOrDefault(t => t.PlayerId == playerId && t.Status == TicketStatus.Active);

    public IReadOnlyList<MatchmakingTicket> GetActiveTickets()
        => _tickets.Values.Where(t => t.Status == TicketStatus.Active).ToList().AsReadOnly();
}

public sealed class CryptoRandomProvider : IRandomProvider
{
    public int NextInt(int minInclusive, int maxExclusive)
        => RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 50_000;

    public string Hash(string rawPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public bool Verify(string rawPassword, string passwordHash)
    {
        var parts = passwordHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out int iters))
            return false;

        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, iters, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
