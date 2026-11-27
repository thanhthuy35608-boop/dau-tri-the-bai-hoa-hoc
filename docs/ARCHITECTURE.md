# KIẾN TRÚC HỆ THỐNG – HÓA HỌC CHIẾN THUẬT

## 1. Tổng quan công nghệ & Lý do lựa chọn

Dựa trên kiểm tra SDK thực tế (`dotnet --info`: `.NET 8.0.425` LTS & `.NET 10.0.401`; `Python 3.14.4`), hệ thống sử dụng kiến trúc **Web Authoritative Client–Server**:

| Tầng / Thành phần | Công nghệ | Vai trò | Ràng buộc phụ thuộc |
|---|---|---|---|
| **Contracts** (`ChemistryCardGame.Contracts`) | Class Library `.NET 8` | Chứa Enum, ID Value Objects/DTOs, Event contracts, Interfaces giao tiếp TV1 ↔ TV2 | Không phụ thuộc bất kỳ tầng nào khác |
| **Core** (`ChemistryCardGame.Core`) | Class Library `.NET 8` thuần C# | Thực thể miền, Value Objects, Bất biến, `RuleEngine`, `TurnManager`, `CombatResolver`, `SynthesisResolver`, `EffectResolver`, `QuestionResolver`, `DeckShuffler`, `MatchmakingEngine`, GoF Patterns, `CustomExceptions` | Chỉ tham chiếu `Contracts`; **0 `using` ASP.NET Core, SignalR, EF Core, SQLite, UI** |
| **Application** (`ChemistryCardGame.Application`) | Class Library `.NET 8` | Use Case Orchestrators (`MatchService`, `RoomService`, `MatchmakingService`, `AuthService`, `DeckCatalogService`, `SaveLoadService`), Command Dispatch, Ports (`IPlayerRepository`, `IMatchRepository`, `ISaveStorage`, `IGameNotifier`, `IRandomProvider`, `IClock`) | Tham chiếu `Core`, `Contracts` |
| **Infrastructure** (`ChemistryCardGame.Infrastructure`) | Class Library `.NET 8` | `AppDbContext` (EF Core + SQLite), Repositories, `JsonCatalogLoader`, `JsonSaveStorage`, `CryptoRandomProvider`, `SystemClock`, `PasswordHasher` | Tham chiếu `Application`, `Core`, `Contracts` |
| **WebApi** (`ChemistryCardGame.WebApi`) | ASP.NET Core 8 + SignalR | REST Controllers (Auth, Profile, Deck, MatchHistory, SaveLoad, Settings), `MatchHub` (SignalR), `MatchTimerHostedService`, `AiTurnRunner`, Composition Root (DI) | Tham chiếu `Application`, `Infrastructure`, `Contracts` (chỉ đăng ký concrete ở DI) |
| **Client** (`ChemistryCardGame.Client`) | React + TypeScript + Vite | Giao diện bám sát Figma, SignalR client, `AudioManager` (BGM/SFX + localStorage), state renderer thuần túy (0 luật game trong UI) | Giao tiếp qua REST + SignalR DTOs |

**Lưu ý môi trường:** Hiện máy chưa cài Node.js/npm trong `PATH` (`docs/OPEN_QUESTIONS.md` M-01). Cần cài Node.js LTS ở đầu Giai đoạn B để build `ChemistryCardGame.Client`; toàn bộ backend (`Core`, `Application`, `Infrastructure`, `WebApi`, `Tests`) biên dịch và kiểm thử độc lập ngay trên `.NET 8.0 SDK` hiện có.

---

## 2. Cấu trúc thư mục Solution

