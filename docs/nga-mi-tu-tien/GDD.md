# Nga Mi Tu Tiên: tài liệu thiết kế rút gọn

> Số liệu lấy từ `src/config.js` (commit `c1bb7d2`). Đây là game **duy nhất đã live thật**: thường 10–20 người xem cùng lúc, người cao nhất đã lên tới **Chân Tiên** (bậc cuối, 3.000.000 tu vi).

## 1. Một câu

Màn hình livestream là một **tông môn tu tiên**. Người xem thả tim, tặng quà để nhập môn, tích **tu vi**, lên cảnh giới và đổi trang phục. Người tu vi cao nhất ngồi ghế **Chưởng môn** giữa màn hình.

## 2. Người chơi là ai

| Nhóm | Họ muốn gì | Game đáp lại bằng |
| --- | --- | --- |
| **Người thả tim** (không tiêu tiền) | Có mặt, thấy mình tiến bộ | Thả tim là có chỗ ngồi ngay. 30 tu vi là lên Luyện Khí tầng 2, có câu chúc mừng |
| **Người tặng quà đều đặn** | Leo cảnh giới, đổi trang phục | 10 đại cảnh giới (42 bậc), 10 bộ trang phục, thanh tiến độ trên đầu |
| **Người tặng lớn** | Địa vị | Ghế Chưởng môn, Hộ pháp, giọng đọc tên khi đột phá đại cảnh giới |
| **Cả phòng** | Có việc chung để làm | Tỉ thí 2 phe, đánh rồng, giải cứu người tẩu hỏa, hộ pháp lôi kiếp |
| **Streamer** | Không phải điều khiển gì | Chu kỳ sự kiện tự chạy, giọng đọc tự dẫn |

## 3. Vòng lặp

- **Vòng ngắn (vài giây):** thả tim / tặng quà → +tu vi → hào quang sáng, thanh tiến độ nhích.
- **Vòng giữa (10 phút):** 7 phút tu luyện → 3 phút tỉ thí 2 phe → kết quả. Lặp 3 lần.
- **Vòng 30 phút:** quái rồng xuất hiện, cả phòng đánh tới khi rồng chết, rồi chu kỳ tính lại.
- **Vòng dài (2 tuần):** tu vi tích lũy qua mọi buổi live, có bảng top để treo thưởng. Hết kỳ thì về 0.

## 4. Luật cốt lõi

- **Thả tim hoặc tặng quà là tham gia.** Bình luận không làm người mới tham gia, chỉ hiện bóng thoại trên đầu người đang ngồi.
- **53 chỗ:** 1 Chưởng môn, 2 Hộ pháp, 5 hàng × 10. Thứ hạng theo tu vi, vượt là lên ghế ngay.
- **Im lặng 2 phút** thì mờ dần rồi rời chỗ, nhường người khác. **Tu vi giữ nguyên**, thả tim lại là quay về.
- **Không bao giờ tụt cấp vì tu luyện.** Chỉ bị đánh (rồng, tẩu hỏa, tỉ thí) mới có thể mất tu vi.
- **Game không tự quy đổi.** Quà nào được bao nhiêu tu vi do streamer đặt trong TikTool. Game chỉ đưa ra hành động `tu_luyen` và 10 pháp bảo.

## 5. Bảng cảnh giới

10 đại cảnh giới, 42 bậc. Bảng đầy đủ ở `Game/NgaMi_TuTien/README.md`. Phân tích cân bằng: [CAN_BANG_GAME.md](CAN_BANG_GAME.md).

| Mốc | Tu vi | ≈ Xu quà (1 xu = 50 tu vi) |
| --- | ---: | ---: |
| Luyện Khí tầng 2 | 30 | 1 |
| Trúc Cơ (đổi trang phục lần đầu) | 1.000 | 20 |
| Kết Đan | 4.000 | 80 |
| Nguyên Anh (bắt đầu có lôi kiếp) | 13.000 | 260 |
| Hóa Thần | 36.000 | 720 |
| Độ Kiếp | 1.000.000 | 20.000 |
| Chân Tiên | 3.000.000 | 60.000 |

**Cách thiết kế:**

- **Luyện Khí dồn 9 tầng vào 750 tu vi.** Người mới thả vài chục tim là lên tầng, có câu chúc mừng ngay. Đây là "móc câu" đầu buổi live.
- **Từ Trúc Cơ, mỗi đại cảnh giới đắt gấp 2,2–4 lần cảnh giới trước.** Bậc càng cao càng hiếm, để ghế Chưởng môn và bộ Chân Tiên có giá trị.
- **Mỗi đại cảnh giới chia 4 tiểu cảnh.** Người bậc cao vẫn thấy tiến độ, không phải chờ một bước nhảy quá dài.

## 6. Sự kiện

