# KỊCH BẢN THUYẾT TRÌNH BÁO CÁO BÀI TẬP LỚN MI4090 (12–15 PHÚT)

**Đề tài:** HÓA HỌC CHIẾN THUẬT – CHEMISTRY CARD GAME (V2.2)  
**Học phần:** Lập trình hướng đối tượng (MI4090) – Đại học Bách khoa Hà Nội  
**Quy mô nhóm:** 02 thành viên (**TV1**: Core Gameplay & Battle UI | **TV2**: Online, Player, Deck, AI & Lobby UI)  
**Tổng thời lượng dự kiến:** **13 phút 30 giây** (nằm gọn trong khung 12–15 phút, chừa thời gian hỏi đáp A ↔ B / Live OCP).

---

## Phân bổ thời lượng tổng thể

| Phần | Slide | Người trình bày | Thời lượng | Mục tiêu trọng tâm |
|---|---|---|---:|---|
| **I. Giới thiệu dự án** | Slide 1 – 3 | TV1 + TV2 | `1p 45s` | Giới thiệu đề tài, giá trị giáo dục THCS & trải nghiệm lượt chơi |
| **II. Khảo sát & Đặc tả** | Slide 4 – 6 | TV2 (4, 6) + TV1 (5) | `2p 00s` | 4W1H ánh xạ Code, luật V2.2 + sân `5+2`, 12 Use Cases |
| **III. Phân tích & Thiết kế** | Slide 7 – 13 | TV1 + TV2 luân phiên | `4p 15s` | 17 nhóm Entity/VO, 4 thuật toán Big-O, UML 6 quan hệ, 5 tầng, 5 GoF |
| **IV. Hiện thực OOP & SOLID** | Slide 14 – 16 | TV1 (14) + TV2 (15–16) | `2p 00s` | Encapsulation/LSP/DIP bằng code thật + JSON/SQLite/Save-Load |
| **V. Kiểm thử & Sản phẩm** | Slide 17 – 22 | TV2 (17–19) + TV1 (20–22) | `3p 30s` | 35/35 xUnit PASS, phân công nhóm & Git, Demo thật 7 bước, Đánh giá |
| **Phụ lục đối chiếu** | Slide 23 | Tham chiếu khi hỏi đáp | — | Bảng ánh xạ 20 tiêu chí MI4090 ↔ Slide ↔ Mã nguồn |

---

## Kịch bản chi tiết từng Slide

### PHẦN I – GIỚI THIỆU DỰ ÁN (1 phút 45 giây)

- **Slide 1 – Trang bìa (TV1, ~30s):**  
  *"Kính chào thầy/cô và các bạn. Hôm nay nhóm gồm 2 thành viên là [TV1] và [TV2] xin trình bày báo cáo Bài tập lớn môn Lập trình hướng đối tượng MI4090 với đề tài **Hóa Học Chiến Thuật – Chemistry Card Game V2.2**. Đây là game thẻ bài chiến thuật theo lượt 1v1 trên nền tảng Web dành cho học sinh THCS, xây dựng với lõi Pure C# .NET 8 tách biệt khỏi giao diện React TypeScript."*
- **Slide 2 – Tổng quan đề tài (TV2, ~35s):**  
  *"Về bối cảnh, môn Hóa học THCS có nhiều kiến thức dễ khô khan như hóa trị, công thức và dãy hoạt động kim loại. Nhóm lồng ghép trực tiếp kiến thức này vào game chiến thuật theo lượt, đồng thời luôn hiển thị cảnh báo mô phỏng an toàn học đường. Điểm khác biệt cốt lõi là bộ bài chuẩn công bằng tuyệt đối **40 Main + 20 Extra** cho cả hai người chơi; điểm Rank chỉ để ghép trận chứ không cộng chỉ số chiến đấu; toàn bộ logic kiểm tra ở Server."*
- **Slide 3 – Ý tưởng & Trải nghiệm trò chơi (TV1, ~40s):**  
  *"Mỗi lá bài mang hiệu ứng sát với tính chất hóa học: ví dụ Natri tránh Nước, Sắt tăng DEF khi có Oxi và Nước, Axit loãng tác động lên kim loại đứng trước H. Một lượt chơi kéo dài tối đa 60 giây gồm 4 pha: Rút bài, Hành động (đặt bài, tổng hợp hợp chất, trả lời Thử Thách 20 giây), Chiến đấu và Kết thúc lượt."*

---

### PHẦN II – KHẢO SÁT & ĐẶC TẢ TRÒ CHƠI (2 phút 00 giây)