```text
ChemistryCardGame.sln
├── .gitignore
├── .env.example
├── README.md
├── data/
│   ├── cards.json                  # 48 định nghĩa thẻ (35 chuẩn + 13 dự phòng) theo Excel V2.2
│   ├── standard_deck_v2_2.json     # Danh sách chính xác 40 Main + 20 Extra
│   ├── questions_v2_2.json         # 12 câu hỏi Ngân hàng câu hỏi + khóa gắn thẻ
│   ├── rules_v2_2.json             # Hằng số luật V2.2 (LP=4000/5000, 60s, 30m, 20s, slots...)
│   └── balance_config.json         # Thông số cân bằng & trọng số AI/Matchmaking
├── src/
│   ├── ChemistryCardGame.Contracts/
│   ├── ChemistryCardGame.Core/
│   ├── ChemistryCardGame.Application/
│   ├── ChemistryCardGame.Infrastructure/
│   ├── ChemistryCardGame.WebApi/
│   └── ChemistryCardGame.Client/
├── tests/
│   ├── ChemistryCardGame.Core.Tests/
│   ├── ChemistryCardGame.Application.Tests/
│   └── ChemistryCardGame.IntegrationTests/
└── docs/
    ├── PLAN.md
    ├── ARCHITECTURE.md
    ├── TEAM_WORK_SPLIT.md
    ├── checklist-mapping.md
    ├── OPEN_QUESTIONS.md
    ├── design-audit.md
    └── UML/
```

---

## 3. Sơ đồ kiến trúc phân tầng & ranh giới TV1 – TV2

```text
+-----------------------------------------------------------------------+
|                       PRESENTATION (Client + WebApi)                  |
|  React+TS+Vite (UI, AudioManager)  <--->  REST Controllers & MatchHub |
+-----------------------------------+-----------------------------------+
                                    | Calls Use Cases / Subscribes Events
                                    v
+-----------------------------------------------------------------------+
|                        APPLICATION (Use Cases & Ports)                |
|  TV1: MatchCommandHandler          |  TV2: Auth/Room/Matchmaking/Deck |
|  Ports: IPlayerRepository, IMatchRepository, ISaveStorage, IClock...  |
+--------------------+----------------------------------+---------------+
                     |                                  |
                     v                                  v
+-----------------------------------------------------------------------+
|                     CORE (Pure C# Domain & Rules)                     |
|  TV1: RuleEngine, TurnManager,     |  TV2: DeckCatalog, DeckValidator |
|       CombatResolver, Synthesis,   |       DeckShuffler, MatchRoom,   |
|       EffectResolver, DuelBoard    |       MatchmakingQueue, AI       |
|  Bridge Patterns: IMatchActionCommand, IMatchEventPublisher, ICard    |
+------------------------------------+----------------------------------+
                                     ^
                                     | Implements Ports
+------------------------------------+----------------------------------+
|                  INFRASTRUCTURE (Persistence & IO)                    |
|  SQLite/EF Core Repositories, JsonSaveStorage, JsonCatalogLoader,     |
|  CryptoRandomProvider, SignalRGameNotifier                            |
+-----------------------------------------------------------------------+
```

**Nguyên tắc không phụ thuộc vòng:**
- `Core` không tham chiếu `Application`, `Infrastructure`, `WebApi`.
- Trong `Core`, phân hệ TV1 và TV2 giao tiếp qua Interface/Domain Events (`ICardEffectStrategy`, `IMatchActionCommand`, `IMatchEventPublisher`, `IDeckCatalog`, `IRandomProvider`, `IAiStrategy`), tuyệt đối không gọi trực tiếp lớp cụ thể nội bộ của phân hệ còn lại.
- Tầng `WebApi` đóng vai trò **Composition Root** duy nhất kết nối các implementation thực (SQLite, JSON, SignalR, CryptoRandom, Factories).

---

## 4. Mô hình tương tác Player – Room – Match – Deck (Server Authoritative)

### 4.1. Người chơi & Tài khoản (`PlayerAccount`, `PlayerProfile`, `PlayerRank`, `PlayerStats`)
- `PlayerId` (`Guid`), `Username` (unique), `DisplayName`, `PasswordHash` (PBKDF2/ASP.NET PasswordHasher — không lưu plaintext), `AvatarKey`, `CreatedAt`, `LastSeenAt`.
- `PlayerRank` (`Tier`, `Rating`, `Points`): **chỉ phục vụ ghép trận và hiển thị thành tích**, bất biến tách biệt hoàn toàn với `LifePointManager` và `CombatResolver` (không bao giờ cộng ATK/DEF/LP).
- `PlayerStats`: `TotalMatches`, `Wins`, `Losses`, `Draws`, `RecentMatchIds`.
- `PlayerPresenceState`: `Offline | Online | Queuing | InRoom | InMatch`.
- Xác thực bằng JWT/Session token có thời hạn; mọi endpoint/Hub kiểm tra `PlayerId` từ token, không tin `playerId` do client tự truyền.

