# Nga Mi Tu Tiên: luật chơi chi tiết

> File chính về luật chơi: mọi luật, con số và ý đồ thiết kế đều ở đây. Số liệu lấy từ `Game/NgaMi_TuTien/src/config.js` (commit `c1bb7d2`). Đây là game **duy nhất đã live thật**: thường 10–20 người xem cùng lúc, người cao nhất đã lên tới **Chân Tiên** (bậc cuối, 3.000.000 tu vi).
> Bảng 42 bậc đầy đủ: [canh_gioi.csv](canh_gioi.csv) (mở bằng Excel / Google Sheets) hoặc [README của game](../../Game/NgaMi_TuTien/README.md). Lịch sử thay đổi: [NHAT_KY_THIET_KE.md](NHAT_KY_THIET_KE.md).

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
- **Không bao giờ tụt cấp vì tu luyện.** Chỉ bị đánh (rồng, tẩu hỏa, tỉ thí) mới có thể mất tu vi.
- **Game không tự quy đổi.** Quà nào được bao nhiêu tu vi do streamer đặt trong TikTool. Game chỉ đưa ra hành động `tu_luyen` và 10 pháp bảo.

### Chỗ ngồi và chức vị

| Thông số | Giá trị | Lý do |
| --- | --- | --- |
| Số chỗ | 53 (1 Chưởng môn, 2 Hộ pháp, 5 hàng × 10 đệ tử) | Ai đang chơi cũng hiện trên màn hình dọc 1080×1920 |
| Chức vị theo thứ hạng | #1 Chưởng môn, #2–3 Hộ pháp, #4–13 Trưởng lão, #14–33 Chân truyền, #34–53 Nội môn | Thứ hạng theo tu vi, vượt là lên ghế ngay |
| Im lặng rời chỗ | 2 phút, mờ dần trong 3 giây | Nhường chỗ người mới; **tu vi giữ nguyên**, thả tim lại là quay về |
| Đọc tên khi đổi ghế top | chỉ từ 1.000 tu vi | Đầu buổi live đỡ ồn |
| Hào quang | sáng khi được cộng tu vi, tắt sau 90 giây | Nhìn là biết ai đang hoạt động |

## 5. Cảnh giới

10 đại cảnh giới, **42 bậc**: Luyện Khí 9 tầng, 8 cảnh giới giữa mỗi cái 4 tiểu cảnh (Sơ kỳ → Đại viên mãn), Chân Tiên 1 bậc. Tu vi tích lũy trong **2 tuần**, hết kỳ về 0.

| Đại cảnh giới | Tu vi bắt đầu | Gấp cảnh giới trước | ≈ Xu quà (1 xu = 50 tu vi) | Lôi kiếp: số đạo sét | Lôi kiếp: kết giới cần |
| --- | ---: | ---: | ---: | ---: | ---: |
| Luyện Khí | 0 (tầng 2: 30) | — | 0 | — | — |
| Trúc Cơ (đổi trang phục lần đầu) | 1.000 | — | 20 | — | — |
| Kết Đan | 4.000 | x4,0 | 80 | — | — |
| Nguyên Anh (bắt đầu có lôi kiếp) | 13.000 | x3,3 | 260 | 6 | 650 |
| Hóa Thần | 36.000 | x2,8 | 720 | 7 | 1.800 |
| Luyện Hư | 90.000 | x2,5 | 1.800 | 7 | 4.500 |
| Hợp Thể | 200.000 | x2,2 | 4.000 | 8 | 10.000 |
| Đại Thừa | 460.000 | x2,3 | 9.200 | 8 | 23.000 |
| Độ Kiếp | 1.000.000 | x2,2 | 20.000 | 9 | 30.000 (trần) |
| Chân Tiên | 3.000.000 | x3,0 | 60.000 | 9 | 30.000 (trần) |

