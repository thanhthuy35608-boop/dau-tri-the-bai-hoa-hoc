# PROMPT ANTIGRAVITY – XÂY DỰNG GAME HÓA HỌC CHIẾN THUẬT (NHÓM 2 NGƯỜI)

Bạn đóng vai trò **Software Architect + Senior C#/.NET Engineer + Frontend Engineer + Game Designer + QA Engineer**. Hãy giúp nhóm 2 sinh viên xây dựng một ứng dụng web game thẻ bài chiến thuật **Hóa Học Chiến Thuật** cho học sinh THCS. Mục tiêu là một sản phẩm hoàn chỉnh ở phạm vi đồ án, chạy được end-to-end, có kiến trúc OOP rõ ràng, có tài liệu thiết kế, kiểm thử tự động, dữ liệu hóa và có thể bảo vệ từng dòng code theo checklist MI4090.

## 0. NGUỒN TÀI LIỆU – BẮT BUỘC ĐỌC TRƯỚC KHI THIẾT KẾ

Đọc toàn bộ các tài liệu sau trong workspace, không chỉ đọc tên file hoặc một vài sheet:

1. `Checklist_BTL_Game_v2026(1).xlsx` – đặc biệt sheet **“Nhóm 02 người”** và **“Rubric A-F & Vấn đáp”**. Đây là nguồn chuẩn về tiêu chí, định mức và cách đánh giá cho nhóm 2 người.
2. `HuongdanXDGame_v2026.pdf` – đọc đủ 32 trang, đặc biệt phần Use Case, thực thể, thuật toán, UML, 6 quan hệ UML, State/Sequence, GoF, UI/HUD, JSON Save/Load, kiến trúc phân tầng, SOLID, Git và đóng gói.
3. `Bo_the_Hoa_hoc_chien_thuat_THCS_V2_2_Bo_Bai_Chuan_1v1_v2.xlsx` – đọc tất cả sheet: `Tổng quan`, `Danh sách thẻ V2`, `Luật chơi nhanh`, `Tra cứu kiến thức`, `Ngân hàng câu hỏi`, `Hướng dẫn Online`, `Cơ chế Cân Bằng`, `Bộ bài chuẩn 1v1`.
4. Figma – giao diện tham chiếu chính của game:  
   `https://www.figma.com/design/jPjL5iB9p6kg6PuGHYETku/Untitled?node-id=0-1&t=5UxSR4zY6QgAAoMR-1`

**Thứ tự ưu tiên khi có khác biệt:**
- Luật và dữ liệu gameplay: lấy phiên bản **V2.2 – Bộ bài chuẩn 1v1** trong file Excel bộ thẻ làm chuẩn. Không tự sửa luật, số lượng thẻ, chỉ số, hiệu ứng hay nội dung câu hỏi.
- Định mức đánh giá: lấy sheet **“Nhóm 02 người”** trong Checklist làm chuẩn. Khi tài liệu PDF có ví dụ/định mức tổng quát thấp hơn, không được dùng mức thấp hơn để thay thế checklist nhóm 2.
- PDF là tài liệu hướng dẫn cách phân tích, thiết kế, cài đặt và kiểm chứng; không được bỏ qua các yêu cầu kiến trúc/UML/kiểm thử.
- Figma là chuẩn tham chiếu về đồ họa và bố cục. Không tự ý đổi phong cách giao diện khi chưa kiểm tra thiết kế gốc.

Nếu thiếu file hoặc không đọc được sheet/frame, hãy ghi rõ tên tài liệu/phần không truy cập được vào `docs/OPEN_QUESTIONS.md`; không được tự phỏng đoán nội dung như thể đã đọc.

## 1. MỤC TIÊU SẢN PHẨM VÀ PHẠM VI

- Tên sản phẩm: **Hóa Học Chiến Thuật**.
- Đối tượng: học sinh THCS; ngôn ngữ giao diện mặc định là tiếng Việt, thuật ngữ tiếng Anh chỉ dùng khi cần cho mã nguồn/tài liệu kỹ thuật.
- Nền tảng: **Web**. Không chuyển sang Unity, WinForms hoặc WPF.
- Thể loại: game thẻ bài chiến thuật theo lượt, trọng tâm là đấu 1v1 online. Cảm giác tương tác có thể tham khảo game đấu thẻ bài như Yu-Gi-Oh, nhưng không sao chép tài sản, tên riêng, giao diện hay luật có bản quyền; chỉ dùng làm định hướng về bố cục đấu bài và luồng thao tác.
- Phạm vi: complete ở mức đồ án – có tài khoản/người chơi, hồ sơ, ghép trận, phòng riêng có mã, danh sách bộ bài, đấu bài, câu hỏi hóa học, lịch sử trận, lưu/tải, bảng thành tích, cài đặt, kiểm thử và tài liệu bàn giao.
- Làm sản phẩm **đủ tính năng, đơn giản và ổn định**, ưu tiên đúng luật và đúng checklist hơn hiệu ứng phức tạp.

### Công nghệ đề xuất

Trước khi tạo project, kiểm tra môi trường và SDK đang có. Ưu tiên kiến trúc:
- Backend: C# / ASP.NET Core Web API, SignalR cho giao tiếp trận đấu thời gian thực.
- Core: Class Library C# thuần, không phụ thuộc ASP.NET, SignalR, Entity Framework, trình duyệt hoặc thư viện UI.
- Frontend: React + TypeScript + Vite; CSS/component tự xây dựng để bám sát Figma.
- Lưu trữ: SQLite + Entity Framework Core cho tài khoản, hồ sơ, lịch sử và dữ liệu bền vững ở bản đồ án; JSON cho catalog/config/save snapshot theo đúng yêu cầu tài liệu. Thiết kế interface để có thể thay SQLite bằng DB khác mà không sửa Core.
- Unit/Integration Test: xUnit hoặc NUnit (chọn một và dùng thống nhất).
- Dùng phiên bản .NET LTS tương thích SDK thực tế trên máy; không khóa cứng phiên bản khi chưa kiểm tra `dotnet --info`.
- `.gitignore` phải phù hợp dự án Web + .NET + Node/React và loại trừ `bin/`, `obj/`, `Library/`, `Temp/`, `node_modules/`, `dist/`, `.env` và secret; không bê nguyên cấu hình Unity nếu dự án không dùng Unity.

Nếu môi trường có cấu hình sẵn phù hợp hơn, có thể điều chỉnh nhưng phải giữ **Core C# thuần, frontend web, backend authoritative và các yêu cầu kiểm thử/OOP**. Không thay đổi stack mà không nêu lý do trong kiến trúc.

## 2. QUY TẮC LÀM VIỆC CỦA ANTIGRAVITY

**Không code ngay.** Thực hiện theo các cổng sau:

### Giai đoạn A – Khảo sát và lập kế hoạch (chỉ đọc, chưa tạo code)
1. Kiểm kê file nguồn và xác nhận đã đọc từng sheet/từng phần quan trọng.
2. Kiểm tra Figma: xem các frame, component, typography, màu sắc, kích thước, lưới, khoảng cách, card, icon, trạng thái hover/selected/disabled, overlay/modal và luồng chuyển màn.
3. Lập bảng đối chiếu luật V2.2, dữ liệu thẻ, câu hỏi, màn hình, use case, lớp, thuật toán, pattern và tiêu chí checklist.
4. Đề xuất kiến trúc tổng thể, cấu trúc project, mô hình dữ liệu, mô hình tương tác người chơi/phòng/ván/bộ bài, kế hoạch chia việc TV1–TV2, thứ tự triển khai và kiểm thử.
5. Nêu rõ các điểm mơ hồ/xung đột giữa những sheet, không âm thầm chọn luật mới. Đề xuất cách xử lý mặc định và ghi vào `docs/OPEN_QUESTIONS.md` để nhóm duyệt.
6. Xuất kế hoạch thành tài liệu trong `docs/` và trình bày tóm tắt trước khi viết mã.

**Dừng tại đây để người dùng duyệt kế hoạch.** Chỉ sau khi người dùng đồng ý mới chuyển sang giai đoạn B. Sau khi được duyệt, không cần hỏi lại ở từng tác vụ nhỏ; tự triển khai theo kế hoạch và báo cáo các thay đổi quan trọng.

### Giai đoạn B – Thiết kế chi tiết và triển khai
- Triển khai từng lát chức năng có thể chạy được, không tạo hàng loạt file rỗng chỉ để đủ số lượng.
- Sau mỗi lát: build, chạy test liên quan, kiểm tra luồng UI và cập nhật ma trận A↔B.
- Không để luật gameplay nằm trong React component, controller API, SignalR Hub hoặc lớp vẽ giao diện.
- Mọi hành động từ client phải được server xác thực và cập nhật trạng thái có kiểm soát.

