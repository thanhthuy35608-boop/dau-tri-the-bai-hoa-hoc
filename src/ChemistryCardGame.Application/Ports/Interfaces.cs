using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Ai;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Gameplay;
using ChemistryCardGame.Core.Players;

namespace ChemistryCardGame.Application.Ports;

public interface IGameDataCatalog : IDeckProvider
{
    GameRulesConfig Rules { get; }
    BalanceConfig Balance { get; }
    StandardDeckDto StandardDeckDto { get; }
    IReadOnlyList<KnowledgeTopicDto> KnowledgeTopics { get; }
}

public interface IPlayerRepository
{
    Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default);
    Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task AddAsync(PlayerAccount account, CancellationToken ct = default);
    Task UpdateAsync(PlayerAccount account, CancellationToken ct = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int limit = 50, CancellationToken ct = default);
}

public interface IMatchHistoryRepository
{
    Task AddAsync(MatchHistoryEntryDto entry, string actionLogJson, CancellationToken ct = default);
    Task<IReadOnlyList<MatchHistoryEntryDto>> GetByPlayerIdAsync(Guid playerId, int limit = 30, CancellationToken ct = default);
    Task<(MatchHistoryEntryDto Entry, IReadOnlyList<ActionLogEntryDto> Logs)?> GetDetailAsync(Guid matchId, CancellationToken ct = default);
}

public interface ISaveStorage
{
    Task<SavedMatchSummaryDto> SaveAsync(MatchSaveStateDto saveState, CancellationToken ct = default);
    Task<MatchSaveStateDto> LoadAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default);
    Task<IReadOnlyList<SavedMatchSummaryDto>> ListByOwnerAsync(Guid ownerPlayerId, CancellationToken ct = default);
    Task DeleteAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string plainPassword);
    bool Verify(string plainPassword, string storedHash);
}

public interface ITokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) Generate(PlayerAccount account);
}

public interface IRealtimeMatchNotifier
{
    Task NotifyMatchUpdatedAsync(Guid matchId, Guid player1Id, Guid player2Id, MatchSnapshotDto p1Snapshot, MatchSnapshotDto p2Snapshot, CancellationToken ct = default);
    Task NotifyRoomUpdatedAsync(RoomSnapshotDto room, CancellationToken ct = default);
    Task NotifyMatchFoundAsync(Guid playerId, RoomSnapshotDto room, Guid matchId, CancellationToken ct = default);
}

public interface IAiStrategyFactory
{
    IAiStrategy Resolve(MatchMode mode);
    void Register(string key, IAiStrategy strategy);
    IReadOnlyList<string> GetRegisteredKeys();
}
