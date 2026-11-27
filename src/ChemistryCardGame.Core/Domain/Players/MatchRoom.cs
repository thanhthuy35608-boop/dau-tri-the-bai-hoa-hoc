using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Core.Domain.Players;

public sealed class RoomCode
{
    public string Value { get; }

    private RoomCode(string value)
    {
        Value = value;
    }

    public static RoomCode Parse(string raw, RuleConfig rules)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new RoomNotFoundException("Mã phòng không được để trống.");

        var normalized = raw.Trim().ToUpperInvariant();
        if (normalized.Length != rules.RoomCodeLength)
            throw new RoomNotFoundException($"Mã phòng phải gồm đúng {rules.RoomCodeLength} ký tự.");

        foreach (var ch in normalized)
        {
            if (!rules.RoomCodeAlphabet.Contains(ch))
                throw new RoomNotFoundException("Mã phòng chứa ký tự không hợp lệ.");
        }

        return new RoomCode(normalized);
    }

    public static RoomCode Generate(IRandomProvider random, RuleConfig rules)
    {
        var alphabet = rules.RoomCodeAlphabet;
        var chars = new char[rules.RoomCodeLength];
        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] = alphabet[random.NextInt(0, alphabet.Length)];
        }
        return new RoomCode(new string(chars));
    }

    public override string ToString() => Value;
}

public sealed class RoomParticipant
{
    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public string RankTier { get; }
    public int Rating { get; }
    public bool IsReady { get; private set; }
    public bool IsConnected { get; private set; }
    public bool IsAi { get; }
    public DateTimeOffset? DisconnectedAtUtc { get; private set; }

    public RoomParticipant(Guid playerId, string displayName, string avatarKey, string rankTier, int rating, bool isAi = false, bool isReady = false)
    {
        PlayerId = playerId;
        DisplayName = displayName;
        AvatarKey = avatarKey;
        RankTier = rankTier;
        Rating = rating;
        IsAi = isAi;
        IsReady = isReady;
        IsConnected = true;
    }

    public void SetReady(bool ready) => IsReady = ready;

    public void SetDisconnected(DateTimeOffset utcNow)
    {
        IsConnected = false;
        DisconnectedAtUtc = utcNow;
    }

    public void SetReconnected()
    {
        IsConnected = true;
        DisconnectedAtUtc = null;
    }

    public RoomParticipantDto ToDto() => new()
    {
        PlayerId = PlayerId,
        DisplayName = DisplayName,
        AvatarKey = AvatarKey,
        RankTier = RankTier,
        Rating = Rating,
        IsReady = IsReady,
        IsConnected = IsConnected,
        IsAi = IsAi
    };
}

public sealed class MatchRoom
{
    private readonly List<RoomParticipant> _participants = new();

    public Guid RoomId { get; }
    public RoomCode Code { get; }
    public Guid HostPlayerId { get; private set; }
    public RoomStatus Status { get; private set; }
    public MatchMode Mode { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset ExpiresAtUtc { get; }
    public Guid? MatchId { get; private set; }
    public IReadOnlyList<RoomParticipant> Participants => _participants.AsReadOnly();

    public MatchRoom(
        Guid roomId,
        RoomCode code,
        RoomParticipant host,
        MatchMode mode,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        RoomId = roomId;
        Code = code;
        HostPlayerId = host.PlayerId;
        Mode = mode;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        Status = RoomStatus.Waiting;
        _participants.Add(host);
    }

    public void Join(RoomParticipant guest, DateTimeOffset utcNow)
    {
        if (Status == RoomStatus.Closed || Status == RoomStatus.Completed)
            throw new RoomAccessDeniedException("Phòng đã đóng.");
        if (utcNow > ExpiresAtUtc && Status == RoomStatus.Waiting)
            throw new RoomNotFoundException("Phòng đã hết hạn.");
        if (_participants.Any(p => p.PlayerId == guest.PlayerId))
            throw new RoomAccessDeniedException("Bạn không thể tự tham gia lại phòng của chính mình.");
        if (_participants.Count >= 2 || Status != RoomStatus.Waiting)
            throw new RoomAccessDeniedException("Phòng đã đủ 2 người chơi.");

        _participants.Add(guest);
        Status = RoomStatus.Ready;
    }

    public void SetPlayerReady(Guid playerId, bool isReady)
    {
        if (Status != RoomStatus.Ready && Status != RoomStatus.Waiting)
            throw new RoomAccessDeniedException("Không thể đổi trạng thái sẵn sàng ở giai đoạn này.");

        var participant = _participants.FirstOrDefault(p => p.PlayerId == playerId)
            ?? throw new RoomAccessDeniedException("Người chơi không thuộc phòng này.");

        participant.SetReady(isReady);
    }

    public bool CanStartMatch()
    {
        return Status == RoomStatus.Ready
            && _participants.Count == 2
            && _participants.All(p => p.IsReady);
    }

    public void MarkMatchStarted(Guid matchId)
    {
        if (!CanStartMatch())
            throw new RoomAccessDeniedException("Cả hai người chơi cần sẵn sàng trước khi bắt đầu trận.");
        MatchId = matchId;
        Status = RoomStatus.Playing;
    }

    public void Leave(Guid playerId)
    {
        var existing = _participants.FirstOrDefault(p => p.PlayerId == playerId);
        if (existing is null)
            throw new RoomAccessDeniedException("Người chơi không thuộc phòng này.");

        if (Status == RoomStatus.Playing)
            throw new RoomAccessDeniedException("Không thể rời phòng trực tiếp khi đang đấu; hãy đầu hàng nếu muốn kết thúc trận.");

        _participants.Remove(existing);
        if (_participants.Count == 0)
        {
            Status = RoomStatus.Closed;
            return;
        }

        if (HostPlayerId == playerId)
            HostPlayerId = _participants[0].PlayerId;

        _participants[0].SetReady(false);
        Status = RoomStatus.Waiting;
    }

    public void MarkCompleted()
    {
        Status = RoomStatus.Completed;
    }

    public void Close()
    {
        Status = RoomStatus.Closed;
    }

    public RoomDto ToDto() => new()
    {
        RoomId = RoomId,
        RoomCode = Code.Value,
        HostPlayerId = HostPlayerId,
        Status = Status,
        Mode = Mode,
        CreatedAtUtc = CreatedAtUtc,
        ExpiresAtUtc = ExpiresAtUtc,
        MatchId = MatchId,
        Participants = _participants.Select(p => p.ToDto()).ToList()
    };
}
