# CÁC ĐIỂM MƠ HỒ, XUNG ĐỘT & GIẢ ĐỊNH CẦN NHÓM DUYỆT (`OPEN_QUESTIONS.md`)

> Theo nguyên tắc Giai đoạn A: mọi mâu thuẫn giữa các sheet Excel, hướng dẫn PDF và thiết kế Figma đều phải liệt kê minh bạch tại đây cùng đề xuất mặc định — **không tự ý sửa luật ngầm**.

---

## 1. Xung đột giữa Figma và Excel V2.2

| Mã | Nguồn mâu thuẫn | Chi tiết phát hiện | Đề xuất mặc định (chờ nhóm duyệt) |
|---|---|---|---|
| **Q-01** | Figma `4:2` vs Excel `Luật chơi nhanh` (R10) | Figma `4:2` vẽ **2 ô** `BÀI PHÉP 1` và `BÀI PHÉP 2` mỗi bên sân. Excel cũ ghi 3 ô Nguyên tố/Hợp chất và 1 ô Phép/Bẫy. | **[ĐÃ CHỐT BỞI NGƯỜI DÙNG]** Đính chính quy tắc chính thức: **tối đa 5 vị trí Nguyên tố/Hợp chất** và **tối đa 2 vị trí Bài Phép/Bẫy** mỗi bên sân; lá Thử Thách vẫn không chiếm ô sân. |
| **Q-02** | Figma `14:2` & `14:27` vs Excel `Danh sách thẻ V2` | Figma tự ghi chú lệch mã gốc `10, 27, 59`. Kiểm tra trực tiếp ảnh PNG 2× phát hiện text hiệu ứng bị lệch 1 dòng trên các bản sao kế tiếp (`HC22-M008`, `M010`, `M012`, `M014`, `M018`, `M020`, `M022`, `M025`, `M027`–`M033`, `X003`, `X006`, `X008`, `X010`, `X012`, `X014`, `X016`, `X018`, `X019`). Ảnh concept `La_Bai_Dun_Nong_t.png` cũng gắn text `-300 ATK` dưới tên `Đun nóng`. | **Excel `Danh sách thẻ V2` + `Bộ bài chuẩn 1v1` là nguồn chuẩn tuyệt đối** cho tên, ATK/DEF, hiệu ứng và kiến thức THCS; chỉ lấy visual layout, color tokens và artwork từ Figma. |
| **Q-03** | Figma không có các màn phụ trợ | Kiểm tra trực tiếp URL Figma và `Page 1` xác nhận chỉ có 3 frame (`4:2`, `14:2`, `14:27`), chưa có frame cho Login, Profile, Matchmaking, Lobby, History, Settings, Challenge Modal, Synthesis Modal. | Nhóm dùng bộ wireframe mở rộng trong `docs/design-audit.md` tuân thủ 100% Design System của Figma (`#080f20`, `#101f39`, `#48c8fa`, `#f1f0e4`, Inter). |

---

## 2. Điểm cần làm rõ trong Luật Gameplay & Thẻ bài V2.2