- **Luyện Khí dồn 9 tầng vào 750 tu vi.** Bước đầu chỉ +30, người thả vài chục tim là lên tầng 2, có câu chúc mừng ngay. Đây là "móc câu" đầu buổi live.
- **Từ Trúc Cơ, mỗi cảnh giới đắt gấp 2,2–4 lần cảnh giới trước.** Bước nhảy lớn nhất nằm ở hai đầu: Kết Đan (x4) để tách người chơi thử với người chơi thật, và Chân Tiên (x3) để giữ đỉnh hiếm.
- **Mỗi đại cảnh giới chia 4 tiểu cảnh.** Người bậc cao vẫn thấy tiến độ, không phải chờ một bước nhảy quá dài.
- **Kết giới lôi kiếp = 5% ngưỡng cảnh giới mới, tối đa 30.000.** Có trần để ở cảnh giới cao, cả phòng vẫn góp đủ được.
- Cột xu dùng tỉ lệ tham chiếu 1 xu = 50 tu vi. Streamer cài tỉ lệ khác trong TikTool thì bảng đổi theo.

## 6. Sự kiện

```
0'──── tu luyện ────7'─ tỉ thí 3' ─10'──── tu luyện ────17'─ tỉ thí ─20'──── 27'─ tỉ thí ─30' RỒNG → (rồng chết) → lặp lại
```

| Sự kiện | Khi nào | Người xem làm gì / thông số | Thưởng / phạt |
| --- | --- | --- | --- |
| **Tỉ thí 2 phe** | Phút 7, 17, 27; dài 3 phút | Bình luận "1" (Thanh Liên) hoặc "2" (Hồng Liên), rồi góp tu vi như thường. Mỗi lần góp là một đòn sang phe kia, người trúng mất 50% tu vi của đòn | Phe thắng +300 / người. Công đầu: thêm đúng số đã góp (x2) + 1 lượt quay. Hòa +100. **Phe thua: 0, không bị phạt** |
| **Quái rồng** | Phút 30 | Mọi tu vi kiếm được thành sát thương lên rồng (30.000 máu). Không giới hạn giờ: rồng chết nhanh hay chậm hoàn toàn do cả phòng | Rồng đánh 1 người −50 mỗi 5 giây; đòn thứ 5 phun lửa cả tông môn −50. Công đầu +2.000 + 1 lượt quay |
| **Tẩu hỏa nhập ma** | Một người nhận ≥ 5.000 tu vi trong 60 giây (≈ 100 xu) | Người đó lên chỗ quái; mỗi lần họ tặng thì đánh một người ngồi dưới. Cả phòng góp tu vi để giải cứu (máu giải cứu dùng chung ô máu rồng) | Cứu xong, mỗi người góp sức được thêm đúng số đã góp (x2) |
| **Thiên Kiếp** | Lên đại cảnh giới từ Nguyên Anh | 30 giây, 6–9 đạo sét. Đồng môn góp tu vi dựng kết giới (5% ngưỡng cảnh giới mới, tối đa 30.000); người độ kiếp tự góp 50% tu vi của mình vào kết giới | Thành công: +5% tu vi; người hộ pháp +50% số đã góp, người góp nhiều nhất thêm +1.000. Thất bại: kẹt ở Đại viên mãn, thử lại sau 3 phút hoặc khi tu vi tăng 10% |
| **Linh Khí Triều Dâng** | Ngẫu nhiên mỗi 15–25 phút | Tặng như thường, 60 giây | Tu vi từ tim / quà x2 cho mọi người |

- **Đòn rồng chỉ mang tính tượng trưng.** Phòng 15 người, mỗi người mất trung bình khoảng 150 tu vi mỗi phút, nhỏ hơn nhiều so với một bước tiểu cảnh từ Trúc Cơ trở lên. Rồng tạo cảm giác bị đe dọa mà không làm ai mất tiến độ thật.
- **Tẩu hỏa đặt ngưỡng ở 5.000 tu vi / phút** (khoảng 100 xu): chỉ cú nạp lớn mới kích hoạt, và khi đó cả phòng có việc để làm.
- **Không có thưởng nào cho phe thua tỉ thí, nhưng cũng không phạt.** Khác với Đại Chiến Xanh Đỏ, đây là game tích lũy dài hạn: người xem phải muốn quay lại buổi sau.

### Tỉ thí: người góp nhiều to dần

| Tu vi đã góp trong trận | 0 | 300 | 1.000 | 3.000 | 8.000 | 20.000 | 50.000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Cỡ nhân vật | x0,82 | x0,9 | x1 | x1,15 | x1,3 | x1,45 | x1,6 |

Trần x1,6 (trước là x2,6) để người góp lớn nổi bật mà không che kín người góp nhỏ bên cạnh.

## 7. Pháp bảo và linh thú