- **Slide 4 – Phân tích 4W1H (TV2, ~35s):**  
  *"Bám sát bước 1 của hướng dẫn MI4090, nhóm lập bảng 4W1H ánh xạ 1-1 sang mã nguồn: WHO gồm PlayerAccount, AI Bot và RuleEngine; WHAT quản lý luật V2.2 và LP trong LifePointManager; WHERE gồm 15 màn hình React; WHEN điều khiển bởi State Machine và bộ đếm 60s/20s/30 phút; HOW nhận lệnh có ActionId qua REST/SignalR và lưu trữ JSON/SQLite."*
- **Slide 5 – Luật chơi, Sân 5+2 & Game Loop (TV1, ~45s):**  
  *"Trên cơ sở Excel V2.2 và bản đính chính sân đấu mới nhất, mỗi bên có **5 ô Nguyên tố/Hợp chất** và **2 ô Bài Phép/Bẫy** (Thử Thách không chiếm ô sân). Khi tổng hợp, hệ thống phân biệt Hợp chất đơn giản (như H₂O, HCl — không dùng Cân Bằng) và Hợp chất phức tạp (như Fe₂O₃, NaOH — bắt buộc 1 lá Cân Bằng nguyên tử)."*
- **Slide 6 – Sơ đồ Use Case & Phân công (TV2, ~40s):**  
  *"Nhóm thiết kế 12 Use Cases chia đều: TV1 phụ trách UC01–UC06 về ván đấu và chiến đấu; TV2 phụ trách UC07–UC12 về tài khoản, ghép trận, phòng mã, thư viện thẻ và lưu/tải. Hai phân hệ liên kết chặt chẽ qua UC01 (khởi tạo trận) và UC11/UC12 (Save/Load và Rematch)."*

---

### PHẦN III – PHÂN TÍCH & THIẾT KẾ (4 phút 15 giây)

- **Slide 7 – Phân tích Thực thể Miền (TV1, ~35s):**  
  *"Nhóm xây dựng 17 nhóm thực thể và Value Object thực chất trong Core, không dùng Anemic Model. Ví dụ LifePointManager giữ bất biến 0 ≤ LP ≤ 5000; DuelBoard bảo vệ đúng 5 + 2 FieldSlot; PlayerRank tách biệt khỏi chỉ số chiến đấu."*
- **Slide 8 – 4 Thuật toán Cốt lõi (TV1 & TV2 mỗi người ~25s = 50s):**  
  - **TV1:** *"Về phần Gameplay, SynthesisResolver thực hiện giao dịch nguyên tử (atomic) — kiểm tra đủ điều kiện trước khi trừ bài để hủy hoặc timeout không mất thẻ; CombatResolver xử lý đối kháng ATK/DEF, phản sát thương và quy tắc Natri/H₂O trong $O(M+E)$."*  
  - **TV2:** *"Về phần hệ thống Online, DeckShuffler xáo độc lập 40 lá cho từng người bằng Fisher–Yates $O(n)$; MatchmakingEngine nới dần cửa sổ Rank theo thời gian chờ nhưng chặn tự ghép trùng PlayerId."*
- **Slide 9 & 10 – UML Class Diagram & 6 Quan hệ (TV1 Slide 9 ~35s, TV2 Slide 10 ~35s):**  
  *"Sơ đồ lớp gồm 28+ lớp thực chất được tách thành 2 trang để dễ đọc. Slide 9 minh họa cụm Aggregate Root MatchSession – DuelBoard và cây kế thừa 6 loại thẻ từ CardDefinition. Slide 10 minh họa cụm RuleEngine, AI, Phòng đấu cùng đủ 6 quan hệ UML đúng ngữ nghĩa vòng đời (Composition khởi tạo nội bộ `FieldSlot` vs Aggregation giữ tham chiếu `PlayerAccount`)."*
- **Slide 11 – UML State & Sequence Diagram (TV1, ~35s):**  
  *"State Machine mô tả vòng đời pha lượt chơi của TurnManager với các Guard màu đỏ chặn lệnh cấm (như đặt bài ở pha Chiến đấu). Sequence Diagram bên phải cho thấy luồng gọi xuyên TV2 → TV1 → SignalR khi mở và chấm câu hỏi Thử Thách 20 giây."*
- **Slide 12 – Kiến trúc Hệ thống 5 tầng (TV2, ~30s):**  
  *"Solution tổ chức thành 5 project sạch sẽ: Contracts và Core thuần C# nằm ở lõi, 0 `using` Web hay UI, giúp 24/24 test trong Core.Tests chạy Headless độc lập. WebApi đóng vai trò adapter và Composition Root duy nhất."*
