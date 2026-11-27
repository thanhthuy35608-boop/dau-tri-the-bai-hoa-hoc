# GAME DESIGN DOCUMENT (GDD) – HÓA HỌC CHIẾN THUẬT

## 1. Tổng quan sản phẩm
- **Tên trò chơi:** Hóa Học Chiến Thuật
- **Thể loại:** Game thẻ bài chiến thuật theo lượt trực tuyến 1v1 (Web) kết hợp câu hỏi kiến thức Hóa học THCS.
- **Đối tượng mục tiêu:** Học sinh THCS (lớp 6–9). Ngôn ngữ mặc định: Tiếng Việt.
- **Triết lý thiết kế:** Công bằng tuyệt đối ở chế độ chuẩn 1v1 (hai người dùng cùng bộ bài chuẩn 40 Main + 20 Extra), Server Authoritative chống gian lận, gắn chặt kiến thức hóa học THCS với cơ chế tổng hợp hợp chất – Cân Bằng nguyên tử – tương tác hóa học.
- **Cảnh báo an toàn khoa học:** Đây là mô phỏng học tập giáo dục. Tuyệt đối không thực hiện thí nghiệm thực tế với Natri, khí Clo, axit hay hóa chất nguy hiểm. Các chỉ số ATK/DEF/LP và cơ chế Cân Bằng là quy ước gameplay.

## 2. Vòng lặp gameplay cốt lõi (Turn Loop: Validate → Apply → Resolve)
1. **Khởi tạo trận:** Gán bộ bài chuẩn 40 Main + 20 Extra giống nhau cho 2 người, server xáo Main Deck độc lập (`Fisher–Yates`), mỗi người rút 5 lá, chọn ngẫu nhiên công bằng người đi trước, LP = 4.000 (tối đa 5.000), đồng hồ trận 30 phút, đồng hồ lượt 60 giây.
2. **Rút bài (Draw Phase):** Rút 1 lá từ Main Deck (người đi trước bỏ qua bước rút ở lượt đầu). Nếu hết Main Deck khi phải rút → kết thúc trận, so LP.
3. **Hành động (Action Phase):** Trong tối đa 60 giây của lượt (trên sân **5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy**):
   - Đặt tối đa 1 lá Nguyên tố/đơn chất lên 1 trong 5 ô sân (Công hoặc Thủ).
   - Đặt/Kích hoạt tối đa 1 lá Phép hoặc Bẫy vào 1 trong 2 ô Phép/Bẫy.
   - Tổng hợp Hợp chất từ Extra Deck nếu đủ nguyên liệu (đơn giản hoặc phức tạp + Cân Bằng).
   - Đổi thế (Công ↔ Thủ) tối đa 1 lần/lá/lượt trước khi lá đó tấn công.
   - Kích hoạt tối đa 1 lá Thử Thách/lượt (tối đa 3 lá/trận): mở modal câu hỏi 20 giây A/B/C/D (đồng hồ nằm trong 60s lượt), đúng +300 LP (không quá 5.000).
4. **Chiến đấu (Battle Phase):** Mỗi lá ở thế Công tấn công tối đa 1 lần/lượt (ATK vs ATK hoặc ATK vs DEF; hoặc tấn công trực tiếp nếu sân đối thủ trống).
5. **Kết thúc lượt / Kết thúc trận:** Nếu LP đối thủ = 0 → thắng ngay; nếu hết 30 phút → so LP → tổng ATK trên sân → hòa.

## 3. Các chế độ chơi (4 Modes dùng chung Core Rule Engine)
1. **Đấu nhanh 1v1 Online (`QuickMatch`):** Hàng đợi ghép cặp theo Rank & thời gian chờ.
2. **Phòng riêng 1v1 Online (`PrivateRoom`):** Tạo phòng sinh mã 6 ký tự, chia sẻ cho bạn vào lobby, Ready để đấu.
3. **Luyện tập AI Dễ (`PracticeAiEasy`):** Bot chọn nước đi hợp lệ bằng heuristic nhẹ.
4. **Luyện tập AI Khó (`PracticeAiHard`):** Bot chấm điểm lợi thế bàn đấu/tổng hợp/sát thương không đọc bài ẩn.
