# Đấu Trường: nhật ký thiết kế

> Lấy từ `KE_HOACH_UNITY.md`, `README.md`, chú thích trong code và lịch sử commit (30/11 → 09/12/2026). Mỗi mục: **vấn đề → thay đổi → lý do**. Game chưa live thật, nên mọi điều chỉnh đến từ chạy thử, chưa có phản hồi người xem. Lý do ở mục 3, 4, 11 suy ra từ code, chủ dự án chưa ghi lại.

## 1. Lực văng giảm một nửa

- **Vấn đề:** bản web đầu tiên, đang đánh nhau mà bay ra khỏi sân ngay, chưa kịp có giao tranh đã hết.
- **Thay đổi:** lực văng gốc còn 3,5.
- **Lý do:** bị loại phải là kết cục của một pha giao tranh, không phải cú đánh đầu tiên.

## 2. Chuyển từ web (Three.js) sang Unity

- **Vấn đề:** bản web khó làm đẹp hơn mà vẫn giữ 60 khung hình/giây với 40 võ sĩ.
- **Thay đổi:** viết lại bằng Unity 6 (URP), giữ nguyên `id` game, các action và luật chơi; TikTool chạy thẳng `Build/DauTruong.exe` (30/11 → 02/12).
- **Lý do:** mapping quà streamer đã cài vẫn chạy, người xem chỉ thấy game đẹp hơn.

## 3. Máu gốc 100 → 900

- **Vấn đề:** máu 100 thì vài cú là hết, trận quá ngắn để hiệu ứng quà kịp phát huy.
- **Thay đổi:** máu gốc 900, sát thương mỗi cú giữ 7–12; hai võ sĩ thường đấu tay đôi khoảng 70 giây.
- **Lý do:** đủ thời gian để người xem thấy nhân vật của mình đánh nhau, và để quà biến hình tạo khác biệt rõ.

## 4. Bỏ siêu nhân, thêm nắm đấm băng

- **Vấn đề:** kế hoạch có 2 kiểu biến hình (siêu nhân, robot) na ná nhau.
- **Thay đổi:** chỉ giữ robot; thêm nắm đấm băng: đấm trúng ai thì người đó đóng băng 1,6 giây, tan xong được miễn 2,2 giây.
- **Lý do:** nắm đấm băng đối xứng với nắm đấm lửa, cộng dồn được với lửa, kiếm, lốc xoáy. Thời gian miễn để không ai bị khóa mãi bởi một người đấm băng liên tục.

## 5. Người đang mạnh khó bị hất khỏi đảo

- **Vấn đề:** vừa tặng quà to đã bị đánh văng khỏi sân trước khi kịp thấy hiệu ứng của mình.
- **Thay đổi:** đang mang hiệu ứng chỉ văng 30% quãng đường; người vừa gọi robot hoặc chiêu toàn sân văng 50% trong 4 giây (1 giây chờ + 3 giây hiệu ứng).
- **Lý do:** người tặng phải được ở lại xem món quà của mình.

## 6. Chiêu lớn dùng model 3D thay video

- **Vấn đề:** video intro chiếu đè lên màn hình che mất sân, người xem không thấy võ sĩ trúng đòn.
- **Thay đổi:** ném bom thành phi đội máy bay; gọi sét thành mây giông; robot rơi từ trời xuống vòng triệu hồi; đóng băng thành nữ pháp sư băng phả hơi lạnh kèm bông tuyết và pha lê; dậm đất thành quái Orc nện chùy. Video đóng băng và dậm đất chỉ còn phát tiếng (09/12).
- **Lý do:** hiệu ứng diễn ngay trên đảo, vừa hoành tráng vừa không che trận đánh.

## 7. Tặng dồn: từ cộng chồng thành xếp hàng

- **Vấn đề:** gọi robot lần hai khi robot đầu gần hết máu thì không thấy gì khác: vẫn robot cũ, vẫn gần hết máu. Món quà thứ hai vô hình.
- **Thay đổi:** cùng một hiệu ứng có thời hạn thì xếp hàng, hết lượt trước mới tới lượt sau, lượt mới chạy như mới. Robot bị phá mà còn lượt chờ thì robot mới rơi xuống thay, không bị loại. Trên đầu hiện `ROBOT x2` (09/12).
- **Lý do:** mỗi món quà phải có một màn xuất hiện riêng, người tặng thấy rõ phần của mình.

## 8. Chiêu toàn sân đè lên nhau, cùng chiêu thì trễ 0,7 giây

- **Vấn đề:** chiêu toàn sân mà cũng xếp hàng thì mất cảm giác hỗn loạn khi nhiều người tặng cùng lúc.
- **Thay đổi:** sét, bom, dậm đất, đóng băng chạy chồng lên nhau; cùng một chiêu tặng dồn thì lượt sau trễ 0,7 giây (09/12).
- **Lý do:** nhiều quà cùng lúc phải ra cảm giác mãnh liệt; trễ một chút để vẫn nhìn ra là hai lần.

## 9. Nhìn rõ trận đánh hơn

