# Đại Chiến Xanh Đỏ: tài liệu thiết kế rút gọn

> Số liệu lấy từ code tại commit `c1bb7d2` (`GameSettings.cs`, `EffectManager.cs`, `Fighter.cs`, `TeamPower.cs`, `CommandRouter.cs`).

## 1. Một câu

Trận chiến 3D **không bao giờ dừng** giữa phe Xanh và phe Đỏ, chạy trên TikTok LIVE. Người xem tặng quà, thả tim để đưa nhân vật **mang tên mình** ra sân. Phe nào bị phá lâu đài thì thua, sân reset, ván mới bắt đầu ngay.

## 2. Người chơi là ai

| Nhóm | Họ muốn gì | Game đáp lại bằng |
| --- | --- | --- |
| **Người xem lướt qua** (chưa tặng gì) | Hiểu trong 3 giây đang có chuyện gì | Hai màu đối nghịch, hai lâu đài, thanh máu to, tỉ số `XANH 3 : 5 ĐỎ` |
| **Người tặng quà nhỏ** (1 xu, thả tim) | Thấy mình có mặt trên sân | Lính mang tên họ, tim cộng sức mạnh cả phe trong 5 giây |
| **Người tặng quà lớn** (100 xu trở lên) | Khoảnh khắc "cả sân nhìn mình" | Banner kèm avatar, camera tự quay vào hiệu ứng, MVP cuối ván |
| **Streamer** | Có chuyện để dẫn, không phải điều khiển | Camera tự đạo diễn, sự kiện tự chạy, câu dẫn soạn sẵn |

Điểm khác với game thường: **người chơi không cầm tay cầm**. Mỗi quyết định của họ là một món quà, nên thiết kế xoay quanh câu hỏi: *món quà này mang lại cảm giác gì, cho ai, trong bao lâu?*

## 3. Vòng lặp chính

```
Thấy phe mình đang thua ──► Tặng quà / thả tim ──► Nhân vật hoặc hiệu ứng mang tên mình xuất hiện
        ▲                                                         │
        │                                                         ▼
 Ván mới bắt đầu ngay ◄── Lâu đài vỡ, +1 điểm, MVP ◄── Camera quay vào, sân thay đổi rõ rệt
```

- **Vòng ngắn (vài giây):** tặng quà → thấy tên mình trên sân.
- **Vòng giữa (một ván, vài phút):** giằng co, lâu đài tụt máu, kêu gọi cứu.
- **Vòng dài (cả buổi live):** tỉ số trong ngày, top người tặng, MVP.

## 4. Luật chơi cốt lõi

- **Không lobby, không đồng hồ.** Ai vào lúc nào cũng được.
- **Mỗi lâu đài 1000 máu, không có cách hồi.** Lâu đài về 0 thì thua.
- **Chưa gửi lệnh thì không có nhân vật.** Không có nhân vật vô danh: mọi lính, siêu nhân, xe tăng, robot đều mang tên người gọi ra.
- **Quà cố định phe:** quà `blue_*` luôn cho Xanh, `red_*` luôn cho Đỏ. Mỗi người có một nhân vật chính, thuộc phe của lệnh đầu tiên.
- **Khi một phe chết hết lính**, lính phe kia kéo thẳng vào lâu đài. Đây là khoảnh khắc kêu gọi "vào cứu" mạnh nhất.
- **Quà tặng lúc ăn mừng không mất:** game giữ lại, chạy ngay khi ván mới bắt đầu.

## 5. Bậc quà và vai trò

Game chỉ đưa ra **hàm**. Streamer tự gắn quà nào vào hàm nào trong TikTool. Cột "Gợi ý" là cách gắn mặc định.

| Bậc | Hiệu ứng | Gợi ý | Vai trò thiết kế |
| --- | --- | --- | --- |
| 0 | Tim tiếp sức | mỗi 50 tim | +5% sát thương cả phe trong 5 giây, tối đa +100%. Ai cũng góp được, kể cả người không tiêu tiền |
| 1 | Triệu hồi lính | 1 xu | Có mặt trên sân, có tên mình |
| 3 | Siêu Chiến Binh | 20–99 xu | Một nhân vật "của riêng mình" đủ mạnh để người khác nhìn thấy |
| 4 | Robot khổng lồ | 100–299 xu | Quà lớn đầu tiên: khoảnh khắc trình diễn, săn xe/robot địch |
| 5 | Sấm sét | 300–999 xu | Dọn lính địch |
| 6 | Xe tăng | 1000–2999 xu | Đánh xa, khống chế giữa sân 20 giây |
| 7 | Mưa thiên thạch | 3000+ xu | Quét cả vùng, xóa xe/robot địch |

**Nguyên tắc:** quà lớn **thay đổi thế trận** chứ không **kết thúc trận ngay**. Mục 6 có số liệu.

## 6. Số liệu cân bằng (từ code)

Bảng đầy đủ, có so sánh hiệu quả theo giá và quà lớn đấu nhau: [CAN_BANG_QUA.md](CAN_BANG_QUA.md) (kèm file [CSV](can_bang_qua.csv) mở bằng Excel / Google Sheets).

### Lính