### Giai đoạn C – Kiểm chứng và bàn giao
- Chạy toàn bộ test, kiểm tra dữ liệu biên, lưu/tải, reconnect, bảo mật luồng đấu và clean-room build.
- Đối chiếu từng tiêu chí checklist với code, test, UML và minh chứng cụ thể.
- Cập nhật README, hướng dẫn chạy, video demo, báo cáo, sơ đồ và phân công Git.

## 3. LUẬT GAMEPLAY – PHẢI CÀI ĐẶT ĐÚNG V2.2

### 3.1. Bộ bài và khởi tạo trận

Mỗi người chơi dùng **đúng cùng một bộ bài chuẩn**, không tự chọn, thêm hoặc thay lá trong chế độ chuẩn:
- Main Deck: 40 lá/người.
  - 24 lá Nguyên tố/đơn chất.
  - 5 lá Phép thường.
  - 4 lá Bẫy.
  - 3 lá Cân Bằng nguyên tử.
  - 4 lá Thử Thách hóa học.
- Extra Deck: 20 lá/người, giống nhau giữa hai người; đây là danh sách truy xuất hợp chất theo công thức, không rút theo thứ tự.
- Tổng cộng 60 lá/người.
- Server xáo Main Deck riêng cho từng người ở đầu trận. Hai người có cùng thành phần nhưng thứ tự rút độc lập. Người chơi không được xem trước hoặc tự xếp thứ tự rút.
- Mỗi người rút 5 lá đầu trận. Người đi trước bỏ qua bước rút ở lượt đầu; từ lượt sau mỗi lượt rút 1 lá.
- Xác định người đi trước bằng cách ngẫu nhiên công bằng phía server; nếu tài liệu nguồn quy định khác ở sheet khác, ưu tiên dữ liệu nguồn và ghi rõ đối chiếu.

### 3.2. LP, trận đấu, thời gian và cấp bậc

- Mỗi người bắt đầu với 4.000 LP; LP tối đa 5.000.
- Điều kiện thắng chính: đưa LP đối thủ về 0; trận kết thúc ngay.
- Nếu người chơi phải rút bài nhưng Main Deck đã hết: trận kết thúc, người có LP cao hơn thắng; bằng LP thì hòa.
- Thời lượng mục tiêu 15–25 phút; giới hạn cứng 30 phút.
- Khi hết 30 phút: so LP; nếu bằng thì so tổng ATK của các lá Nguyên tố/Hợp chất đang trên sân; nếu vẫn bằng thì hòa.
- Mỗi lượt tối đa 60 giây. Hết giờ, server tự kết thúc lượt. Thao tác chưa xác nhận bị hủy; nguyên liệu chưa thanh toán không mất. Đồng hồ câu hỏi 20 giây nằm trong lượt, không cộng thêm thời gian lượt.
- Cấp bậc/rank chỉ dùng để ghép trận và hiển thị thành tích. Không được cộng ATK, DEF, LP hoặc tạo lợi thế gameplay theo rank.
- ATK/DEF/LP là chỉ số gameplay, không đại diện cho mức độ nguy hiểm, độ mạnh hoặc tính chất vật lý thực tế của hóa chất.

### 3.3. Sân đấu và cấu trúc lượt

Mỗi người có:
- Tối đa 3 vị trí Nguyên tố/Hợp chất.
- 1 vị trí Bài Phép/Bẫy.
- Bài Thử Thách mở thành cửa sổ câu hỏi tạm thời, không chiếm ô sân; trả lời xong thì đưa lá về Mộ.

Một lượt gồm 3 bước:
1. **Rút bài:** rút 1 lá, ngoại trừ lượt đầu của người đi trước.
2. **Hành động:** đặt tối đa 1 lá Nguyên tố; kích hoạt tối đa 1 lá Phép/Bẫy thường; có thể tổng hợp nếu đủ nguyên liệu; kích hoạt tối đa 1 lá Thử Thách.
3. **Chiến đấu:** mỗi lá đang ở thế Công được tấn công tối đa 1 lần.

Quy tắc đổi thế:
- Một lá được đổi Công/Thủ tối đa một lần trong lượt và phải đổi trước khi tấn công.
- Khóa chức năng đổi thế sau khi lá đã tấn công.

### 3.4. Tổng hợp hợp chất và Cân Bằng nguyên tử

- Chỉ tổng hợp công thức có trong Extra Deck.
- Hợp chất đơn giản: có tối đa 2 nguyên tố khác nhau và chỉ số mỗi nguyên tố không lớn hơn 2. Người chơi hiến tế 1 lá Nguyên tố cho mỗi nguyên tố khác nhau trong công thức; không cần đủ số lá theo chỉ số; không cần Cân Bằng.
- Hợp chất phức tạp: có từ 3 nguyên tố khác nhau trở lên **hoặc** có ít nhất một chỉ số từ 3 trở lên. Người chơi phải hiến tế 1 lá của mỗi nguyên tố khác nhau và đúng 1 lá Cân Bằng nguyên tử.
- Cân Bằng chỉ giúp hệ thống bù số nguyên tử còn thiếu theo công thức đã lưu; không thể thay thế một loại nguyên tố hoàn toàn vắng mặt.
- Một lần tổng hợp chỉ được dùng đúng 1 lá Cân Bằng; lá này bị hiến tế khi tổng hợp thành công.
- Phải có và chọn đủ ít nhất một lá của từng nguyên tố khác nhau. Không được tổng hợp nếu thiếu bất kỳ nguyên tố thành phần nào.
- Quy trình UI: chọn công thức → chọn lá nguyên liệu → hệ thống liệt kê điều kiện/chi phí → yêu cầu Cân Bằng nếu là hợp chất phức tạp → hiển thị tổng chi phí cuối cùng → người chơi xác nhận → server kiểm tra lại và thanh toán nguyên liệu một cách nguyên tử (atomic transaction).
- Trước khi server xác nhận, người chơi có thể hủy; nếu hủy hoặc hết giờ trước xác nhận, tất cả nguyên liệu được trả về đúng vị trí. Không trừ bài một phần.
- Ghi lại nhật ký nguyên liệu đã hiến tế để phục vụ Điện phân và xem lại trận.
- Đây là **quy ước gameplay** để game dễ chơi, không mô tả cách tạo nguyên tử trong hóa học thực tế. Phần kiến thức phải nói rõ phản ứng thật phải tuân theo bảo toàn nguyên tử.

### 3.5. Chiến đấu và tấn công trực tiếp

- Nếu mục tiêu ở thế Công: so ATK với ATK.
- Nếu mục tiêu ở thế Thủ: so ATK bên tấn công với DEF mục tiêu.
- Chênh lệch trừ vào LP của người điều khiển lá có chỉ số thấp hơn; bằng nhau thì không mất LP.
- Nếu đối thủ không có lá Nguyên tố/Hợp chất trên sân, lá ở thế Công có thể tấn công trực tiếp và gây sát thương LP bằng ATK hiện tại, trừ khi hiệu ứng card quy định khác.
- Nếu đối thủ còn lá trên sân, phải chọn lá đối thủ làm mục tiêu, trừ khi hiệu ứng card cho phép ngoại lệ.
- Hiệu ứng tăng/giảm chỉ số phải có điều kiện, mục tiêu, thời hạn và số lần sử dụng rõ ràng; hiệu ứng giống nhau không cộng dồn trừ khi card ghi rõ.

### 3.6. Câu hỏi Thử Thách trực tuyến

- Khi kích hoạt lá Thử Thách, server mở câu hỏi trắc nghiệm A/B/C/D.
- Có 20 giây; chỉ được khóa một đáp án.
- Server xáo thứ tự các lựa chọn cho từng người, chấm đáp án ở phía server; không gửi đáp án đúng về client trước khi khóa lựa chọn.
- Trả lời đúng: +300 LP, không vượt 5.000 LP.
- Trả lời sai hoặc hết giờ: không thưởng và không trừ LP.
- Mỗi người tối đa 1 lá Thử Thách mỗi lượt và 3 lá mỗi trận.
- Dữ liệu câu hỏi lấy từ sheet `Ngân hàng câu hỏi` (12 câu). Bốn lá Thử Thách trong Main Deck chuẩn là các lá được đánh dấu trong `Bộ bài chuẩn 1v1`; các lá thử thách khác đang ở trạng thái dự phòng thì không tự động đưa vào bộ chuẩn.
- Nếu cần gắn câu hỏi vào card, dùng mã/khóa ổn định thay vì so khớp chuỗi tên tùy tiện. Không thay câu hỏi, phương án, đáp án hoặc giải thích nếu chưa được nhóm duyệt.

