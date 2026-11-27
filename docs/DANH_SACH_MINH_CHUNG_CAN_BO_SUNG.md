# DANH SÁCH MINH CHỨNG CÒN THIẾU CẦN NHÓM BỔ SUNG (`DANH_SACH_MINH_CHUNG_CAN_BO_SUNG.md`)

> Tài liệu này liệt kê trung thực toàn bộ thông tin hành chính và minh chứng kiểm định còn thiếu khi đối chiếu mã nguồn, tài liệu dự án và `Checklist_BTL_Game_v2026.xlsx` (Nhóm 02 người) trước khi bảo vệ chính thức.

---

## 1. Thông tin hành chính trên Trang bìa & Phiếu chấm (Slide 1)

| Hạng mục thiếu | Vị trí trong Slide | Hành động nhóm cần bổ sung |
|---|---|---|
| **Mã nhóm & Mã lớp học phần** | Slide 1 | Điền chính xác mã nhóm và mã lớp HP (VD: `174374-MI4090`). |
| **Họ tên & MSSV của TV1, TV2** | Slide 1 | Điền đầy đủ Họ tên – MSSV tương ứng vai trò TV1 và TV2. |
| **Tên Giảng viên hướng dẫn** | Slide 1 | Điền học vị và họ tên giảng viên hướng dẫn lớp của nhóm. |

---

## 2. Minh chứng Git & Đóng góp Nhóm 40%–60% (Tiêu chí 1.4 — Slide 18, 21)

| Hạng mục thiếu | Hiện trạng kiểm tra thực tế | Hành động nhóm cần thực hiện |
|---|---|---|
| **Kho lưu trữ `.git/` chưa tồn tại** | Chạy `git log` tại `d:\OOP THẺ` trả về `fatal: not a git repository`. | 1. Chạy `git init`, tạo nhánh `main`, `develop`, `feature/tv1-*`, `feature/tv2-*`.<br>2. Thực hiện tối thiểu **24 commits thực chất** qua quy trình Branch → Commit → Pull Request → Merge (mỗi thành viên đóng góp **40%–60%** mã logic).<br>3. Đẩy lên GitHub/GitLab và điền link repo vào `Checklist_BTL_Game_v2026.xlsx`. |
| **Ảnh minh chứng `git log` / `git shortlog` / `git blame`** | Chưa có dữ liệu thực tế nên không đưa vào Slide 18. | Chụp ảnh kết quả lệnh `git shortlog -sn --no-merges`, lịch sử PR/Merge và `git blame` trên thư mục `src/` để dán vào Slide 18. |

---

## 3. Minh chứng Kiểm thử & Thực nghiệm Bảo vệ (Tiêu chí 1.4, 4.2, 4.6, 5.2, 5.3 — Slide 17, 20, 21)

| Hạng mục thiếu | Hiện trạng kiểm tra thực tế | Hành động nhóm cần thực hiện |
|---|---|---|
| **Video Demo sản phẩm (3–5 phút)** | Chưa có tệp video demo trong workspace. | Quay video 3–5 phút (có thể kèm âm thanh BGM/SFX thật) demo trọn vòng đời: Đăng nhập → Phòng riêng / Đấu nhanh / AI → Tổng hợp → Thử Thách 20s → Chiến đấu → Save/Load → Rematch. |
| **Ảnh chụp IDE Test Explorer / Live Fault-Injection** | Đã chạy thành công `dotnet test` (35/35 PASS) qua CLI, nhưng chưa có ảnh chụp IDE Test Runner khi tiêm lỗi (Fault-Injection) chuyển đỏ (FAIL) rồi Debug sửa xanh lại. | Thực hiện diễn tập 2 kịch bản trong `docs/TEST_PLAN.md`, chụp ảnh màn hình IDE Test Explorer + Debugger (Breakpoint, Call Stack, Watch) để dự phòng khi vấn đáp. |
| **Kiểm thử trình duyệt E2E 2 tab SignalR** | Đã xác minh luồng chơi thực tế với AI trên `http://localhost:5080`; chưa chạy test tự động Playwright/Cypress cho đồng bộ SignalR 2 tab người chơi. | Chơi thử trực tiếp 2 cửa sổ trình duyệt (`hocsinh1` & `hocsinh2` qua Phòng riêng 6 ký tự), ghi nhận kết quả Playtest thực tế vào bảng nghiệm thu. |

---

## 4. Điểm kỹ thuật nhỏ cần hoàn thiện trong Code (`POST_IMPLEMENTATION_AUDIT.md`)

| STT | Hạng mục trong mã nguồn | Tác động & Mức ưu tiên |
|---|---|---|
| 1 | Đồng bộ cờ `CardInstance.HasActivatedEffectThisTurn` vào `CardInstanceSnapshotDto` & `MatchSnapshotMapper`. | **Cao (Save/Load):** Tránh trường hợp Save rồi Load lại ngay trong cùng lượt thì `Oxi`/`S`/`NaOH` có thể kích hoạt lần 2 trong lượt đó. |
| 2 | Giữ `ChallengeModal.tsx` hiển thị kết quả Đúng/Sai + giải thích khoa học khoảng 2 giây trước khi đóng. | **Trung bình (UX giáo dục):** Giúp học sinh THCS kịp đọc phần giải thích hóa học sau khi trả lời. |
| 3 | Cho phép click trực tiếp lá Phép/Bẫy úp của bản thân trên `BattleArenaPage.tsx` để mở `CardDetailModal`. | **Thấp (UX):** Tăng tiện lợi tra cứu hiệu ứng trong trận. |