| Thông số | Lính thường | Siêu Chiến Binh |
| --- | --- | --- |
| Máu | 170 | 170, nhưng giảm 75% sát thương từ sấm sét |
| Sát thương / cú | 10 | 50 (x5) |
| Nhịp đấm | 0,8 giây | 0,8 giây |
| Đánh lâu đài / cú | 5 | 15 (x3) |
| Tốc độ | 3,5 m/s | 5,6 m/s (x1,6) |
| Tỉ lệ ra chiêu đặc biệt | 8% | 16% |

Tính ra:

- **Hai lính đấu tay đôi mất khoảng 13,6 giây** (170 ÷ 12,5 sát thương/giây). Trước đây máu là 300, mất 24 giây, chạy thử thấy sân gần như đứng yên nên đã hạ xuống.
- **10 lính phá xong một lâu đài trống trong khoảng 16 giây.** Thua hết quân là thua rất nhanh, nên áp lực "vào cứu" là thật.

### Quà lớn đánh lâu đài

| Hiệu ứng | Máu | Thời gian | Sát thương lên lâu đài | Tối đa lên lâu đài / lần (ước tính) |
| --- | --- | --- | --- | --- |
| Robot | 1200 | 20 giây | 25 / 1,6 giây | ~310 nếu chỉ bắn lâu đài |
| Xe tăng | 600 | 20 giây | 20 / phát | ~250 |
| Sấm sét | — | tức thì | 30, chỉ khi địch hết lính | 30 |
| Thiên thạch | — | tức thì | 22 / viên trong 8m quanh lâu đài | ~200 khi lâu đài trống quân |

**Nhận xét:** không có quà nào phá được quá 1/3 lâu đài trong một lần. Quà đắt chủ yếu để **dọn quân và xe địch**: thiên thạch trừ 250 / viên vào xe tăng hoặc robot, sấm sét giết 5 lính / đợt. Muốn thắng vẫn cần quân của cả phe.

### Sức mạnh phe

Không có cơ chế tự buff phe yếu. Áp đảo là phần thưởng cho phe đang được ủng hộ; muốn lật kèo thì phe yếu phải tự gọi người vào cứu.


`sát thương = gốc × (1 + tim tiếp sức) × X2`

- Tim tiếp sức: +5% mỗi đơn vị, tối đa +100%, hết hạn sau 5 giây không có tim mới.
- X2 Sức Mạnh: ngẫu nhiên mỗi 3–5 phút, kéo dài 30 giây, cho cả hai phe.

### Giới hạn sân

| Thông số | Giá trị | Lý do |
| --- | --- | --- |
| Tối đa lính | 200 | Giữ khung hình; đầy thì quà lính đổi thành tim tiếp sức, người tặng không mất gì |
| Thảm họa | khi vượt 120 lính | Giết 40% mỗi phe, mỗi phe giữ ít nhất 3, không trừ lâu đài, hồi chiêu 20 giây |
| Hiện tên đầy đủ | dưới 40 lính | Đông hơn thì chỉ hiện tên người camera đang theo, người vừa tặng và top 3 |

### Điểm đóng góp (để chọn MVP)

Số xu thật nếu TikTool gửi kèm. Không có thì tính theo bậc 1–7: **1 / 5 / 20 / 100 / 300 / 1000 / 5000**. Tim, bình luận, follow không tính điểm.

## 7. Camera là người dẫn chuyện

Người xem không điều khiển camera, nên camera phải tự kể chuyện. Thứ tự ưu tiên:

**thắng ván > thảm họa > quà lớn (robot > thiên thạch > xe tăng > sấm sét > siêu nhân) > lâu đài dưới 20% > người mới vào > triệu hồi lính > toàn cảnh**

- Nhịp chính là toàn cảnh thấy cả hai lâu đài. Cảnh nhỏ chỉ lướt khoảng 1 giây, giữa hai cảnh nhỏ có 2 giây toàn cảnh.
- Hai hiệu ứng lớn của hai phe ở xa nhau (cách từ 22m trở lên), hoặc hơn 10 hiệu ứng trong 2 giây: tự về toàn cảnh để không bỏ lỡ bên nào.
- Hơn 3 người vào trong 2 giây: gom thành một thông báo "+N chiến binh mới vào phe X".

## 8. Cảm giác muốn mang lại

- **"Tên mình ở trên sân."** Mọi thứ đều mang tên người gọi ra.
- **"Phe mình đang cần mình."** Lâu đài bốc khói dưới 50%, cháy rực dưới 25%, thanh máu nháy đỏ.
- **Vui, không bạo lực.** Phong cách đồ chơi nhựa bày trên bàn, va chạm có chữ truyện tranh ("BỐP!", "RẦM!"), lính gục thì phụt khói chứ không có máu.
- **Đọc được trên điện thoại.** Xanh `#2D7DFF` và Đỏ `#FF3B3B` chỉ dùng cho quân. Cảnh vật không bao giờ dùng hai màu này. Vàng `#FFD43B` chỉ cho thứ đặc biệt.

## 9. Ràng buộc đã tính đến

- **Chính sách TikTok LIVE:** không hứa thưởng tiền hay vật phẩm thật cho người tặng.
- **Bản quyền:** không dùng nhân vật có thương hiệu ("Siêu Chiến Binh", không phải Superman), chỉ dùng tài nguyên CC0.
- **Khung hình:** game vuông 1080×1080, nằm giữa khung dọc 1080×1920, phía trên là camera streamer, phía dưới là bình luận.
