# Đấu Trường: luật chơi chi tiết

> File chính về luật chơi: mọi luật, con số và ý đồ thiết kế đều ở đây. Số liệu khớp với `Game/DauTruong/UnityProject` (bản Unity, bản web đã gỡ), cập nhật 09/12/2026. Game đang chạy thử, chưa live thật.
> Lịch sử thay đổi: [NHAT_KY_THIET_KE.md](NHAT_KY_THIET_KE.md).

## 1. Một câu

Một **đảo bay**. Người xem tặng quà hoặc thả tim là có nhân vật trên đảo, nhân vật tự đấm nhau liên tục. **Hết máu hoặc bị đánh văng khỏi đảo** là bị loại. Người cuối cùng còn trên đảo được +1 **Sống**.

## 2. Vòng lặp

```
Tặng quà / thả tim ──► Có nhân vật trên đảo, tự đánh người gần nhất ──► Hết máu hoặc văng khỏi đảo: bị loại
        ▲                                                                       │
        └───────────────── Tặng quà / thả tim để vào lại ◄──────────────────────┘
                 Còn 1 người: +1 Sống, nhảy ăn mừng tới khi có người mới
```

Không chia ván, không có nút bấm, chỉ dẫn hay phím tắt. Mọi thứ chạy theo lệnh từ TikTool.

## 3. Vào đảo và bị loại

- **Không có lệnh "vào đảo" riêng.** Bất kỳ hiệu ứng nào (kể cả hồi máu từ thả tim) gửi tới người chưa có trên đảo hoặc đã bị loại đều thả người đó vào đảo trước, rồi mới áp hiệu ứng.
- Nhân vật rơi từ trên trời xuống một chỗ trống trên đảo. Tối đa **40 võ sĩ**; đảo đầy thì báo "Đảo đã đầy, chờ chút" và bỏ qua lệnh.
- **Hai cách bị loại:** hết máu, hoặc bị đánh văng ra khỏi mép đảo.
- **Vào lại không giới hạn**, chỉ cần một món quà hoặc lượt tim tiếp theo.
- Streamer có thể thả bot (lệnh `spawn_bots`, 1–20 bot mỗi lần) để đảo không vắng.

## 4. Đánh nhau

| Thông số | Giá trị |
| --- | --- |
| Máu | 900 |
| Sát thương mỗi cú | 7–12 |
| Hồi chiêu giữa 2 cú | 0,55–0,95 giây |
| Tầm đánh | 1,35m |
| Tốc độ chạy | 3,2 |
| Chí mạng | 12%: sát thương x1,8, văng x1,5 |

- Mỗi võ sĩ tự chọn người **gần nhất** để đánh. Hai võ sĩ thường đấu tay đôi mất khoảng 70 giây mới hết máu (trung bình 9,5 sát thương mỗi 0,75 giây).
- **Võ sĩ tự tránh mép đảo** (giữ cách mép 1,6m), chỉ rơi khi bị đánh văng. Nhà, cây, lều, hốc suối là vật cản.

### Văng

- **Văng đều, không phụ thuộc máu còn lại.** Lực văng = 3,5 × 1,5 × hệ số tấn công của người đánh × hệ số chịu văng của người bị đánh × (x1,5 nếu chí mạng) × ngẫu nhiên 0,85–1,2.
- **Hệ số tấn công (đánh văng xa hơn):** kiếm x1,6, khổng lồ x1,7, robot x1,4; mang nhiều thì nhân với nhau.
- **Hệ số chịu văng (ít bị văng hơn):**
  - đang mang bất kỳ hiệu ứng chiến đấu nào (robot, kiếm, nắm đấm lửa, nắm đấm băng, khổng lồ, lốc xoáy): x0,30;
  - khổng lồ: nhân thêm x0,35 (tổng x0,105); robot: nhân thêm x0,15 (tổng x0,045);
  - người vừa gọi robot hoặc chiêu toàn sân, không mang hiệu ứng nào: x0,50 trong 4 giây (1 giây chờ + 3 giây hiệu ứng);
  - bất tử: không bị văng, không mất máu;
  - đang bị đóng băng: không bị văng (vẫn mất máu).

## 5. Hiệu ứng có thời hạn

**Thời gian do TikTool quyết định** (tham số `seconds` trong mapping, game nhận 1–300 giây). Cột "thời gian gợi ý" là số game dùng khi mapping không đặt.

