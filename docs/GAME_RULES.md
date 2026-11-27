# ĐẶC TẢ LUẬT CHƠI CHUẨN V2.2 (`GAME_RULES.md`)

> Nguồn chuẩn duy nhất: `Bo_the_Hoa_hoc_chien_thuat_THCS_V2_2_Bo_Bai_Chuan_1v1_v2.xlsx` (tất cả 8 sheet). Các tham số cấu hình xem tại `data/rules_v2_2.json` và `docs/OPEN_QUESTIONS.md`.

## 1. Cấu trúc Bộ bài chuẩn 1v1 (60 lá / người)
- **Main Deck (40 lá):**
  - 24 lá Nguyên tố / đơn chất: H (3), O (3), C (2), Na (2), Cl (2), Mg (2), Al (2), Zn (2), Fe (2), Cu (2), S (1), Ca (1).
  - 5 lá Bài phép thường: Đun nóng (1), Axit loãng (2), Điện phân (1), Quỳ tím (1).
  - 4 lá Bài bẫy: Trung hòa (1), Ngăn gỉ (1), Kết tủa (1), Bảo toàn nguyên tử (1).
  - 3 lá Cân Bằng nguyên tử (`CB-∞`).
  - 4 lá Thử Thách hóa học (`ABCD`): Nguyên tử (1), Kí hiệu (1), Nước (1), Đơn chất (1).
- **Extra Deck (20 lá):** H₂O (3), NaCl (3), CO₂ (2), MgO (2), Fe₂O₃ (2), HCl (2), NaOH (2), CaCO₃ (2), CuSO₄ (1), Ca(OH)₂ (1).
- **Thẻ dự phòng (13 loại, số lượng = 0):** Ag, Au, N, Cr, Sơn bảo vệ, và 8 Thử Thách dự phòng (`STT 41–48`). Không bao giờ đưa vào bộ chuẩn 1v1.

## 2. Khởi tạo trận & LP
- Mỗi người chơi khởi đầu với **4.000 LP**, tối đa **5.000 LP**.
- Server xáo Main Deck riêng cho từng người bằng Fisher–Yates; hai người không chung thứ tự rút.
- Mỗi người rút **5 lá** đầu trận. Server chọn ngẫu nhiên công bằng người đi trước; người đi trước **bỏ qua bước rút ở lượt 1**.

## 3. Cấu trúc sân đấu & Lượt chơi
- Mỗi người có **5 ô Nguyên tố/Hợp chất** và **2 ô Bài Phép/Bẫy** (cập nhật đính chính chính thức thay cho 3/1 trong bản Excel cũ; các giới hạn mỗi lượt giữ nguyên theo V2.2).
- Thử Thách mở cửa sổ 20s, không chiếm ô sân, xong đưa về Mộ.
- **Một lượt (tối đa 60 giây):**
  1. `Draw`: Rút 1 lá (trừ lượt 1 của người đi trước).
  2. `Action`: Đặt tối đa **1 Nguyên tố**, kích hoạt/đặt tối đa **1 Phép/Bẫy**, tổng hợp hợp chất nếu đủ nguyên liệu, kích hoạt tối đa **1 Thử Thách** (và tối đa **3 Thử Thách/trận**), đổi thế tối đa **1 lần/lá/lượt** (trước khi tấn công).
  3. `Battle`: Mỗi lá ở thế Công được tấn công tối đa **1 lần/lượt**.
- Hết 60 giây lượt: server tự kết thúc lượt, hủy mọi thao tác tổng hợp chưa xác nhận và không trừ nguyên liệu; nếu câu hỏi 20s đang mở cũng tự khóa và tính sai.

## 4. Quy tắc Tổng hợp Hợp chất & Cân Bằng
- Chỉ tổng hợp công thức có trong Extra Deck còn bản sao.
- **Hợp chất đơn giản** (tối đa 2 nguyên tố khác nhau và mọi chỉ số $\le 2$: `H₂O`, `CO₂`, `NaCl`, `MgO`, `HCl`): hiến tế **1 lá** cho mỗi nguyên tố khác nhau trong công thức; **không dùng** Cân Bằng.
- **Hợp chất phức tạp** ($\ge 3$ nguyên tố khác nhau HOẶC có ít nhất 1 chỉ số $\ge 3$: `Fe₂O₃`, `NaOH`, `CaCO₃`, `CuSO₄`, `Ca(OH)₂`): hiến tế **1 lá** cho mỗi nguyên tố khác nhau + đúng **1 lá Cân Bằng nguyên tử**.
- *Lưu ý công thức `NaOH` (`Na:1, O:1, H:1`): có 3 nguyên tố khác nhau $\Rightarrow$ Hợp chất phức tạp (cần Cân Bằng).*
- *Lưu ý công thức `HCl` (`H:1, Cl:1`): có 2 nguyên tố, mỗi chỉ số $\le 2$ $\Rightarrow$ Hợp chất đơn giản (không cần Cân Bằng).*
- *Lưu ý `MgO`: yêu cầu thêm điều kiện đã kích hoạt `Đun nóng` trong lượt (và có Oxi).*
- Thanh toán là giao dịch nguyên tử (atomic): chỉ trừ lá khi người chơi xác nhận và server kiểm tra hợp lệ; ghi nhật ký `SacrificeRecord` cho lá `Điện phân`.

## 5. Chiến đấu & Điều kiện kết thúc trận
- Tấn công mục tiêu ở thế Công: so `ATK_attacker` vs `ATK_target`. Bên thấp hơn chịu sát thương chênh lệch LP và bị đưa vào Mộ (bằng nhau: cả 2 vào Mộ hoặc không mất LP — xử lý chuẩn: bằng nhau cùng hủy nếu ATK vs ATK và 0 mất LP; ATK vs DEF nếu bằng nhau không hủy, không mất LP; nếu `ATK_attacker < DEF_target`, bên tấn công mất `DEF_target - ATK_attacker` LP và không hủy lá phòng thủ).
- Tấn công trực tiếp: khi sân đối thủ không có Nguyên tố/Hợp chất, gây sát thương LP bằng ATK hiện tại (riêng `Na` cộng thêm +300 LP).
- Thắng ngay khi LP đối thủ về `0`. Hết Main Deck khi phải rút: người LP cao hơn thắng, bằng thì hòa. Hết 30 phút: so LP → tổng ATK trên sân → hòa.