**10 pháp bảo** cộng tu vi như tu luyện thường. Khác nhau ở **độ hoành tráng của hiệu ứng**, không phải sức mạnh. Số tu vi mỗi món do streamer đặt trong TikTool.

| Bậc hiệu ứng | Thời gian hiệu ứng | Pháp bảo | Giọng đọc ưu tiên |
| --- | --- | --- | --- |
| 1 | 1,6 giây | Linh Thạch, Tụ Khí Đan, Chu Quả | Không |
| 2 | 2,2 giây | Bàn Đào, Thiên Niên Linh Chi | Không |
| 3 | 3 giây | Ngọc Dịch Quỳnh Tương, Bí Tịch Công Pháp, Phi Kiếm Trận, Linh Thú Đản | Có |
| 4 | 5 giây | Long Châu | Có |

**Linh thú** nở từ trứng (Linh Thú Đản):

| Linh thú | Tỉ lệ nở | Mỗi sao (tối đa 3 sao) |
| --- | ---: | --- |
| Ngọc Thố | 45% | +5% tu vi |
| Hỏa Kỳ Lân | 40% | +5% sát thương |
| Kim Phượng | 15% | +5% tu vi và +5% sát thương |

- Nở trùng loại thì lên sao (5% → 10% → 15%). Đủ 3 sao mà nở trùng tiếp thì được 1 lượt quay.
- **Mạnh nhất có thể: +30%** (Ngọc Thố 3 sao + Kim Phượng 3 sao). Chọn cộng đều thay vì nhân đôi (5 / 10 / 20%) để người mới không bị bỏ quá xa.
- Linh thú reset cùng tu vi mỗi 2 tuần. Kỳ 2 tuần có từ khi người xem nói muốn có thời gian nuôi pet.

## 8. Vòng quay

| Giải | +200 | +500 | +1.000 | +2.000 | +5.000 | +10.000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Tỉ lệ | 30% | 25% | 20% | 13% | 9% | 3% |

**Kỳ vọng mỗi lượt: 1.395 tu vi**, khoảng một bước tiểu cảnh Trúc Cơ. Đủ vui để mong, không đủ để đảo lộn bảng xếp hạng.

## 9. Âm thanh và giọng đọc

- Giọng AI chạy trên máy đọc thông báo: nhập môn, đột phá, lên ghế, kết quả tỉ thí, rồng.
- **Chống ồn khi live đông:** hàng chờ tối đa 8 câu, đầy thì bỏ câu ít quan trọng nhất. Một người lên nhiều bậc liền thì chỉ đọc bậc mới nhất. Pháp bảo cùng người, cùng món trong 4 giây thì gom thành một câu.
- **Chữ luôn hiện**, kể cả khi tắt giọng.
- Tên toàn emoji hoặc chữ Hán thì đọc là "một vị đạo hữu".

## 10. Ràng buộc

- **Khung dọc 1080×1920.** TikTok che khoảng 1/20 phía trên và 1/4 phía dưới, nên mọi thứ quan trọng nằm trong khoảng y 100–1440.
- **Bối cảnh kiếm phái tu tiên, tránh hình ảnh chùa / Phật giáo.** Không dùng nhân vật Kim Dung.
- **Giọng đọc hiện tại không được dùng thương mại**, phải thay trước khi phân phối.

## 11. Quyết định thiết kế

**Mục tiêu khi cân bằng:**
1. **Người mới có thành quả ngay trong phút đầu.** Vài chục tim là lên tầng, có câu chúc mừng.
2. **Bậc cao phải hiếm.** Ghế Chưởng môn và bộ trang phục Chân Tiên chỉ có giá trị khi ít người đạt được.
3. **Không phạt người chơi nhỏ.** Phe thua tỉ thí không mất gì, rời chỗ không mất tu vi, không bao giờ tụt cấp vì tu luyện.
4. **Biến tiền của một người thành việc của cả phòng.** Người nạp mạnh tạo ra sự kiện (tẩu hỏa, thiên kiếp) để người khác cùng tham gia và cùng được thưởng.

**Ý đồ chung của sự kiện:** mỗi sự kiện biến tiền của một người thành **việc của cả phòng**. Tẩu hỏa là ví dụ rõ nhất: một người nạp quá mạnh không chỉ leo bảng một mình, mà thành "boss" để cả phòng cùng giải cứu, và ai góp sức cũng được thưởng.
