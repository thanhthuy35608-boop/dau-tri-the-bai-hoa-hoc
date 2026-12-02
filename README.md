# HÓA HỌC CHIẾN THUẬT — WEB GAME THẺ BÀI CHIẾN THUẬT 1V1 (V2.2 · NHÓM 02 NGƯỜI)

Ứng dụng Web Game thẻ bài chiến thuật theo lượt cho học sinh THCS, xây dựng theo kiến trúc **Clean Architecture + Pure C# OOP Core + ASP.NET Core / SignalR + SQLite EF Core + React / TypeScript / Vite**, bám sát 100% luật **V2.2 – Bộ bài chuẩn 1v1 (40 Main Deck + 20 Extra Deck)**, thiết kế **Figma (`4:2`, `14:2`, `14:27`, `14:48`)** và **Checklist MI4090 (Nhóm 02 người)**.

---

## 1. Tính năng cốt lõi đã triển khai
- **Bộ bài chuẩn 1v1 công bằng tuyệt đối (`StandardDeckV2_2`):** 40 Main Deck (`24` Nguyên tố + `5` Phép + `4` Bẫy + `3` Cân Bằng `CB-∞` + `4` Thử Thách) + 20 Extra Deck (10 hợp chất chuẩn) + thư viện đầy đủ **104 thẻ** & **52 câu hỏi THCS** & **11 chủ đề Tra cứu kiến thức** nạp động từ `data/*.json` (có kiểm định `schemaVersion: "2.2.0"` lúc khởi động).
- **3 Chế độ chơi thực chất dùng chung 1 lõi luật (`RuleEngine`):**
  1. **Đấu nhanh Online 1v1 (`QuickMatch`):** Hàng đợi `MatchmakingEngine` ghép theo Rating/Rank + nới biên tự động `±100 MMR (+50 / 10s)`.
  2. **Phòng riêng Online 1v1 (`PrivateRoom`):** Sinh mã phòng 6 ký tự (bỏ `O/0/I/1`), TTL 15 phút, Lobby Ready 2 phía, SignalR thời gian thực + Reconnect.
  3. **Luyện tập AI (`EasyAiStrategy` / `HardAiStrategy`):** AI không gian lận (chỉ đọc snapshot công khai đã ẩn bài tay/đáp án đối thủ), phản hồi `< 50ms`, hỗ trợ tạm dừng đồng hồ & **Lưu/Tải JSON 100% trạng thái**.
- **Đúng luật V2.2 & Server Authoritative:** 4.000 LP (trần 5.000 LP), 30 phút/trận (hòa so LP → tổng ATK sân → hòa), 60s/lượt, 20s/câu hỏi Thử Thách (server xáo A/B/C/D, ẩn đáp án đúng, +300 LP, tối đa 1/lượt & 3/trận), 3 ô Nguyên tố/Hợp chất + 1 ô Phép/Bẫy, Tổng hợp Đơn giản vs Phức tạp (`CB-∞`) thanh toán nguyên tử (atomic), 4 combo chuẩn (`H₂O`, `NaCl`, `Đun nóng + MgO`, `Axit loãng ↔ Trung hòa`), Rematch sạch dọn toàn bộ state, âm thanh BGM/SFX lưu bền vững.

---

## 2. Cài đặt & Chạy Clean-room (≤ 3 phút)

### Yêu cầu môi trường
- **.NET SDK 10.0+** (`dotnet --version`)
- **Node.js LTS 20/22+** (`node -v` và `npm -v`) — chỉ cần khi build lại Frontend (bundle sản phẩm đã sẵn trong `WebApi/wwwroot` nếu build trước).

### Bước 1: Build Frontend React + TypeScript + Vite
```powershell
cd src\ChemistryCardGame.Client
npm install
npm run build
cd ..\..
```
*(Lệnh `npm run build` tự kiểm tra TypeScript `tsc --noEmit` và xuất gói tĩnh vào `src/ChemistryCardGame.WebApi/wwwroot`)*

### Bước 2: Chạy toàn bộ 40 Automated Tests (Unit + Mock + Integration)
```powershell
dotnet test ChemistryCardGame.sln
```
- `ChemistryCardGame.Core.Tests`: **26 Unit Tests** Pure Headless (14 TV1 + 12 TV2, 0 DB/Web/UI).
- `ChemistryCardGame.Application.Tests`: **4 Cross-Module Mock Tests** (2 TV1 + 2 TV2).
- `ChemistryCardGame.IntegrationTests`: **10 Integration & Regression Tests** (SQLite thật, Save/Load JSON Round-Trip, Corrupt JSON HTTP 422, 2-Player Room, Quick Match, AI Easy/Hard, Rematch sạch, Anti-cheat).

### Bước 3: Khởi chạy ứng dụng
```powershell
dotnet run --project src\ChemistryCardGame.WebApi --urls http://localhost:5090
```
Mở trình duyệt tại **`http://localhost:5090`** (mở thêm 1 cửa sổ ẩn danh để test 2 tài khoản đấu Online 1v1 / Phòng riêng / Đấu nhanh thời gian thực).

*(Nếu muốn chạy chế độ hot-reload Frontend dev server: giữ backend chạy ở `:5090` và chạy `npm run dev` trong `src/ChemistryCardGame.Client` rồi mở `http://localhost:5173`.)*

---