### 4.2. Phòng đấu & Mã phòng (`MatchRoom`, `RoomCode`)
- Tách bạch 4 định danh: `RoomId` (`Guid`), `RoomCode` (mặc định 6 ký tự `[A-HJ-NP-Z2-9]`, loại `O/0/I/1`, cấu hình được), `MatchId` (`Guid`), `PlayerId` (`Guid`), và `ConnectionId` (SignalR tạm thời).
- Vòng đời `MatchRoom`:
  1. Host A tạo phòng → `RoomStatus.Waiting`, sinh `RoomCode` duy nhất, `ExpiresAt` cấu hình được (mặc định 15 phút).
  2. Player B nhập `RoomCode` → Server kiểm tra: mã tồn tại, chưa hết hạn, không phải `HostPlayerId`, chưa đủ 2 người, Player B không đang ở phòng/trận khác.
  3. Đủ 2 người → chuyển `Waiting → Ready`. Khi cả 2 xác nhận `SetReady(true)` → tạo `MatchSession`, gán `StandardDeckV2_2`, xáo độc lập cho A và B, rút 5 lá mỗi người, chọn ngẫu nhiên người đi trước, chuyển phòng → `Playing`.
  4. Kết thúc trận → lưu `MatchHistoryEntry`, cập nhật `PlayerStats`/`PlayerRank`, phòng → `Completed`/`Closed`.
  5. Mất kết nối/Reconnect: giữ slot trong `ReconnectGraceSeconds` (mặc định 45s, cấu hình được) trong khi đồng hồ lượt 60s và đồng hồ trận 30 phút phía server vẫn chạy đúng luật V2.2.

### 4.3. Ghép trận nhanh (`MatchmakingQueue`, `MatchmakingTicket`)
- Mỗi người chơi tối đa 1 `MatchmakingTicket` đang `Active`.
- Hàng đợi ghép theo cặp dựa trên `|RatingA - RatingB| <= BaseWindow + WaitSeconds * ExpansionRate` (cấu hình trong `balance_config.json`), xử lý đồng bộ bằng lock/atomic dequeue để chống ghép trùng hoặc race condition khi hủy tìm trận đồng thời.
- Ghép thành công → tự động tạo `MatchRoom` (mode `QuickMatch`) và phát sự kiện SignalR cho cả 2 client.

### 4.4. Ván đấu (`MatchSession`, `DuelBoard`, `PlayerMatchState`, `TurnManager`)
- `MatchSession` quản lý: `MatchId`, `RoomId?`, `MatchMode` (`QuickMatch`, `PrivateRoom`, `PracticeAiEasy`, `PracticeAiHard`), `MatchStatus`, `StartedAt`, `MatchDeadline` (+30 phút), `TurnNumber`, `TurnDeadline` (+60 giây), `ActivePlayerId`, `TurnPhase` (`Draw`, `Action`, `Battle`, `Ended`), `Version` (tăng đơn điệu mỗi thay đổi), `ProcessedActionIds` (chống gửi trùng `ActionId`), `ActionLog`.
- Mỗi người chơi (`PlayerMatchState`) có:
  - `LifePoints` (`0 <= LP <= 5000`, khởi đầu `4000`).
  - `MainDeck` (stack/list ẩn phía server, 40 `CardInstance`).
  - `Hand` (`CardInstance` rút từ `MainDeck`, khởi đầu 5).
  - `ExtraDeck` (20 `CardInstance` truy xuất theo công thức).
  - `MonsterZones` (`FieldSlot[5]`: chứa tối đa 5 Nguyên tố hoặc Hợp chất ở thế `Attack`/`Defense`).
  - `SpellTrapZones` (`FieldSlot[2]`: chứa tối đa 2 Phép/Bẫy úp hoặc đang kích hoạt).
  - `Graveyard` (`List<CardInstance>`).
  - Bộ đếm giới hạn lượt/trận: `ElementsPlacedThisTurn` (tối đa 1), `SpellsOrTrapsActivatedThisTurn` (tối đa 1), `ChallengesUsedThisTurn` (tối đa 1), `ChallengesUsedInMatch` (tối đa 3), `HeatingUnlockedThisTurn` (bool), `ActiveChallenge` (20s timer nằm trong 60s lượt), `SacrificeLogs` (phục vụ `Điện phân` & xem lại trận).