### 3.7. Card data và hiệu ứng

- Nạp định nghĩa card từ Excel/JSON, không hard-code danh sách card trong UI hoặc switch-case khổng lồ.
- Dùng `Bộ bài chuẩn 1v1` để xác định đúng số lượng trong Main Deck/Extra Deck.
- Dùng `Danh sách thẻ V2` để đọc ATK, DEF, hiệu ứng, kiến thức, chủ đề và lưu ý khoa học.
- Các lá có số lượng 0 hoặc ghi `Ngoài bộ chuẩn / dự phòng` không được xuất hiện trong deck chuẩn; có thể hiển thị trong thư viện với nhãn “Thẻ dự phòng/phiên bản mở rộng”.
- Mỗi lá có tối đa một hiệu ứng chính; hiệu ứng phải được cài qua lớp xử lý riêng/Strategy, có điều kiện kích hoạt, mục tiêu hợp lệ, thời hạn, giới hạn lượt và test.
- Không tự phát minh hiệu ứng để làm card “hấp dẫn” hơn. Không gộp hoặc bỏ hiệu ứng đã có trong file.
- Các điểm chưa rõ giữa `Danh sách thẻ V2` và luật V2.2 (ví dụ cách diễn giải hiệu ứng Axit loãng, điều kiện tấn công trực tiếp của Natri, việc hoàn trả Extra Deck sau khi hợp chất rời sân) phải được ghi vào `docs/OPEN_QUESTIONS.md` và cấu hình hóa; không âm thầm đặt luật mới. Ngoài ra, Figma frame `4:2` vẽ hai ô Bài Phép trong khi Excel quy định một vị trí Phép/Bẫy; Figma frame `14:2` đánh dấu các mã gốc 10, 27, 59 cần rà soát nội dung. Đây là các mục đối chiếu thiết kế–dữ liệu bắt buộc.

### 3.8. An toàn và tính chính xác khoa học

- Đây là mô phỏng giáo dục. Không hướng dẫn hoặc khuyến khích làm thí nghiệm thực tế với Natri, khí Clo, axit hoặc hóa chất nguy hiểm.
- Mỗi card nên có tooltip/chi tiết “Kiến thức Hóa học” và “Quy ước trong game” tách biệt.
- Giữ các cảnh báo/lưu ý khoa học ở file nguồn; không biến ATK/DEF thành kết luận khoa học.

## 4. MÔ HÌNH TƯƠNG TÁC NGƯỜI CHƠI – PHÒNG – VÁN – BỘ BÀI

Thiết kế theo mô hình **server authoritative**: server là nguồn sự thật duy nhất cho LP, bộ bài, thứ tự rút, bài trên sân, lượt, thời gian, hiệu ứng, câu trả lời và kết quả. Client chỉ gửi ý định/hành động và render trạng thái server trả về.

### 4.1. Người chơi và tài khoản

Mỗi người chơi cần có:
- `PlayerId` duy nhất (GUID), `Username` duy nhất, `DisplayName`, `PasswordHash`, `AvatarKey`, `CreatedAt`, `LastSeenAt`.
- `PlayerProfile`: thông tin hiển thị và cấu hình cá nhân.
- `PlayerRank` hoặc `Rating`: dùng để ghép trận/thành tích, không can thiệp luật.
- `PlayerStats`: số trận, thắng, thua, hòa, lịch sử gần đây; không tính chỉ số thành tích thành buff gameplay.
- Trạng thái online/offline/đang ghép trận/đang chơi.
- Không lưu mật khẩu dạng rõ; validate input; session/token có thời hạn; chỉ trả dữ liệu hồ sơ cần thiết cho client.

### 4.2. Phòng đấu và mã phòng

Tách rõ các định danh:
- `RoomId`: ID nội bộ duy nhất của phòng.
- `RoomCode`: mã ngắn người chơi nhập/chia sẻ để vào phòng riêng; đề xuất mặc định 6 ký tự chữ in hoa và số, loại bỏ ký tự dễ nhầm như O/0 và I/1. Độ dài/ký tự phải cấu hình được.
- `MatchId`: GUID duy nhất của ván đấu sau khi bắt đầu; không dùng thay `RoomCode`.
- `PlayerId`: định danh tài khoản; `ConnectionId` SignalR chỉ là kết nối tạm thời, không dùng làm ID người chơi.

Luồng phòng riêng:
1. Người chơi A chọn “Tạo phòng riêng”.
2. Server tạo `RoomId`, sinh `RoomCode` duy nhất, trạng thái `Waiting`, `HostPlayerId=A`, số người tối đa là 2, thời điểm tạo và thời điểm hết hạn.
3. UI hiển thị mã phòng, nút sao chép/chia sẻ, trạng thái “Đang chờ người chơi”.
4. Người chơi B nhập mã; server kiểm tra mã tồn tại, chưa hết hạn, chưa đủ người, không tự join phòng của chính mình và tài khoản không ở trận khác.
5. Khi đủ 2 người, chuyển `Waiting → Ready`; cả hai xác nhận sẵn sàng.
6. Khi cả hai Ready, tạo `MatchSession`, gán bộ bài chuẩn giống nhau, xáo độc lập ở server, bốc 5 lá, xác định người đi trước và bắt đầu đồng hồ lượt.
7. Phòng chuyển trạng thái `Playing`; khi trận kết thúc, lưu lịch sử và chuyển sang `Completed`/`Closed`.
8. Xử lý mã phòng sai, hết hạn, phòng đầy, người tạo rời phòng, người chơi mất kết nối, kết nối lại, gửi lệnh trùng và gửi lệnh sai thứ tự. Các timeout của phòng/reconnect phải cấu hình được và ghi rõ trong tài liệu; không tự thay đổi luật 60 giây mỗi lượt hay 30 phút mỗi trận.

### 4.3. Ghép trận nhanh

- Người chơi chọn “Đấu nhanh 1v1”; server đưa vào `MatchmakingQueue`.
- Ghép theo rank/rating và thời gian chờ; có thể nới dần ngưỡng rank theo thời gian chờ để tránh chờ vô hạn.
- Mỗi người chỉ có một queue ticket hoạt động; chống ghép trùng.
- Khi ghép thành công, tạo room/session riêng, thông báo hai người qua SignalR và chuyển tới lobby.
- Cấp bậc chỉ làm tiêu chí ghép; tuyệt đối không thay đổi ATK/DEF/LP/hiệu ứng.
- Hỗ trợ hủy tìm trận, timeout, người chơi offline và race condition khi hai lệnh ghép tới đồng thời.

### 4.4. Ván đấu và trạng thái người chơi trong ván

`MatchSession` phải quản lý tối thiểu:
- `MatchId`, `RoomId?`, mode, trạng thái trận, thời điểm bắt đầu/kết thúc, người chơi, người đi trước, người đang tới lượt, số lượt, pha lượt và deadline.
- Trạng thái riêng từng người: LP, Main Deck (draw pile), hand, graveyard, Extra Deck availability, các ô sân, số lần dùng Thử Thách, giới hạn hành động trong lượt.
- `TurnState`: Draw / Action / Battle / Ended hoặc enum tương đương; guard chặn thao tác ngoài lượt/ngoài pha.
- `CardInstanceId` riêng cho từng bản sao của card để không nhầm các bản sao cùng tên.
- Trạng thái hiệu ứng và bộ đếm thời hạn; log đầy đủ LP trước/sau, card sử dụng, câu trả lời, nguyên liệu tổng hợp và hành động.
- Mỗi lệnh có `ActionId/RequestId` để chống xử lý hai lần khi mạng gửi lại.
- Mỗi cập nhật trạng thái có `Version/SequenceNumber` để client phát hiện snapshot cũ và đồng bộ lại.

### 4.5. Danh sách bộ bài và thư viện thẻ

