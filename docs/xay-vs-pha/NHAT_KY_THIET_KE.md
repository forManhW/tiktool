# Dòng game Xây vs Phá: nhật ký thiết kế qua 4 bản thử

> Cả 4 bản chưa live thật. Ba bản web đầu nằm chung một commit gốc, nên **không có lịch sử từng bước**: các mục dưới đây so sánh code giữa các bản. Bảng dưới xếp theo độ phức tạp.

| Bản | Công nghệ | Hình thức |
| --- | --- | --- |
| **Tháp PK** | Web, HTML/CSS | Tháp 12 khối, phe Xây / phe Phá / khiên |
| **Blocks** | Web | Leo bậc, đếm ngược giữ đỉnh, móng có độ bền |
| **Tower Game** | Web, chỉnh từ mã nguồn mở `iamkun/tower_game` (MIT) | Thả khối bằng tay, thêm lớp tương tác live |
| **Bánh Cưới 100 Tầng** | Unity 3D | Bản chính: cốt truyện, 3D, hàng đợi, 3 hiệu ứng |

## 1. Phá khi tháp đã về 0 không còn là quà phí

- **Vấn đề (Tháp PK):** tháp đã về 0 mà người xem vẫn tặng quà phá thì game chỉ hiện "TRƯỢT MỤC TIÊU!". Quà mất trắng, người tặng không thấy tác dụng.
- **Thay đổi (Blocks trở đi):** thêm **móng / đế bánh có máu**. Phần phá dư đập thẳng vào đế, đế về 0 thì thua ván.
- **Lý do:** mọi món quà phải tạo ra hậu quả nhìn thấy được. Đồng thời phe Phá có "đòn kết liễu", nên tháp thấp cũng là lúc căng thẳng nhất.

## 2. Bỏ khiên, không có miễn nhiễm

- **Vấn đề (Tháp PK):** phe Xây có khiên chặn mọi đòn phá trong vài giây. Lúc có khiên, người tặng quà phá thấy quà mình bị vô hiệu.
- **Thay đổi (Bánh Cưới):** bỏ khiên. Ghi rõ trong luật: không có miễn nhiễm, phá liên tiếp thì nhận liên tiếp.
- **Lý do:** trong game tương tác live, **chặn quà của người xem là cảm giác tệ nhất**. Muốn phe Giúp chống lại thì cho họ đẩy tháp lên, không cho họ xóa hành động của phe kia.

## 3. Đích từ 12 khối lên 100 tầng, chỉnh được tự do

- **Vấn đề (Tháp PK):** đích cố định 12 khối. Một ván xong trong vài phút, mỗi món quà nhảy quá nhiều phần trăm tiến độ.
- **Thay đổi:** số tầng chỉnh được (Blocks, Tower Game mặc định 100). Bánh Cưới thêm mục tiêu Win cho cả buổi.
- **Lý do:** buổi live kéo dài 4–6 tiếng. Ván phải đủ dài để có lên xuống, và streamer cần chỉnh theo cỡ phòng.

## 4. Thắng thua thành số Win có thể âm

- **Vấn đề:** thua chỉ là chơi lại, không có gì để mất.
- **Thay đổi (Blocks trở đi):** thắng +1 Win, thua −1 Win, Win được phép âm. Hiển thị `WIN −12 / 10`.
- **Lý do:** con số âm tự nó là một câu chuyện ("streamer đang −12, phe Phá thắng đậm"). Nó cho phe Phá một mục tiêu dài hơn một ván.

## 5. Bỏ tính điểm theo tay nghề

- **Vấn đề (Tower Game gốc):** bản gốc chấm 25 điểm cho lần đặt thường, 50 cho đặt hoàn hảo, cộng dồn khi hoàn hảo liên tiếp. Game xoay quanh tay nghề người chơi.
- **Thay đổi:** mỗi lần đặt trúng, kể cả hoàn hảo, chỉ +1 tầng. Bánh Cưới đi xa hơn: vùng hoàn hảo 14%, bề rộng tối thiểu 50%, tốc độ chỉ tăng 20%, tháp nghiêng không bao giờ tự đổ.
- **Lý do:** trên live, **người xem phải là tâm điểm**. Nếu tay nghề streamer quyết định kết quả, quà của người xem trở thành phụ.

## 6. Thêm đếm ngược giữ đỉnh

- **Vấn đề (Tháp PK):** chạm đích là thắng ngay. Một món quà Giúp lớn kết thúc ván trong tích tắc, phe Phá không kịp phản ứng.
- **Thay đổi (Blocks, Tower Game):** đủ tầng thì đếm ngược 10 giây, giữ được tới hết mới tính thắng. Quà phá trong lúc đó hủy đếm ngược, xây đủ lại thì đếm lại.
- **Lý do:** tạo một cao trào cuối ván mà cả hai phe đều có việc để làm. Giữ nguyên ở Bánh Cưới.

## 7. Cắt từ 16 hiệu ứng xuống 3

- **Vấn đề:** kế hoạch Bánh Cưới ban đầu có 8 bậc Phá và 8 bậc Giúp, mỗi bậc một con vật hoặc đồ vật riêng.
- **Thay đổi:** còn 3: cộng tầng, trừ tầng, quạt trần. Độ lớn nằm ở `amount`, streamer tự đặt theo giá quà.
- **Lý do:** 16 hiệu ứng rời rạc làm rối màn hình, khó đọc trên điện thoại và nhiều việc làm hình. Ba hiệu ứng tác động thẳng vào tháp thì ai nhìn cũng hiểu ngay.

## 8. Hàng đợi không giới hạn, giữ qua ván

- **Vấn đề:** quà đến dồn dập. Nếu chạy hết cùng lúc thì không ai thấy quà của mình. Nếu gộp hoặc cắt thì có người mất lượt.
- **Thay đổi (Bánh Cưới):** hàng đợi không giới hạn, mỗi giây ra một hiệu ứng, giữ qua ván mới, HUD hiện số lệnh đang chờ.
- **Lý do:** con số "Hàng đợi: 145 🔥" tự nó tạo căng thẳng. Và không có quà nào bị bỏ.