- **Bảo mật dữ liệu client (Projection):** Server gửi `MatchViewDto` riêng cho từng `PlayerId`: che danh sách/thứ tự `MainDeck`, che mặt bài trên tay và bài úp của đối thủ (trừ khi đã lật bởi hiệu ứng `Quỳ tím`), và **không bao giờ gửi `CorrectOptionIndex` của câu hỏi Thử Thách trước khi người chơi khóa đáp án**.

### 4.5. Bộ bài chuẩn & Thư viện thẻ (`DeckCatalog`, `StandardDeckValidator`)
- Nạp từ `data/cards.json` và `data/standard_deck_v2_2.json`.
- Trong chế độ chuẩn (`Standard 1v1`), `StandardDeckValidator` ép cứng đúng 40 lá Main + 20 lá Extra từng bản sao theo Excel V2.2; server luôn cấp deck chuẩn từ catalog chứ không tin payload deck từ client.
- 13 lá `Ngoài bộ chuẩn / dự phòng` (`qty = 0`) được hiển thị trong Thư viện thẻ với nhãn `"Thẻ dự phòng / Phiên bản mở rộng"`, bị từ chối nếu đưa vào trận chuẩn.

---

## 5. Cây `CustomException` & Bảo vệ bất biến (Invariants)

**Cây ngoại lệ kế thừa `DomainException` (hoặc `ChemistryGameException`):**
- `InvalidCardDataException` (dữ liệu JSON thẻ/câu hỏi sai hoặc thiếu trường)
- `InvalidDeckException` (deck không đủ 40/20 hoặc chứa thẻ ngoài bộ chuẩn)
- `RoomNotFoundException` / `RoomAccessDeniedException` (mã phòng sai, hết hạn, đầy, tự join)
- `MatchRuleViolationException` (hành động sai pha, ngoài lượt, hết quota, thiếu nguyên liệu, sai mục tiêu)
- `DuplicateActionException` (gửi lại `ActionId` đã xử lý)
- `SaveCorruptedException` (JSON lưu trận hỏng, sai version, sai checksum/thiếu trường bắt buộc)

**Bất biến miền bắt buộc (Invariant Guards):**
1. `0 <= LifePoints <= 5000` (clamp max 5000 khi hồi LP, clamp min 0 khi nhận sát thương và kích hoạt kết thúc trận ngay).
2. `FieldSlots.Count == 5` cho Nguyên tố/Hợp chất và `SpellTrapSlots.Count == 2` cho Phép/Bẫy.
3. Collection công khai luôn bọc `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>`; mọi thay đổi đi qua method có guard kiểm tra trạng thái.
4. Không tồn tại `catch {}` rỗng; mọi lỗi đều được log và chuyển thành thông báo tiếng Việt thân thiện cho client.

---

## 6. Sơ đồ luồng Save/Load & Replay sạch trạng thái

- **Save Snapshot (`GameStateSnapshotDto`):** Tuần tự hóa đầy đủ phiên bản schema (`SchemaVersion = "2.2.0"`), trạng thái `MatchSession` (TV1) + thông tin `MatchRoom`/người chơi/settings (TV2). Lưu trên server (SQLite/JSON file qua `ISaveStorage`) và hỗ trợ xuất/nhập JSON để kiểm thử Round-Trip và kiểm thử file hỏng.
- **Replay / Rematch:** Tạo `MatchId` mới, sinh lại `CardInstanceId` mới cho 60 lá × 2 người, reset toàn bộ `TurnManager`, `EffectResolver`, timers, `ProcessedActionIds`, hủy đăng ký listener cũ trước khi gắn session mới — đảm bảo 0 rò rỉ dữ liệu từ ván cũ.
