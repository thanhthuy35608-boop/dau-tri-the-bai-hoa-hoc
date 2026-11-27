# BÁO CÁO KIỂM TRA & ĐỒNG BỘ SAU TRIỂN KHAI (`POST_IMPLEMENTATION_AUDIT.md`)

> **Ngày kiểm toán:** 2026-11-26  
> **Phạm vi:** Rà soát toàn bộ cấu trúc solution, build Frontend/Backend, chạy toàn bộ Automated Tests, đối chiếu đồng bộ luật sân đấu **5 Nguyên tố/Hợp chất + 2 Phép/Bẫy** (Thử Thách không chiếm ô sân), và rà soát các chức năng còn thiếu/cần ưu tiên.

---

## 1. Cấu trúc dự án & Đồng bộ quy tắc sân đấu 5 + 2

- **Solution:** `ChemistryCardGame.slnx` (`.NET 8.0` LTS) gồm 5 project nguồn (`Contracts`, `Core`, `Application`, `Infrastructure`, `WebApi`), 1 SPA Frontend (`ChemistryCardGame.Client` – React 18 + TypeScript + Vite) và 3 project test (`Core.Tests`, `Application.Tests`, `IntegrationTests`).
- **Đồng bộ quy tắc sân đấu 5 + 2 (không phá vỡ luật V2.2 khác):**
  - `data/rules_v2_2.json`: `"maxElementZones": 5`, `"maxSpellTrapZones": 2` (giữ nguyên `40` Main Deck, `20` Extra Deck, `4000/5000` LP, `60s/turn`, `1800s/match`, `20s/challenge`, đặt tối đa 1 Nguyên tố/lượt, 1 Phép/Bẫy/lượt, 1 Thử Thách/lượt, 3 Thử Thách/trận).
  - `Contracts` (`ConfigurationDtos.cs`, `ClientDtos.cs`, `SnapshotDtos.cs`): cập nhật `MaxElementZones = 5`, `MaxSpellTrapZones = 2`, và danh sách `SpellTrapSlots` (2 phần tử) + `MonsterSlots` (5 phần tử).
  - `Core` (`DuelBoard.cs`, `PlayerMatchState.cs`, `CombatResolver.cs`, `SynthesisResolver.cs`, `MatchSnapshotMapper.cs`): `DuelBoard` khởi tạo 5 ô Nguyên tố/Hợp chất và 2 ô Phép/Bẫy; kiểm tra tấn công trực tiếp quét toàn bộ 5 ô sân; `MatchSnapshotMapper` kiểm tra chặt độ dài `5` và `2` khi Load.
  - `Client` (`BattleArenaPage.tsx`, `theme.css`): lưới `.monster-5-grid` (5 ô) và `.spell-2-grid` (2 ô `BÀI PHÉP 1`, `BÀI PHÉP 2`) đối xứng hai phía theo Figma `4:2`.
  - **Sửa sót trong đợt rà soát này:**
    1. Sửa 2 câu mô tả cũ `"3 ô sân"` và `"1 ô Phép/Bẫy"` còn sót tại mục `Q-06` và `Q-09` trong `docs/OPEN_QUESTIONS.md`.
    2. Bổ sung cờ `CardInstance.HasActivatedEffectThisTurn` + `MarkEffectActivated()` trong `CardEffects.cs` cho `Oxi`, `Lưu huỳnh`, `NaOH` để khóa đúng quy tắc *"mỗi lượt chỉ kích hoạt 1 lần"*.
    3. Bổ sung test `Api_RulesAndStandardDeckEndpoints_Return5Plus2SlotsAnd40Plus20Deck` trong `EndToEndIntegrationTests.cs`.

---

## 2. Chức năng đã hoàn thành (có minh chứng chạy thật)