- **Slide 13 – 5 GoF Design Patterns (TV1, ~35s):**  
  *"Nhóm hiện thực 5 GoF Pattern: State (`TurnManager`), Command (12 lệnh `IMatchActionCommand` làm cầu nối TV2→TV1), Strategy (13 hiệu ứng thẻ & AI Dễ/Khó), Observer (`MatchEventPublisher` cầu nối TV1→TV2 tới SignalR) và Factory Method (`StandardCardFactory`, `DefaultEffectFactory`, `AiStrategyFactory`)."*

---

### PHẦN IV – HIỆN THỰC HÓA OOP & SOLID (2 phút 00 giây)

- **Slide 14 – 4 Nguyên lý OOP (TV1, ~40s):**  
  *"Bốn nguyên lý OOP được minh họa trực tiếp bằng mã nguồn C#: Đóng gói ẩn `CurrentLp` và bọc `IReadOnlyList`; Trừu tượng qua `CardDefinition` và Interface ở Contracts; Kế thừa 6 loại thẻ và 7 `DomainException`; Đa hình qua Dynamic Binding `ICardEffectStrategy.Execute()`, không ép kiểu `is/as`."*
- **Slide 15 – SOLID & Clean Architecture (TV2, ~40s):**  
  *"Mỗi lớp giữ đúng 1 trách nhiệm (SRP), mở rộng dễ dàng bằng Live OCP cho cả 2 TV (TC-U13 & TC-U23), đảm bảo Cross-Module LSP, chia nhỏ Interface ISP (`IRandomProvider`, `IClock`, `ISaveStorage`) và đảo ngược phụ thuộc DIP tiêm qua Constructor tại `WebApi/Program.cs`."*
- **Slide 16 – Dữ liệu Ngoài JSON & Save/Load (TV2, ~40s):**  
  *"Toàn bộ 48 thẻ, 12 câu hỏi và thông số cân bằng được tách ra `data/*.json` (schema 2.2.0). SQLite lưu tài khoản PBKDF2 và lịch sử trận; Save/Load dùng `GameStateSnapshotDto` đồng bộ cả 2 phân hệ và ném `SaveCorruptedException` nếu JSON hỏng. `MatchViewProjector` luôn ẩn bài úp và đáp án đúng trước khi trả về Client."*

---

### PHẦN V – KIỂM THỬ, SẢN PHẨM & ĐÁNH GIÁ (3 phút 30 giây)

- **Slide 17 – Kiểm thử Phần mềm (TV2, ~40s):**  
  *"Chạy trực tiếp `dotnet test ChemistryCardGame.slnx` cho kết quả **35/35 Automated Tests PASS (100%, 0 Error, 0 Warning)**: 24 Core Unit Tests, 2 Application Tests và 9 Integration/Regression Tests (gắn với BUG-001..003 trong `BUG_LOG.md`). Nhóm cũng ghi nhận rõ khoảng trống chưa có Playwright E2E và ảnh chụp IDE Test Runner."*
- **Slide 18 – Git & Phân công Nhóm (TV2, ~30s):**  
  *"Bảng phân công cho thấy TV1 và TV2 đều tự code đủ 4 mảng: Domain – Pattern – Test – UI. Nhóm đã chuẩn bị `.gitignore` và quy ước nhánh Branch/PR, đồng thời báo cáo trung thực hiện tại thư mục dự án chưa khởi tạo `.git/` nên chưa có thống kê commit/blame — nhóm sẽ bổ sung trước buổi bảo vệ."*
- **Slide 19 & 20 – Giao diện Thực tế & Demo 7 Bước (TV1, ~1p 20s):**  
  *"Slide 19 và 20 sử dụng hoàn toàn ảnh chụp ứng dụng chạy thật tại `http://localhost:5080`. Từ đăng nhập, Main Menu, chi tiết thẻ, bàn đấu 5 ô Nguyên tố + 2 ô Phép/Bẫy, đến các bước trong trận: đặt Natri, mở Modal Tổng hợp ghép CO₂ không cần Cân Bằng, trả lời Thử Thách 20s tăng LP lên 4.300, chuyển pha Chiến đấu và kết thúc trận có Rematch sạch."*
- **Slide 21 & 22 – Đánh giá, Kết luận & Cảm ơn (TV1 + TV2, ~1p 00s):**  
  *"Nhóm tổng kết các kết quả đạt được, chỉ rõ những hạn chế còn lại như chưa khởi tạo Git, cần đưa thêm cờ `HasActivatedEffectThisTurn` vào Snapshot và giữ modal giải thích câu hỏi thêm 2 giây. Em xin trân trọng cảm ơn thầy/cô đã lắng nghe; nhóm xin sẵn sàng demo trực tiếp, chạy Test Runner, Debug Call Stack và mở rộng Live OCP theo yêu cầu của thầy/cô."*
