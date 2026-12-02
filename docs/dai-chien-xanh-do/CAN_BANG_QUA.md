# Đại Chiến Xanh Đỏ: bảng cân bằng 7 mức quà

> Số liệu lấy từ code (`GameSettings.cs`, `EffectManager.cs`, `Fighter.cs`, `CommandRouter.cs`). Mức xu là gợi ý; streamer tự gắn quà nào vào mức nào trong TikTool. Tải bảng về mở bằng Excel / Google Sheets: [can_bang_qua.csv](can_bang_qua.csv).

## Mục tiêu khi cân bằng

1. **Quà lớn đổi được thế trận, nhưng không thắng ván ngay.** Không món nào được phá quá 1/3 lâu đài (1000 máu) trong một lần.
2. **Quà càng đắt, vai trò càng chuyển từ "đánh lâu đài" sang "dọn quân và vũ khí địch".** Muốn thắng vẫn cần quân của cả phe.
3. **Quà nhỏ luôn có chỗ đứng.** Lính và Siêu Chiến Binh là thứ duy nhất đứng lại trên sân đủ lâu để phá lâu đài.

## Bảng chính

| Mức | Hiệu ứng | Gợi ý giá | Máu | Tồn tại | Sát thương lên lâu đài | Tối đa lên lâu đài / lần | Vai trò chính |
| --- | --- | --- | ---: | --- | --- | ---: | --- |
| 0 | Tim tiếp sức | mỗi 50 tim | — | 5 giây | — | — | +5% sát thương cả phe, tối đa +100% |
| 1 | Lính | 1 xu | 170 | tới khi chết | 5 / cú (0,8 giây) | không giới hạn | Có mặt trên sân; số đông phá lâu đài |
| 3 | Siêu Chiến Binh | 20–99 xu | 170, chịu đòn tốt | tới khi chết | 15 / cú | không giới hạn | Mạnh x5, nổi bật, mang tên người tặng |
| 4 | Robot khổng lồ | 100–299 xu | 1.200 | 20 giây | 25 / 1,6 giây | ~310 | Săn xe tăng, robot địch bằng laze |
| 5 | Sấm sét | 300–999 xu | — | tức thì | 30, chỉ khi địch hết lính | 30 | Dọn lính địch (~5 lính / đợt) |
| 6 | Xe tăng | 1.000–2.999 xu | 600 | 20 giây | 20 / phát (1,6 giây) | ~250 | Khống chế giữa sân từ xa (tầm 14m) |
| 7 | Mưa thiên thạch | 3.000+ xu | — | tức thì | 22 / viên trong 8m quanh lâu đài | ~200 | Xóa xe tăng, robot địch (250 / viên) |

## Hiệu quả theo giá (tính ở mức giá thấp nhất)

| Hiệu ứng | Giá thấp nhất | Tối đa lên lâu đài | Máu lâu đài / xu | % lâu đài |
| --- | ---: | ---: | ---: | ---: |
| Robot | 100 xu | ~310 | ~3,1 | 31% |
| Sấm sét | 300 xu | 30 | 0,1 | 3% |
| Xe tăng | 1.000 xu | ~250 | 0,25 | 25% |
| Thiên thạch | 3.000 xu | ~200 | ~0,07 | 20% |

**Đọc bảng:** sát thương lên lâu đài trên mỗi xu **giảm mạnh** khi quà đắt lên. Đây là chủ ý: quà đắt mua **khoảnh khắc** và **lợi thế trên sân**, không mua chiến thắng. Không món nào vượt 1/3 lâu đài.

## Quà lớn đấu nhau

| Bên đánh → Bên bị đánh | Sát thương | Thời gian hạ | Kết quả trong 20 giây tồn tại |
| --- | --- | --- | --- |
| Robot → Xe tăng (600 máu) | 90 / 1,6 giây | ~11 giây | Robot thắng |
| Xe tăng → Robot (1.200 máu) | 70 / 1,6 giây | ~27 giây | Xe tăng **không** hạ kịp |
| Thiên thạch → Xe tăng | 3 viên x 250 = 750 / đợt | 1 đợt | Xe tăng nổ |
| Thiên thạch → Robot | 3 viên x 250 = 750 / đợt | 2 đợt | Robot còn ~450 máu sau 1 đợt |

**Điểm cần xem lại:** robot (100 xu) đang thắng xe tăng (1.000 xu) khi đấu tay đôi. Bản cân bằng tiếp theo sẽ thử một trong hai hướng: tăng sát thương xe tăng lên xe/robot địch, hoặc giảm máu robot. Việc này sẽ chốt sau buổi live thử đầu tiên.

## Lính

| Chỉ số | Lính | Siêu Chiến Binh |
| --- | ---: | ---: |
| Máu | 170 | 170 (giảm 75% sát thương sét) |
| Sát thương / cú | 10 | 50 |
| Nhịp đấm | 0,8 giây | 0,8 giây |
| Đánh lâu đài / cú | 5 | 15 |
| Tốc độ | 3,5 m/s | 5,6 m/s |

- Hai lính đấu tay đôi: khoảng **13,6 giây** (trước là 24 giây khi máu 300).
- 10 lính phá xong lâu đài trống: khoảng **16 giây**.

## Điểm đóng góp (chọn MVP)

Số xu thật nếu TikTool gửi kèm. Không có thì tính theo mức:

| Mức | 1 | 3 | 4 | 5 | 6 | 7 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Điểm | 1 | 20 | 100 | 300 | 1.000 | 5.000 |