1. **Tài khoản, Hồ sơ & Bảng xếp hạng:** Đăng ký/Đăng nhập JWT + PBKDF2 (`AuthController`, `AuthAndProfileService`), lưu SQLite (`AppDbContext`), cập nhật tên/avatar/âm lượng, Leaderboard theo Rating (không cộng chỉ số gameplay).
2. **Phòng riêng & Ghép trận nhanh:** Sinh `RoomCode` 6 ký tự (loại `O/0/I/1`), tạo/join/ready/leave phòng, `MatchmakingQueue` nới ngưỡng rank theo thời gian chờ, chống tự join/ghép trùng (`RoomAndMatchmakingService`).
3. **Luyện tập AI Dễ / Khó:** `EasyAiStrategy` & `HardAiStrategy` dùng chung `RuleEngine`, chỉ đọc `MatchViewDto` công khai, tự động đi lượt 1 nếu Bot đi trước (`RoomsController.StartPracticeAi`).
4. **Core Rule Engine V2.2 & Sân 5 + 2:** Xáo Main Deck 40 lá độc lập bằng Fisher–Yates, giữ Extra Deck 20 lá, Turn State Machine (`Draw`/`Action`/`Battle`/`Ended`), `SynthesisResolver` (đơn giản vs phức tạp + Cân Bằng + giao dịch nguyên tử + `Đun nóng` + `Điện phân`), `CombatResolver` (`ATK/ATK`, `ATK/DEF`, Direct Attack, `Natri` vs `H₂O`, `HCl` vs kim loại), hiệu ứng Phép/Bẫy (`Axit loãng`, `Quỳ tím`, `Trung hòa`, `Ngăn gỉ`, `Kết tủa`, `Bảo toàn nguyên tử`), Thử Thách 20s server-side (+300 LP, ẩn đáp án trước khi khóa), timeout 60s/30m (`MatchTimerHostedService`).
5. **Save/Load JSON, Lịch sử trận & Rematch:** `JsonSaveStorage` + `MatchSnapshotMapper` khôi phục 5/2 slots & log hiến tế; ném `SaveCorruptedException` với JSON hỏng/thiếu trường; `MatchHistory` lưu SQLite; `RematchAsync` tạo `MatchId` và `CardInstanceId` mới hoàn toàn.
6. **Frontend React + Figma Assets + Âm thanh:** 15 màn hình/overlay bám thiết kế Figma (`4:2`, `14:2`, `14:27`, `14:48`), trích xuất đủ 35 ảnh thẻ chuẩn + avatar, `AudioManager` (BGM + 8 SFX, lưu `localStorage` + SQLite).

---

## 3. Kết quả Build thực tế

| Thành phần | Lệnh thực thi | Kết quả | Thời gian / Chi tiết |
|---|---|---|---|
| **Frontend (React + TS + Vite)** | `npm run build` (`tsc -b && vite build`) | **PASS** (`EXIT=0`) | `1.15s` – 64 modules, xuất ra `src/ChemistryCardGame.WebApi/wwwroot/` (`index.html`, `index-B8t8BKLq.css`, `index-CyMAf7Gk.js`). |
| **Backend (.NET 8 Solution)** | `dotnet build ChemistryCardGame.slnx --no-restore` | **PASS** (`EXIT=0`) | `21.90s` – **0 Warning(s), 0 Error(s)** trên cả 8 project (`Contracts`, `Core`, `Application`, `Infrastructure`, `WebApi`, 3 test projects). |

---

## 4. Kết quả Kiểm thử thực tế (`dotnet test ChemistryCardGame.slnx --no-build`)