Tạo khu vực “Bộ bài của tôi / Danh sách bộ bài” với:
- Danh sách template deck, tên deck, chế độ được dùng, Main Deck count, Extra Deck count, thời gian cập nhật và trạng thái hợp lệ.
- Màn chi tiết Main Deck 40 lá và Extra Deck 20 lá, nhóm theo Nguyên tố/đơn chất, Phép, Bẫy, Cân Bằng, Thử Thách và Hợp chất.
- Bộ lọc theo nhóm, tên, ký hiệu/công thức, chủ đề; tìm kiếm và mở chi tiết card.
- Chi tiết card phải có hình, ATK/DEF nếu có, hiệu ứng, kiến thức THCS, lưu ý khoa học và nhãn có/không thuộc bộ chuẩn.
- Với **Standard 1v1**, chỉ có một deck chuẩn cố định giống nhau cho hai người. Nút “Chọn bộ bài” chỉ xác nhận dùng `StandardDeckV2_2`; không cho chỉnh số lượng, thêm/bớt/đổi lá trong mode này.
- Nếu xây dựng tính năng deck builder mở rộng, đặt sau feature flag hoặc mode không xếp hạng; không được làm thay đổi bộ bài chuẩn và phải được nhóm duyệt riêng.
- Server kiểm tra deck đúng 40/20 và đúng từng bản sao trước khi tạo trận; không tin danh sách deck do client gửi.

### 4.6. Các chế độ/PCU để phù hợp nhánh thẻ bài

Không tạo 10 màn chơi chiến dịch giả tạo. Hãy thiết kế tối thiểu các chế độ/phương thức chơi thực chất, dùng chung một Core Rule Engine:
1. Đấu nhanh online 1v1.
2. Phòng riêng online 1v1 bằng RoomCode.
3. Luyện tập/hướng dẫn đấu với AI, có ít nhất hai mức Easy/Hard dùng cùng luật và bộ bài chuẩn; AI không được gian lận hoặc đọc dữ liệu ẩn của người chơi.

Mọi mode phải dùng chung luật V2.2 và Standard Deck. AI Easy/Hard là hai Strategy khác nhau, chỉ chọn trong tập hành động hợp lệ và không được gian lận hoặc dùng card ngoài bộ chuẩn. Nếu triển khai đủ ba mode làm phát sinh rủi ro tiến độ, báo rõ trong kế hoạch nhưng không tự ý bỏ mode; chỉ thay đổi sau khi người dùng duyệt và có cách quy đổi tương đương được ghi trong `docs/checklist-mapping.md`.

## 5. LUỒNG MÀN HÌNH VÀ USE CASE

Tạo tối thiểu 10 PCU/màn/luồng khác biệt thực chất; tối thiểu 8 Use Case, chia cân bằng cho TV1 và TV2. Mỗi màn phải ánh xạ một-một tới Use Case/route/component/controller tương ứng và truy vết được về code.

Bộ màn gợi ý (có thể điều chỉnh theo Figma nhưng không được giảm chức năng):
1. Đăng nhập / Đăng ký.
2. Trang chủ / Main Menu.
3. Hồ sơ người chơi / Rank / Thống kê.
4. Đấu nhanh / Matchmaking queue.
5. Tạo phòng / Nhập mã phòng.
6. Lobby phòng – danh sách người chơi – Ready state.
7. Bộ bài chuẩn / Danh sách thẻ / Bộ lọc.
8. Chi tiết lá bài / Tra cứu kiến thức hóa học.
9. Màn đấu bài – sân hai bên, LP, tay bài, lượt, đồng hồ, nút hành động.
10. Modal câu hỏi Thử Thách A/B/C/D với đồng hồ 20 giây.
11. Kết quả trận / Match summary / xem nhật ký.
12. Lịch sử trận / Bảng xếp hạng.
13. Cài đặt âm thanh, giao diện và hướng dẫn luật.
14. Pause/Settings overlay phù hợp từng mode (không dừng đồng hồ server trong trận online).
15. Replay/Rematch: khởi tạo ván mới sạch trạng thái cho cả gameplay và player/online; không tái sử dụng nhầm CardInstance, ActionId hay timer cũ.

Tối thiểu 8 UC được mô tả bằng mã, actor, tiền điều kiện, luồng chính, luồng phụ/ngoại lệ, hậu điều kiện, màn hình và lớp xử lý. Phân chia mẫu:
- TV1 (gameplay/core): UC khởi tạo ván; UC thực hiện lượt/chơi thẻ; UC tổng hợp hợp chất; UC chiến đấu/giải quyết hiệu ứng; UC trả lời Thử Thách; UC kết thúc trận.
- TV2 (player/online/presentation): UC đăng nhập/quản lý hồ sơ; UC đấu nhanh; UC tạo/join phòng bằng mã; UC xem/chọn deck chuẩn và thư viện thẻ; UC lịch sử/xếp hạng/cài đặt.

Có thể nhiều hơn 8 UC. Phải chứng minh hai phân hệ gọi qua hợp đồng chung, không phải hai ứng dụng riêng ghép vào một menu. Bắt buộc có các UC phụ trợ cho pause/settings, Replay/Rematch và thống kê trận để đáp ứng luồng Menu → Chơi → Pause/Settings → Thắng/Thua → Replay của checklist; trong trận online, Pause chỉ mở overlay cài đặt/hướng dẫn và không tạm dừng đồng hồ hoặc trạng thái server.

## 6. CHIA VIỆC TV1 – TV2 CÂN BẰNG VÀ TÍCH HỢP THẬT

Chia theo hai phân hệ có trách nhiệm rõ, nhưng **không chia kiểu một người chỉ code Core và người còn lại chỉ làm UI/asset**. Theo checklist, cả hai phải tự code và bảo vệ được Domain – Pattern – Test – UI trong phần mình, có thể hỏi chéo phần của nhau.

### TV1 – Gameplay Domain / Rule Engine
Sở hữu chính:
- Card domain, TurnManager, RuleEngine, GameSession state trong trận.
- CombatResolver, SynthesisResolver, EffectResolver, QuestionResolver.
- Command/State hoặc pattern phù hợp của phân hệ gameplay.
- UI slice có tương tác thật: các thao tác trên bàn đấu, chọn mục tiêu, tổng hợp, đánh bài, đổi thế.
- Unit tests cho luật, combat, synthesis, hiệu ứng, trạng thái lượt; Integration tests xuyên hợp đồng với TV2.

### TV2 – Player / Online / Deck / Presentation
Sở hữu chính:
- PlayerAccount/Profile/Rank/Stats, RoomManager, RoomCode, MatchmakingQueue, MatchHistory.
- DeckCatalog/DeckValidator, dữ liệu card/question, persistence, SignalR transport adapters.
- Strategy AI Easy/Hard nếu có; Observer/event cập nhật HUD; Factory/Adapter phù hợp.
- UI slice có tương tác thật: đăng nhập, hồ sơ, ghép trận, phòng bằng mã, danh sách bộ bài, lịch sử.
- Unit tests cho shuffle, matchmaking, room lifecycle, deck validation, persistence; Integration tests xuyên hợp đồng với TV1.

### Quy tắc phối hợp
- Có một hợp đồng `Contracts/Shared Domain Schema` thống nhất: PlayerId, CardId, CardInstanceId, MatchId, RoomId, RoomCode, DTO, enums, event contracts.
- TV1 và TV2 không gọi thẳng concrete class nội bộ của nhau. Giao tiếp qua Interface/Event + Dependency Injection.
- Cả hai cùng review PR, cùng tham gia UML, kiểm thử chéo và kiểm chứng luồng end-to-end.
- Tỷ lệ mã logic mục tiêu 40%–60% mỗi người; tối thiểu khoảng 35%–65% mới chỉ ở mức an toàn theo rubric B. Không tính docs/assets/Designer/generated code để làm đẹp tỷ lệ.
- Cả hai đều tự thực hiện Live OCP: tạo một biến thể concrete mới, đăng ký tại Factory/Composition Root, chạy được mà không sửa Context/Engine cũ.

## 7. KIẾN TRÚC OOP VÀ CẤU TRÚC PROJECT

Tối thiểu 3 tầng, đề xuất:

```text
src/
  ChemistryCardGame.Core/            # Domain entities, value objects, enums, rules
  ChemistryCardGame.Application/     # Use cases, services, commands, ports/interfaces
  ChemistryCardGame.Infrastructure/  # SQLite/EF, JSON, random, repositories, SignalR adapters
  ChemistryCardGame.WebApi/          # REST API, SignalR Hubs, auth, composition root
  ChemistryCardGame.Client/          # React + TypeScript + Vite, UI only
  ChemistryCardGame.Contracts/       # DTO/event contracts nếu cần tách assembly
 tests/
  ChemistryCardGame.Core.Tests/
  ChemistryCardGame.Application.Tests/
  ChemistryCardGame.IntegrationTests/
 data/
  cards.json
  standard_deck_v2_2.json
  questions_v2_2.json
  rules_v2_2.json
  balance_config.json
 docs/
  GDD.md
  4W1H.md
  GAME_RULES.md
  USE_CASES.md
  DOMAIN_DICTIONARY.md
  ALGORITHMS.md
  UML/
  ARCHITECTURE.md
  UI_SCREEN_MAP.md
  DATA_SCHEMA.md
  CHECKLIST_TRACEABILITY.md
  TEST_PLAN.md
  BUG_LOG.md
  TEAM_WORK_SPLIT.md
  OPEN_QUESTIONS.md
README.md
.gitignore
```

