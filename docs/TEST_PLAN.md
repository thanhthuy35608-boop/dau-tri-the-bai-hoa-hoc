# KẾ HOẠCH KIỂM THỬ & PLAYTEST CHÉO (`TEST_PLAN.md`)

## 1. Chiến lược kiểm thử (≥26 Automated Tests)
- **Unit Tests Pure Logic (`Core.Tests`: 24 tests + `Application.Tests`: 2 tests = 26 Unit Tests):**
  - TV1 sở hữu 14 Unit Tests (`Tv1GameplayTests.cs`) + TV2 sở hữu 12 Unit Tests (`Tv2OnlineAndDeckTests.cs` & `ApplicationServiceTests.cs`).
  - Dùng chuẩn **AAA (Arrange–Act–Assert)**, phủ **Equivalence Partitioning (EP)**, **Boundary Value Analysis (BVA)** (`LP=0`, `LP=5000`, `5 Monster slots`, `2 Spell/Trap slots`, `20s` challenge, `30m` match), trạng thái cấm và ngoại lệ.
  - Mocks/Stubs/Fakes chéo: `SequenceRandomProvider`, `FakeClock`, `SpyMatchEventObserver`, `FakePlayerRepo`, `FakeMatchRepo`, `FakeStore`, `FakeNotifier`, `FakeSaveStorage`.
- **Integration & Regression Tests (`IntegrationTests`: 8 tests):**
  - Save/Load Round-Trip (`SaveLoad_RoundTrip_Preserves5MonsterSlots2SpellTrapSlotsAndFullState`) + File JSON hỏng/thiếu trường (`SaveLoad_CorruptedJsonOrMissingFields_ThrowsSaveCorruptedExceptionSafely`).
  - 3 ca tương tác xuyên TV1↔TV2 qua `WebApplicationFactory<Program>` + SQLite thật (Private Room 2 người, QuickMatch queue, Practice AI Hard + MatchHistory).
  - 3 ca Regression gắn trực tiếp với `BUG-001`, `BUG-002`, `BUG-003` trong `docs/BUG_LOG.md`.

## 2. Kịch bản Live Fault-Injection (Kiểm chứng đột biến)
1. **TV1 Fault-Injection:** Sửa `Math.Max(0, CurrentLp - amount)` trong `LifePointManager.ApplyDamage` thành `CurrentLp -= amount` (cho phép LP âm) → chạy `dotnet test` → `LifePointManager_ApplyDamageAndHeal_RespectsBounds0To5000` chuyển **FAIL** ngay lập tức; dùng Debugger đặt Breakpoint kiểm tra Watch & sửa lại PASS 100%.
2. **TV2 Fault-Injection:** Bỏ kiểm tra `!c.Definition.IsStandard` trong `StandardDeckValidator` hoặc đổi `SchemaVersion` check trong `MatchSnapshotMapper` → chạy `dotnet test` → `StandardDeckValidator_BackupCardOrWrongQuantity_ThrowsInvalidDeckException` / `SaveLoad_CorruptedJsonOrMissingFields_ThrowsSaveCorruptedExceptionSafely` chuyển **FAIL** ngay lập tức.

## 3. Bảng Playtest Chéo (15 kịch bản: TV1 test TV2 & TV2 test TV1)

| Ca # | Người test | Phân hệ được test | Kịch bản kiểm tra | Kết quả mong đợi | Trạng thái |
|---|---|---|---|---|---|
| PT-01 | TV1 | TV2 Auth | Đăng ký tài khoản mới + Đăng nhập sai mật khẩu | Đăng ký tạo token; sai MK báo lỗi lịch sự | Đạt (Auto-tested) |
| PT-02 | TV1 | TV2 Room | Tạo phòng riêng → sao chép mã 6 ký tự (không chứa O/0/I/1) | Sinh mã hợp lệ, trạng thái `Waiting` | Đạt (Auto-tested) |
| PT-03 | TV1 | TV2 Room | Tự nhập mã phòng của chính mình | Chặn với `RoomAccessDeniedException` | Đạt (Unit-tested) |
| PT-04 | TV1 | TV2 Room | Người 2 nhập mã → cả hai Ready → vào màn đấu | Khởi tạo `MatchSession` 40/20 + 5 lá tay | Đạt (Auto-tested) |
| PT-05 | TV1 | TV2 QuickMatch | 2 tài khoản bấm Đấu nhanh → 1 người hủy trước khi ghép | Hủy sạch ticket, không ghép ma | Đạt (Auto-tested) |
| PT-06 | TV1 | TV2 Deck | Mở Bộ bài chuẩn → lọc `Hợp chất`, tìm `CaCO3`, mở chi tiết | Hiện đủ 20 Extra + 40 Main + 13 Dự phòng | Đạt (Build & API) |
| PT-07 | TV1 | TV2 Audio | Tắt BGM, chỉnh SFX 30%, F5 tải lại trang | Cấu hình được khôi phục bền vững | Đạt (AudioManager + DB) |
| PT-08 | TV2 | TV1 Board 5/2 | Đặt đủ 5 Nguyên tố + 2 Phép/Bẫy → thử đặt lá thứ 6/thứ 3 | Sân chứa đủ 5/2 và chặn vượt ô | Đạt (Unit + Reg) |
| PT-09 | TV2 | TV1 Synthesis | Tổng hợp `H + O -> H2O` (không Cân Bằng) & `Fe + O + CB -> Fe2O3` | Đơn giản không cần CB; Phức tạp trừ 1 CB | Đạt (Unit-tested) |
| PT-10 | TV2 | TV1 Synthesis | Chọn thiếu nguyên tố hoặc hủy modal tổng hợp | Hoàn nguyên 100% tay bài, không mất lá | Đạt (Unit-tested) |
| PT-11 | TV2 | TV1 MgO + Heat | Tổng hợp `MgO` khi chưa dùng `Đun nóng`, rồi dùng `Đun nóng` | Chặn khi thiếu nhiệt; thành công sau khi mở | Đạt (Unit-tested) |
| PT-12 | TV2 | TV1 Combat/Natri | Dùng `Natri` đánh `H2O` đối thủ, sau đó đánh trực tiếp sân trống | Chặn đánh `H2O`; đánh trực tiếp gây 1.100 LP | Đạt (Unit-tested) |
| PT-13 | TV2 | TV1 Acid/Trap | Dùng `Axit loãng` vào `Zn`, rồi vào sân có `NaOH + Trung hòa` | `Zn` phản 200 LP; `Trung hòa` hủy Axit | Đạt (Unit-tested) |
| PT-14 | TV2 | TV1 Challenge | Mở Thử Thách 20s → trả lời đúng (+300 LP) → thử dùng lá thứ 4 | Cap 5.000 LP; chặn lá thứ 4 trong trận | Đạt (Unit-tested) |
| PT-15 | TV2 | TV1+TV2 Rematch | Kết thúc trận → bấm Chơi lại / Rematch 2 lần | Tạo `MatchId` mới, LP=4.000, 0 rác cũ | Đạt (Unit + App) |
