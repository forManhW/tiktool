# Xây vs Phá (Bánh Cưới 100 Tầng): bảng cân bằng game

> Số liệu lấy từ code Bánh Cưới (`GameSettings.cs`, `StackController.cs`, `SliceUtil.cs`, `SabotageEffects.cs`) và 3 bản thử web trước đó. Mọi thông số trong bảng đầu đều chỉnh được trong menu F10 của game.

## Mục tiêu khi cân bằng

1. **Người xem quyết định kết quả, không phải tay nghề streamer.** Streamer chỉ cần thả tầng nhàn tay để còn nói chuyện với người xem.
2. **Hai phe kéo co ngang nhau.** Một tầng Giúp và một tầng Phá triệt tiêu nhau.
3. **Không quà nào bị mất.** Tháp đã về 0 thì đòn Phá dư vẫn đập vào đế bánh.
4. **Cuối ván phải có cao trào.** Đủ tầng chưa thắng ngay, phải giữ được đỉnh qua 10 giây đếm ngược.

## Luật ván

| Thông số | Mặc định | Ý nghĩa |
| --- | ---: | --- |
| Số tầng để thắng | 100 | Đủ dài để có lên xuống trong một ván |
| Đếm ngược giữ đỉnh | 10 giây | Phe Phá còn một cơ hội cuối *(code Bánh Cưới đang khôi phục)* |
| Máu đế bánh | 100 | — |
| Sát thương lên đế mỗi tầng Phá dư | 10 | Tháp về 0 rồi thì 10 tầng Phá nữa là vỡ đế |
| Mạng mỗi ván | 3 | Mất khi streamer thả trượt hẳn ra ngoài |
| Mục tiêu Win buổi live | 10 (0 = vô hạn) | Win được phép âm |
| Khoảng cách giữa 2 hiệu ứng | 1 giây | Ai cũng thấy được quà của mình |

**Phe Phá cần bao nhiêu để thắng ván:** từ tháp đầy 100 tầng, cần **110 tầng Phá** (100 để về 0, thêm 10 để vỡ đế). Phe Giúp chỉ cần đẩy lại phần đã mất. Phe Phá luôn phải bỏ ra nhiều hơn một chút, để streamer có lợi thế nhẹ và ván không kết thúc quá sớm.

## Ba hiệu ứng

| Hiệu ứng | Phe | Số lượng mỗi lệnh | Tác dụng |
| --- | --- | ---: | --- |
| Xây thêm tầng | Giúp | 1–50 | +1 tầng hoàn hảo cho mỗi đơn vị |
| Đập vỡ tầng | Phá | 1–50 | −1 tầng cho mỗi đơn vị; dư thì đập vào đế (10 máu / tầng) |
| Quạt trần | Phá | 1–3 (mức gió) | −2 tầng cho mỗi mức gió (2 / 4 / 6 tầng), tháp rung 5 giây |

Streamer tự đặt số lượng theo giá quà. Ví dụ quà 1 xu = 1 tầng, quà lớn = 15–30 tầng.

## Làm dễ cho streamer

| Thông số | Giá trị | Mục đích |
| --- | ---: | --- |
| Vùng thả hoàn hảo | lệch trong 14% bề rộng | Gần như không thể thả trượt |
| Bề rộng tối thiểu | 50% bề rộng gốc | Tầng không bao giờ teo tới mức bất khả thi |
| Thả hoàn hảo 3 lần liền | tầng nở lại 15% | Có đường hồi phục |
| Tốc độ trượt | 2,6, ở đỉnh nhanh hơn tối đa 20% | Không khó dần |
| Tháp nghiêng | chỉ là hiệu ứng | Không bao giờ tự đổ |

## Thông số qua 4 phiên bản

| Thông số | Tháp PK | Blocks | Tower Game | Bánh Cưới |
| --- | --- | --- | --- | --- |
| Đích | 12 khối, cố định | chỉnh được (mặc định 100) | chỉnh được (mặc định 100) | chỉnh được (mặc định 100) |
| Phá khi tháp đã về 0 | **mất trắng** ("trượt mục tiêu") | trừ độ bền móng | trừ độ bền đáy | trừ máu đế bánh |
| Khiên chặn quà Phá | **có** | không | không | không |
| Đếm ngược giữ đỉnh | không, chạm đích là thắng | 10 giây | 10 giây | 10 giây (đang khôi phục) |
| Thắng / thua | một trận | Win được âm | Win được âm | Win được âm |
| Tay nghề streamer | không có | thả theo nhịp | đặt hoàn hảo cũng chỉ +1 | vùng hoàn hảo 14%, không bao giờ đổ |

Mỗi cột là một bước sửa: bỏ quà mất trắng, bỏ khiên chặn quà, thêm cao trào cuối ván, bớt phụ thuộc vào tay nghề streamer.