Quy tắc kiến trúc:
- `Core` không được `using` ASP.NET Core, SignalR, EF Core, SQLite, React hoặc thư viện UI.
- UI không chứa luật đánh bài; Controller/Hub chỉ nhận lệnh, kiểm tra quyền và gọi Application service.
- Có `AudioManager`/`IAudioService` ở Presentation/Infrastructure: tách BGM và SFX, bật/tắt riêng, chỉnh âm lượng, phát âm thanh theo event (đặt bài, tổng hợp, tấn công, trả lời đúng/sai, thắng/thua), lưu cấu hình âm lượng bền vững. Không phụ thuộc vào asset âm thanh có bản quyền.
- Tách Domain/Application/Infrastructure/Presentation; không có phụ thuộc vòng.
- Dùng constructor injection; tránh static global state, Singleton tùy tiện, God GameManager/Fat Interface.
- Đóng gói thuộc tính, bảo vệ invariant: `0 <= LP <= 5000`, Main Deck/Extra Deck đúng thành phần, mỗi lượt đúng giới hạn hành động, không thể thao tác ngoài lượt, không thể đặt bài vượt ô sân.
- Collection công khai dưới dạng `IReadOnlyList`/read-only view; thay đổi qua method có kiểm tra.
- Không dùng `is/as` hoặc downcast tùy tiện để điều khiển logic; không override rỗng; không tạo DTO/class rỗng để đủ số lượng.
- Có cây `CustomException` rõ ràng, ví dụ `InvalidCardDataException`, `InvalidDeckException`, `RoomNotFoundException`, `MatchRuleViolationException`, `SaveCorruptedException`; không dùng `catch {}` rỗng.
- JSON/config dùng đường dẫn tương đối và schema có version. Thay đổi card/question/config không cần sửa code hoặc build lại.

## 8. THỰC THỂ VÀ UML – ĐỊNH MỨC NHÓM 2

Phải có **ít nhất 20 lớp UML thực chất** trong một sơ đồ Class Diagram tổng duy nhất, đồng bộ 100% với mã nguồn. Đồng thời đảm bảo ít nhất 13 lớp miền/entity thực chất; không tính Program, Designer, DTO rỗng, class chỉ getter/setter, enum ít giá trị hoặc lớp không có hành vi vào định mức thực chất.

Danh mục lớp khởi điểm để phân tích (có thể tinh chỉnh, không tạo class bloat):
- PlayerAccount, PlayerProfile, PlayerRank/Rating, PlayerStats.
- DeckDefinition, DeckEntry, CardDefinition (abstract), ElementCard, CompoundCard, SpellCard, TrapCard, BalanceCard, ChallengeCard, CardInstance.
- MatchRoom, RoomCode, MatchmakingTicket/Queue, MatchSession, MatchParticipant, PlayerMatchState.
- DuelBoard, FieldSlot, TurnManager, TurnState/TurnPhase, LifePointManager.
- RuleEngine, CombatResolver, SynthesisResolver, EffectResolver, QuestionResolver, DeckShuffler.
- MatchHistoryEntry, GameSnapshotDTO, ISaveStorage, IPlayerRepository, IMatchRepository, IGameNotifier/IGameEventPublisher.

Đây là danh sách gợi ý. Chỉ đưa lớp vào UML khi có trách nhiệm, thuộc tính, method, quan hệ và code thực chạy.

UML bắt buộc:
1. **Class Diagram:** >=20 lớp thực chất, đủ visibility, thuộc tính, method signature, kiểu dữ liệu, quan hệ và multiplicity; thống nhất một bản tổng duy nhất.
2. **Đủ 6 quan hệ UML:** Inheritance, Realization, Composition, Aggregation, Association, Dependency. Ghi đúng ý nghĩa vòng đời; tránh vẽ hình thức.
3. **>=4 sơ đồ hành vi động:** ít nhất 1 State Machine và 1 Sequence cho TV1; ít nhất 1 State Machine và 1 Sequence cho TV2; trong đó có ít nhất 1 Sequence xuyên TV1↔TV2. Các sơ đồ phải khớp Call Stack thực tế.
4. **Package/Component Diagram:** tối thiểu 3 tầng và thể hiện ranh giới module TV1–TV2 cùng hợp đồng nối.
5. State machine phải có state, transition, guard, event và các chuyển trạng thái cấm; code phải chặn đúng bằng guard.
6. Sequence diagram phải thể hiện actor, UI, Controller/Hub, Application service, Domain, Repository/Transport, kết quả và nhánh lỗi/timeout; không vẽ lời gọi không tồn tại.

Lưu sơ đồ ở định dạng có thể chỉnh sửa (ưu tiên PlantUML `.puml` hoặc Mermaid nguồn) và xuất PNG/SVG trong `docs/UML/`. Tên lớp, field, method, kiểu trả về trong UML phải khớp code 100%.

## 9. THUẬT TOÁN – >=4 THUẬT TOÁN, >=2 MỖI THÀNH VIÊN

Không dùng thuật toán giả để đủ số lượng. Mỗi thuật toán phải có giả mã, lớp chịu trách nhiệm, đầu vào/đầu ra, độ phức tạp thời gian/bộ nhớ, trường hợp biên và test.

Phân chia tối thiểu:

**TV1 – Gameplay:**
1. `SynthesisResolver`: phân loại công thức đơn giản/phức tạp, kiểm tra đủ nguyên tố, kiểm tra Cân Bằng, lập danh sách hiến tế và xác nhận thanh toán nguyên tử. Phân tích độ phức tạp theo số loại nguyên tố/ingredient; xử lý thiếu nguyên tố, thiếu Balance, công thức không có trong Extra Deck, hủy thao tác, timeout và bản sao card không còn.
2. `CombatResolver`: kiểm tra lượt/pha/điều kiện target, xác định ATK-vs-ATK hoặc ATK-vs-DEF, xử lý direct attack, sát thương LP, effect modifier và điều kiện kết thúc. Nêu rõ độ phức tạp theo số card trên sân/hiệu ứng liên quan.

**TV2 – Player/Online:**
3. `DeckShuffler`: Fisher–Yates shuffle chạy phía server với random provider phù hợp; độ phức tạp O(n), kiểm chứng tính độc lập thứ tự hai người chơi và không lộ deck order.
4. `MatchmakingEngine`: chọn cặp dựa trên rank/rating và thời gian chờ, nới ngưỡng có kiểm soát, tránh ghép trùng/race. Phân tích độ phức tạp theo số ticket trong queue và tình huống queue rỗng, một người, nhiều người cùng rating, timeout/hủy đồng thời.

Có thể bổ sung `QuestionSelector/AnswerShuffler`, `EffectDurationScheduler` hoặc AI heuristic để tăng chiều sâu; không được thay thế 4 thuật toán tối thiểu nêu trên.

Nếu triển khai AI Easy/Hard:
- `Easy`: chọn trong các hành động hợp lệ bằng heuristic nhẹ/ngẫu nhiên có kiểm soát.
- `Hard`: chấm điểm hành động theo LP, lợi thế sân, khả năng tổng hợp, mức nguy hiểm, hiệu ứng và tài nguyên; có giới hạn thời gian/độ sâu và chạy bất đồng bộ/background phù hợp, không treo UI.
- AI không được truy cập bài úp/đáp án đúng hoặc dữ liệu ẩn của đối phương.

## 10. GOF DESIGN PATTERN – TỐI THIỂU 3 MẪU THỰC CHẤT

Áp dụng ít nhất 3 GoF Pattern thuộc ít nhất 2 nhóm; TV1 có ít nhất 1 mẫu, TV2 có ít nhất 1 mẫu và có ít nhất 1 mẫu làm cầu nối TV1↔TV2. Không tính Game Loop/Object Pool/Singleton đơn thuần là GoF Pattern.

Đề xuất phù hợp:
- **State (Behavioral):** MatchState/TurnPhaseState; trạng thái Waiting, Ready, Playing, Finished; guard chặn lệnh sai pha.
- **Command (Behavioral):** PlayCardCommand, SynthesizeCommand, AttackCommand, ChangePositionCommand, EndTurnCommand; tất cả đi qua validation server và action log. Không cho Undo trong trận xếp hạng trực tuyến; Command phục vụ đóng gói hành động, audit và replay.
- **Strategy (Behavioral):** IAiStrategy (Easy/Hard), có thể dùng cho chiến thuật ghép trận nếu thật sự cần.
- **Observer (Behavioral):** sự kiện LPChanged, TurnChanged, CardPlaced, MatchEnded cập nhật HUD/History mà Core không phụ thuộc UI.
- **Factory Method (Creational):** CardFactory/EffectFactory tạo concrete card/effect từ catalog JSON, không switch-case lớn trong controller.

