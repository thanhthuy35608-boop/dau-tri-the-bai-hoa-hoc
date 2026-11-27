# KẾ HOẠCH TRIỂN KHAI DỰ ÁN – HÓA HỌC CHIẾN THUẬT (NHÓM 2 NGƯỜI)

> **Trạng thái:** Giai đoạn A – Khảo sát & Lập kế hoạch (Chờ duyệt trước khi viết mã)  
> **Học phần:** Lập trình hướng đối tượng (MI4090) – Chuẩn đánh giá `Checklist_BTL_Game_v2026.xlsx` (Sheet *Nhóm 02 người* & *Rubric A-F & Vấn đáp*)  
> **Chuẩn gameplay:** `Bo_the_Hoa_hoc_chien_thuat_THCS_V2_2_Bo_Bai_Chuan_1v1_v2.xlsx` (V2.2 – Bộ bài chuẩn 1v1)  
> **Chuẩn giao diện:** Figma & 3 bản xuất PNG 2× (`Hóa học chiến thuật · Đồ họa game 1v1.png`, `Main Deck · Bộ thẻ hóa học V2.2.png`, `Extra Deck · Bộ thẻ hóa học V2.2.png`)

---

## 1. Tóm tắt kiểm kê nguồn tài liệu (Stage A Gate)

| Nguồn tài liệu | Trạng thái đọc | Phạm vi đã đọc | Vai trò chuẩn hóa |
|---|---|---|---|
| `Checklist_BTL_Game_v2026.xlsx` | Đã đọc 100% | Cả 3 sheet: `Nhóm 01 người`, `Nhóm 02 người`, `Rubric A-F & Vấn đáp` | Chuẩn định mức & tiêu chí chấm nhóm 2 người |
| `HuongdanXDGame_v2026.pdf` | Đã đọc 100% | Đủ 32/32 trang (4W1H, GDD, UC, thực thể, thuật toán, UML, 6 quan hệ, GoF, UI/HUD, JSON Save/Load, 3 tầng, SOLID, Git, đóng gói) | Chuẩn phương pháp phân tích, thiết kế OOP, kiểm thử |
| `Bo_the_Hoa_hoc_chien_thuat_THCS_V2_2_Bo_Bai_Chuan_1v1_v2.xlsx` | Đã đọc 100% | Đủ 8/8 sheet: `Tổng quan`, `Danh sách thẻ V2` (48 dòng), `Luật chơi nhanh` (21 quy tắc), `Tra cứu kiến thức`, `Ngân hàng câu hỏi` (12 câu), `Hướng dẫn Online`, `Cơ chế Cân Bằng`, `Bộ bài chuẩn 1v1` (40 Main + 20 Extra) | Nguồn chuẩn duy nhất cho luật chơi, thẻ bài, câu hỏi |
| Figma & bản xuất PNG 2× | Đã kiểm tra ảnh xuất 2× + đang kiểm tra link web | `4:2` (2048×1152), `14:2` Main Deck (4448×11476), `Extra Deck` (4448×6100), cộng 4 ảnh concept (`UI_Ban_Co_Chien_Thuat_1v1.jpg`, `La_Bai_*`) | Nguồn chuẩn hệ thống màu, card frame, HUD, lưới |

**Kiểm tra môi trường thực tế (`dotnet --info`, `python`, `node`, `git`):**
- **.NET SDK:** Đã cài sẵn `.NET 8.0.425` (LTS) và `.NET 10.0.401` (`Microsoft.AspNetCore.App 8.0.31` & `10.0.12`). Chọn **`.NET 8.0` (LTS)** làm target framework thống nhất (`net8.0`) để ổn định lâu dài với EF Core SQLite và SignalR.
- **Python:** `Python 3.14.4` (`openpyxl`, `pandas`, `pypdf`, `Pillow` đã cài sẵn) – dùng để sinh/kiểm tra chéo dữ liệu JSON từ Excel và sinh sơ đồ/kiểm chứng nếu cần.
- **Git:** `git 2.54.0.windows.1` đã sẵn sàng.
- **Node.js / npm:** **Chưa có trong `PATH` của máy hiện tại.** Ghi nhận tại `docs/OPEN_QUESTIONS.md` mục M-01; cần cài Node.js LTS (v20/v22) trước khi khởi tạo `ChemistryCardGame.Client` (React + TypeScript + Vite) ở Giai đoạn B.

---

## 2. Phạm vi sản phẩm & Chế độ chơi (PCU)

Theo nhánh quy đổi **Cờ AI / Thẻ bài / Boardgame theo lượt** của Checklist MI4090 (Nhóm 02 người):
1. **Bộ luật đầy đủ V2.2 (Bộ bài chuẩn 1v1 + Đính chính sân đấu):** 40 Main Deck (24 Nguyên tố, 5 Phép, 4 Bẫy, 3 Cân Bằng, 4 Thử Thách) + 20 Extra Deck (10 loại hợp chất, tổng 20 bản sao); 4.000/5.000 LP; 30 phút trận / 60 giây lượt / 20 giây câu hỏi; **5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy**; tổng hợp đơn giản vs phức tạp + Cân Bằng; chiến đấu ATK/DEF/Direct Attack; Thử Thách A/B/C/D chống gian lận server-side.
2. **4 chế độ chơi thực chất dùng chung Core Rule Engine (vượt ngưỡng ≥3 chế độ/mức AI):**
   - **Đấu nhanh 1v1 Online (Quick Match):** `MatchmakingQueue` ghép cặp theo rank/rating và thời gian chờ, có hủy tìm trận và chống ghép trùng.
   - **Phòng riêng 1v1 Online (Private Room):** Tạo phòng sinh `RoomCode` 6 ký tự (loại bỏ O/0, I/1), nhập mã tham gia, trạng thái `Waiting → Ready → Playing → Completed`, hỗ trợ reconnect.
   - **Luyện tập vs AI Dễ (`EasyAiStrategy`):** Bot chọn nước đi hợp lệ bằng heuristic nhẹ/ngẫu nhiên có kiểm soát, không đọc bài úp hay đáp án đúng.
   - **Luyện tập vs AI Khó (`HardAiStrategy`):** Bot chấm điểm nước đi theo lợi thế LP, ATK/DEF sân, cơ hội tổng hợp Extra Deck, xử lý đe dọa và tài nguyên, chạy bất đồng bộ có giới hạn thời gian/độ sâu.