| Mã | Lá bài / Luật | Điểm chưa rõ trong Excel | Đề xuất mặc định (cấu hình trong `rules_v2_2.json`) |
|---|---|---|---|
| **Q-04** | **Axit loãng** (STT 18) | Ghi: *"gây 300 sát thương LP (hoặc −300 ATK đến hết lượt theo quy ước V2.1)"*. Trong khi `Nhôm` giảm 200 sát thương LP từ Axit loãng và `Kẽm` phản hồi 200 sát thương LP khi bị Axit loãng nhắm mục tiêu. | Dùng **300 sát thương LP** (chuẩn V2.2, khớp với `Al`, `Zn` và preview lá `Axit loãng` trong frame `4:2`), cấu hình bằng `acidEffectMode: "LpDamage300"` trong `rules_v2_2.json`. Chỉ nhắm kim loại thuộc danh sách `{Mg, Al, Zn, Fe}` trên sân đối thủ. |
| **Q-05** | **Natri** (STT 4) | Ghi: *"Nếu đối thủ có lá Nước (H₂O) trên sân, không được chọn H₂O làm mục tiêu tấn công; khi Natri tấn công trực tiếp, gây thêm 300 sát thương LP cho đối thủ."* | Theo `Luật chơi nhanh` R16: chỉ tấn công trực tiếp khi sân đối thủ **trống** (khi đó Natri gây `800 + 300 = 1.100 LP`). Nếu đối thủ có `H₂O` và còn lá khác thì phải đánh lá khác; nếu chỉ có `H₂O` thì Natri không thể tấn công trực tiếp trừ khi bật cờ mở rộng `allowNatriBypassWater: false` (mặc định `false`). |
| **Q-06** | **Nguồn nguyên liệu khi Tổng hợp** | Người chơi chỉ đặt tối đa 1 lá Nguyên tố/lượt và có 5 ô sân, nhưng `CaCO₃`, `CuSO₄`, `Ca(OH)₂` cần 3 nguyên tố khác nhau (`Ca+C+O`, `Cu+S+O`, `Ca+O+H`), còn `Bảo toàn nguyên tử` ghi *"trả nguyên liệu đã chọn về đúng vị trí"*. | Cho phép chọn nguyên liệu hiến tế từ **Tay bài và/hoặc Sân đấu** (`synthesisSource: "HandOrField"`). Lưu chính xác `OriginZone` (Hand hay FieldSlot) trong `SacrificeRecord` để trả về đúng vị trí khi hủy hoặc dùng `Điện phân`. |
| **Q-07** | **Phạm vi kiểm tra `"trên sân"` & Ký hiệu `O₂`** | Các thẻ `Fe` (*"có O₂ và Nước cùng trên sân"*), `Mg` (*"có O₂ trên sân"*), `NaOH` (*"có HCl trên sân"*), `H` (*"có O₂ và điều kiện đốt cháy"*) không ghi rõ chỉ tính sân mình hay cả 2 sân, và thẻ Nguyên tố có ký hiệu `O` (Oxi) chứ không phải `O₂`. | Chuẩn hóa ký hiệu `O₂` trong điều kiện thẻ ánh xạ tới thẻ Nguyên tố `Oxi (O)`. Với điều kiện hỗ trợ (`Fe` nhận +200 DEF, `Mg` tổng hợp `MgO`, `Trung hòa` dùng `NaOH`/`Ca(OH)₂`) kiểm tra trên **sân người điều khiển**; riêng `NaOH` vô hiệu hóa `HCl` của **đối thủ trên sân** (vẫn rõ ràng khi cả 2 bên có thể thấy `HCl`). |
| **Q-08** | **Extra Deck sau khi Hợp chất bị phá hủy** | `Điện phân` (STT 19) ghi *"đưa hợp chất về Extra Deck"*. Khi hợp chất bị tiêu diệt trong chiến đấu thì đi vào Mộ hay quay lại Extra Deck? | Hợp chất bị tiêu diệt trong chiến đấu vào **Mộ** (không tái sử dụng từ Extra Deck); chỉ `Điện phân` đưa hợp chất từ sân về lại `ExtraDeck` và hoàn nguyên liệu về tay. |
| **Q-09** | **Kích hoạt Bài Bẫy (`Trung hòa`, `Ngăn gỉ`, `Kết tủa`, `Bảo toàn nguyên tử`)** | Excel không nêu cơ chế prompt phản xạ thời gian thực (priority window) hay tự kích hoạt. | Để giữ nhịp 60s/lượt mượt trên Web: Bài Bẫy được đặt úp vào một trong 2 ô Phép/Bẫy ở pha Hành động và **server tự kích hoạt tự động** khi điều kiện xảy ra (trừ `Bảo toàn nguyên tử` kích hoạt như nút hủy trước xác nhận tổng hợp). |
| **Q-10** | **Tag hiệu ứng `"Ăn mòn"` cho `Ngăn gỉ`** | `Ngăn gỉ` (STT 23) chặn *"hiệu ứng Ăn mòn nhắm vào lá Sắt của bạn"*, nhưng trong Bộ chuẩn 1v1 ngoài `Sơn bảo vệ` (dự phòng), thẻ nào mang tag `Ăn mòn`? | Gắn tag `Corrosion` có cấu hình cho hiệu ứng tác động vào `Fe` từ `CuSO₄` và/hoặc điều kiện gỉ/axit nếu áp dụng (`rules_v2_2.json`), để `Ngăn gỉ` có tương tác thực sự trong bộ chuẩn 1v1. |
| **Q-11** | **Tên file Checklist** | Prompt nhắc `Checklist_BTL_Game_v2026(1).xlsx`; file thực tế trong workspace là `Checklist_BTL_Game_v2026.xlsx`. | Sử dụng trực tiếp `Checklist_BTL_Game_v2026.xlsx` trong workspace. |

---

## 3. Vấn đề Môi trường (Environment Blockers)

| Mã | Thành phần | Hiện trạng | Hành động cần xử lý ở Giai đoạn B |
|---|---|---|---|
| **M-01** | **Node.js / npm** | Máy hiện có `.NET SDK 8.0.425` + `10.0.401`, `Python 3.14.4`, `Git 2.54.0`, nhưng **chưa có `node`/`npm` trong `PATH`**. | Khi được duyệt Giai đoạn B, kiểm tra cài đặt Node.js LTS (hoặc dùng `winget install OpenJS.NodeJS.LTS` nếu có quyền, nếu không sẽ báo để người dùng cài đặt) trước khi build/run `ChemistryCardGame.Client`. Toàn bộ Backend `.NET 8` + Unit/Integration Tests chạy được ngay. |
