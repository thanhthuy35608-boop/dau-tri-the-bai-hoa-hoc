# KIỂM TOÁN THIẾT KẾ FIGMA & BẢN ĐỒ MÀN HÌNH (DESIGN AUDIT & WIREFRAMES)

> **Nguồn kiểm tra:**
> 1. Link Figma trực tiếp (`https://www.figma.com/design/jPjL5iB9p6kg6PuGHYETku/Untitled?node-id=0-1&t=5UxSR4zY6QgAAoMR-1`): Đã mở ở chế độ view-only; xác nhận `Page 1` chỉ có đúng **3 top-level frames**: `4:2` (`Hóa học chiến thuật · Đồ họa game 1v1`), `14:2` (`Main Deck · Bộ thẻ hóa học V2.2`), và `14:27` (`Extra Deck · Bộ thẻ hóa học V2.2`). Không có frame riêng cho Đăng nhập, Hồ sơ, Matchmaking, Lobby phòng, Lịch sử hoặc Cài đặt.
> 2. 3 bản xuất PNG 2× trong workspace: `Hóa học chiến thuật · Đồ họa game 1v1.png` (`2048×1152`), `Main Deck · Bộ thẻ hóa học V2.2.png` (`4448×11476`), `Extra Deck · Bộ thẻ hóa học V2.2.png` (`4448×6100`).

---

## 1. Bảng kiểm toán các Frame Figma hiện có

| Node ID | Tên Frame | Kích thước chuẩn (1×) | Thành phần chính | Trạng thái ánh xạ code |
|---|---|---|---|---|
| `4:2` | `Hóa học chiến thuật · Đồ họa game 1v1` | `1024 × 576 px` (16:9) | `4:3 Nền phòng thí nghiệm`, `4:4 HUD trận đấu`, `4:5 Sân đấu đối thủ`, `4:6 Dải phân cách chiến trường`, `4:7 Sân đấu của bạn`, `4:9 Thông tin lượt` | Ánh xạ vào `BattleArenaPage` (Màn đấu bài 1v1) |
| `14:2` | `Main Deck · Bộ thẻ hóa học V2.2` | `2224 × 5738 px` | `Nhận diện và quy ước thẻ` + 8 hàng × 5 cột = 40 lá (`HC22-M001` → `HC22-M040`) | Ánh xạ vào `DeckLibraryPage` (tab Main Deck + bộ lọc) |
| `14:27` | `Extra Deck · Bộ thẻ hóa học V2.2` | `2224 × 3050 px` | `14:28 Nhận diện và quy ước thẻ` + 4 hàng × 5 cột = 20 lá (`HC22-X001` → `HC22-X020`) | Ánh xạ vào `DeckLibraryPage` (tab Extra Deck) |
| `14:48` | `HC22-M001 · Hiđro` (Card mẫu) | `400 × 640 px` (tỷ lệ 5:8) | Viền cấp (I/II/III), Header (Cấp + Tên + Ký hiệu), Minh họa, Dải loại + ATK/DEF, Panel ngà (Hiệu ứng + Kiến thức THCS), Footer (`HC22-*` + `MÃ GỐC`) | Ánh xạ vào `CardFullView` & `CardCompactView` |

---

## 2. Design Tokens chuẩn hóa từ Figma

### 2.1. Bảng màu (Color Tokens)
- **Nền chính & Bề mặt tối:**
  - `--bg-canvas`: `#080f20` (Nền bộ sưu tập thẻ)
  - `--bg-lab-deep`: `#05172c` / `#071e42` (Nền HUD & phòng lab)
  - `--bg-card-surface`: `#101f39` / `#142341` (Nền thân thẻ & panel phụ)
  - `--bg-slot-empty`: `#07152c` với viền `#0f4882` / `#48c8fa` (Ô sân đấu)
  - `--bg-panel-ivory`: `#f1f0e4` (Panel nội dung Hiệu ứng & Kiến thức trên mặt thẻ, chữ `#142638` / `#496075`)
- **Accent & Viền năng lượng:**
  - `--accent-cyan`: `#48c8fa` (Viền phát sáng HUD, khung minh họa, dải "KHU VỰC ĐẤU")
  - `--tier-bronze` (Cấp I · Đồng): `#d99a69`
  - `--tier-silver` (Cấp II · Bạc): `#cbd5e1` / `#94a3b8`
  - `--tier-gold` (Cấp III · Vàng): `#facc15` / `#eab308`
