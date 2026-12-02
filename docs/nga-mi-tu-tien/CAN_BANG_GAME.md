# Nga Mi Tu Tiên: bảng cân bằng game

> Số liệu lấy từ `Game/NgaMi_TuTien/src/config.js`. Game **đã live thật** (10–20 người xem cùng lúc, có người lên tới Chân Tiên). Bảng 42 bậc đầy đủ: [canh_gioi.csv](canh_gioi.csv) (mở bằng Excel / Google Sheets) hoặc [README của game](../../Game/NgaMi_TuTien/README.md).

## Mục tiêu khi cân bằng

1. **Người mới có thành quả ngay trong phút đầu.** Vài chục tim là lên tầng, có câu chúc mừng.
2. **Bậc cao phải hiếm.** Ghế Chưởng môn và bộ trang phục Chân Tiên chỉ có giá trị khi ít người đạt được.
3. **Không phạt người chơi nhỏ.** Phe thua tỉ thí không mất gì, rời chỗ không mất tu vi, không bao giờ tụt cấp vì tu luyện.
4. **Biến tiền của một người thành việc của cả phòng.** Người nạp mạnh tạo ra sự kiện (tẩu hỏa, thiên kiếp) để người khác cùng tham gia và cùng được thưởng.

## Cảnh giới

10 đại cảnh giới, **42 bậc**: Luyện Khí 9 tầng, 8 cảnh giới giữa mỗi cái 4 tiểu cảnh (Sơ kỳ → Đại viên mãn), Chân Tiên 1 bậc. Tu vi tích lũy trong **2 tuần**, hết kỳ về 0.

| Đại cảnh giới | Tu vi bắt đầu | Gấp cảnh giới trước | ≈ Xu quà (1 xu = 50 tu vi) | Lôi kiếp: số đạo sét | Lôi kiếp: kết giới cần |
| --- | ---: | ---: | ---: | ---: | ---: |
| Luyện Khí | 0 | — | 0 | — | — |
| Trúc Cơ | 1.000 | — | 20 | — | — |
| Kết Đan | 4.000 | x4,0 | 80 | — | — |
| Nguyên Anh | 13.000 | x3,3 | 260 | 6 | 650 |
| Hóa Thần | 36.000 | x2,8 | 720 | 7 | 1.800 |
| Luyện Hư | 90.000 | x2,5 | 1.800 | 7 | 4.500 |
| Hợp Thể | 200.000 | x2,2 | 4.000 | 8 | 10.000 |
| Đại Thừa | 460.000 | x2,3 | 9.200 | 8 | 23.000 |
| Độ Kiếp | 1.000.000 | x2,2 | 20.000 | 9 | 30.000 (trần) |
| Chân Tiên | 3.000.000 | x3,0 | 60.000 | 9 | 30.000 (trần) |

**Đọc bảng:**
- **Luyện Khí dồn 9 tầng vào 750 tu vi.** Bước đầu chỉ +30, người thả vài chục tim là lên tầng 2. Đây là "móc câu" đầu buổi live.
- **Từ Trúc Cơ, mỗi cảnh giới đắt gấp 2,2–4 lần cảnh giới trước.** Bước nhảy lớn nhất nằm ở hai đầu: Kết Đan (x4) để tách người chơi thử với người chơi thật, và Chân Tiên (x3) để giữ đỉnh hiếm.
- **Kết giới lôi kiếp = 5% ngưỡng cảnh giới mới, tối đa 30.000.** Có trần để ở cảnh giới cao, cả phòng vẫn góp đủ được.
- Cột xu dùng tỉ lệ tham chiếu 1 xu = 50 tu vi. Streamer cài tỉ lệ khác trong TikTool thì bảng đổi theo.

## Chỗ ngồi và chức vị

| Thông số | Giá trị | Lý do |
| --- | --- | --- |
| Số chỗ | 53 (1 Chưởng môn, 2 Hộ pháp, 50 đệ tử) | Ai đang chơi cũng hiện trên màn hình dọc 1080×1920 |
| Chức vị theo thứ hạng | #1 Chưởng môn, #2–3 Hộ pháp, #4–13 Trưởng lão, #14–33 Chân truyền, #34–53 Nội môn | Leo hạng là thấy đổi chỗ ngay |
| Im lặng rời chỗ | 2 phút, mờ dần trong 3 giây | Nhường chỗ người mới; tu vi giữ nguyên |
| Đọc tên khi đổi ghế top | chỉ từ 1.000 tu vi | Đầu buổi live đỡ ồn |
| Hào quang | sáng khi được cộng tu vi, tắt sau 90 giây | Nhìn là biết ai đang hoạt động |

## Chu kỳ sự kiện

```
0'──── tu luyện ────7'─ tỉ thí 3' ─10'──── tu luyện ────17'─ tỉ thí ─20'──── 27'─ tỉ thí ─30' RỒNG → (rồng chết) → lặp lại
```

