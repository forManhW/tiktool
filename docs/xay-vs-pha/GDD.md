# Dòng game Xây vs Phá (Bánh Cưới 100 Tầng): luật chơi chi tiết

> Bản chính là **Bánh Cưới 100 Tầng** (Unity 3D). Ba bản thử trước cùng ý tưởng: **Tháp PK**, **Blocks**, **Tower Game** (web). Số liệu lấy từ code Bánh Cưới (`GameSettings.cs`, `StackController.cs`, `SliceUtil.cs`, `SabotageEffects.cs`) và 3 bản thử web trước đó. Chưa live thật.
> File chính về luật chơi: mọi luật, con số và ý đồ thiết kế đều ở đây. Lịch sử thay đổi: [NHAT_KY_THIET_KE.md](NHAT_KY_THIET_KE.md).

## 1. Một câu

Streamer xếp tháp bánh cưới. Người xem **chia hai phe tự nhiên**: phe Giúp đẩy tháp cao lên, phe Phá đập tháp xuống. Đủ số tầng thì streamer +1 Win, đế bánh vỡ thì −1 Win. Win được phép âm.

## 2. Khác biệt cốt lõi so với game kéo co thường

- **Streamer có tay nghề, nhưng tay nghề chỉ là nền.** Streamer tự bấm thả từng tầng, nhưng game được làm dễ có chủ đích để người xem mới là bên quyết định.
- **Không cần chọn phe.** Người xem kích hoạt hiệu ứng bên nào thì tên vào bảng Top Giúp hoặc Top Phá bên đó. Cùng một người có thể vừa giúp vừa phá.
- **Phe Phá là "phản diện được yêu thích".** Câu chuyện Bà Tám Bánh Mì thuê ruồi, chuột, quạt trần tới phá cho người xem cái cớ vui để chống lại streamer mà không thấy mình xấu tính.

## 3. Vòng lặp

```
Streamer thả tầng ──► Tháp cao dần ──► Phe Giúp đẩy lên / Phe Phá đập xuống
        ▲                                            │
        │                                            ▼
  Bấm "Tiếp tục" ◄── Thắng +1 Win / Thua −1 Win ◄── Đủ tầng hoặc đế vỡ / hết 3 mạng
```

- **Vòng ngắn (1 giây):** một hiệu ứng ra khỏi hàng đợi, tháp nhảy lên hoặc tụt xuống.
- **Vòng ván:** tới đích 100 tầng hoặc thua.
- **Vòng buổi live (4–6 tiếng):** số Win so với mục tiêu, ví dụ `WIN −3 / 10`.

## 4. Luật cốt lõi

| Luật | Giá trị mặc định | Chỉnh được (menu F10 trong game) |
| --- | --- | --- |
| Số tầng để thắng ván | 100 | Có |
| Mục tiêu Win của buổi | 10 (0 = vô hạn) | Có |
| Máu đế bánh | 100 | Có |
| Mỗi tầng phá dư khi tháp đã về 0 | −10 máu đế | Có |
| Mạng mỗi ván (thả trượt hẳn ra ngoài) | 3 | Có |
| Khoảng cách giữa hai hiệu ứng | 1 giây | Có |

**Thắng:** đủ số tầng thì bắn pháo hoa và **đếm ngược 10 giây**. Giữ đủ tầng tới hết đếm ngược mới +1 Win. Quà phá làm tụt tầng trong lúc đó sẽ hủy đếm ngược; xây đủ lại thì đếm lại từ đầu. Đây là 10 giây căng nhất của ván: phe Phá còn một cơ hội cuối, phe Giúp phải giữ.

> ⚠ Code Bánh Cưới hiện tại đang **thắng ngay khi chạm đích**, chưa có đếm ngược. Đây là chỗ code chưa khớp thiết kế, đang khôi phục.

**Hai cách thua:** mất 3 mạng, hoặc đế bánh về 0. Cả hai đều −1 Win.

**Phe Phá cần bao nhiêu để thắng ván:** từ tháp đầy 100 tầng, cần **110 tầng Phá** (100 để về 0, thêm 10 để vỡ đế). Phe Giúp chỉ cần đẩy lại phần đã mất. Phe Phá luôn phải bỏ ra nhiều hơn một chút, để streamer có lợi thế nhẹ và ván không kết thúc quá sớm.

## 5. Ba hiệu ứng cho người xem

| Phe | Hàm | Tác dụng |
| --- | --- | --- |
| Giúp | `giup_cong_tang` | +`amount` tầng hoàn hảo (1–50). Chạm đích thì bắt đầu đếm ngược giữ đỉnh |
| Phá | `pha_tru_tang` | −`amount` tầng. Phần dư khi tháp đã về 0 đập vào đế bánh |
| Phá | `pha_quat_tran` | Quạt trần hạ xuống, thổi văng `amount × 2` tầng (mức gió 1–3: 2 / 4 / 6 tầng), tháp rung 5 giây |

