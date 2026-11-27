using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Domain.Match;
using ChemistryCardGame.Core.Domain.Players;

namespace ChemistryCardGame.Application.Ports;

public interface IPlayerRepository
{
    Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default);
    Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task AddAsync(PlayerAccount account, CancellationToken ct = default);
    Task UpdateAsync(PlayerAccount account, CancellationToken ct = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 20, CancellationToken ct = default);
}

public interface IMatchRepository
{
    Task SaveHistoryAsync(MatchHistoryDetailDto detail, CancellationToken ct = default);
    Task<IReadOnlyList<MatchHistorySummaryDto>> GetPlayerHistoryAsync(Guid playerId, int limit = 20, CancellationToken ct = default);
    Task<MatchHistoryDetailDto?> GetHistoryDetailAsync(Guid matchId, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string rawPassword);
    bool Verify(string rawPassword, string passwordHash);
}

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAtUtc) CreateToken(PlayerAccount account);
}

public interface IMatchSessionStore
{
    void SaveRoom(MatchRoom room);
    MatchRoom? GetRoomById(Guid roomId);
    MatchRoom? GetRoomByCode(string roomCode);
    MatchRoom? FindActiveRoomForPlayer(Guid playerId);
    IReadOnlyList<MatchRoom> GetAllRooms();

    void SaveMatch(MatchSession session);
    MatchSession? GetMatch(Guid matchId);
    MatchSession? FindActiveMatchForPlayer(Guid playerId);
    IReadOnlyList<MatchSession> GetActiveMatches();
    void RemoveMatch(Guid matchId);

    void EnqueueTicket(MatchmakingTicket ticket);
    MatchmakingTicket? GetActiveTicketForPlayer(Guid playerId);
    IReadOnlyList<MatchmakingTicket> GetActiveTickets();
}