| Sự kiện | Khi nào | Thông số | Thưởng / phạt |
| --- | --- | --- | --- |
| **Tỉ thí 2 phe** | Phút 7, 17, 27; dài 3 phút | Mỗi lần góp tu vi = 1 đòn; người trúng mất 50% tu vi của đòn | Phe thắng +300 / người. Công đầu: thêm đúng số đã góp (x2) + 1 lượt quay. Hòa +100. **Phe thua: 0** |
| **Quái rồng** | Phút 30 | 30.000 máu, không giới hạn giờ | Rồng đánh 1 người −50 mỗi 5 giây; đòn thứ 5 phun lửa cả tông môn −50. Công đầu +2.000 + 1 lượt quay |
| **Tẩu hỏa nhập ma** | Một người nhận ≥ 5.000 tu vi trong 60 giây (≈ 100 xu) | Máu giải cứu dùng chung ô máu rồng | Cứu xong, mỗi người góp sức được thêm đúng số đã góp (x2) |
| **Thiên Kiếp** | Lên đại cảnh giới từ Nguyên Anh | 30 giây; 6–9 đạo sét; người độ kiếp tự góp 50% tu vi vào kết giới | Thành công: +5% tu vi; người hộ pháp +50% số đã góp, người góp nhiều nhất thêm +1.000. Thất bại: kẹt Đại viên mãn, thử lại sau 3 phút hoặc khi tu vi tăng 10% |
| **Linh Khí Triều Dâng** | Ngẫu nhiên mỗi 15–25 phút | 60 giây | Tu vi từ tim / quà x2 cho mọi người |

**Đọc bảng:**
- **Đòn rồng chỉ mang tính tượng trưng.** Phòng 15 người, mỗi người mất trung bình khoảng 150 tu vi mỗi phút, nhỏ hơn nhiều so với một bước tiểu cảnh từ Trúc Cơ trở lên. Rồng tạo cảm giác bị đe dọa mà không làm ai mất tiến độ thật.
- **Tẩu hỏa đặt ngưỡng ở 5.000 tu vi / phút** (khoảng 100 xu): chỉ cú nạp lớn mới kích hoạt, và khi đó cả phòng có việc để làm.
- **Không có thưởng nào cho phe thua tỉ thí, nhưng cũng không phạt.** Khác với Đại Chiến Xanh Đỏ, đây là game tích lũy dài hạn: người xem phải muốn quay lại buổi sau.

## Tỉ thí: người góp nhiều to dần

| Tu vi đã góp trong trận | 0 | 300 | 1.000 | 3.000 | 8.000 | 20.000 | 50.000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Cỡ nhân vật | x0,82 | x0,9 | x1 | x1,15 | x1,3 | x1,45 | x1,6 |

Trần x1,6 (trước là x2,6) để người góp lớn nổi bật mà không che kín người góp nhỏ bên cạnh.

## Pháp bảo

10 pháp bảo cộng tu vi như tu luyện thường. Khác nhau ở **độ hoành tráng của hiệu ứng**, không phải sức mạnh. Số tu vi mỗi món do streamer đặt trong TikTool.

| Bậc hiệu ứng | Thời gian hiệu ứng | Pháp bảo | Giọng đọc ưu tiên |
| --- | --- | --- | --- |
| 1 | 1,6 giây | Linh Thạch, Tụ Khí Đan, Chu Quả | Không |
| 2 | 2,2 giây | Bàn Đào, Thiên Niên Linh Chi | Không |
| 3 | 3 giây | Ngọc Dịch Quỳnh Tương, Bí Tịch Công Pháp, Phi Kiếm Trận, Linh Thú Đản | Có |
| 4 | 5 giây | Long Châu | Có |

## Linh thú

| Linh thú | Tỉ lệ nở | Mỗi sao (tối đa 3 sao) |
| --- | ---: | --- |
| Ngọc Thố | 45% | +5% tu vi |
| Hỏa Kỳ Lân | 40% | +5% sát thương |
| Kim Phượng | 15% | +5% tu vi và +5% sát thương |

- Nở trùng loại thì lên sao (5% → 10% → 15%). Đủ 3 sao mà nở trùng tiếp thì được 1 lượt quay.
- **Mạnh nhất có thể: +30%** (Ngọc Thố 3 sao + Kim Phượng 3 sao). Chọn cộng đều thay vì nhân đôi (5 / 10 / 20%) để người mới không bị bỏ quá xa.
- Linh thú reset cùng tu vi mỗi 2 tuần. Kỳ 2 tuần có từ khi người xem nói muốn có thời gian nuôi pet.

## Vòng quay

| Giải | +200 | +500 | +1.000 | +2.000 | +5.000 | +10.000 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Tỉ lệ | 30% | 25% | 20% | 13% | 9% | 3% |

**Kỳ vọng mỗi lượt: 1.395 tu vi**, khoảng một bước tiểu cảnh Trúc Cơ. Đủ vui để mong, không đủ để đảo lộn bảng xếp hạng.