| Project Test | Tổng số ca | Passed | Failed | Skipped | Thời gian | Nội dung phủ chính |
|---|---:|---:|---:|---:|---:|---|
| `ChemistryCardGame.Core.Tests` | 24 | **24** | 0 | 0 | `1 s` | 13 ca TV1 (LP 0..5000, sân 5+2, tổng hợp H₂O/Fe₂O₃/MgO+t°, combat Na/H₂O/DEF, Axit+Zn+Trung hòa, Điện phân, Thử Thách 20s, DuplicateAction, Cross-Module LSP) + 11 ca TV2 (Deck 40/20, thẻ dự phòng, Fisher–Yates, Matchmaking, RoomCode/Room, Rank, Projection ẩn, Snapshot 5+2, AI Easy/Hard, AI OCP, Timeout 30m). |
| `ChemistryCardGame.Application.Tests` | 2 | **2** | 0 | 0 | `1 s` | Auth/Audio clamp + PrivateRoom → Playing → Forfeit → Rematch reset sạch. |
| `ChemistryCardGame.IntegrationTests` | 9 | **9** | 0 | 0 | `13 s` | Save/Load JSON 5+2 Round-trip, JSON hỏng/thiếu trường, Private Room E2E, QuickMatch queue E2E, Practice AI Hard + SQLite History, 3 Regression tests (`BUG-001`..`BUG-003`), `/api/decks/rules` & `/api/decks/standard` (5+2 & 40+20). |
| **Tổng cộng** | **35** | **35** | **0** | **0** | **`15 s`** | **100% PASS** (`TEST_EXIT=0`). |

---

## 5. Vấn đề / Khoảng trống còn tồn tại (Chưa làm hoặc cần lưu ý)

1. **Chưa khởi tạo kho Git & lịch sử commit nhóm:** Kiểm tra thực tế thấy thư mục gốc chưa có `.git/` (`NO_GIT_REPO_YET`). Cần khởi tạo Git và chia branch/PR thực chất giữa TV1–TV2 đạt tối thiểu 24 commits (40%–60% mã logic/người) theo Checklist 1.4.
2. **Chưa có test UI trình duyệt tự động (Playwright/Cypress):** Luồng UI React mới được kiểm tra bằng `tsc -b`, `vite build`, và API Integration Tests (`WebApplicationFactory`), chưa chạy test E2E bấm chuột trực tiếp trên trình duyệt cho SignalR real-time 2 tab.
3. **Chi tiết nhỏ ở Snapshot & Modal Thử Thách:**
   - Trường `HasActivatedEffectThisTurn` vừa bổ sung trên `CardInstance` chưa đưa vào `CardInstanceSnapshotDto` (nếu Save/Load ngay giữa lượt sau khi dùng Oxi/S/NaOH, sau Load lá đó có thể kích hoạt lại trong cùng lượt).
   - `ChallengeModal.tsx` đóng ngay khi trả lời xong (kết quả chỉ hiện ở thanh status phía trên bàn đấu chứ chưa giữ modal 2 giây để hiển thị giải thích chi tiết).
   - Một số thẻ ở `BattleArenaPage.tsx` (ô Phép/Bẫy úp của bản thân) chưa mở `CardDetailModal` khi click trực tiếp.
4. **Tài liệu bảo vệ ngoài mã nguồn:** Slide thuyết trình và Video Demo 3–5 phút chưa tạo (thuộc phần nhóm sinh viên tự quay/lắp ráp trước buổi chấm).

---

## 6. Công việc cần ưu tiên tiếp theo

1. **Ưu tiên 1 (Git & Bảo vệ):** Khởi tạo Git repo (`git init`), phân nhánh `main`/`develop`/`feature/tv1-*`/`feature/tv2-*`, thực hiện quy trình PR/Merge và chạy kiểm thử Playtest 2 trình duyệt thật trên `http://localhost:5080`.
2. **Ưu tiên 2 (Hoàn thiện trải nghiệm UI):** Giữ `ChallengeModal` thêm bước hiển thị *Đúng/Sai + Giải thích khoa học* trước khi đóng; cho phép click lá Phép/Bẫy đang đặt của bản thân để xem chi tiết; đồng bộ `HasActivatedEffectThisTurn` vào `CardInstanceSnapshotDto` & `MatchSnapshotMapper`.
3. **Ưu tiên 3 (Chuẩn bị Vấn đáp MI4090):** Tập dượt Live OCP (thêm 1 `ICardEffectStrategy` và 1 `IAiStrategy`), Live Fault-Injection trên `Core.Tests`, và quay Video Demo 3–5 phút + Slide.