- **Vấn đề:** rung màn hình khi pháp sư băng thi triển quá mạnh, không thấy gì; banner chiêu lớn che mất model; đòn đấm có vòng tròn loang trông như đấm vào vũng nước; vết nứt dậm đất lệch màu, lệch mặt đất, kèm cột tia sáng thẳng.
- **Thay đổi:** giảm rung; banner thấp còn 2/3; bỏ vòng tròn loang, thay bằng luồng khí phụt ra sau nạn nhân; vết nứt làm lại màu đất, nằm sát mặt sân, bỏ tia sáng (09/12).
- **Lý do:** hiệu ứng là để nhấn trận đánh, không được che nó.

## 10. Người bị đấm lửa phải bốc cháy thấy rõ

- **Vấn đề:** người bị đốt chỉ có vài đốm lửa nhỏ, không nhận ra đang cháy.
- **Thay đổi:** vòng lưỡi lửa vàng cam bao quanh người suốt 3 giây cháy (09/12).
- **Lý do:** sát thương theo thời gian phải nhìn thấy được, nếu không người xem không hiểu vì sao máu tụt.

## 11. Bỏ hết phím tắt

- **Vấn đề:** phím thử nghiệm (F3, F5–F9) có thể bị bấm nhầm khi đang live.
- **Thay đổi:** bỏ hết, mọi lệnh thử bằng Test Lab của TikTool (09/12).
- **Lý do:** game chạy bằng lệnh từ TikTool, giống lúc live thật.

## 12. Bỏ luật máu thấp văng xa hơn

- **Vấn đề:** lực văng nhân theo máu đã mất (x0,8 khi đầy máu tới x2,6 khi sắp hết), nên người sắp chết bị hất văng rất xa, kết quả phụ thuộc máu hơn là hiệu ứng.
- **Thay đổi:** văng đều với hệ số cố định 1,5 (bằng mức trung bình cũ để nhịp văng khỏi đảo gần như cũ). Chỉ hiệu ứng chiến đấu (robot, kiếm, nắm đấm lửa/băng, khổng lồ, lốc xoáy, bất tử) mới làm ít văng (09/12, chủ dự án chốt).
- **Lý do:** muốn khó bị hất thì phải có hiệu ứng, tức là phải tặng quà. Máu chỉ quyết định thua vì hết máu.

## 13. Bỏ lệnh "vào đảo"

- **Vấn đề:** có một action riêng để vào đảo (gắn với bình luận "join" và follow), trong khi quà nào, tim nào cũng đã tự thả người chưa có trên đảo vào.
- **Thay đổi:** bỏ action `join` khỏi game và TikTool, xóa 2 mapping dùng nó (bình luận "join/vao/đấm", follow). Tặng quà hoặc thả tim là có nhân vật trên đảo (09/12, chủ dự án chốt).
- **Lý do:** một đường vào duy nhất, gắn với hành động có giá trị (quà, tim). Người xem không phải học cú pháp bình luận.

## 14. Thời gian hiệu ứng do TikTool quyết định

- **Vấn đề:** tài liệu ghi "thời gian mặc định" như thể game quyết định thời lượng.
- **Thay đổi:** thời lượng là tham số `seconds` streamer đặt trong mapping TikTool; số trong game chỉ là gợi ý khi mapping không đặt (09/12).
- **Lý do:** game chỉ đưa ra hành động, streamer tự định giá quà nào ra bao lâu.

## 15. Nắm đấm băng: bỏ thời gian miễn đóng băng

- **Vấn đề:** sau khi tan băng, người bị đấm được miễn đóng băng 2,2 giây, nên 2–3 cú đấm tiếp theo trúng mà không băng. Trên live trông như nắm đấm băng lúc ăn lúc không, người xem tưởng phải đấm mấy cái mới đóng băng.
- **Thay đổi:** bỏ hẳn thời gian miễn: cú nào trúng cũng đóng băng 1,6 giây, vừa tan mà bị đấm tiếp là băng lại ngay (10/12).
- **Lý do:** chủ dự án chọn hiệu ứng rõ ràng, dễ hiểu trên live hơn là an toàn cân bằng. Chấp nhận người cầm nắm đấm băng gần như khóa được một đối thủ; người bị khóa chỉ thoát khi hết hiệu ứng, bị đánh văng khỏi đảo, hoặc có Bất tử.

## 16. Người có hiệu ứng to hơn, có aura, bảng tên gọn

- **Vấn đề:** test live thấy nhân vật quá khó nhìn: người đang có hiệu ứng chiến đấu không nổi giữa đám đông, còn bảng tên của họ là khung to bọc cả tên lẫn thanh máu, che người phía sau.
- **Thay đổi (10/12):** người có kiếm, bất tử, nắm đấm lửa, nắm đấm băng, lốc xoáy to x1,3 (chỉ về hình); thêm aura vận khí màu theo hiệu ứng (không đổi màu nhân vật, bỏ aura riêng cho người chỉ cầm kiếm); bảng tên bỏ khung nền, chỉ còn nhãn hiệu ứng nhỏ, tên trắng, thanh máu, vạch thời gian.
- **Lý do:** làm nổi người có hiệu ứng bằng chính nhân vật thay vì bằng bảng tên to. Tầm đánh giữ theo cỡ gốc để không đổi cân bằng.

## Còn mở

- Số tia sét: code nhận 8–14 nhưng TikTool chỉ cho chọn tới 10.