Streamer tự đặt số lượng theo giá quà. Ví dụ quà 1 xu = 1 tầng, quà lớn = 15–30 tầng. Một tầng Giúp và một tầng Phá triệt tiêu nhau.

Kế hoạch ban đầu có 8 bậc Phá và 8 bậc Giúp (ruồi, chuột, mèo, sầu riêng, cột tre...). Bản hiện tại **cắt còn 3** để tập trung vào trải nghiệm chính là xây và phá tháp.

## 6. Làm dễ cho streamer có chủ đích

| Thông số | Giá trị | Mục đích |
| --- | --- | --- |
| Vùng thả hoàn hảo | lệch trong 14% bề rộng thì tự căn thẳng | Gần như không thể đặt trượt |
| Bề rộng tối thiểu | 50% bề rộng gốc | Tầng không bao giờ teo tới mức bất khả thi |
| Thả hoàn hảo 3 lần liền | tầng mới nở lại 15% | Có đường hồi phục |
| Tốc độ trượt | 2,6; ở đỉnh chỉ nhanh hơn tối đa 20% so với tầng đầu | Không khó dần, streamer luôn thả nhàn tay |
| Tháp nghiêng | chỉ là hiệu ứng, **không bao giờ tự đổ** | Không có thua vì lỗi tay |

Streamer cần rảnh tay để nói chuyện với người xem. Nếu game khó, streamer mải chơi và live mất nhịp.

## 7. Hàng đợi hiệu ứng

- **Không giới hạn độ dài, không gộp mất lượt.** HUD hiện tổng số lệnh đang chờ, ví dụ `Hàng đợi: 145 🔥`.
- **Mỗi giây ra một hiệu ứng**, được chồng lên nhau.
- **Không có miễn nhiễm:** bị phá liên tiếp thì nhận liên tiếp.
- **Hàng đợi giữ qua ván mới:** quà gửi lúc đang ăn mừng không mất.
- **Đòn Phá tạm dừng tầng đang trượt** cho tới khi đòn kết thúc, để không chồng hình.
- **Giúp hiện bên trái, Phá hiện bên phải** màn hình.

## 8. Cảm giác muốn mang lại

- **Kịch tính kiểu "var".** Số Win âm (`−100 / 10`) là chuyện để kể, không phải thất bại.
- **Hài, không ác ý.** Tên hiệu ứng và lời thoại vui; cấm hẳn yếu tố body-shaming.
- **Đồ chơi kẹo ngọt 3D.** Mọi thứ nảy kiểu squash & stretch, va chạm có chữ tượng thanh ("BẸP!", "TOANG!"). Nền đổi màu theo độ cao: kem dâu ở 0% → trời đêm sao ở 80% → ánh trăng vàng khi chạm đỉnh.

## 9. Thông số qua 4 phiên bản

| Thông số | Tháp PK | Blocks | Tower Game | Bánh Cưới |
| --- | --- | --- | --- | --- |
| Đích | 12 khối, cố định | chỉnh được (mặc định 100) | chỉnh được (mặc định 100) | chỉnh được (mặc định 100) |
| Phá khi tháp đã về 0 | **mất trắng** ("trượt mục tiêu") | trừ độ bền móng | trừ độ bền đáy | trừ máu đế bánh |
| Khiên chặn quà Phá | **có** | không | không | không |
| Đếm ngược giữ đỉnh | không, chạm đích là thắng | 10 giây | 10 giây | 10 giây (đang khôi phục) |
| Thắng / thua | một trận | Win được âm | Win được âm | Win được âm |
| Tay nghề streamer | không có | thả theo nhịp | đặt hoàn hảo cũng chỉ +1 | vùng hoàn hảo 14%, không bao giờ đổ |

Mỗi cột là một bước sửa: bỏ quà mất trắng, bỏ khiên chặn quà, thêm cao trào cuối ván, bớt phụ thuộc vào tay nghề streamer.

## 10. Ràng buộc

- Khung vuông 1080×1080, ghép giữa khung dọc 1080×1920.
- Chỉ dùng tài nguyên CC0 hoặc tự tạo. Nhạc Kevin MacLeod cần ghi credit.
- Game không gắn cứng sự kiện nào. Streamer tự chọn quà nào ra hàm nào.

## 11. Quyết định thiết kế

**Mục tiêu khi cân bằng:**
1. **Người xem quyết định kết quả, không phải tay nghề streamer.** Streamer chỉ cần thả tầng nhàn tay để còn nói chuyện với người xem.
2. **Hai phe kéo co ngang nhau.** Một tầng Giúp và một tầng Phá triệt tiêu nhau.
3. **Không quà nào bị mất.** Tháp đã về 0 thì đòn Phá dư vẫn đập vào đế bánh.
4. **Cuối ván phải có cao trào.** Đủ tầng chưa thắng ngay, phải giữ được đỉnh qua 10 giây đếm ngược.