Chỉ giữ mẫu nào thực sự giải quyết code smell. Với mỗi mẫu phải có sơ đồ Role, lớp Context/Interface/Concrete, vị trí được gọi trong runtime, Unit Test và ví dụ mở rộng. Nêu ít nhất 2 đánh đổi/nhược điểm của các Pattern đã chọn.

## 11. UI/UX – BÁM SÁT FIGMA

Figma là nguồn chuẩn về hình thức. File hiện có ít nhất hai frame tham chiếu đã đọc trực tiếp:
- `4:2 – Hóa học chiến thuật · Đồ họa game 1v1`, canvas 1.024 × 576 px.
- `14:2 – Main Deck · Bộ thẻ hóa học V2.2`, canvas 2.224 × 5.738 px; hiển thị bộ sưu tập Main Deck 40 lá.
- `14:48 – HC22-M001 · Hiđro`, component/frame chi tiết của một lá thẻ mẫu 400 × 640 px.

Khi truy cập được Figma, audit thêm các frame/component/asset liên quan và lập `docs/design-audit.md` gồm: frame name, nodeId, kích thước, grid, color tokens, font, button, card components, spacing, border/radius/shadow, icon, trạng thái tương tác, responsive behavior và màn hình code tương ứng. Các giá trị dưới đây là những điểm nhìn thấy trực tiếp ở các frame đã đọc; cần tiếp tục kiểm tra các node con và asset trước khi triển khai.

### 11.1. Màn đấu 1v1 – bố cục Figma hiện có

Phải bám bố cục chính của frame `4:2`:
- Toàn màn 1.024 × 576 px, nền phòng thí nghiệm khoa học công nghệ màu xanh navy, có các đường viền cyan phát sáng, hình thiết bị/phòng lab và hiệu ứng năng lượng. Không thay bằng nền đơn sắc hoặc dashboard quản trị.
- HUD đầu màn gồm 3 vùng: bên trái là khung đối thủ (avatar, tên, huy hiệu rank, LP hiện tại/tối đa và thanh LP); chính giữa là huy hiệu tên game “HÓA HỌC CHIẾN THUẬT”, mode “ĐẤU 1V1 · BỘ CHUẨN” và đồng hồ trận 30:00; bên phải là bộ đếm BỘ BÀI, MỘ và EXTRA có icon riêng.
- Nửa trên là sân đối thủ, nửa dưới là sân người chơi; ở giữa có dải ngang phát sáng ghi “KHU VỰC ĐẤU”.
- Hai bên sân phải đối xứng về cấu trúc và dễ phân biệt quyền sở hữu. Các vùng trực quan trong bản Figma hiện tại gồm: chồng bài úp/Main Deck, Mộ, 3 ô Nguyên tố/Hợp chất ở trung tâm và các ô Bài Phép ở phía phải. Không tự diễn giải nhãn “Extra” trên các vùng ô thành quy tắc luật; đối chiếu từng node với Excel.
- Khu người chơi ở cạnh dưới gồm khung avatar/tên/rank/LP bên trái, tay bài ở giữa (bản Figma đang trình bày 5 lá), bốn nút thao tác bên phải theo thứ tự bố cục 2 × 2: “ĐẶT BÀI”, “TỔNG HỢP”, “TẤN CÔNG”, “KẾT THÚC LƯỢT”.
- Footer có ba thông tin dễ đọc: cảnh báo an toàn “Mô phỏng học tập — Không tự thực hiện thí nghiệm hóa học.”, nhãn lượt hiện tại và đồng hồ lượt 60 GIÂY.
- Các bộ đếm phải bind với trạng thái trận server trả về (không dùng số mẫu 35, 00, 20 hay 4.000 cố định trong bản thật). Đồng hồ trận khởi đầu từ 30:00; đồng hồ lượt hiển thị 60 giây và phải đồng bộ theo server.
- Hiệu ứng chọn bài, hover, drag/drop (nếu được dùng), đặt bài, tổng hợp, tấn công, kết thúc lượt, báo lỗi nước đi và modal câu hỏi phải sử dụng cùng phong cách viền sáng/overlay trong Figma; animation ngắn, không che thông tin quan trọng.

**Đối chiếu xung đột phải ghi vào `docs/OPEN_QUESTIONS.md`:** Figma frame `4:2` đang vẽ hai ô có nhãn “BÀI PHÉP 1” và “BÀI PHÉP 2” cho mỗi phía; trong khi sheet `Luật chơi nhanh` của Excel quy định mỗi người có đúng **1 vị trí Bài phép/Bẫy**. Luật Excel V2.2 được giữ làm chuẩn gameplay; không tự ý cho phép hai lá Phép/Bẫy cùng tồn tại. Hãy trình bày đề xuất hiển thị lại/ẩn một ô trong UI và chờ nhóm xác nhận nếu muốn sửa luật nguồn.

### 11.2. Bộ sưu tập Main Deck và thiết kế card

Phải bám frame `14:2` và mẫu card `14:48`:
- Bộ sưu tập có tiêu đề `MAIN DECK`, nhãn `40 LÁ · V2.2`, dòng mô tả cơ cấu 24 Nguyên tố · 5 Phép · 4 Bẫy · 3 Cân Bằng · 4 Thử Thách.
- Bố cục card catalog tham chiếu là lưới 5 cột trên canvas rộng; giữ tỷ lệ card dọc, khoảng cách đều, hiển thị cả 40 bản sao theo đúng số lượng bộ chuẩn. Ở màn hình nhỏ hơn, chuyển số cột hợp lý nhưng không bóp méo card.
- Có chú giải cấp viền I · ĐỒNG, II · BẠC, III · VÀNG. Figma ghi rõ cấp viền chỉ để phân biệt đồ họa, **không cộng chỉ số**. Không được nối cấp viền/rarity với rank hoặc sức mạnh gameplay.
- Chú giải màu loại trong Figma: Nguyên tố/đơn chất – xanh lam; Hợp chất – tím; Phép – xanh lá; Bẫy – hồng; Cân Bằng – xanh ngọc; Thử Thách – vàng. Dùng token nhất quán giữa card catalog, tay bài, tooltip và sân đấu.
- Card mẫu 400 × 640 px có cấu trúc: viền kim loại theo cấp; header gồm huy hiệu cấp, tên lá và ô ký hiệu/công thức; vùng minh họa lớn; dải phân loại + ATK/DEF; panel sáng màu ngà gồm nhãn “HIỆU ỨNG · THEO EXCEL”, nội dung hiệu ứng và khung riêng “KIẾN THỨC THCS”; footer gồm mã card (ví dụ `HC22-M001`) và mã gốc/phiên bản (ví dụ `MÃ GỐC 01 · V2.2`).
- Typography của card mẫu dùng Inter; tên card đậm, ký hiệu/công thức dễ nhận diện, hiệu ứng và kiến thức dùng cỡ chữ nhỏ hơn nhưng đọc được. Không đưa toàn bộ nội dung kiến thức dài lên card thu nhỏ trong tay bài; bản tay bài dùng phiên bản rút gọn có kiểm soát, mở chi tiết khi người chơi click/hover.
- Tông card mẫu: nền xanh navy đậm, viền kim loại đồng/vàng cho cấp I, ký hiệu hóa học xanh cyan, vùng minh họa có viền cyan, panel hiệu ứng màu ngà sáng. Các màu tham chiếu nhìn thấy ở node mẫu gồm `#101f39`, `#d99a69`, `#48c8fa`, `#07152c`, `#f1f0e4`, `#142638`, `#496075`; coi đây là màu quan sát được của mẫu Hiđro, không áp dụng máy móc cho mọi loại card nếu Figma định nghĩa màu riêng.
- Mã card và dữ liệu effect/knowledge phải lấy từ Excel và ánh xạ ổn định sang ID hình thức Figma như `HC22-Mxxx` cho Main Deck và `HC22-Xxxx` cho Extra Deck. Không dùng tên card làm primary key vì có các bản sao cùng tên.

