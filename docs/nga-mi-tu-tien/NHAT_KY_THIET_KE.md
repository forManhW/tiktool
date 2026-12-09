# Nga Mi Tu Tiên: nhật ký thiết kế

> Lấy từ `KE_HOACH.md`, `KE_HOACH_BAN_2.md`, chú thích trong `src/config.js` và lịch sử commit (10/11 → 17/11/2026). Mỗi mục: **vấn đề → thay đổi → lý do**.

## 1. Bỏ lệnh bình luận "tham gia"

- **Vấn đề:** bản đầu yêu cầu bình luận một từ khóa để nhập môn. Người xem mới phải đọc luật rồi mới làm được gì.
- **Thay đổi:** thả tim hoặc tặng quà là tham gia luôn. Bình luận chỉ còn hiện bóng thoại trên đầu người đang ngồi. Thả tim lẻ chưa đủ 100 vẫn giữ được chỗ. (10/11)
- **Lý do:** thả tim là hành động người xem TikTok vẫn làm theo phản xạ. Bám vào phản xạ có sẵn thì không cần dạy luật.

## 2. Rời chỗ không còn mất tu vi

- **Vấn đề:** luật cũ: người dưới Kết Đan rời chỗ thì mất tu vi.
- **Thay đổi:** bỏ. Rời chỗ chỉ là rời màn hình, tu vi giữ tới hết kỳ. (10/11)
- **Lý do:** người xem live ra vào liên tục. Phạt người vắng mặt chỉ khiến họ không quay lại.

## 3. Lưu tu vi theo buổi → theo tuần → theo 2 tuần

- **Vấn đề:** tu vi reset mỗi buổi live thì không ai có lý do quay lại buổi sau.
- **Thay đổi:** tu vi tích lũy theo tuần, có bảng top xuất ra Excel để streamer treo thưởng (10/11). Sau đó kéo dài thành 2 tuần, linh thú reset cùng tu vi.
- **Lý do:** tạo vòng lặp dài kéo người xem qua nhiều buổi. Lần kéo lên 2 tuần đến từ **người xem trên live**: họ nói muốn có thời gian nuôi pet. Một tuần không đủ để nở trùng và lên 3 sao trước khi bị reset.

## 4. Thưởng công đầu tỉ thí theo tỉ lệ đóng góp

- **Vấn đề:** công đầu phe thắng được cố định +1.000. Người góp 50.000 và người góp 1.500 nhận như nhau.
- **Thay đổi:** công đầu được thêm đúng số tu vi đã góp trong trận (x2) và 1 lượt quay. (11/11)
- **Lý do:** thưởng phải lớn lên theo công sức, nếu không người góp lớn thấy phần thưởng vô nghĩa.

## 5. Người góp nhiều to lên, nhưng không được che người khác

- **Vấn đề:** trong tỉ thí, người góp nhiều to dần tới 2,6 lần, đè kín người bên cạnh. Người góp nhỏ biến mất khỏi màn hình.
- **Thay đổi:** tối đa còn 1,6 lần (13/11). Sau đó thu cỡ vẽ của mọi người trong phe xuống 0,8 lần, giữ nguyên luật và mốc đóng góp (15/11).
- **Lý do:** phần thưởng thị giác cho người góp lớn không được lấy đi sự hiện diện của người góp nhỏ. Cả hai đều phải thấy mình trên màn hình.

## 6. Thiên Kiếp kéo dài từ 15 lên 30 giây

- **Vấn đề:** 15 giây không đủ để người xem hiểu chuyện gì đang xảy ra và kịp góp tu vi hộ pháp.
- **Thay đổi:** 30 giây, số đạo sét tăng theo cảnh giới (6–9 đạo). (14/11)
- **Lý do:** sự kiện cộng đồng cần thời gian để lan ra cả phòng. Có độ trễ giữa lúc banner hiện và lúc người xem phản ứng.

## 7. Thiên Kiếp thất bại: từ "không phạt" thành "kẹt bình cảnh"

- **Vấn đề:** bản kế hoạch ghi thất bại vẫn lên cảnh giới, không phạt, để tránh không khí tiêu cực. Nhưng như vậy thì góp hộ pháp hay không cũng như nhau.
- **Thay đổi:** thất bại thì kẹt ở Đại viên mãn, độ kiếp lại sau 3 phút hoặc khi tu vi tăng thêm 10%. Người độ kiếp tự tu luyện cũng góp 50% vào kết giới của mình.
- **Lý do:** có rủi ro thì việc hộ pháp mới có ý nghĩa. Phạt chỉ là chờ, không mất tu vi.

## 8. Hình sáng và nét hơn sau khi kênh bị TikTok nhắc

- **Vấn đề (từ live thật):** kênh bị TikTok nhắc. Hình trên live tối và mờ.
- **Thay đổi:** tìm ra 3 nguyên nhân: cửa sổ game bị thu nhỏ rồi phóng lên; ảnh nền gốc chỉ 941×1672; nền cảnh đêm cộng nhiều lớp tối. Sửa: quay bằng Browser Source đúng 1080×1920, nền mới ban ngày, bảng chữ nền sáng. (12/11)
- **Lý do:** TikTok không công bố tiêu chí nhắc nhở, nhưng hình tối và mờ thì nên sửa dù sao đi nữa.

## 9. Hào quang: bỏ rồi thêm lại

- **Vấn đề:** bản 1 chốt không có hào quang thường trực để máy nhẹ. Khi lên live, người đang tu luyện và người đang im lặng trông giống hệt nhau.
- **Thay đổi:** thêm lại hào quang, vẽ bằng một lớp gradient. Được cộng tu vi thì sáng, 90 giây không được cộng thì tắt. 53 người cùng có hào quang vẫn nhẹ. (12/11)
- **Lý do:** người xem cần thấy ngay ai đang hoạt động. Giải bài toán hiệu năng bằng kỹ thuật vẽ, thay vì cắt tính năng.

## 10. Giọng đọc chống ồn khi quà dồn

- **Vấn đề:** pháp bảo dồn dập làm hàng chờ giọng đọc kín, các câu quan trọng (đột phá, kết quả tỉ thí) bị đẩy ra.
- **Thay đổi:** gom lời đọc pháp bảo theo người + món trong 4 giây (chữ vẫn hiện từng lần). Hàng chờ luôn giữ 1 chỗ cho câu mức 3. Câu đã sai trạng thái thì bỏ khi tới lượt. Lời nhắc luật nền từ 30 giây xuống 15 giây. (15/11)
- **Lý do:** giọng đọc là kênh có băng thông thấp nhất trên live. Phải ưu tiên câu nào, bỏ câu nào bằng luật rõ ràng.

## 11. Đòn đánh mang hình của món quà

- **Vấn đề:** dùng pháp bảo nào thì đòn tỉ thí hay đòn đánh rồng cũng chỉ là một vệt sáng giống nhau. Người tặng Long Châu không thấy khác gì người tặng Linh Thạch.
- **Thay đổi:** mỗi lần cộng tu vi có mã riêng, đòn đánh sinh ra từ lần cộng đó mang hình của món (ngọc rồng, phi kiếm, đá linh thạch). Có ngân sách 64 phần tử hiệu ứng, quá thì quay về vệt sáng cũ. (15/11)
- **Lý do:** nối hành động của người xem với hậu quả trên màn hình, để họ nhận ra "cú đó là của mình".