3. **15 màn/luồng UI khác biệt thực chất** (xem `docs/design-audit.md`) và **12 Use Case** chia đều 6 TV1 / 6 TV2.
4. **35 định nghĩa thẻ chuẩn + 13 thẻ dự phòng (48 tổng)** với **≥12 loại thẻ/hiệu ứng có tương tác combo liên phân hệ**, trong đó kiểm thử đầy đủ tối thiểu 4 combo trọng tâm:
   - `H + O → H₂O` (Đơn giản, bảo vệ khỏi Đun nóng).
   - `Na + Cl → NaCl` (Đơn giản, rút 1 lá Main Deck; tương tác `Na` vs `H₂O`).
   - `Mg + O + Đun nóng → MgO` (Điều kiện nhiệt độ kích hoạt trong lượt).
   - `Axit loãng ↔ Mg/Al/Zn/Fe / Cu / NaOH / Ca(OH)₂ / Trung hòa` (Combo dãy hoạt động kim loại, phản hồi sát thương Zn, giảm sát thương Al, tăng DEF Cu, bẫy Trung hòa).

---

## 3. Lộ trình triển khai 11 bước (theo Giai đoạn A → B → C)

| Giai đoạn | Bước | Nội dung công việc | Đầu ra kiểm chứng | Trạng thái |
|---|---|---|---|---|
| **A – Khảo sát & Kế hoạch** | 1 | Đọc toàn bộ Excel, PDF (32 trang), Figma PNG & check SDK | Báo cáo khảo sát, `docs/OPEN_QUESTIONS.md` | Hoàn tất |
| **A – Khảo sát & Kế hoạch** | 2 | Lập kế hoạch, kiến trúc, chia việc TV1–TV2, checklist mapping, design audit | `PLAN.md`, `ARCHITECTURE.md`, `TEAM_WORK_SPLIT.md`, `checklist-mapping.md`, `design-audit.md` | Đang hoàn thiện |
| **Cổng duyệt** | — | **DỪNG CHỜ NGƯỜI DÙNG DUYỆT GIAI ĐOẠN A & `OPEN_QUESTIONS.md`** | Chữ ký duyệt của nhóm | Chờ duyệt |
| **B – Thiết kế chi tiết** | 3 | Viết GDD, 4W1H, GAME_RULES V2.2, USE_CASES (12 UC), DOMAIN_DICTIONARY, ALGORITHMS (4+ giả mã) | Hồ sơ phân tích đầy đủ trong `docs/` | Chưa bắt đầu |
| **B – Thiết kế chi tiết** | 4 | Vẽ UML `.puml` + xuất PNG/SVG: 01 Class Diagram tổng (≥20 lớp, 6 quan hệ), Package 3+ tầng, ≥4 sơ đồ động (State + Sequence xuyên TV1↔TV2) | `docs/UML/*.puml`, `*.svg`/`*.png` | Chưa bắt đầu |
| **B – Thiết kế dữ liệu** | 5 | Trích xuất 100% Excel V2.2 thành JSON chuẩn (`cards.json`, `standard_deck_v2_2.json`, `questions_v2_2.json`, `rules_v2_2.json`, `balance_config.json`) + Schema Validator | Bộ `data/*.json` khớp 100% Excel | Chưa bắt đầu |
| **B – Cài đặt Core (TV1+TV2)** | 6 | Dựng Solution `.NET 8`, `Contracts`, `Core` (thuần C#, State/Command/Strategy/Observer/Factory, `SynthesisResolver`, `CombatResolver`, `DeckShuffler`, `MatchmakingEngine`, `CustomExceptions`) | Build sạch `Core`, 0 dependency UI/ASP.NET/EF | Chưa bắt đầu |
| **B – Unit Test Core** | 7 | Viết ≥18 Unit Test AAA (≥9 TV1, ≥9 TV2, mỗi bên ≥2 Mock/Stub) + Test Quality Gates | `dotnet test` Core 100% PASS | Chưa bắt đầu |
| **B – Backend & Persistence** | 8 | Cài `Application`, `Infrastructure` (SQLite/EF Core, JSON Save/Load snapshot, Config loader), `WebApi` (REST Auth/Profile/Deck/History + SignalR `MatchHub` + AI runner + Timers) | Integration tests Save/Load & TV1↔TV2 PASS | Chưa bắt đầu |
| **B – Frontend React/Figma** | 9 | Dựng `Client` (React + TS + Vite) bám sát Figma (`4:2`, `14:2`, `14:48`), `AudioManager`, nối REST + SignalR, đầy đủ 15 màn + states (loading/error/reconnect/replay) | Chạy end-to-end 2 trình duyệt & vs AI | Chưa bắt đầu |
| **C – Kiểm chứng & Bàn giao** | 10–11 | Playtest chéo ≥15 ca, `BUG_LOG.md` ≥6 lỗi + ≥3 Regression tests (tổng ≥26 tests PASS), Live Fault-Injection, đối chiếu UML–Code 100%, Clean-room build ≤3 phút, README, kịch bản video demo | Bộ hồ sơ bàn giao hoàn chỉnh | Chưa bắt đầu |
