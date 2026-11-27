# PHÂN CÔNG CÔNG VIỆC TV1 – TV2, LỚP THỰC THỂ, THUẬT TOÁN & DESIGN PATTERN

> Tuân thủ tiêu chí nhóm 2 người (`Checklist_BTL_Game_v2026.xlsx`):
> - Tỷ lệ đóng góp mã logic mục tiêu: **40% – 60%** cho mỗi thành viên (tính trên code C# + TypeScript logic, không tính `docs/`, ảnh, file sinh tự động).
> - Cả hai thành viên đều trực tiếp lập trình đủ 4 mảng: **Domain – GoF Pattern – Automated Test – UI Slice**, thực hiện **Live OCP** và bảo vệ chéo được phần của nhau.

---

## 1. Phân chia sở hữu theo 2 phân hệ & hợp đồng nối

| Mảng công việc | TV1 – Gameplay Domain & Battle UI | TV2 – Online / Player / Deck / AI & Lobby UI | Hợp đồng giao tiếp chung (`Contracts`) |
|---|---|---|---|
| **Domain & Rules (`Core`)** | `RuleEngine`, `TurnManager`, `TurnPhaseState`, `DuelBoard`, `FieldSlot`, `LifePointManager`, `CombatResolver`, `SynthesisResolver`, `EffectResolver`, `QuestionResolver`, `SacrificeRecord` | `PlayerAccount`, `PlayerProfile`, `PlayerRank`, `PlayerStats`, `MatchRoom`, `RoomCode`, `MatchmakingQueue`, `MatchmakingTicket`, `DeckCatalog`, `StandardDeckValidator`, `DeckShuffler`, `EasyAiStrategy`, `HardAiStrategy` | `PlayerId`, `CardId`, `CardInstanceId`, `MatchId`, `RoomId`, `RoomCode`, `CardDefinition`, `CardInstance`, `IMatchActionCommand`, `IMatchEventPublisher`, `ICardEffectStrategy`, `IAiStrategy`, `ISaveStorage` |
| **Application & API** | `MatchCommandHandler`, `MatchTimerService`, `ChallengeAnswerService`, `MatchSnapshotBuilder` | `AuthService`, `ProfileService`, `RoomService`, `MatchmakingService`, `DeckQueryService`, `MatchHistoryService`, `SaveLoadService`, `MatchHub` (SignalR) | `IMatchSessionStore`, `IPlayerRepository`, `IMatchRepository`, `IRandomProvider`, `IClock` |
| **Frontend UI Slices (`Client`)** | Màn Đấu bài (`4:2`), Tay bài, Sân 2 bên, Modal Tổng hợp Hợp chất, Modal Câu hỏi Thử Thách 20s, Overlay Đổi thế/Chọn mục tiêu, Kết quả trận | Đăng nhập/Đăng ký, Main Menu, Hồ sơ/Rank, Đấu nhanh Queue, Tạo/Vào Phòng mã, Lobby Ready, Bộ bài chuẩn & Thư viện thẻ (`14:2`), Chi tiết lá (`14:48`), Lịch sử/BXH, Cài đặt/Pause & `AudioManager` | Shared TS types (`MatchViewDto`, `CardDto`, `ActionRequestDto`, `SignalREvents`) |
| **Thuật toán (≥4, ≥2/TV)** | 1. `SynthesisResolver` (phân loại đơn giản/phức tạp + Cân Bằng + atomic transaction) <br> 2. `CombatResolver` (so ATK/ATK, ATK/DEF, direct attack, modifiers, thắng/thua) <br> *(Bổ sung: `EffectDurationScheduler`)* | 3. `DeckShuffler` (Fisher–Yates `O(n)` độc lập 2 người, chống lộ) <br> 4. `MatchmakingEngine` (ghép theo rank window nới dần + chống race/trùng) <br> *(Bổ sung: `AiMoveEvaluator`, `ChallengeAnswerShuffler`)* | Giao tiếp qua `IDeckShuffler`, `IMatchmakingEngine`, `IAiStrategy` |
| **GoF Patterns (≥3, ≥2 nhóm)** | **State** (`IMatchTurnPhaseState`: Draw/Action/Battle/Ended), **Command** (`IMatchActionCommand`: 9 concrete commands) | **Strategy** (`IAiStrategy`: Easy/Hard, `IMatchmakingStrategy`), **Factory Method** (`StandardCardFactory`, `EffectFactory`) | **Observer** (Cầu nối TV1↔TV2: `IMatchEventPublisher` đẩy event từ `RuleEngine` sang SignalR/History/Audio) |
| **Use Cases (12 UC: 6 TV1 + 6 TV2)** | UC01 Khởi tạo ván đấu <br> UC02 Thực hiện lượt & Đặt/Đổi thế bài <br> UC03 Tổng hợp Hợp chất & Cân Bằng <br> UC04 Chiến đấu & Tấn công trực tiếp <br> UC05 Kích hoạt Phép/Bẫy & Giải quyết Hiệu ứng <br> UC06 Mở & Chấm Thử Thách 20s | UC07 Đăng ký / Đăng nhập & Quản lý Hồ sơ <br> UC08 Đấu nhanh 1v1 (Matchmaking) <br> UC09 Tạo & Tham gia Phòng riêng bằng mã <br> UC10 Xem Bộ bài chuẩn & Tra cứu Thẻ/Kiến thức <br> UC11 Lưu/Tải trạng thái, Lịch sử trận & BXH <br> UC12 Cài đặt Âm thanh/Hướng dẫn, Pause & Rematch | UC01, UC08, UC09, UC11, UC12 chạy xuyên biên TV1 ↔ TV2 |
| **Automated Tests (≥26 tổng)** | ≥9 Unit Tests Pure Logic (≥2 Mock TV2: `IRandomProvider`, `IMatchRepository`/`IGameNotifier`) + ≥4 Integration/Regression Tests | ≥9 Unit Tests Pure Logic (≥2 Mock TV1: `IMatchSessionStore`, `IRuleEngine`/`IClock`) + ≥4 Integration/Regression Tests (Save/Load + Round-trip + Corrupt + TV1↔TV2) | Tổng ≥18 Unit + ≥8 Integration/Regression = ≥26 Tests 100% PASS |
| **Live OCP (Cả 2 TV tự mở rộng)** | Thêm 1 `ICardEffectStrategy` mới (hoặc `IMatchActionCommand`) và đăng ký tại `EffectFactory`/DI, 0 sửa `RuleEngine` | Thêm 1 `IAiStrategy` mới (VD: `DefensiveAiStrategy`) và đăng ký tại `AiStrategyFactory`/DI, 0 sửa `MatchEngine`/`RoomService` | Đăng ký qua Composition Root (`Program.cs`) |

---

## 2. Danh mục lớp thực chất (≥20 lớp UML tổng, ≥13 Entity/VO/Enum thực chất)

> **Quy tắc đếm:** Chỉ tính lớp có hành vi/bất biến/vai trò thuật toán rõ ràng. Không tính `Program.cs`, DTO getter/setter rỗng, hay Enum ≤2 giá trị.

### A. Nhóm Thực thể Miền & Value Objects (16 lớp thực chất — vượt ngưỡng ≥13)
1. `PlayerAccount` (Entity: thông tin định danh, kiểm tra mật khẩu, cập nhật trạng thái online/lastSeen)
2. `PlayerProfile` (Entity/VO: displayName, avatarKey, audio/UI preferences validation)
3. `PlayerRank` (Value Object: tier, rating, điểm rank, công thức cập nhật Elo/Rank sau trận, bất biến không cộng chỉ số gameplay)
4. `PlayerStats` (Entity: wins, losses, draws, streak, ghi nhận kết quả trận)
5. `CardDefinition` *(abstract)* (Entity gốc thẻ bài: ID, mã gốc `HC22-*`, tên, ký hiệu, nhóm, bất biến chỉ số, phương thức đa hình `CanPlaceOnBoard()`, `Describe()`)
6. `ElementCard` (Kế thừa `CardDefinition`: nguyên tố hóa học, ATK/DEF gốc, thuộc tính kim loại/phi kim, nhóm trước/sau H)
7. `CompoundCard` (Kế thừa `CardDefinition`: công thức thành phần `IReadOnlyDictionary<string, int>`, `IsComplexCompound()`, kiểm tra yêu cầu Đun nóng/Cân Bằng)
8. `SpellCard` (Kế thừa `CardDefinition`: loại Phép thường/Cân Bằng, điều kiện mục tiêu)
9. `TrapCard` (Kế thừa `CardDefinition`: sự kiện kích hoạt bẫy)
10. `ChallengeCard` (Kế thừa `CardDefinition`: `QuestionId`, giới hạn thời gian/thưởng)
11. `CardInstance` (Entity đại diện 1 bản sao cụ thể trong ván đấu với `CardInstanceId` duy nhất, vị trí hiện tại, thế Công/Thủ, bộ đếm buff/debuff/protection, trạng thái đã tấn công/đổi thế trong lượt)
12. `MatchRoom` (Entity: `RoomId`, `RoomCode`, `HostPlayerId`, danh sách người tham gia, vòng đời `Waiting → Ready → Playing → Completed/Closed`, timeout/expiry guards)
13. `RoomCode` (Value Object: chuẩn hóa/validate mã 6 ký tự loại `O/0/I/1`)
14. `MatchmakingTicket` (Entity: `PlayerId`, `Rating`, `EnqueuedAt`, `Status`, tính ngưỡng mở rộng theo thời gian chờ)
15. `DuelBoard` & `FieldSlot` (Composition: `DuelBoard` sở hữu 5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy cho mỗi người chơi, bảo vệ bất biến giới hạn ô)
16. `PlayerMatchState` & `LifePointManager` (Quản lý LP `0..5000`, MainDeck, Hand, Graveyard, ExtraDeck, Challenge quota `≤1/turn, ≤3/match`, SacrificeLog)
17. `MatchSession` (Aggregate Root của ván đấu: `MatchId`, `TurnNumber`, `Version`, `ProcessedActionIds`, `ActiveChallenge`, `ActionLogs`)

### B. Nhóm Điều phối, Thuật toán, Pattern & Hạ tầng (12+ lớp thực chất → Tổng ≥28 lớp UML)
18. `TurnManager` + `IMatchTurnPhaseState` (`DrawPhaseState`, `ActionPhaseState`, `BattlePhaseState`, `EndedPhaseState`) — State Pattern
19. `RuleEngine` (Điều phối thực thi `IMatchActionCommand`, kiểm tra điều kiện thắng/thua/hòa/30 phút/deck-out)
20. `SynthesisResolver` (Thuật toán phân loại & thanh toán tổng hợp nguyên tử)
21. `CombatResolver` (Thuật toán giải quyết chiến đấu & tấn công trực tiếp)
22. `EffectResolver` + `ICardEffectStrategy` (Chiến lược hiệu ứng từng thẻ, hỗ trợ **Cross-Module LSP** và **Live OCP**)
23. `QuestionResolver` (Mở câu hỏi, xáo đáp án server-side, khóa 1 lần trả lời trong 20s, cộng +300 LP)
24. `DeckShuffler` (Thuật toán Fisher–Yates)
25. `MatchmakingEngine` (Thuật toán ghép cặp theo rank & wait time)
26. `StandardDeckValidator` & `DeckCatalog` (Nạp & kiểm chứng 40/20 chuẩn V2.2)
27. `IAiStrategy` (`EasyAiStrategy`, `HardAiStrategy`) — Strategy Pattern
28. `StandardCardFactory` / `EffectFactory` — Factory Method Pattern
29. `IMatchEventPublisher` / `SignalRGameNotifier` — Observer Pattern (cầu nối TV1↔TV2)
30. `SaveLoadService` & `JsonSaveStorage` (`ISaveStorage`) + `MatchHistoryRepository` (`IMatchRepository`)

---

## 3. Ánh xạ 6 Quan hệ UML chuẩn vòng đời

1. **Inheritance (`<|—`):** `CardDefinition <|— ElementCard, CompoundCard, SpellCard, TrapCard, ChallengeCard`; `DomainException <|— InvalidDeckException, MatchRuleViolationException, SaveCorruptedException`.
2. **Realization (`<|..`):** `ICardEffectStrategy <|.. OxygenBuffEffect, AcidDamageEffect, ...`; `IMatchActionCommand <|.. PlayElementCommand, SynthesizeCommand, AttackCommand, ...`; `IAiStrategy <|.. EasyAiStrategy, HardAiStrategy`; `ISaveStorage <|.. JsonSaveStorage`.
3. **Composition (`*—`):** `MatchSession *— 2 PlayerMatchState`; `PlayerMatchState *— 1 DuelBoard`; `DuelBoard *— 7 FieldSlot` (5 Monster + 2 Spell/Trap, khởi tạo nội bộ trong constructor; hủy `MatchSession` là hủy toàn bộ bàn đấu và slot của ván đó).
4. **Aggregation (`o—`):** `MatchRoom o— 1..2 PlayerAccount` (hủy phòng đấu không xóa tài khoản người chơi); `DeckCatalog o— 48 CardDefinition` (thẻ tồn tại độc lập với từng template deck).
5. **Association (`——`):** `RuleEngine —— 1 TurnManager`; `PlayerMatchState —— 0..* CardInstance`; `MatchSession —— 0..1 ActiveChallenge`.
6. **Dependency (`..>`):** `RuleEngine ..> SynthesisResolver` (hoặc nhận qua tham số/phương thức `Resolve`); `MatchHub ..> ActionRequestDto`; `CombatResolver ..> CombatResult`.

---

## 4. Quy trình Git & Kiểm soát 40%–60%

- Nhánh: `main` (protected), `develop`, `feature/tv1-*`, `feature/tv2-*`, `fix/*`, `test/*`.
- Quy ước commit: `<type>(tv1|tv2|shared): <mô tả ngắn>` (VD: `feat(tv1): implement SynthesisResolver atomic transaction`).
- Kế hoạch ≥24 commits thực chất (≥12 commits TV1, ≥12 commits TV2) rải đều trên lộ trình, có PR review chéo giữa TV1 và TV2 trước khi merge vào `develop`/`main`.
- `.gitignore` loại trừ triệt để `bin/`, `obj/`, `node_modules/`, `dist/`, `.env`, `*.db`, `*.user`.
