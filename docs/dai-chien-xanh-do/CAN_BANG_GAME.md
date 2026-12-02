# Đại Chiến Xanh Đỏ: bảng cân bằng game

> Số liệu lấy từ code (`GameSettings.cs`, `EffectManager.cs`, `Fighter.cs`, `CommandRouter.cs`). Tải bảng về mở bằng Excel / Google Sheets: [can_bang_game.csv](can_bang_game.csv).

## Mục tiêu khi cân bằng

1. **Hiệu ứng lớn đổi được thế trận, nhưng không thắng ván ngay.** Không hiệu ứng nào được phá quá 1/3 lâu đài (1000 máu) trong một lần.
2. **Hiệu ứng càng lớn, vai trò càng chuyển từ "đánh lâu đài" sang "dọn quân và vũ khí địch".** Muốn thắng vẫn cần quân của cả phe.
3. **Hiệu ứng nhỏ luôn có chỗ đứng.** Lính và Siêu Chiến Binh là thứ duy nhất đứng lại trên sân đủ lâu để phá lâu đài.
4. **Trận phải biến động.** Lính chết đủ nhanh để sân luôn thay đổi, đủ chậm để người gọi ra kịp thấy tên mình.

## Các mức hiệu ứng

| Mức | Hiệu ứng | Máu | Tồn tại | Sát thương lên lâu đài | Tối đa lên lâu đài / lần | % lâu đài | Sát thương lên xe / robot địch | Vai trò |
| --- | --- | ---: | --- | --- | ---: | ---: | --- | --- |
| 0 | Tim tiếp sức | — | 5 giây | — | — | — | — | +5% sát thương cả phe, tối đa +100% |
| 1 | Lính | 170 | tới khi chết | 5 / cú (0,8 giây) | không giới hạn | — | lính vây đánh | Số đông phá lâu đài |
| 3 | Siêu Chiến Binh | 170, chịu đòn tốt | tới khi chết | 15 / cú | không giới hạn | — | mạnh x5 | Mũi nhọn của phe |
| 4 | Robot khổng lồ | 1.200 | 20 giây | 25 / 1,6 giây | ~310 | 31% | 90 / 1,6 giây | Săn xe tăng, robot địch bằng laze |
| 5 | Sấm sét | — | tức thì | 30, chỉ khi địch hết lính | 30 | 3% | — | Dọn ~5 lính địch mỗi đợt |
| 6 | Xe tăng | 600 | 20 giây | 20 / phát (1,6 giây) | ~250 | 25% | 70 / phát | Khống chế giữa sân từ xa (tầm 14m) |
| 7 | Mưa thiên thạch | — | tức thì | 22 / viên trong 8m quanh lâu đài | ~200 | 20% | 250 / viên | Xóa xe tăng, robot địch |

**Đọc bảng:** không hiệu ứng nào vượt 1/3 lâu đài. Các mức cao (sấm sét, xe tăng, thiên thạch) gây ít sát thương lên lâu đài hơn robot, nhưng mạnh hơn hẳn khi dọn quân và vũ khí địch.

## Hiệu ứng lớn đấu nhau

| Bên đánh → Bên bị đánh | Sát thương | Thời gian hạ | Kết quả trong 20 giây tồn tại |
| --- | --- | --- | --- |
| Robot → Xe tăng (600 máu) | 90 / 1,6 giây | ~11 giây | Robot thắng |
| Xe tăng → Robot (1.200 máu) | 70 / 1,6 giây | ~27 giây | Xe tăng **không** hạ kịp |
| Thiên thạch → Xe tăng | 3 viên x 250 = 750 / đợt | 1 đợt | Xe tăng nổ |
| Thiên thạch → Robot | 3 viên x 250 = 750 / đợt | 2 đợt | Robot còn ~450 máu sau 1 đợt |

**Điểm cần xem lại:** robot (mức 4) đang thắng xe tăng (mức 6) khi đấu tay đôi. Bản cân bằng tiếp theo sẽ thử một trong hai hướng: tăng sát thương xe tăng lên xe/robot địch, hoặc giảm máu robot. Việc này sẽ chốt sau buổi live thử đầu tiên.

## Lính

| Chỉ số | Lính | Siêu Chiến Binh |
| --- | ---: | ---: |
| Máu | 170 | 170 (giảm 75% sát thương sét) |
| Sát thương / cú | 10 | 50 |
| Nhịp đấm | 0,8 giây | 0,8 giây |
| Đánh lâu đài / cú | 5 | 15 |
| Tốc độ | 3,5 m/s | 5,6 m/s |
| Tỉ lệ ra chiêu đặc biệt | 8% | 16% |

- Hai lính đấu tay đôi: khoảng **13,6 giây**. Trước là 24 giây khi máu 300, sân gần như đứng yên.
- 10 lính phá xong lâu đài trống: khoảng **16 giây**. Hết quân là thua rất nhanh, nên áp lực gọi người vào cứu là thật.

## Giới hạn sân và sự kiện

| Thông số | Giá trị | Lý do |
| --- | --- | --- |
| Tối đa lính trên sân | 200 | Giữ khung hình; đầy thì lệnh gọi lính đổi thành tim tiếp sức |
| Thảm họa | khi vượt 120 lính | Giết 40% mỗi phe, mỗi phe giữ ít nhất 3, không trừ lâu đài, hồi chiêu 20 giây |
| X2 Sức Mạnh | ngẫu nhiên mỗi 3–5 phút, 30 giây | Cả hai phe mạnh gấp đôi, tạo cao trào |
| Phe yếu | **không** có buff tự động | Áp đảo là phần thưởng; phe yếu phải tự gọi người vào cứu |

## Điểm đóng góp (chọn MVP)

Tính theo số xu thật nếu TikTool gửi kèm. Không có thì tính theo mức:

| Mức | 1 | 3 | 4 | 5 | 6 | 7 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Điểm | 1 | 20 | 100 | 300 | 1.000 | 5.000 |

## Gợi ý gắn quà

Game không gắn cứng giá. Streamer tự chọn quà nào gọi mức nào trong TikTool. Gợi ý mặc định: mức 1 = quà 1 xu, mức 3 = 20–99 xu, mức 4 = 100–299 xu, mức 5 = 300–999 xu, mức 6 = 1.000–2.999 xu, mức 7 = từ 3.000 xu.