| Hiệu ứng | Thời gian gợi ý | Sát thương | Văng | Hiệu ứng khác |
| --- | ---: | --- | --- | --- |
| Rút kiếm | 20 giây | Gây x2,2 | Đánh văng x1,6 · Bị văng x0,30 | Chém trúng nhiều người |
| Hóa khổng lồ | 20 giây | Gây x2,8 | Đánh văng x1,7 · Bị văng x0,105 | To x2,1, máu x2 (1.800), hồi đầy khi bắt đầu |
| Bất tử | 10 giây | Gây x1 · Không mất máu | Đánh văng x1 · Không bị văng | Xóa và kháng đóng băng, thiêu đốt |
| Robot bắn laze | 20 giây | Gây x4,0 · Nhận 50% | Đánh văng x1,4 · Bị văng x0,045 | Rơi từ trời xuống, đầy máu; bắn laze xuyên hàng mỗi 1,1 giây (220 sát thương mỗi người trúng) |
| Lốc xoáy | 6 giây | 8 mỗi 0,3 giây, nhân hệ số các hiệu ứng khác | Lực văng 4 mỗi nhịp · Bị văng x0,30 | Quét mọi người trong bán kính 2,2m |
| Nắm đấm lửa | 15 giây | Gây x1,5 | Đánh văng x1 · Bị văng x0,30 | Người bị đấm bốc cháy 3 giây, mất 12 máu mỗi 0,5 giây |
| Nắm đấm băng | 15 giây | Gây x1,3 | Đánh văng x1 · Bị văng x0,30 | Cú nào trúng cũng đóng băng người bị đấm 1,6 giây, không có thời gian miễn: vừa tan mà bị đấm tiếp là đóng băng lại ngay |

"Gây" là hệ số sát thương gây ra, "Nhận" là sát thương nhận vào. "Đánh văng" là hệ số lực văng lên người bị mình đánh, "Bị văng" là hệ số khi mình bị đánh (x1 là như người thường).

- **Các hiệu ứng khác nhau cộng dồn được**: lửa + băng + kiếm + lốc xoáy + robot cùng lúc. Hệ số sát thương nhân với nhau (ví dụ kiếm + lửa = x3,3).
- **Robot bị phá** (hết máu) thì người lái bị loại, trừ khi còn lượt robot đang chờ (xem mục 6).
- Hết giờ thì hiệu ứng tự tắt sạch, nhân vật về như thường.

## 6. Tặng dồn cùng một hiệu ứng: xếp hàng

- Tặng lại hiệu ứng có thời hạn đang chạy thì **xếp hàng, không cộng chồng**: hết lượt trước mới tới lượt sau, lượt sau đủ thời gian của nó.
- Lượt mới chạy như mới: robot rơi xuống lại và đầy máu, khổng lồ đầy máu.
- Robot bị phá mà còn lượt chờ thì robot mới rơi xuống thay, người lái không bị loại.
- Trên đầu hiện số lượt, ví dụ `ROBOT x2`; dòng thông báo ghi "thêm 1 lượt ... (chờ N)".
- Riêng đóng băng (bị người khác đóng băng) thì cộng thời gian, không xếp hàng.

## 7. Chiêu toàn sân

Mọi chiêu toàn sân **không bao giờ đánh trúng người tặng**. Mỗi chiêu có **1 giây chờ** (banner + tiếng) trước khi gây sát thương.

| Chiêu | Hình | Phạm vi | Sát thương | Lực văng |
| --- | --- | --- | ---: | ---: |
| Gọi sét | 3 mây giông sà xuống | 8–10 tia (TikTool chọn 1–10, dưới 8 vẫn ra 8), ưu tiên trúng người, phần dư rải khắp sân | 820 trúng thẳng / 580 lan trong 2,8m | 6,5 / 5,5 |
| Ném bom | 3 máy bay bay ngang | 7 quả rải khắp đảo, quả đầu vào chỗ đông nhất, mỗi quả bán kính 4,8m | tối đa 760, giảm theo khoảng cách | tối đa 8,5 |
| Dậm đất | Quái Orc nện chùy, người tặng nhảy lên đấm đất | bán kính 11,5m quanh tâm | tối đa 780, giảm theo khoảng cách | 3–10,5, gần thì văng xa |
| Đóng băng | Nữ pháp sư băng phả hơi lạnh, bông tuyết, pha lê | cả đảo trừ người tặng và người bất tử | — | — |

- **Đóng băng:** thời gian do TikTool quyết định (gợi ý 4 giây, TikTool cho chọn 1–15). Bị đóng băng thì bất động hoàn toàn, kể cả khi nhận sát thương hoặc tặng quà khác; vẫn mất máu nhưng không văng; hết giờ thì băng vỡ. Chỉ Bất tử mới xóa và kháng.
- **Nhiều người tặng cùng lúc:** các chiêu chạy chồng lên nhau. Cùng một chiêu tặng dồn thì lượt sau trễ 0,7 giây so với lượt trước.

## 8. Hồi máu