| Sự kiện | Khi nào | Người xem làm gì | Thưởng / phạt |
| --- | --- | --- | --- |
| **Tỉ thí** | Phút 7, 17, 27, dài 3 phút | Bình luận "1" (Thanh Liên) hoặc "2" (Hồng Liên), rồi góp tu vi như thường. Mỗi lần góp là một đòn sang phe kia, người trúng mất 50% tu vi của đòn | Phe thắng +300/người. Công đầu x2 tu vi đã góp + 1 lượt quay. Hòa +100. **Phe thua không bị phạt** |
| **Quái rồng** | Phút 30 | Mọi tu vi kiếm được thành sát thương lên rồng (30.000 máu). Không giới hạn giờ: rồng chết nhanh hay chậm hoàn toàn do cả phòng | Rồng đánh 1 người -50 mỗi 5 giây, đòn thứ 5 phun lửa cả tông môn -50. Công đầu +2.000 + 1 lượt quay |
| **Tẩu hỏa nhập ma** | Một người nhận ≥ 5.000 tu vi trong 60 giây | Người đó lên chỗ quái; mỗi lần họ tặng thì đánh một người ngồi dưới. Cả phòng góp tu vi để giải cứu | Cứu xong, mỗi người góp sức được thêm đúng số đã góp |
| **Thiên Kiếp** | Lên đại cảnh giới từ Nguyên Anh | 30 giây, đồng môn góp tu vi dựng kết giới (5% ngưỡng cảnh giới mới, tối đa 30.000) | Thành công: +5% tu vi, người hộ pháp +50% số đã góp. Thất bại: kẹt ở Đại viên mãn, thử lại sau 3 phút |
| **Linh Khí Triều Dâng** | Ngẫu nhiên mỗi 15–25 phút | Tặng như thường | 60 giây nhân đôi tu vi cho mọi người |

**Ý đồ chung:** mỗi sự kiện biến tiền của một người thành **việc của cả phòng**. Tẩu hỏa là ví dụ rõ nhất: một người nạp quá mạnh không chỉ leo bảng một mình, mà thành "boss" để cả phòng cùng giải cứu, và ai góp sức cũng được thưởng.

## 7. Pháp bảo và linh thú

**10 pháp bảo** (Linh Thạch → Long Châu) đều cộng tu vi như tu luyện, chỉ khác **độ hoành tráng của hiệu ứng**: bậc 1 kéo dài 1,6 giây, bậc 4 kéo dài 5 giây. Món đắt có giọng đọc. Số tu vi mỗi món do streamer đặt.

**Linh thú** nở từ trứng (Linh Thú Đản):

| Linh thú | Tỉ lệ nở | Tác dụng mỗi sao (tối đa 3 sao) |
| --- | ---: | --- |
| Ngọc Thố | 45% | +5% tu vi |
| Hỏa Kỳ Lân | 40% | +5% sát thương |
| Kim Phượng | 15% | +5% tu vi và +5% sát thương |

Nở trùng thì lên sao. Đủ 3 sao mà nở trùng tiếp thì được 1 lượt quay. Mạnh nhất là +30%. Chọn cách **cộng đều 5/10/15%** thay vì nhân đôi (5/10/20%) để người mới không bị bỏ quá xa.

## 8. Vòng quay

| Giải | +200 | +500 | +1.000 | +2.000 | +5.000 | +10.000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Tỉ lệ | 30% | 25% | 20% | 13% | 9% | 3% |

Kỳ vọng mỗi lượt khoảng **1.395 tu vi**, xấp xỉ một bậc Trúc Cơ: đủ vui để mong, không đủ để phá bảng xếp hạng.

## 9. Âm thanh và giọng đọc

- Giọng AI chạy trên máy đọc thông báo: nhập môn, đột phá, lên ghế, kết quả tỉ thí, rồng.
- **Chống ồn khi live đông:** hàng chờ tối đa 8 câu, đầy thì bỏ câu ít quan trọng nhất. Một người lên nhiều bậc liền thì chỉ đọc bậc mới nhất. Pháp bảo cùng người, cùng món trong 4 giây thì gom thành một câu.
- **Chữ luôn hiện**, kể cả khi tắt giọng.
- Tên toàn emoji hoặc chữ Hán thì đọc là "một vị đạo hữu".

## 10. Ràng buộc

- **Khung dọc 1080×1920.** TikTok che khoảng 1/20 phía trên và 1/4 phía dưới, nên mọi thứ quan trọng nằm trong khoảng y 100–1440.
- **Bối cảnh kiếm phái tu tiên, tránh hình ảnh chùa / Phật giáo.** Không dùng nhân vật Kim Dung.
- **Giọng đọc hiện tại không được dùng thương mại**, phải thay trước khi phân phối.