**Lưu ý chất lượng dữ liệu hiển thị:** frame `14:2` tự ghi chú “một số hiệu ứng lệch tên/kiến thức (mã gốc 10, 27, 59). Giữ nguyên Excel; cần rà soát trước phát hành.” Hãy thêm đúng các mã này vào `docs/OPEN_QUESTIONS.md`, đối chiếu từng dòng Excel với Figma và không tự sửa tên, hiệu ứng, kiến thức hoặc hình minh họa khi chưa có quyết định của nhóm. Excel V2.2 vẫn là nguồn chuẩn cho gameplay.

### 11.3. Các màn hình chưa có thiết kế Figma chi tiết

Các frame đã kiểm tra hiện bao phủ màn đấu và Main Deck card catalog. Không được tuyên bố rằng login, profile, matchmaking, private-room lobby, history, leaderboard hoặc setting đã được thiết kế trong file nếu không tìm thấy frame tương ứng. Hãy dùng đúng design system quan sát được ở hai frame trên để đề xuất các màn còn thiếu, gắn nhãn “màn mở rộng do nhóm thiết kế từ design system hiện có”, và trình bày wireframe trong Giai đoạn A để nhóm duyệt trước khi code.

Yêu cầu:
- Giữ đúng phong cách, palette, typography, tỷ lệ card, bố cục, hierarchy và cách trình bày trong Figma; không tự thiết kế lại theo sở thích.
- Nếu Figma có component variants, tạo component tái sử dụng tương ứng trong React.
- Nếu không đọc được Figma qua link, không được giả vờ đã xem. Yêu cầu người dùng cung cấp export PNG/PDF hoặc cấp quyền/link truy cập; trong lúc đó chỉ dựng skeleton logic/wireframe trung tính và đánh dấu UI là `BLOCKED_BY_FIGMA`.
- Thiết kế responsive tối thiểu cho desktop/laptop; không làm mất khả năng thao tác trên tablet. Ưu tiên desktop vì bàn đấu có nhiều thành phần.
- UI tiếng Việt, rõ với học sinh THCS; không quá nhiều chữ trên mặt bài, dùng tooltip/chi tiết để giải thích.
- Có loading, empty, error, reconnecting, waiting room, disabled, selected, invalid move, turn timer warning và match finished states.
- Có animation/feedback thị giác đúng với state của game; BGM/SFX có thể bật tắt, chỉnh volume và nhớ cấu hình sau khi đóng/mở ứng dụng. Replay phải dọn sạch trạng thái của cả hai phân hệ trước khi tạo ván mới.
- Mọi nút phải có tương tác thật; không để nút trang trí không hoạt động.

### Bố cục màn đấu gợi ý
- Khu vực đối thủ: avatar/tên/rank, LP, trạng thái kết nối, sân 3 ô, khu Mộ/Extra Deck theo quy ước hiển thị.
- Khu vực giữa: lượt hiện tại, pha lượt, đồng hồ 60 giây, thông báo sự kiện và log ngắn.
- Khu vực người chơi: sân 3 ô, ô Phép/Bẫy, tay bài, Main Deck count, LP, thao tác.
- Khi tổng hợp: modal chọn công thức/nguyên liệu, hiển thị nguyên tố còn thiếu, Cân Bằng cần dùng, chi phí và nút xác nhận cuối.
- Khi dùng Thử Thách: modal câu hỏi A/B/C/D, đồng hồ 20 giây, trạng thái đã khóa đáp án và kết quả; không hiển thị đáp án đúng trước thời điểm server chấm.
- Có xác nhận trước thao tác tiêu hao nguyên liệu; trạng thái UI phải đồng bộ với kết quả server.

## 12. DỮ LIỆU, LƯU/TẢI VÀ LỊCH SỬ

- Dữ liệu card, standard deck, question bank, rule config và balance config phải tách khỏi code, có schema rõ, có version và validation khi khởi động.
- Dùng `GameStateDTO`/snapshot chung để lưu đủ trạng thái của cả gameplay và người chơi trong trận: active player, turn/phase/timer timestamp, LP, hand, draw pile order (chỉ server), graveyard, field, Extra Deck availability, effect counters, challenge quota, nguyên liệu đã dùng, action sequence, room/match state.
- Save/Load phải khôi phục 100% trạng thái có thể khôi phục. Không ghi dữ liệu bí mật của đối thủ vào client snapshot.
- Cần tối thiểu 2 Integration Test cho Save/Load Round-Trip và tệp JSON bị hỏng/thiếu field/khác version.
- `MatchHistory` lưu matchId, người chơi, thời gian, kết quả, LP cuối, số lượt, log hành động, đáp án và kết quả câu hỏi, card đã dùng, tổng hợp và nguyên liệu; cung cấp màn xem lại.
- Không lưu plain password hoặc đáp án đúng lộ ra ở client.

## 13. TESTING VÀ QA – CÁC NGƯỠNG BẮT BUỘC

Phải tạo `TEST_PLAN.md`, `TEST_TRACEABILITY_MATRIX.csv` hoặc bảng tương đương, `BUG_LOG.md` và báo cáo test chạy được.

### 13.1. Unit Test
- Ít nhất **18 Unit Tests Pure Logic**, tối thiểu 9 test do TV1 sở hữu và 9 test do TV2 sở hữu.
- Dùng chuẩn AAA (Arrange–Act–Assert); test Core không cần mở UI hoặc server thật.
- Mỗi TV có ít nhất 2 Mock/Stub/Fake cho hợp đồng của phân hệ còn lại.
- Phủ Equivalence Partitioning, Boundary Value Analysis, state cấm, ngoại lệ, timeout và lỗi dữ liệu.
- Không chấp nhận test getter/setter, chỉ `IsNotNull`, test tautology, không assert, `[Ignore]`, catch nuốt lỗi hoặc expected chép lại trực tiếp cùng công thức implementation.

### 13.2. Integration/Regression Test
- Ít nhất **8 Integration/Regression Tests**:
  - >=2 test Save/Load (round-trip và tệp hỏng/thiếu trường).
  - >=3 test tương tác xuyên TV1↔TV2.
  - >=3 Regression Test bắt lỗi có thật trong Bug Log.
- Bug Log có tối thiểu 6 lỗi thực tế, ít nhất 3 lỗi do mỗi TV phát hiện/sửa, có mô tả, bước tái hiện, mức độ, nguyên nhân gốc, commit sửa và test hồi quy.
- Playtest chéo tối thiểu 15 ca; TV1 test phần TV2 và ngược lại.

### 13.3. Tổng kiểm thử và fault injection
- Tổng tối thiểu **26 Automated Tests**, 100% PASS trước khi bàn giao.
- Cả hai TV tự thực hiện Live Fault-Injection trên code thuộc phần mình: đổi điều kiện biên LP, sửa giới hạn lượt, làm sai điều kiện tổng hợp, bỏ trường Save, làm hỏng room transition hoặc shuffle/queue.
- Phải chứng minh ít nhất một test chuyển FAIL ngay sau khi tiêm lỗi, xác định root cause bằng Debugger/Call Stack/Watch, sửa lại và chạy toàn suite PASS.
- Có thể bổ sung test bảo mật: không cho người không thuộc phòng gửi lệnh, không thao tác ngoài lượt, không gửi lại ActionId, không đọc đáp án đúng, không join phòng đầy/hết hạn.
- Bổ sung test Replay/Rematch: ván mới không nhận LP, card, effect, timer, listener hay ActionId từ ván trước; test cấu hình âm thanh được lưu và nạp sau khi restart.

## 14. CHECKLIST NHÓM 2 – ĐIỀU KIỆN NGHIỆM THU CỤ THỂ

Tạo `docs/checklist-mapping.md` với mỗi dòng gồm: mã tiêu chí, yêu cầu, file/lớp/method, UML liên quan, test ID, thành viên phụ trách, cách demo và minh chứng. Không được đánh dấu “đạt” nếu chưa có minh chứng chạy được.

