# Đấu Trường: bảng cân bằng game

> Số liệu lấy từ `Game/DauTruong/game.js` (bảng `CFG`, các hàm `dmgMul`, `kbMul`, `kbTaken`, `dmgTaken`, `EFFECTS`). Game đang làm, chưa live thật.

## Mục tiêu khi cân bằng

1. **Bị loại phải là kết cục của một pha giao tranh**, không phải cú đánh đầu tiên.
2. **Quà làm nhân vật mạnh lên rõ rệt nhưng có thời hạn.** Hết thời gian thì về như mọi người.
3. **Người tặng luôn có lợi.** Hiệu ứng diện rộng không bao giờ đánh trúng chính người tặng.

## Võ sĩ thường

| Thông số | Giá trị |
| --- | ---: |
| Máu | 100 |
| Sát thương / cú | 7–12 |
| Hồi chiêu giữa 2 cú | 0,55–0,95 giây |
| Tầm đánh | 1,35m |
| Tốc độ chạy | 3,2 |
| Chí mạng | 12% (sát thương x1,8, văng x1,5) |
| Lực văng gốc | 3,5 (đã giảm một nửa so với bản đầu) |
| Tối đa võ sĩ trên đảo | 40 |

- **Hai võ sĩ thường đấu tay đôi: khoảng 8 giây** mới hết máu (trung bình 9,5 sát thương mỗi 0,75 giây).
- **Hai cách bị loại:** hết máu, hoặc bị đánh văng khỏi đảo. Độ văng không phụ thuộc lượng máu. *(Code hiện tại vẫn cho máu thấp văng xa hơn, đang sửa.)*

## Biến hình (có thời hạn)

| Hiệu ứng | Thời gian mặc định | Sát thương gây ra | Lực văng gây ra | Văng khi bị đánh | Sát thương nhận vào | Khác |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Rút kiếm | 20 giây | x2 | x1,6 | x0,6 | x1 | Chém trúng nhiều người |
| Hóa khổng lồ | 20 giây | x1,8 | x1,7 | x0,21 | x1 | Máu x2, to x2,1 |
| Siêu nhân | 20 giây | x1,6 | x2 | x0,3 | x0,75 | Bay; bị văng thì tự bay về |
| Robot laze | 20 giây | x1,5 | x1,4 | x0,09 | x0,5 | Bắn laze xuyên hàng mỗi 1,1 giây |
| Nắm đấm lửa | 15 giây | x1,3 | x1 | x0,6 | x1 | Đốt đối thủ −2 máu mỗi 0,5 giây trong 3 giây |
| Lốc xoáy | 6 giây | — | — | x0,6 | x1 | Xoay tròn quét người xung quanh |
| Bất tử | 10 giây | x1 | x1 | không văng | không mất máu | — |

"Văng khi bị đánh" = mọi nhân vật đang có hiệu ứng đều chỉ văng 0,6 lần, nhân thêm với hệ số riêng của từng biến hình.

## Hiệu ứng diện rộng

| Hiệu ứng | Phạm vi | Sát thương | Lực văng |
| --- | --- | ---: | ---: |
| Gọi sét | 3 người ngẫu nhiên (1–10) | 22 / người | 4 |
| Ném bom | bán kính 4,5m quanh chỗ đông nhất | tối đa 28, giảm theo khoảng cách | tối đa 8 |
| Dậm đất | bán kính 7m quanh người tặng | 10 | 2–8, gần thì văng xa |
| Đóng băng | cả đảo trừ người tặng | — | — (4 giây, đánh trúng thì vỡ băng) |
| Hồi máu / hồi đầy | người tặng | +30 mặc định (tối đa 1.000) / đầy | — |

## Điểm cần xem lại

- **Biến hình cộng dồn nhân với nhau.** Một người có đủ kiếm, khổng lồ, siêu nhân, robot và lửa cùng lúc gây sát thương **x11** (2 × 1,8 × 1,6 × 1,5 × 1,3) và gần như không văng được. Cần cân nhắc đặt trần cho tổng hệ số, hoặc không cho cộng dồn một số cặp.
- **Robot gần như không thể bị đánh văng** (x0,09) và chỉ nhận nửa sát thương. Trong 20 giây, robot gần như chắc chắn sống sót. Sẽ kiểm tra lại khi live thử.
