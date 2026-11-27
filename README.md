# HÓA HỌC CHIẾN THUẬT (V2.2 – BỘ BÀI CHUẨN 1V1)

Ứng dụng web game thẻ bài chiến thuật theo lượt cho học sinh THCS, xây dựng theo kiến trúc **Server Authoritative (.NET 8 ASP.NET Core + SignalR + Pure C# Core + React TypeScript Vite + SQLite)** và bám sát bộ tiêu chí **MI4090 – Nhóm 02 người**.

> **Lưu ý khoa học & an toàn:** Trò chơi là mô phỏng học tập giáo dục. Không tự ý thực hiện thí nghiệm với Natri, khí Clo, axit hay hóa chất ngoài đời thực. Chỉ số ATK/DEF/LP và cơ chế Cân Bằng là quy ước gameplay.

---

## 1. Cấu trúc dự án & Kiến trúc 3+ tầng

- `src/ChemistryCardGame.Contracts/` — Enum, DTOs, Snapshot schema, Domain Events và Interface hợp đồng giữa TV1 & TV2.
- `src/ChemistryCardGame.Core/` — **Lõi C# thuần** (0 phụ thuộc Web/SignalR/EF/UI): Thực thể miền, `RuleEngine`, `TurnManager` (State), `MatchCommands` (Command), `CardEffects` (Strategy + Factory), `MatchEventPublisher` (Observer), `SynthesisResolver`, `CombatResolver`, `DeckShuffler` (Fisher–Yates), `MatchmakingEngine`, `EasyAiStrategy` / `HardAiStrategy`.
- `src/ChemistryCardGame.Application/` — Use Cases (`AuthAndProfileService`, `RoomAndMatchmakingService`, `MatchApplicationService`) & Repository Ports.
- `src/ChemistryCardGame.Infrastructure/` — SQLite + EF Core (`AppDbContext`), `JsonCatalogLoader`, `JsonSaveStorage`, `CryptoRandomProvider`, `Pbkdf2PasswordHasher`.
- `src/ChemistryCardGame.WebApi/` — REST API, SignalR `MatchHub`, `MatchTimerHostedService`, Composition Root (DI) và phục vụ tĩnh Frontend `wwwroot/`.
- `src/ChemistryCardGame.Client/` — React + TypeScript + Vite (15 màn hình/overlay bám sát Figma V2.2, `AudioManager` BGM/SFX).
- `data/` — Dữ liệu chuẩn Excel V2.2 tách khỏi mã nguồn (`cards.json`, `standard_deck_v2_2.json`, `questions_v2_2.json`, `rules_v2_2.json`, `balance_config.json`).
- `tests/` — `Core.Tests` (24 Unit Tests), `Application.Tests` (2 Unit Tests), `IntegrationTests` (8 Integration/Regression Tests) — **Tổng 34/34 PASS**.
- `docs/` — GDD, 4W1H, GAME_RULES, USE_CASES, DOMAIN_DICTIONARY, ALGORITHMS, ARCHITECTURE, TEAM_WORK_SPLIT, TEST_PLAN, BUG_LOG, checklist-mapping, OPEN_QUESTIONS và `docs/UML/*.puml` + `*.svg`.

---

## 2. Yêu cầu môi trường & Chạy Clean-Room (≤ 3 phút)

- **.NET SDK 8.0** (hoặc mới hơn tương thích `net8.0`)
- **Node.js LTS (v20+ / npm)** (chỉ cần nếu build lại Frontend; bản build tĩnh đã được xuất sẵn vào `src/ChemistryCardGame.WebApi/wwwroot/`)

### Bước 1: Build & Chạy toàn bộ Automated Tests (Headless Core + Integration)
```powershell
dotnet test ChemistryCardGame.slnx
```

### Bước 2: Build Frontend (tùy chọn khi chỉnh sửa `src/ChemistryCardGame.Client`)
```powershell
cd src/ChemistryCardGame.Client
npm install
npm run build
cd ../..
```

### Bước 3: Chạy ứng dụng Web (Backend + Frontend hợp nhất)
```powershell
dotnet run --project src/ChemistryCardGame.WebApi/ChemistryCardGame.WebApi.csproj
```
Mở trình duyệt tại `http://localhost:5080` (hoặc URL hiển thị trên console).

*(Chế độ phát triển song song Vite HMR: chạy backend ở cổng `5080`, mở terminal thứ 2 chạy `cd src/ChemistryCardGame.Client && npm run dev` tại `http://localhost:5173`.)*

---

## 3. Hướng dẫn chơi & Demo 2 tài khoản (Phòng riêng 1v1)

1. Mở 2 cửa sổ trình duyệt (hoặc 1 thường + 1 ẩn danh) tại `http://localhost:5080`.
2. Đăng ký 2 tài khoản học sinh khác nhau (ví dụ `hocsinh1` và `hocsinh2`).
3. Tại cửa sổ 1: vào **Phòng Riêng Có Mã** → **Tạo phòng mới** → sao chép mã phòng 6 ký tự.
4. Tại cửa sổ 2: vào **Phòng Riêng Có Mã** → nhập mã 6 ký tự → **Vào phòng**.
5. Cả 2 nhấn **Sẵn sàng vào trận** → hệ thống gán đúng **40 Main + 20 Extra**, xáo độc lập phía server, bốc 5 lá và bắt đầu trận 1v1!
6. **Quy tắc sân đấu cập nhật:** mỗi bên có **5 ô Nguyên tố/Hợp chất** và **2 ô Phép/Bẫy**; mỗi lượt tối đa 60 giây, đặt 1 Nguyên tố, 1 Phép/Bẫy, 1 Thử Thách (20s, tối đa 3/trận), tổng hợp Hợp chất qua nút **TỔNG HỢP** và tấn công qua **PHA TẤN CÔNG → TẤN CÔNG**.