- **Màu phân loại thẻ (Category Legend trong `14:2` & `14:27`):**
  - Nguyên tố / đơn chất: Xanh lam (`#2563eb` / `#38bdf8`)
  - Hợp chất: Tím (`#6634a5` / `#a855f7`)
  - Bài phép: Xanh lá (`#16a34a` / `#22c55e`)
  - Bài bẫy: Hồng (`#db2777` / `#ec4899`)
  - Cân Bằng nguyên tử: Xanh ngọc (`#14b8a6` / `#2dd4bf`)
  - Thử Thách hóa học: Vàng (`#eab308` / `#facc15`)
- **Nút hành động chính (Frame `4:2`, cụm 2×2 góc dưới phải):**
  - `ĐẶT BÀI`: Nền xanh dương `#1d4ed8` / `#2563eb`
  - `TỔNG HỢP`: Nền tím `#6634a5`
  - `TẤN CÔNG`: Nền đỏ `#9b2932`
  - `KẾT THÚC LƯỢT`: Nền vàng hổ phách `#855f0a`
- **Thanh LP:**
  - Đối thủ: thanh đỏ trên nền `#071f43`
  - Người chơi: thanh xanh lá ngọc trên nền `#071e41`

### 2.2. Typography, Lưới & Khoảng cách
- **Font:** `Inter`, sans-serif (fallback `system-ui`).
- **Tỷ lệ Card:** `5:8` (`400 × 640 px` ở chi tiết; thu gọn tỷ lệ tương ứng trong tay bài và ô sân).
- **Lưới Bộ sưu tập:** 5 cột trên desktop rộng (`>=1280px`), 3–4 cột trên laptop nhỏ, 2 cột trên tablet, giữ nguyên tỷ lệ 5:8 không méo thẻ.
- **Trạng thái tương tác bắt buộc:** `hover` (nâng viền cyan phát sáng), `selected` (viền cyan đậm + badge chọn), `disabled` (giảm opacity + khóa cursor), `invalid move` (rung nhẹ + toast lỗi tiếng Việt), `turn timer warning` (đồng hồ <= 10s chuyển đỏ nhấp nháy nhẹ), `loading`, `empty`, `reconnecting`.

---

## 3. Lưu ý xung đột Figma ↔ Excel cần duyệt (`OPEN_QUESTIONS.md`)
1. Frame `4:2` vẽ 2 ô `BÀI PHÉP 1` và `BÀI PHÉP 2` mỗi bên — khớp hoàn toàn với đính chính quy tắc mới (**2 ô Phép/Bẫy** mỗi người chơi). Sân Nguyên tố/Hợp chất hiển thị **5 ô** cân đối ở khu trung tâm trên `BattleArenaPage`.
2. Text hiệu ứng trên nhiều lá bản sao trong ảnh `14:2` và `14:27` bị lệch dòng (do Figma tự ghi chú mã gốc 10, 27, 59 và thực tế lệch trên các bản sao kế tiếp). Đề xuất mặc định: **100% text/ATK/DEF/hiệu ứng/kiến thức lấy từ Excel V2.2**, chỉ lấy hệ thống đồ họa và artwork từ Figma.

---

## 4. Danh mục 15 Màn hình / Overlay & Wireframe màn mở rộng

> **Ghi chú minh bạch:** Màn `07`, `08`, `09` bám trực tiếp các frame `4:2`, `14:2`, `14:27`, `14:48` của Figma. Các màn `01–06` và `10–15` là **màn mở rộng do nhóm thiết kế từ chính Design System của Figma** (`#080f20`, `#101f39`, `#48c8fa`, viền góc vát công nghệ lab), trình bày wireframe để nhóm duyệt trong Giai đoạn A.

