# Đấu Trường: tài liệu thiết kế rút gọn

> Số liệu lấy từ `Game/DauTruong/game.js`. Đang phát triển, chưa live thật. Game mới có 2 commit nên **chưa có nhật ký chỉnh sửa**: phần cuối chỉ ghi các quyết định thiết kế đọc được từ code.

## 1. Một câu

Một **đảo bay**. Người xem vào đảo, nhân vật tự đấm nhau liên tục. **Hết máu hoặc bị đánh văng khỏi đảo** là bị loại. Người cuối cùng còn trên đảo được +1 **Sống**.

## 2. Vòng lặp

```
Vào đảo (tim / quà) ──► Tự đánh người gần nhất ──► Hết máu hoặc văng khỏi đảo: bị loại
        ▲                                                   │
        └──────── Tặng quà bất kỳ để vào lại ◄──────────────┘
                     Còn 1 người: +1 Sống, nhảy ăn mừng tới khi có người mới
```

**Không chia ván, không có nút bấm hay chỉ dẫn trên màn hình.** Mọi thứ chạy theo lệnh từ TikTool.

## 3. Luật cốt lõi

| Thông số | Giá trị |
| --- | --- |
| Tối đa võ sĩ | 40 |
| Máu gốc | 100 |
| Tầm đánh | 1,35m |
| Tỉ lệ chí mạng | 12% |
| Lực văng gốc | 3,5 (đã giảm một nửa so với bản đầu) |

- **Hai cách bị loại:** hết máu, hoặc bị đánh văng ra khỏi đảo.
- **Độ văng không phụ thuộc lượng máu.**

> ⚠ Code hiện tại (`game.js` dòng 828–829) đang cho máu càng thấp văng càng xa, gấp tới khoảng 3 lần lúc đầy máu. Đây là chỗ code chưa khớp thiết kế, đang sửa.

- **Võ sĩ tự tránh mép đảo**, chỉ rơi khi bị đánh văng. Nhà, cây, lều là vật cản.
- **Tặng quà khi chưa có trên đảo** thì được thả vào rồi nhận hiệu ứng luôn.

## 4. Hiệu ứng

| Nhóm | Hiệu ứng |
| --- | --- |
| Hồi phục | Hồi máu (hợp để gắn với thả tim, không hiện banner), hồi đầy máu |
| Biến hình có thời hạn | Rút kiếm (sát thương x2, chém nhiều người), hóa khổng lồ (to x2,1, máu x2, gần như không văng), bất tử, siêu nhân (bị văng thì tự bay về), robot bắn laze xuyên hàng, lốc xoáy, nắm đấm lửa |
| Tác động cả đảo | Gọi sét, ném bom vào chỗ đông nhất, dậm đất đẩy văng xung quanh, đóng băng cả đảo trừ người tặng |
| Khác | Thả thêm bot |

Thời gian hiệu ứng cộng dồn. Cỡ nhân vật: người thường < siêu nhân < robot.

## 5. Quyết định thiết kế đọc từ code

- **Hai cách bị loại.** Ngoài hết máu như game đánh nhau thường, người chơi còn có thể bị đánh văng khỏi đảo. Mỗi cú văng xa là một khoảnh khắc đáng xem.
- **Lực văng đã giảm một nửa.** Bản đầu đang đánh nhau mà bay ra khỏi sân ngay thì chán: chưa kịp có giao tranh đã hết. Văng phải là kết cục của một trận đánh, không phải cú đầu tiên.
- **Võ sĩ tự tránh mép đảo.** Không ai bị loại vì AI đi lạc, chỉ vì bị đánh.
- **Vào lại không giới hạn.** Không có cảm giác bị loại vĩnh viễn, chỉ cần thêm một món quà.
- **Đóng băng trừ người tặng.** Hiệu ứng diện rộng luôn có lợi rõ ràng cho chính người tặng.