Các ngưỡng tối thiểu phải giữ:
- PCU theo đúng tiêu chí 1.1 của Checklist: đạt một nhánh quy đổi hợp lệ. Nhóm này chọn nhánh game thẻ bài: có ít nhất 3 mode/mức AI thực chất và >=12 quân/thẻ combo; đồng thời triển khai >=7 màn khác biệt (hoặc >=5 màn + >=2 chế độ) để có dư địa nghiệm thu. Cụ thể: Quick Match, Private Room và Practice AI với Easy/Hard; các flow phải khác về cách bắt đầu/đối thủ/lobby/hành vi AI, không chỉ đổi màu hoặc chỉ số.
- Ít nhất 8 Use Case, chia đều TV1–TV2; có luồng liên phân hệ thực tế.
- Ít nhất 12 loại quân/thẻ có tương tác combo; ưu tiên dùng chính card types và hiệu ứng trong Excel.
- Bám tiêu chí 1.3 của checklist: ít nhất 4 loại Card/Unit có hành vi/luật/hiệu ứng khác nhau và ít nhất 4 loại Item/Skill/hiệu ứng hỗ trợ có combo thực chất giữa hai phân hệ. Với game thẻ bài, biểu diễn điều này bằng các nhóm Nguyên tố/Hợp chất/Phép/Bẫy/Cân Bằng/Thử Thách và hiệu ứng tương tác, không tạo item giả hoặc chỉ đổi chỉ số.
- Bắt buộc trình bày ít nhất 4 combo được triển khai và test, ví dụ: H + O → H₂O; Na + Cl → NaCl; Mg + O₂ với điều kiện Đun nóng → MgO; Axit loãng ↔ kim loại đứng trước H/Trung hòa. Những ví dụ này là combo gameplay theo công thức và hiệu ứng trong Excel, phải xác nhận từng điều kiện/chi phí với dữ liệu gốc.
- >=13 lớp miền/entity thực chất; **>=20 lớp trong UML Class Diagram tổng**.
- >=4 thuật toán thực chất, >=2 thuật toán do mỗi TV tự cài và bảo vệ, có giả mã + Big-O + edge cases.
- >=4 sơ đồ động (>=1 State và >=1 Sequence mỗi TV, có luồng xuyên module).
- Kiến trúc >=3 tầng; không có circular dependency; Core compile/test độc lập.
- Đủ 6 quan hệ UML.
- >=3 GoF Patterns, >=2 nhóm Pattern, mỗi TV có Pattern riêng và >=1 cầu nối TV1↔TV2; có Live OCP cả hai TV.
- >=18 Unit Tests (>=9/TV); >=8 Integration/Regression; >=26 Automated Tests tổng, 100% PASS.
- >=6 lỗi thực tế trong Bug Log (>=3/TV), >=15 Playtest chéo.
- >=24 Git commits thực chất trải trên >=3 tuần, Branch/PR/Merge rõ; tỷ lệ logic 40%–60% mỗi người.
- Clean-room build/run <=3 phút; README, file chạy, báo cáo/slide, video demo 3–5 phút, .gitignore chuẩn; không commit bin/obj/Library/Temp.

Checklist có hai trục: Trục I – sản phẩm 4.00 điểm (40%); Trục II – hiểu sâu phân tích/thiết kế/kiểm thử gắn với code 6.00 điểm (60%). Không tối ưu chỉ giao diện đẹp mà bỏ kiến trúc, test hoặc khả năng vấn đáp.

## 15. QUY TRÌNH GIT VÀ QUẢN LÝ NHÓM

- Tạo nhánh `main`, `develop`, `feature/tv1-*`, `feature/tv2-*`, `fix/*`, `test/*`.
- Mỗi feature có issue/commit nhỏ, PR, reviewer bên còn lại và test kèm theo.
- Tối thiểu 24 commits thực chất rải ít nhất 3 tuần; không dồn commit trong 48 giờ cuối; commit không chỉ sửa comment/đổi tên.
- Giữ tỷ lệ đóng góp mã logic 40%–60%; dùng `git shortlog`, `git log --stat`, `git blame` để kiểm chứng; không tính docs, asset, code sinh tự động.
- Cả hai người phải có commit ở Domain, Pattern, Test và UI/Presentation; tránh mô hình “một người code, người kia làm slide/asset”.
- Chuẩn bị live probe Δ/W: đổi một luật và truy vết đúng Blast Radius; đặt Breakpoint kiểm chứng State/Sequence/Call Stack; thay implementation qua DI tại Composition Root mà không sửa Core; chứng minh Cross-Module LSP; mỗi TV tự thêm một biến thể concrete mới theo OCP; tiêm một lỗi và để test bắt được.
- Bảo vệ commit/branch để không push trực tiếp vào main; build/test phải pass trước merge.

## 16. THỨ TỰ TRIỂN KHAI ĐỀ XUẤT

1. Đọc tài liệu, kiểm tra Figma, lập bảng xung đột/giả định.
2. Viết GDD, 4W1H, GAME_RULES, Game/Turn Loop và điều kiện thắng/thua.
3. Use Case, screen map, mô hình người chơi/phòng/ván/deck.
4. Domain Dictionary, JSON schema và 4 thuật toán + giả mã.
5. UML Class (>=20), 6 quan hệ, 4 sơ đồ động, Package Diagram.
6. Chốt GoF Pattern và phân công TV1–TV2.
7. Build Core C# và Unit Test trước; chứng minh headless.
8. Build API/SignalR + persistence + room/match lifecycle.
9. Build React UI theo Figma; nối API/SignalR theo DTO và event contract.
10. Integration/Regression, playtest, fault-injection, debug.
11. Kiểm toán checklist, Clean-room build, README, video demo và bàn giao.

## 17. ĐẦU RA PHẢI BÀN GIAO

Trước khi code (Giai đoạn A):
- `docs/PLAN.md` – kế hoạch chức năng và lịch trình.
- `docs/ARCHITECTURE.md` – kiến trúc và sơ đồ thành phần.
- `docs/TEAM_WORK_SPLIT.md` – phân công có kiểm soát tỷ lệ 40–60%.
- `docs/checklist-mapping.md` – bảng ánh xạ checklist 1–1.
- `docs/OPEN_QUESTIONS.md` – mâu thuẫn/giả định chưa được nhóm duyệt.
- Wireframe/screen map và design audit Figma (nếu truy cập được).

Sau khi duyệt và hoàn thành (Giai đoạn B/C):
- Mã nguồn frontend, backend, Core và Infrastructure chạy được.
- Dữ liệu JSON cho card, deck chuẩn, câu hỏi, rule/config; có validation.
- UML nguồn và PNG/SVG; GDD/4W1H; Use Case; Domain Dictionary; Algorithms/Pseudocode; UI Screen Map; schema dữ liệu.
- Unit/Integration/Regression tests; Playtest matrix; Bug Log; kết quả test thực tế.
- README hướng dẫn cài đặt/chạy/build; file `.env.example` không chứa secret; `.gitignore` chuẩn.
- Một bản build demo chạy được; video demo 3–5 phút; hướng dẫn demo theo 2 tài khoản và phòng riêng.

## 18. TIÊU CHÍ CHẤT LƯỢNG CUỐI CÙNG

Chỉ coi là hoàn thành khi:
1. Hai người có thể đăng nhập bằng hai tài khoản khác nhau, tạo phòng, chia sẻ mã, người còn lại join, cả hai Ready và bắt đầu được một ván 1v1.
2. Quick Match ghép được hai người; hủy tìm trận và lỗi mạng không làm kẹt trạng thái.
3. Mỗi người nhận đúng 40 Main + 20 Extra, deck được server xáo độc lập, mỗi người rút 5 lá theo luật.
4. Tất cả hành động trên sân được server kiểm tra; không thể đánh ngoài lượt, vượt số lần chơi, vượt số ô, dùng sai nguyên liệu, trả lời nhiều lần hoặc tấn công mục tiêu trái luật.
5. Combat, synthesis, balance, spell/trap, challenge, LP, timer, deck-out và timeout hoạt động đúng V2.2.
6. Kết quả trận và lịch sử được lưu; reconnect/refresh không tự làm mất trạng thái đã xác nhận.
7. UI nhất quán với Figma, có trạng thái loading/error/empty/disabled/selected, responsive và mọi nút có chức năng; BGM/SFX có thể bật/tắt, chỉnh âm lượng và lưu bền vững.
8. Replay/Rematch khởi tạo ván mới và dọn sạch trạng thái của cả TV1 & TV2; không giữ board, timer, effect, listener hoặc session cũ.
9. Core chạy test độc lập không cần UI/SignalR/DB thật.
10. UML khớp code; Pattern được gọi thật trong runtime; cả TV1 và TV2 đều tự giải thích và mở rộng được.
11. Tất cả ngưỡng checklist, test, Git, Clean-room và hồ sơ bàn giao ở trên có minh chứng cụ thể.

**Yêu cầu phản hồi đầu tiên của bạn:** Chỉ trình bày kết quả khảo sát tài liệu, bảng đối chiếu checklist, các điểm mơ hồ, kiến trúc đề xuất, mô hình tương tác Player–Room–Match–Deck, danh sách màn hình/Use Case, phân công TV1–TV2, danh mục lớp/thuật toán/Pattern và kế hoạch triển khai. Chưa tạo mã nguồn cho tới khi người dùng duyệt Giai đoạn A.