## 3. Kiến trúc & Phân công Nhóm 02 người
- `src/ChemistryCardGame.Contracts/`: Shared Enums, DTOs, `IGameEvent`/`IGameEventPublisher`, cây ngoại lệ `ChemistryGameException` (8 lớp con).
- `src/ChemistryCardGame.Core/`: **Pure C# OOP Core** (0 phụ thuộc ASP.NET, SignalR, EF Core, SQLite hay UI):
  - **TV1:** `CardDefinition` (+6 lớp con), `CardInstance`, `DuelBoard`/`FieldSlot`, `LifePointManager`, `TurnManager`, `ITurnPhaseState` (State), `IGameCommand` (Command), `SynthesisResolver` (Algo #1), `CombatResolver` (Algo #2), `EffectResolver` (Strategy OCP), `QuestionResolver`, `MatchSession`, `RuleEngine`.
  - **TV2:** `CardFactory` (Factory Method), `DeckDefinition`/`DeckValidator`/`DeckShuffler` (Algo #3 Fisher–Yates), `PlayerAccount`/`Profile`/`Rank`/`Stats`, `MatchRoom`/`RoomCode` (State), `MatchmakingEngine` (Algo #4), `EasyAiStrategy`/`HardAiStrategy` (Strategy), `MatchEventPublisher` (Observer cầu nối TV1↔TV2).
- `src/ChemistryCardGame.Application/`: Use-Case Services & Ports (`ISaveStorage`, `IPlayerRepository`, `IMatchHistoryRepository`, `IRealtimeMatchNotifier`).
- `src/ChemistryCardGame.Infrastructure/`: SQLite + EF Core Repositories, `JsonGameDataCatalog`, `JsonMatchSaveStorage`, `Pbkdf2PasswordHasher`, `JwtTokenGenerator`.
- `src/ChemistryCardGame.WebApi/`: REST Controllers, SignalR `GameHub`, `GlobalExceptionMiddleware`, `Program.cs` (Composition Root).
- `src/ChemistryCardGame.Client/`: React 18 + TypeScript + Vite bám sát Figma `4:2`, `14:2`, `14:27`, `14:48` (104 card artworks + arena assets cục bộ, `audioService.ts`).

---

## 4. Bộ Tài liệu Bàn giao (`docs/`)
- [PLAN.md](docs/PLAN.md) · [ARCHITECTURE.md](docs/ARCHITECTURE.md) · [TEAM_WORK_SPLIT.md](docs/TEAM_WORK_SPLIT.md)
- [GDD_AND_4W1H.md](docs/GDD_AND_4W1H.md) · [DOMAIN_DICTIONARY.md](docs/DOMAIN_DICTIONARY.md) · [ALGORITHMS.md](docs/ALGORITHMS.md) · [DATA_SCHEMA.md](docs/DATA_SCHEMA.md)
- [design-audit.md](docs/design-audit.md) · [UI_SCREEN_MAP.md](docs/UI_SCREEN_MAP.md) · [OPEN_QUESTIONS.md](docs/OPEN_QUESTIONS.md)
- [TEST_PLAN.md](docs/TEST_PLAN.md) · [TEST_TRACEABILITY_MATRIX.csv](docs/TEST_TRACEABILITY_MATRIX.csv) · [BUG_LOG.md](docs/BUG_LOG.md) · [checklist-mapping.md](docs/checklist-mapping.md)
- **UML Nguồn & SVG (`docs/UML/`):** `ClassDiagram`, `PackageDiagram`, `State_TurnPhase`, `State_RoomLifecycle`, `Sequence_AtomicSynthesis`, `Sequence_OnlineRoomToMatch`.

---

## 5. Kịch bản Video Demo Sản phẩm (3–5 phút)
1. **0:00–0:40 (Đăng nhập & Bộ bài chuẩn):** Đăng ký/đăng nhập, mở `/decks` giới thiệu 40 Main + 20 Extra chuẩn V2.2, bấm 1 lá mở modal chi tiết chuẩn Figma `14:48` tách riêng Hiệu ứng & Kiến thức THCS.
2. **0:40–1:40 (Đấu Online 1v1 qua Phòng riêng 2 trình duyệt):** Tài khoản A tạo phòng nhận mã 6 ký tự → Tài khoản B nhập mã → cả 2 bấm Ready → vào bàn đấu Figma `4:2` realtime, chứng minh bài tay đối thủ bị ẩn `HIDDEN`.
3. **1:40–3:00 (4 Combo chuẩn & Thử Thách 20s):** Demo đặt Nguyên tố, tổng hợp đơn giản `H₂O`/`NaCl`, kích hoạt `Đun nóng` + tổng hợp `MgO`, tổng hợp phức tạp với `CB-∞`, kích hoạt `Thử Thách` 20s hồi +300 LP và chiến đấu ATK/DEF.
4. **3:00–3:50 (Luyện AI Hard, Save/Load JSON & Rematch sạch):** Đấu AI Hard, lưu JSON giữa trận → tải lại khớp 100% LP/sân/tay → đầu hàng xem Lịch sử + BXH → bấm **Đấu lại sạch** kiểm chứng reset hoàn toàn.
5. **3:50–4:30 (Kiến trúc & 40 Automated Tests):** Chạy `dotnet test ChemistryCardGame.sln` hiển thị 40/40 PASS xanh và kiểm toán 0 phụ thuộc hạ tầng trong `Core`.
