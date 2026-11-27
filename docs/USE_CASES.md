# ĐẶC TẢ 12 USE CASE (`USE_CASES.md`)

> Phân chia cân bằng: **TV1 (UC01–UC06)** | **TV2 (UC07–UC12)**, mỗi màn UI ánh xạ 1-1 về Use Case và lớp xử lý tương ứng.

| Mã UC | Tên Use Case | Actor | Phụ trách | Màn hình / Route | Lớp xử lý chính |
|---|---|---|---|---|---|
| **UC01** | Khởi tạo ván đấu & Xáo bộ bài chuẩn | System, Player A/B | TV1 (kết nối TV2) | `/room/:code`, `/match/:id` | `MatchSession`, `DeckShuffler`, `StandardDeckValidator`, `TurnManager` |
| **UC02** | Rút bài, Đặt Nguyên tố & Đổi thế Công/Thủ | Player | TV1 | `/match/:id` (`BattleArenaPage`) | `RuleEngine`, `PlayElementCommand`, `ChangePositionCommand`, `DuelBoard` |
| **UC03** | Tổng hợp Hợp chất & Cân Bằng nguyên tử | Player | TV1 | `SynthesisModal` | `SynthesisResolver`, `SynthesizeCompoundCommand`, `SacrificeRecord` |
| **UC04** | Chiến đấu & Tấn công trực tiếp | Player | TV1 | `/match/:id` (`BattleArenaPage`) | `CombatResolver`, `AttackCommand`, `LifePointManager` |
| **UC05** | Kích hoạt Bài Phép / Bài Bẫy & Hiệu ứng | Player, Server | TV1 | `/match/:id` (`BattleArenaPage`) | `EffectResolver`, `ICardEffectStrategy`, `ActivateSpellCommand`, `SetTrapCommand` |
| **UC06** | Mở & Chấm câu hỏi Thử Thách 20 giây | Player, Server | TV1 | `ChallengeModal` | `QuestionResolver`, `ActivateChallengeCommand`, `AnswerChallengeCommand` |
| **UC07** | Đăng ký, Đăng nhập & Quản lý Hồ sơ/Rank | Player | TV2 | `/auth`, `/profile` | `AuthService`, `ProfileService`, `PlayerAccount`, `PlayerRank` |
| **UC08** | Đấu nhanh 1v1 Online (Matchmaking Queue) | Player | TV2 | `/play/quick-match` | `MatchmakingService`, `MatchmakingEngine`, `MatchmakingQueue` |
| **UC09** | Tạo phòng riêng bằng mã, Join & Ready Lobby | Player A/B | TV2 | `/play/private-room`, `/room/:code` | `RoomService`, `MatchRoom`, `RoomCode`, `MatchHub` |
| **UC10** | Xem Bộ bài chuẩn 40/20, Lọc thẻ & Kiến thức THCS | Player | TV2 | `/decks`, `CardDetailModal` | `DeckCatalogService`, `DeckCatalog`, `StandardCardFactory` |
| **UC11** | Lưu/Tải trạng thái trận (JSON), Lịch sử & BXH | Player, System | TV2 (chung schema TV1) | `/history`, `MatchResultModal` | `SaveLoadService`, `JsonSaveStorage`, `MatchHistoryService`, `IMatchRepository` |
| **UC12** | Cài đặt Âm thanh, Pause, Luật & Replay/Rematch | Player | TV2 (chung reset TV1) | `/settings`, `InMatchOverlay` | `AudioManager`, `ProfileService`, `MatchService.RematchAsync` |

## Luồng chính, Luồng phụ & Hậu điều kiện tóm tắt
- **UC01:** Tiền ĐK: 2 người Ready (hoặc chọn AI). Luồng chính: Gán 40 Main + 20 Extra → `DeckShuffler` xáo độc lập → bốc 5 lá → ngẫu nhiên người đi trước → bắt đầu Turn 1 (bỏ rút lá đầu). Ngoại lệ: deck sai 40/20 → `InvalidDeckException`. Hậu ĐK: `MatchSession` ở trạng thái `Playing`, `ActionPhase`.
- **UC03:** Tiền ĐK: Pha `Action`, đủ nguyên liệu trên tay/sân, công thức còn bản sao ở Extra Deck. Luồng chính: Chọn công thức → chọn nguyên liệu → kiểm tra đơn giản/phức tạp → yêu cầu 1 Cân Bằng nếu phức tạp → xác nhận → `SynthesisResolver` kiểm tra lại và trừ nguyên liệu nguyên tử → đặt hợp chất lên sân, ghi `SacrificeRecord`, kích hoạt hiệu ứng OnSummon. Ngoại lệ: thiếu nguyên tố/Cân Bằng/hủy/hết giờ 60s → hoàn nguyên toàn bộ, ném `MatchRuleViolationException` nếu gian lận.
- **UC06:** Tiền ĐK: Pha `Action`, chưa dùng Thử Thách trong lượt và `< 3` lần trong trận. Luồng chính: Gửi `ActivateChallengeCommand` → server chọn câu gắn với thẻ, xáo thứ tự A/B/C/D, gửi đề bài (ẩn đáp án đúng), đếm 20s (nằm trong 60s lượt) → nhận `AnswerChallengeCommand` → khóa 1 đáp án, đúng `+300 LP` (max `5000`), đưa lá vào Mộ. Ngoại lệ: hết 20s hoặc gửi lần 2 → tự khóa / từ chối bằng `MatchRuleViolationException`.
- **UC08 & UC09 (Liên phân hệ TV2→TV1):** TV2 tạo `MatchRoom` hoặc ghép `MatchmakingTicket` → gọi `IMatchCommandHandler` / `MatchService` khởi tạo `MatchSession` của TV1 và phát `MatchEvent` qua `IMatchEventPublisher` về SignalR `MatchHub`.
- **UC11 & UC12 (Save/Load & Rematch):** `SaveLoadService` xuất `GameStateSnapshotDto` (gồm cả `MatchSession` TV1 và `Room/Player/Settings` TV2); tệp hỏng ném `SaveCorruptedException`. `Rematch` tạo `MatchId` và `CardInstanceId` mới hoàn toàn, dọn timer/listener cũ.