| STT | Màn hình / Overlay | Route / Component | Nguồn thiết kế | Ánh xạ Use Case |
|---|---|---|---|---|
| 01 | Đăng nhập / Đăng ký | `/auth` (`AuthPage`) | Mở rộng từ Figma DS | UC07 |
| 02 | Trang chủ / Main Menu | `/` (`MainMenuPage`) | Mở rộng từ Figma DS | UC07, UC08, UC09, UC10 |
| 03 | Hồ sơ người chơi / Rank / Thống kê | `/profile` (`ProfilePage`) | Mở rộng từ Figma DS | UC07 |
| 04 | Đấu nhanh 1v1 / Hàng đợi ghép trận | `/play/quick-match` (`QuickMatchPage`) | Mở rộng từ Figma DS | UC08 |
| 05 | Tạo phòng / Nhập mã phòng | `/play/private-room` (`PrivateRoomPage`) | Mở rộng từ Figma DS | UC09 |
| 06 | Lobby phòng (Ready State & Chọn mode AI) | `/room/:roomCode` (`RoomLobbyPage`) | Mở rộng từ Figma DS | UC01, UC09 |
| 07 | Bộ bài chuẩn & Thư viện thẻ (Main 40 / Extra 20 / Dự phòng) | `/decks` (`DeckLibraryPage`) | **Figma `14:2` & `14:27`** | UC10 |
| 08 | Chi tiết lá bài / Tra cứu kiến thức THCS | `CardDetailModal` | **Figma `14:48`** | UC10 |
| 09 | Màn đấu bài 1v1 (Bàn đấu + Tay bài + HUD) | `/match/:matchId` (`BattleArenaPage`) | **Figma `4:2`** | UC01–UC06 |
| 10 | Modal Tổng hợp Hợp chất & Cân Bằng | `SynthesisModal` | Mở rộng từ Figma DS | UC03 |
| 11 | Modal Câu hỏi Thử Thách A/B/C/D (20 giây) | `ChallengeModal` | Mở rộng từ Figma DS | UC06 |
| 12 | Kết quả trận / Match Summary / Nhật ký | `MatchResultModal` | Mở rộng từ Figma DS | UC01, UC11 |
| 13 | Lịch sử trận đấu / Xem lại nhật ký & BXH | `/history` (`HistoryLeaderboardPage`) | Mở rộng từ Figma DS | UC11 |
| 14 | Cài đặt Âm thanh (BGM/SFX) & Hướng dẫn Luật V2.2 | `/settings` (`SettingsGuidePage`) | Mở rộng từ Figma DS | UC12 |
| 15 | Pause / Settings Overlay trong trận & Rematch | `InMatchOverlay` | Mở rộng từ Figma DS | UC12 |

### Wireframe các màn mở rộng (Design System `#080f20` + viền `#48c8fa` + chữ Inter)

```text
[01. AuthPage]                         [02. MainMenuPage]
+-----------------------------------+  +----------------------------------------+
|   HÓA HỌC CHIẾN THUẬT (Badge)     |  | Avatar | Tên | Rank | [Hồ sơ] [Cài đặt]|
| +-------------------------------+ |  +----------------------------------------+
| | [Đăng nhập] | [Đăng ký]       | |  |  +----------------+ +----------------+ |
| | Tên đăng nhập: [____________] | |  |  | ĐẤU NHANH 1V1  | | PHÒNG RIÊNG MÃ | |
| | Mật khẩu:      [____________] | |  |  +----------------+ +----------------+ |
| | Tên hiển thị:  [____________] | |  |  +----------------+ +----------------+ |
| |   [ Vào Phòng Thí Nghiệm ]    | |  |  | LUYỆN TẬP AI   | | BỘ BÀI CHUẨN   | |
| +-------------------------------+ |  |  | (Dễ / Khó)     | | (40M / 20E)    | |
| ! Mô phỏng học tập THCS           |  |  +----------------+ +----------------+ |
+-----------------------------------+  |  [ Lịch sử trận & Bảng xếp hạng ]      |
                                       +----------------------------------------+

[05–06. PrivateRoom & RoomLobby]       [10. SynthesisModal]
+-----------------------------------+  +----------------------------------------+
| MÃ PHÒNG: [ A7K9P2 ] [Sao chép]   |  | CHỌN CÔNG THỨC EXTRA DECK (20 lá)      |
| Trạng thái: Đang chờ / Sẵn sàng   |  | [H2O (Đơn giản)] [Fe2O3 (Phức tạp)] ...|
| +---------------+ +-------------+ |  | Nguyên tố cần: Fe + O                  |
| | Chủ phòng (A) | | Khách (B)   | |  | Bắt buộc thêm: [1x Cân Bằng nguyên tử]|
| | Rank | [SẴN]  | | Rank | [CHỜ]| |  | Chọn lá từ Tay/Sân: [Fe#1] [O#2] [CB]  |
| +---------------+ +-------------+ |  | Tóm tắt chi phí -> [XÁC NHẬN TỔNG HỢP] |
| [BẮT ĐẦU TRẬN] / [RỜI PHÒNG]      |  +----------------------------------------+
+-----------------------------------+

[11. ChallengeModal (20s)]             [12. MatchResultModal]
+-----------------------------------+  +----------------------------------------+
| THỬ THÁCH HÓA HỌC   [20s] +300 LP |  |       CHIẾN THẮNG / THẤT BẠI / HÒA     |
| Câu hỏi: ........................ |  | LP Bạn: 2.300 | LP Đối thủ: 0          |
| [A] ............ [B] ............ |  | Số lượt: 11   | Hợp chất tạo: H2O, MgO |
| [C] ............ [D] ............ |  | Câu hỏi đúng: 2/3 | Rank: +25 điểm     |
| (Khóa 1 đáp án; server chấm)      |  | [CHƠI LẠI / REMATCH] [XEM LOG] [MENU]  |
+-----------------------------------+  +----------------------------------------+
```
