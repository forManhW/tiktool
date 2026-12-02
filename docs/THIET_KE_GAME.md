# Thiết kế game TikTool

> Trang mục lục cho phần thiết kế game của TikTool.

TikTool đưa quà, tim và bình luận từ TikTok LIVE vào game. Tất cả game ở đây giải cùng một bài toán thiết kế: **người chơi không cầm tay cầm**. Mỗi quyết định của họ là một món quà hay một lượt thả tim, nên câu hỏi trung tâm luôn là *món quà này mang lại cảm giác gì, cho ai, trong bao lâu*.

## Các game

| Game | Thể loại | Trạng thái | Tài liệu |
| --- | --- | --- | --- |
| **Nga Mi Tu Tiên** | Tu tiên, leo cảnh giới, sự kiện cộng đồng | **Đã live thật** (10–20 người xem cùng lúc, có người lên tới cảnh giới cuối) | [GDD](nga-mi-tu-tien/GDD.md) · [Nhật ký](nga-mi-tu-tien/NHAT_KY_THIET_KE.md) · [Bảng cân bằng game](nga-mi-tu-tien/CAN_BANG_GAME.md) |
| **Đại Chiến Xanh Đỏ** | Hai phe đánh nhau, phá lâu đài (Unity 3D) | Chạy thử, chưa live | [GDD](dai-chien-xanh-do/GDD.md) · [Nhật ký](dai-chien-xanh-do/NHAT_KY_THIET_KE.md) · [Bảng cân bằng game](dai-chien-xanh-do/CAN_BANG_GAME.md) |
| **Bánh Cưới 100 Tầng** và 3 bản thử Xây vs Phá | Kéo co xây / phá tháp (Unity 3D + web) | Bánh Cưới đang làm, chưa live | [GDD](xay-vs-pha/GDD.md) · [Nhật ký](xay-vs-pha/NHAT_KY_THIET_KE.md) · [Bảng cân bằng game](xay-vs-pha/CAN_BANG_GAME.md) |
| **Đấu Trường** | Đấu trường đẩy văng (Three.js) | Đang làm | [GDD](dau-truong/GDD.md) · [Bảng cân bằng game](dau-truong/CAN_BANG_GAME.md) |

`Game/Clock` là đồng hồ đếm giờ phủ lên live, không phải game, nên không có tài liệu thiết kế.

## Nguyên tắc chung

1. **Mọi thứ trên màn hình mang tên người gọi ra nó.** Không có nhân vật vô danh. Lý do người xem tặng quà là để thấy tên mình.
2. **Không quà nào bị mất.** Quà gửi lúc ăn mừng, lúc hàng đợi dồn, lúc tháp đã về 0 đều phải tạo ra hậu quả nhìn thấy được.
3. **Không chặn hành động của người xem.** Không có khiên miễn nhiễm. Muốn chống lại thì làm ngược lại, không xóa hành động của phe kia.
4. **Game chỉ đưa ra hành động, streamer tự định giá.** Quà nào ra hiệu ứng nào, bao nhiêu điểm, đều cài trong TikTool. Game không gắn cứng giá quà.
5. **Camera và giọng đọc là người dẫn chuyện.** Người xem không điều khiển gì, nên game phải tự quyết định chiếu cái gì, đọc câu nào, bỏ câu nào.
6. **Đọc được trên điện thoại.** Khung hình tính theo vùng TikTok che. Màu phe chỉ dùng cho quân, không dùng cho cảnh vật.
7. **Không hứa thưởng thật.** Không treo tiền hay vật phẩm ngoài đời cho người tặng quà, theo chính sách TikTok LIVE.

## Cùng một câu hỏi, khác câu trả lời

**Có nên giúp bên đang thua không?** Mỗi game trả lời khác nhau, có chủ đích:

- **Đại Chiến Xanh Đỏ: không.** Game sinh ra để hai phe đấu thật. Buff phe yếu là phạt phe đang thắng, người ủng hộ phe mạnh sẽ nản. Áp đảo là phần thưởng. Muốn lật kèo thì phe yếu phải tự gọi người vào cứu.
- **Nga Mi Tu Tiên: không phạt bên thua.** Đây là game tích lũy dài hạn, người xem quay lại nhiều buổi. Phe thua tỉ thí không mất gì, rời chỗ không mất tu vi. Tiền của người nạp mạnh được chuyển thành sự kiện cho cả phòng (tẩu hỏa nhập ma, thiên kiếp).
- **Xây vs Phá: không có bên yếu cố định.** Cùng một người có thể vừa giúp vừa phá. Số Win âm biến thua thành chuyện để kể.