- **Hồi máu:** +30 máu nếu mapping không đặt (TikTool cho chọn 1–200). Không hiện banner, hợp để gắn với thả tim.
- **Hồi đầy máu:** về đủ máu tối đa.
- Cả hai đều thả người chưa có trên đảo vào trước.

## 9. Thắng và Bảng Vinh Danh

- Khi đảo từng có từ 2 người trở lên mà chỉ còn 1, người đó được **+1 Sống**, hiện banner "TRỤ LẠI CUỐI CÙNG!", pháo giấy, rồi nhảy ăn mừng tới khi có người mới vào.
- Bảng Vinh Danh góc phải trên xếp theo số lần trụ lại. Số liệu chỉ giữ trong lúc game đang chạy, tắt game là mất.

## 10. Hiển thị

- Trên đầu mỗi người: tên, thanh máu, nhãn hiệu ứng đang mang (kèm số lượt chờ).
- **Người đang có hiệu ứng chiến đấu** (kiếm, bất tử, nắm đấm lửa, nắm đấm băng, lốc xoáy) to **x1,3** chỉ về hình; tầm đánh và va chạm vẫn tính theo cỡ gốc. Khổng lồ và robot đã to sẵn nên giữ nguyên.
- **Aura vận khí:** quầng khí màu hiệu ứng bao quanh người, vệt sáng chạy ngược lên, chỉ vẽ phía sau người nên không đổi màu nhân vật. Người chỉ cầm kiếm không có aura (kiếm laze đã đủ nổi). Robot không có aura.
- **Bảng tên người có hiệu ứng gọn:** nhãn hiệu ứng nhỏ viền màu, tên trắng, thanh máu, vạch thời gian màu hiệu ứng. Không có khung nền bọc ngoài để khỏi che người phía sau.
- Robot, chiêu toàn sân và người trụ lại cuối cùng hiện **banner mỏng** phía trên màn hình trong 2,3 giây. Quà khác chỉ hiện dòng thông báo góc trái.
- Cửa sổ vuông 1080×1080, chạy nền khi mất focus để OBS ghi.

## 11. Quyết định thiết kế

**Mục tiêu khi cân bằng:**
1. **Bị loại phải là kết cục của một pha giao tranh**, không phải cú đánh đầu tiên.
2. **Quà làm nhân vật mạnh lên rõ rệt nhưng có thời hạn.** Hết thời gian thì về như mọi người.
3. **Người tặng luôn có lợi.** Hiệu ứng diện rộng không bao giờ đánh trúng chính người tặng.


- **Hai cách bị loại.** Ngoài hết máu như game đánh nhau thường, người chơi còn có thể bị đánh văng khỏi đảo. Mỗi cú văng xa là một khoảnh khắc đáng xem.
- **Lực văng đã giảm một nửa.** Bản đầu đang đánh nhau mà bay ra khỏi sân ngay thì chán. Văng phải là kết cục của một trận đánh, không phải cú đầu tiên.
- **Văng đều, chỉ hiệu ứng mới giảm văng.** Muốn khó bị hất khỏi đảo thì phải có hiệu ứng, tức là phải tặng quà. Máu chỉ quyết định thua vì hết máu.
- **Người tặng được ở lại xem quà của mình.** Người vừa gọi chiêu lớn ít bị văng trong 4 giây; chiêu toàn sân không đánh người tặng.
- **Không có lệnh vào đảo riêng.** Tặng quà hay thả tim là có mặt ngay, người xem không phải học cú pháp bình luận.
- **Võ sĩ tự tránh mép đảo.** Không ai bị loại vì AI đi lạc, chỉ vì bị đánh.
- **Vào lại không giới hạn.** Không có cảm giác bị loại vĩnh viễn.
- **Thời gian hiệu ứng do TikTool quyết định.** Game chỉ đưa ra hành động, streamer tự định giá quà nào ra bao lâu.
- **Tặng dồn thì xếp hàng, không cộng chồng.** Cộng chồng thì lượt quà thứ hai vô hình (robot gần hết máu vẫn gần hết máu). Xếp hàng thì mỗi món quà có một màn xuất hiện riêng.
- **Chiêu toàn sân đè nhau.** Nhiều người tặng cùng lúc phải tạo cảm giác hỗn loạn mãnh liệt, không bắt ai chờ. Cùng một chiêu thì trễ 0,7 giây để vẫn nhìn ra là hai lần.
- **Chiêu lớn dùng model 3D thay video.** Video chiếu đè lên màn hình che mất sân; model 3D diễn ngay trên đảo nên người xem vẫn thấy võ sĩ bị đánh trúng.
- **Hiệu ứng không được che trận đánh.** Rung màn hình nhẹ, banner mỏng, vết nứt màu đất; sát thương theo thời gian (bốc cháy) phải nhìn thấy được.
