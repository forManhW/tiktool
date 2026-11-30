# Kế hoạch: Bánh Cưới 100 Tầng (game 3D tương tác TikTok LIVE)

> Tên game: **Bánh Cưới 100 Tầng** (`wedding-cake-100`). Game 3D bằng Unity 6.3 LTS + URP, build ra `.exe` Windows, chạy qua TikTool giống **Đại Chiến Xanh Đỏ**.
> Thể loại: xếp chồng theo nhịp kết hợp kéo co tương tác LIVE. Bối cảnh, nhân vật, hình ảnh, âm thanh đều **tự làm, dùng nguồn free hoặc tạo ảnh 2D riêng**, không dùng bất cứ thứ gì của game khác.
>
> Tài liệu giao việc chi tiết: [BRIEF_CHATGPT.md](BRIEF_CHATGPT.md), [BRIEF_GEMINI.md](BRIEF_GEMINI.md).

---

## 1. Ý tưởng trong một câu

Streamer là thợ làm bánh, xếp đủ **số tầng mục tiêu** (mặc định 100 tầng, chỉnh được tự do) để ghi **+1 Win**, hoặc bị đẩy vỡ đế đặt bánh / hết 3 mạng sẽ bị **−1 Win** (Win có thể **âm**, vd. `−100 / 10 WIN`). Trận đấu hướng tới việc **người xem kéo co Phá vs Giúp là chính** qua follow, quà, tim, comment, share; streamer tự map sự kiện trong dashboard TikTool, game không gắn cứng.

---

## 2. Cốt truyện

**Làng Bánh Bông Lan**, đại tiệc cưới kéo dài cả ngày của **Ông Trưởng Thôn** và cô dâu.

- Ông Trưởng Thôn ra lệnh: *"Hôm nay mời cả tổng, tiệm phải làm đủ **N cái bánh cưới**, cái nào cũng phải cao chót vót vượt tháp nước làng bên!"* (N là mục tiêu số Win streamer đặt cho buổi live, vd. 10 hoặc 20 Win).
- Người nhận đơn là **Chef Bông** (nhân vật của streamer), thợ bánh vui tính, đội nón đầu bếp siêu cao, tay nghề chắc chắn nhưng suốt ngày bị cả làng vây quanh trêu.
- Phe phá là **Hội Ghen Ăn Tức Ở**, cầm đầu bởi **Bà Tám Bánh Mì**, chủ tiệm bánh đối thủ bên kia đường. Bà Tám thuê đủ thứ siêu quậy tới phá: đàn ruồi phi công, chuột đặc vụ, Mèo Hoàng Thượng, quạt trần siêu tốc, thậm chí "thiên thạch sầu riêng" để đẩy sập bánh và đập vỡ luôn cái đế đặt bánh.
- Phe giúp là **Hội Dân Làng Đói Bụng**, những người chỉ mong bánh xong để được ăn ké, cầm đầu bởi **Bà Ngoại Nội Trợ** cùng đám nhóc hò reo.
- Không cần chia phe thủ công: người xem cứ kích hoạt hiệu ứng bên nào thì tên họ hiện ngay trên thông báo / nhân vật đó và tự tính vào bảng **Top Phá** hoặc **Top Giúp**.

**Kết mỗi ván:**
- **Thắng ván** (đạt đủ `goalFloors` tầng): **`+1 Win`**, chạy animation cô dâu chú rể cắt bánh, pháo hoa, Bà Tám tức quá ngất xỉu → hiện màn kết quả và **nút bấm "Tiếp tục"** (không tự khởi động lại).
- **Thua ván** (mất hết 3 mạng kem **hoặc** đế đặt bánh vỡ về `0 HP`): **`−1 Win`** (có thể xuống số âm), chạy animation đế vỡ / Bà Tám cưỡi xe ba gác chạy qua cười / Ông Trưởng Thôn ném dép → hiện màn kết quả và **nút bấm "Tiếp tục"**.
- **Đạt mục tiêu số Win buổi live** (khi `targetWins > 0` và `wins >= targetWins`): hiện màn chúc mừng hoàn thành mục tiêu kèm Top Phá / Top Giúp; streamer vẫn có nút **Chơi tiếp** hoặc **Đặt mục tiêu mới / Reset Win**.

---

## 3. Luật chơi

### 3.1 Cơ chế xếp bánh (dễ chơi để người xem là tâm điểm)

1. Số tầng cần để thắng mỗi ván (`goalFloors`) **chỉnh được tự do** trong `settings.json` và menu `F10` (mặc định `100`, có thể đặt `20`, `50`, `100`, `200`…).
2. **Góc nhìn chính diện & trượt ngang 1 trục (Trái ↔ Phải)**:
   - Camera nhìn thẳng chính diện vào mặt trước tháp bánh (nghiêng xuống nhẹ ~7–9° để thấy rõ lớp kem và topping trên đỉnh, không xoay chéo 3/4).
   - Mỗi lượt có một tầng bánh vuông **dày gấp đôi (×2 chiều cao)** trượt ngang qua lại **duy nhất theo trục X (Trái ↔ Phải)** ngay sát đỉnh tháp.
3. Streamer bấm **Space**, click chuột trái hoặc phím tùy chọn để **thả**.
   - **Tương tác đẩy lên / đập xuống**: phe **Giúp** đẩy tháp bật cao lên (`+tầng`), phe **Phá** giáng đòn đập tháp tụt xuống (`−tầng` / trừ HP đế). Khi đòn **Phá** đang đánh vào tháp, tầng bánh trượt của streamer sẽ **tạm dừng gọn gàng** cho tới khi đòn phá kết thúc rồi trượt tiếp ngay tại đỉnh mới (không bị chồng lấn).
4. **Miếng bánh thiết kế to, gần như không thể đặt trượt**:
   - Kích thước ban đầu rộng, vùng dung sai thả hoàn hảo thoáng (lệch trong khoảng ~12–15% tự căn đẹp, không bị cắt).
   - Phần lệch quá ngưỡng mới bị cắt rời, rơi xuống theo vật lý kèm tiếng "bẹp" và kem văng.
   - Bề rộng tầng bánh có **mức sàn tối thiểu 50% kích thước gốc** (dù đặt lệch hoặc bị chuột gặm cũng không teo nhỏ tới mức bất khả thi).
   - Ba lần thả hoàn hảo liên tiếp thì tầng mới **nở lại 15%** (tối đa 100% gốc).
5. **Tốc độ trượt tăng rất nhẹ, không đáng kể**: tầng trên cùng chỉ nhanh hơn tầng đầu khoảng 15–20%, để streamer luôn thả nhàn tay và tập trung tương tác với người xem.
6. **Không có checkpoint bánh chưng**: bánh có thể bị phá tụt thẳng từ trên cao xuống tận tầng 0. Bánh chưng vẫn xuất hiện như một **kiểu trang trí tầng bánh bình thường** cho vui mắt.

### 3.2 Tháp nghiêng trang trí (không bao giờ tự đổ)

- Tháp có hiệu ứng **nghiêng và rung lắc** bằng lò xo giả lập khi xếp lệch hoặc khi trúng quạt trần / thiên thạch để nhìn sinh động, hài hước.
- **Tuyệt đối không đổ vì nghiêng**: độ nghiêng chỉ là hiệu ứng thị giác, không có thanh phạt nghiêng và không bao giờ tự làm sập tầng.
- Tháp tính bằng logic (không gắn rigidbody cho thân tháp); chỉ miếng bánh bị cắt và các tầng bị hiệu ứng phá đánh rơi mới bật vật lý rồi tự xóa sau 3 giây.

### 3.3 Điều kiện thua ván, HP Đế Đặt Bánh và số Win âm

Có **2 cách thua một ván** (cả 2 đều trừ **`−1 Win`**):
1. **Mất hết 3 mạng kem**: xảy ra khi streamer thả trượt hoàn toàn ra ngoài tầng dưới 3 lần trong một ván (số mạng chỉnh được trong cài đặt).
2. **Đế đặt bánh vỡ (`0 HP`)**:
   - Bên dưới tầng 1 là **Đế Đặt Bánh** có thanh máu riêng (`baseMaxHp`, mặc định `100 HP`, chỉnh được trong `settings.json` / `F10`).
   - Khi hiệu ứng Phá trừ tầng bánh làm số tầng tụt về `0` mà vẫn còn **số tầng phá dư** (hoặc đang ở tầng 0 mà bị phá tiếp), mỗi tầng phá dư đập thẳng vào đế bánh (mặc định `10 HP / tầng dư`, chỉnh được).
   - Ngoài ra có hàm `pha_dap_de` đánh trực tiếp vào HP đế bánh; phe Giúp có thể hồi HP đế bánh qua `giup_cot_tre`, `giup_sua_de`, `giup_phao_banh`.
   - Đế bánh bị nứt dần theo mức máu (dưới 50% nứt toác, dưới 25% rung bần bật bốc khói); về `0 HP` thì đế vỡ tan → **THUA VÁN (`−1 Win`)**.

**Số Win và mục tiêu buổi live (live 4–6 tiếng):**
- **Không giới hạn thời gian**: bỏ đồng hồ đếm ngược, không bao giờ thua vì hết giờ.
- **Số Win cho phép âm không giới hạn**: thắng `+1`, thua `−1` (hiển thị dạng `WIN -12 / 10` hoặc `WIN 4 / 20`, hỗ trợ mọi con số âm như `-100 / 10` để tạo kèo var kịch tính).
- **Mục tiêu số Win (`targetWins`)**: tùy chọn trong `F10` / `settings.json` (vd. `10`, `20`, hoặc `0` = chạy vô hạn).

### 3.4 Kết thúc ván và giữ hàng đợi sang ván mới

- Khi thắng hoặc thua ván:
  1. Cộng `+1 Win` (thắng) hoặc trừ `−1 Win` (thua).
  2. Chạy animation thắng/thua xong sẽ dừng ở bảng kết quả chờ streamer **bấm nút "Tiếp tục"** (không tự động bắt đầu ván mới).
  3. **Reset hiệu ứng đang giao tranh trên sân**: dọn tháp về tầng 0, hồi đầy 3 mạng và hồi đầy `baseMaxHp` đế bánh, tắt các buff/debuff đang chạy trên sân (cúp điện, quạt, lồng bàn, tốc độ trượt…).
  4. **Giữ nguyên hàng đợi hiệu ứng**: mọi hiệu ứng người xem gửi từ ván trước (hoặc gửi trong lúc đang chạy animation / chờ bấm nút) mà **chưa tới lượt chạy** đều nằm nguyên trong hàng đợi; ngay khi streamer bấm **Tiếp tục**, hàng đợi chạy nối tiếp sang ván mới!
- **Người xem tham gia bất cứ lúc nào**: cứ tặng quà / comment / tim / follow / share là hiệu ứng vào hàng đợi ngay, không cần đăng ký trước.

### 3.5 Hàng đợi hiệu ứng (var căng thẳng, không miễn nhiễm)

- **Khoảng cách cố định 1 giây**: mọi hiệu ứng (dù bậc 1 hay bậc 8) đều lấy ra khỏi hàng đợi cách nhau **1 giây** (chỉnh được trong `settings.json`).
- **Cho phép hiệu ứng chồng lên nhau**: hiệu ứng mới chạy ngay sau 1 giây dù hiệu ứng trước vẫn đang diễn ra (vd. vừa cúp điện vừa quạt trần vừa mưa sầu riêng cùng lúc).
- **Hàng đợi dài vô tận**: không giới hạn số lượng chờ, không tự cắt bỏ hay gộp mất lượt (chỉ nhân `amount` khi TikTool gửi 1 combo của cùng người). HUD hiển thị tổng số lệnh đang chờ (vd. `Hàng đợi: 145 🔥`) để tạo cảm giác var căng thẳng.
- **Không có miễn nhiễm**: streamer không được bảo vệ sau cú phá lớn — phá liên tiếp sẽ nhận hiệu ứng liên tiếp.
- **Vị trí thông báo hai bên**:
  - Thông báo hiệu ứng **GIÚP** trượt vào ở **bên TRÁI màn hình** (tông xanh/vàng).
  - Thông báo hiệu ứng **PHÁ** trượt vào ở **bên PHẢI màn hình** (tông đỏ/cam).
  - Hiệu ứng bậc 5+ có thể bật giọng loa làng TTS cục bộ của TikTool (`POST /api/tts`, có nút bật/tắt trong `F10`).
- **Lệnh test không kèm người gửi** (Test Lab): hiện tên mặc định `"Bà Tám"` (Phá) hoặc `"Dân Làng"` (Giúp), không ghi vào bảng xếp hạng.
- *Lưu ý hiệu năng*: dữ liệu hàng đợi không giới hạn kích thước, nhưng số vật thể trang trí/hạt hiển thị đồng thời trên màn hình (như ruồi/hạt nổ) có giới hạn hình ảnh để giữ mượt 60 FPS — còn **logic `+ / −` tầng và sát thương luôn chạy đủ 100%**.

---

## 4. Bảng hiệu ứng (tinh gọn 3 hiệu ứng trọng tâm + 7 hàm quản trị)

Mọi hàm nhận `amount` (mặc định 1) và `source.user` để hiện tên. **Game không gắn cứng sự kiện nào.** Streamer tự map follow, quà, tim, comment, share vào 3 hàm tương tác cốt lõi trong TikTool (loại bỏ toàn bộ hiệu ứng thú/nhân vật rời rạc để tập trung 100% vào trải nghiệm xây & phá tháp bánh 3D thật).

> **Quy tắc đặt tên bắt buộc**: toàn bộ tên hiệu ứng, lời thoại phải vui nhộn, dễ thương hoặc ngầu — **loại bỏ hoàn toàn mọi yếu tố body-shaming**.
>
> **Lưu ý `manifest.json`**: các tham số quản trị không nhân theo combo phải khai báo `"scale": false`.

### 4.1 Ba hiệu ứng tương tác người xem

| Phe | `id` | Tên hiển thị | Hình ảnh & chuyển động | Tác dụng | `amount` |
| --- | --- | --- | --- | --- | --- |
| GIÚP | `giup_cong_tang` | GIÚP: Xây thêm tầng bánh | Tháp bánh bật đẩy cao lên (Push-Up) với tầng bánh 3D thật, kèm sao vàng & pháo giấy bay lên | Cộng thẳng **`+amount` tầng** hoàn hảo (chạm `goalFloors` thắng ngay) | Số tầng thêm (1–50) |
| PHÁ | `pha_tru_tang` | PHÁ: Đập vỡ tầng bánh | Tạm dừng tầng trượt của streamer, giáng sóng xung kích từ trên xuống đập vỡ từng tầng bánh thành lát bánh 3D thật & kem văng | Trừ thẳng **`−amount` tầng** (phần dư quá tầng 0 đập thẳng vào HP đế bánh → 0 HP = `−1 Win`) | Số tầng phá (1–50) |
| PHÁ | `pha_quat_tran` | PHÁ: Quạt trần số 5 | Tạm dừng tầng trượt, chiếc quạt trần 5 cánh bóng đẹp hạ xuống ngay đỉnh bánh quay vù vù cùng luồng gió xoáy làm tháp rung lắc mạnh 5 giây | Thổi văng **`−amount × 2` tầng** (dư trừ vào HP đế bánh) + rung lắc tháp mạnh 5 giây | Mức gió quạt (1–3) |

### 4.2 Hàm quản trị (7 hàm)

| `id` | Tên hiển thị | Việc |
| --- | --- | --- |
| `admin_add_win` | QUẢN TRỊ: Cộng số Win | Cộng `amount` Win (mặc định 1, `scale: false`) |
| `admin_sub_win` | QUẢN TRỊ: Trừ số Win | Trừ `amount` Win (mặc định 1, cho phép xuống số âm, `scale: false`) |
| `admin_reset_round` | QUẢN TRỊ: Reset ván hiện tại | Reset tháp, mạng, HP đế về ban đầu; không đổi số Win |
| `admin_reset_wins` | QUẢN TRỊ: Reset số Win buổi live | Đưa số Win về 0 và bắt đầu lại |
| `admin_pause` | QUẢN TRỊ: Tạm dừng / chạy tiếp | Tạm dừng hoặc tiếp tục trượt bánh và hàng đợi |
| `admin_clear_queue` | QUẢN TRỊ: Xóa hàng đợi hiệu ứng | Dọn sạch hàng đợi đang chờ |
| `admin_reset_board` | QUẢN TRỊ: Reset bảng xếp hạng | Xóa Top Phá / Top Giúp của phiên hiện tại |

---

## 5. Gợi ý mapping (streamer tự chọn, không bắt buộc)

| Sự kiện | Gợi ý | Ghi chú |
| --- | --- | --- |
| Rose (1 xu) | `pha_tru_tang` (`amount: 1`) hoặc `giup_cong_tang` (`amount: 1`) | Combo x10 đập/xây ngay 10 tầng |
| Quà 5–10 xu | `giup_cong_tang` (`amount: 3–5`) / `pha_tru_tang` (`amount: 3–5`) | Đẩy kéo co liên tục |
| Quà ~30 xu | `pha_quat_tran` (`amount: 1–2`) | Hạ quạt trần số 5 thổi lắc tháp |
| Quà lớn (99–1000 xu) | `pha_tru_tang` (`amount: 15–30`) / `giup_cong_tang` (`amount: 15–30`) | Tạo cú lật kèo lớn, có TTS đọc tên |
| Follow / Tim / Comment | `giup_cong_tang` hoặc `pha_tru_tang` (`amount: 1`) | Nên đặt `userCooldownMs` 20–30 giây |

Không đưa mapping này vào `defaultMappings`, để streamer tự cài, giống Đại Chiến Xanh Đỏ.

---

## 6. Hình ảnh

### 6.1 Phong cách và khung hình

- **3D stylized đồ chơi kẹo ngọt đồng nhất**: toàn bộ bánh, nhân vật và động vật dùng chung phong cách tròn trịa dễ thương, đổ bóng mịn (smooth normals 60°) và vật liệu URP bóng nhẹ đồng nhất (hồng dâu `#FF8FB1`, kem vani `#FFF4D6`, xanh matcha `#8BC34A`, socola `#6D4C41`, vàng nhấn `#FFD43B`) dưới ánh sáng studio 3 điểm.
- **Góc nhìn chính diện & sân khấu sạch gọn**: camera nhìn thẳng mặt trước tháp bánh đặt trên bục cưới tròn tinh gọn; bỏ toàn bộ cảnh nền 3D rối mắt.
- Nét hài nằm ở **chuyển động**: cái gì xuất hiện cũng nảy (squash and stretch), Giúp đẩy tháp bật lên, Phá giáng đòn đập xuống, va chạm có chữ tượng thanh 2D bật lên ("BẸP!", "RỘP!", "BỊCH!", "TOANG!").
- **Khung hình vuông `1080×1080`** (giống Đại Chiến Xanh Đỏ, chỉnh được trong `settings.json` → `windowSize` và `manifest.json`). Cửa sổ bị kéo méo thì tự thêm viền đen giữ tỷ lệ 1:1.

### 6.2 Ghép OBS và bố cục trong khung `1080×1080`

Trong OBS / LIVE Studio ghép lên khung dọc TikTok LIVE `1080×1920`:

```
┌─────────────────────────────────┐  0
│         CAMERA STREAMER         │
│            (~420 px)            │
├─────────────────────────────────┤  420
│ 🏆 WIN -3/10     Tầng 47/100    │  ← mục tiêu Win (có thể âm) & tiến độ tầng
│ 🍰🍰🍰     Đế bánh [██████░░]   │  ← 3 mạng kem & thanh HP đế đặt bánh
│                                 │
│ [GIÚP ← @xyz]   [tầng trượt]  [PHÁ → @abc]
│ [+10 tầng!]       ▓▓▓▓▓▓▓     [-10 tầng!]
│                  ▓▓▓▓▓▓▓▓       │  ← thông báo GIÚP bên TRÁI, PHÁ bên PHẢI
│                                 │
│ Hàng đợi (128 🔥): 🐱🪰🎆🧱...   │  ← tổng lệnh đang chờ dài vô tận
│ Top phá: ...   |   Top giúp: ...│  ← dải bảng xếp hạng gọn ở đáy khung vuông
├─────────────────────────────────┤  1500
│        BÌNH LUẬN TIKTOK         │
│            (~420 px)            │
└─────────────────────────────────┘  1920
```

Giữ HUD mảnh ở 2 mép trên/dưới (~12% trên, ~12% dưới) để dành khoảng trống lớn ở giữa cho tháp bánh, hai cột thẻ thông báo Trái (Giúp) / Phải (Phá) và hiệu ứng 3D.

### 6.3 Phông nền Candy Studio Gradient đổi theo tỉ lệ độ cao (`floor / goalFloors`)

Phông nền tối giản, sạch sẽ theo phong cách **Candy Studio Gradient** (không đặt nhà cửa, đồi cỏ, tường bếp hay vật thể 3D rối mắt phía sau), dùng vòm trời chuyển sắc 3 tầng mượt mà kèm hiệu ứng hạt bokeh / sao lấp lánh nhẹ phía xa; tự co giãn theo `goalFloors` streamer cài đặt:

| Tỉ lệ hoàn thành | Sắc nền Candy Studio Gradient |
| --- | --- |
| `0% – 20%` | Kem dâu ấm áp (pastel đào – hồng kem) + bokeh ánh vàng dịu |
| `20% – 40%` | Xanh trời pastel trong trẻo + hạt sáng bay nhẹ |
| `40% – 60%` | Xanh lam tươi mát pha ánh mây hồng nhạt |
| `60% – 80%` | Hoàng hôn tím oải hương – vàng đào mơ mộng |
| `80% – <100%` | Đêm chạng vạng xanh chàm sâu + sao lấp lánh dịu |
| `100%` (chạm đỉnh) | Ánh trăng vàng rực rỡ + pháo giấy và sao ăn mừng |

### 6.4 Tầng bánh 3D thật (không dùng khối hộp tự vẽ)

Toàn bộ tầng bánh đang trượt và tầng bánh trên tháp đều dùng **mô hình bánh kem 3D thật (CC0)** (Tiny Treats Baked Goods, Kenney Food Kit, Low Poly Bakery Pack…) được chuẩn hóa tỷ lệ dày đầy đặn, đặt khít hoàn hảo chồng lên nhau. Khi thả lệch hoặc bị phá tầng, các **lát bánh 3D thật** văng ra kèm hạt kem tươi và sao lấp lánh; không đặt nhân vật hay con vật rối mắt bên cạnh tháp.

### 6.5 Nhân vật

| Nhân vật | Mô tả | Nguồn gợi ý |
| --- | --- | --- |
| Chef Bông | Thợ bánh vui tính, đội nón đầu bếp siêu cao, đứng dưới chân tháp, mỗi lần bị phá thì ôm đầu hoảng hốt | Quaternius Ultimate Modular Men + nón tự ghép, hoạt ảnh Mixamo |
| Bà Tám Bánh Mì | Tóc uốn xoăn, khăn rằn, cười ha hả, chống nạnh tinh nghịch | Quaternius Modular Women |
| Bà Ngoại Nội Trợ | Áo bà ba hiền hậu, cầm cây cán bột siêu tốc | Quaternius Modular Women |
| Ông Trưởng Thôn, cô dâu | Xuất hiện đầu buổi, lúc thắng (cắt bánh) và lúc thua (ném dép) | Quaternius |
| Ruồi phi công, chuột đặc vụ, Mèo Hoàng Thượng | Mắt to, biểu cảm phóng đại dễ thương/ngầu (mèo cam đội vương miện) | Quaternius Ultimate Animated Animals, Poly Pizza (CC0) |
| Sầu riêng | Khối cầu gai bốc lửa, tự dựng trong Blender hoặc ProBuilder | Tự làm |
| Đế đặt bánh, quạt trần, lồng bàn, cây tre, khẩu thần công | Đế có trạng thái nguyên / nứt / vỡ; đồ vật low-poly đơn giản | Kenney Furniture Kit, tự dựng ProBuilder |

---

## 7. Âm thanh

- Nhạc nền vui nhộn, nhịp nhanh dần khi đạt trên 80% số tầng mục tiêu, khi đế bánh còn dưới 35% HP, hoặc khi hàng đợi đang dồn căng thẳng.
- Âm mỗi hành động: "ting" khi thả hoàn hảo, "bẹp" khi cắt bánh, "rắc/vỡ" khi đế bánh dính đòn hoặc vỡ, "rầm" khi rơi tầng, ruồi "vo ve", chuột "rộp rộp", mèo "meooo", còi báo động khi sầu riêng đến.
- Giọng loa làng (TTS cục bộ của TikTool qua `POST /api/tts`) đọc tên người xem khi có hiệu ứng bậc 5 trở lên (bật/tắt trong `F10`).

---

## 8. Nguồn tài nguyên miễn phí và ảnh 2D

| Loại | Nguồn | Giấy phép | Dùng cho |
| --- | --- | --- | --- |
| Đồ ăn, bánh, đồ nội thất | **Kenney.nl**: Food Kit, Furniture Kit | CC0 | Trang trí bánh, quầy, lò, đế bánh |
| Nhân vật người | **Quaternius**: Ultimate Modular Men / Women | CC0 | Chef Bông, Bà Tám, Bà Ngoại, Ông Trưởng Thôn |
| Con vật | **Quaternius** Ultimate Animated Animals, **Poly Pizza** (lọc CC0) | CC0 | Mèo Hoàng Thượng, chuột, ruồi |
| Hoạt ảnh | **Mixamo** (tài khoản Adobe free) | Free, dùng thương mại được | Nhân vật nhảy múa, ôm đầu, chống nạnh |
| Hiệu ứng hạt 3D | **Cartoon FX Remaster Free** (Unity Asset Store), Kenney Particle Pack | Asset Store EULA / CC0 | Khói, sao, nổ, kem văng |
| Tween / nảy | **DOTween** (free) | Free | Squash and stretch, thẻ thông báo |
| Dựng hình đơn giản | **ProBuilder** (package Unity) | Unity | Sầu riêng, lồng bàn, thần công, đế bánh |
| Âm thanh | **Kenney Audio** (Impact, Interface), **Freesound** (lọc CC0), **Sonniss GDC Bundle** | CC0 / royalty-free | Hiệu ứng âm |
| Nhạc | **Kevin MacLeod – incompetech.com** (vd. *Monkeys Spinning Monkeys*, *Sneaky Snitch*) | CC-BY 4.0, **phải ghi credit** | Nhạc nền |
| Font | **Be Vietnam Pro**, **Baloo 2** (Google Fonts) | OFL | Chữ tiếng Việt, chữ tượng thanh |
| **Hình ảnh & hiệu ứng 2D** | **Tạo ảnh bằng ChatGPT** (chỉnh tách nền/cỡ trong Photopea) | Tự sở hữu | Khung thẻ thông báo Trái (Giúp) / Phải (Phá), icon 16+ hiệu ứng, chữ tượng thanh 2D ("BẸP!", "BỊCH!", "TOANG!"), icon mạng/đế bánh/cúp, banner thắng/thua, logo |

Quy tắc: kiểm tra lại giấy phép ngay trên trang tải trước khi dùng, ghi mọi asset vào `CREDITS.md`, không dùng asset trả phí hay bản dùng thử.

---

## 9. Công nghệ và kiến trúc

Dùng lại nền của Đại Chiến Xanh Đỏ: Unity `6000.3.29f1`, URP, Mono, `ClientWebSocket`, Newtonsoft JSON, build bằng `BuildScript` dòng lệnh.

### 9.1 Thư mục và dữ liệu

```
Game/BanhCuoi100Tang/
├─ manifest.json          sinh bằng tools/gen-manifest.js từ danh sách hàm ở mục 4
├─ KE_HOACH.md            file này
├─ CREDITS.md
├─ tools/                 gen-manifest.js, test-scenario.js (test tự động với --test-dir)
├─ Build/                 BanhCuoi100Tang.exe (KHÔNG commit, tự build bằng BuildScript)
└─ UnityProject/Assets/_Game/Scripts/
   ├─ Core/      GameBootstrap, GameSettings, GameState, GameEvents, SessionStore,
   │             RoundManager (thắng/thua/mạng/HP đế/số Win âm-dương/nút Tiếp tục)
   ├─ Stack/     StackController (trượt chậm-dễ, thả, cắt sàn 50%), SliceUtil,
   │             TowerModel (danh sách tầng, goalFloors động, HP đế bánh), TowerWobble (nghiêng trang trí)
   ├─ Effects/   EffectQueue (vô tận, cách 1s, chồng nhau, giữ nguyên qua ván mới), IEffect,
   │             Sabotage/*.cs (8 bậc + trừ tầng + đập đế + random),
   │             Help/*.cs (8 bậc + cộng tầng + sửa đế + thêm mạng + random), EffectRegistry (id → class)
   ├─ Net/       TikToolSource (copy từ Đại Chiến, đổi gameId = "wedding-cake-100"),
   │             TtsClient (gọi POST /api/tts của hub), DebugKeySource (F1–F8 phá, Shift+F1–F8 giúp)
   ├─ Camera/    CameraFollow (bám đỉnh, rung khi bị phá, zoom out khi sập/vỡ đế)
   ├─ UI/        Hud, SideNotificationFeed (Trái = Giúp, Phải = Phá), QueueBar, Leaderboard,
   │             EndScreen (có nút Tiếp tục), SettingsMenu (F10)
   ├─ Debug/     DebugHud (IMGUI tạm), TestHook (--test-dir: debug_screenshot, debug_state)
   └─ Editor/    ProjectSetup, BuildScript
```

Dữ liệu chạy trên máy (không commit, giống Đại Chiến Xanh Đỏ):
- `%USERPROFILE%\AppData\LocalLow\TikTool\BanhCuoi100Tang\settings.json`: `goalFloors` (mặc định 100), `targetWins` (mặc định 10, `0` = vô hạn), `baseMaxHp` (mặc định 100), `baseDamagePerOverflowFloor` (mặc định 10), `livesPerRound` (mặc định 3), `queueIntervalSec` (mặc định 1.0), tốc độ trượt, `windowSize` (1080), âm lượng, bật/tắt TTS.
- `%USERPROFILE%\AppData\LocalLow\TikTool\BanhCuoi100Tang\data\YYYY-MM-DD.json`: số Win hiện tại (có thể âm), lịch sử ván, top Phá / top Giúp theo ngày (giữ 30 ngày).

### 9.2 Phím điều khiển và test trong game

| Phím | Việc |
| --- | --- |
| `Space` / Click chuột trái | Thả tầng bánh đang trượt |
| Nút **"Tiếp tục"** (hoặc `Enter`) | Sang ván mới sau khi animation thắng/thua kết thúc |
| `F2` | Ẩn / hiện toàn bộ giao diện |
| `F10` | Menu cài đặt trong game (chỉnh số tầng `goalFloors`, mục tiêu Win `targetWins`, HP đế, tốc độ, âm thanh, TTS) |
| `M` / `N` | Bật / tắt nhạc nền / âm thanh hiệu ứng |
| `Ctrl+R` | Reset ván hiện tại (không đổi số Win) |
| `Ctrl+Shift+R` | Reset số Win buổi live về 0 |
| `F1`–`F8` | Test nhanh 8 hiệu ứng Phá bậc 1–8 |
| `Shift+F1`–`F8` | Test nhanh 8 hiệu ứng Giúp bậc 1–8 |

### 9.3 Luồng một lệnh

```
TikTok LIVE → TikTool (mapping) → ws:8765 → TikToolSource
  → EffectRegistry.Create(action, params, user) → EffectQueue.Enqueue (không giới hạn)
  → (mỗi 1 giây lấy 1 lệnh khi đang playing; nếu đang thắng/thua thì giữ nguyên cho ván sau)
  → IEffect.Play() (chồng lên nhau được): tác động TowerModel/BaseHP/StackController + hình ảnh + âm thanh
  → GameEvents (thông báo Trái/Phải, HUD, camera, TTS, bảng xếp hạng) → gửi command_result + game_state về TikTool
```

- `command_result` trả ngay khi lệnh **vào hàng đợi**, không đợi hiệu ứng chạy xong.
- Mỗi hiệu ứng là một class riêng có `Tier`, `Side` (Phá/Giúp), `Play()`. Thêm hiệu ứng mới chỉ cần thêm một file và đăng ký `id`.

### 9.4 `game_state`

```json
{
  "phase": "playing",
  "wins": -3,
  "targetWins": 10,
  "floor": 47,
  "goalFloors": 100,
  "baseHp": 80,
  "baseMaxHp": 100,
  "lives": 3,
  "queueLength": 128,
  "queuePreview": [{ "id": "pha_meo_hoang_thuong", "side": "pha", "user": "abc" }],
  "topPha": [["abc", 23]],
  "topGiup": [["xyz", 15]],
  "result": null
}
```

- `phase`: `"playing"` | `"win_anim"` | `"lose_anim"` | `"waiting_continue"` | `"session_complete"` | `"paused"`.

### 9.5 Bảng xếp hạng

- **Top phá**: tổng số tầng đã đánh rơi + sát thương đế bánh quy đổi.
- **Top giúp**: tổng số tầng đã cộng + HP đế bánh đã hồi / cú phá đã chặn quy đổi.
- Tính cộng dồn xuyên suốt buổi live (lưu theo ngày), hiện gọn ở đáy khung vuông và hiện chi tiết ở màn tổng kết. Có thể đồng bộ thêm lên bảng tuần qua API `players` của hub (`weeklyBoard`).

### 9.6 Phân việc (Ai làm gì)

Nguyên tắc: **mỗi bên sở hữu một vùng file riêng**, không sửa đè vùng của bên khác.

| Vai trò | Phụ trách | Vùng file / Đầu ra | Tài liệu chi tiết |
| --- | --- | --- | --- |
| **Chủ dự án** | Chốt luật, cân bằng, duyệt hình ảnh, cài mapping quà trong TikTool, chuyển ảnh ChatGPT vào đúng thư mục, duyệt merge PR, phát live thử | `tiktool/data/`, quyết định sản phẩm | File này |
| **Bên code lõi & TikTool** | Khung project Unity, lõi xếp bánh, HP đế bánh, hàng đợi vô tận + đủ hiệu ứng, camera, kết nối TikTool, TTS, `manifest.json`, gắn model 3D & VFX vào scene, test tự động & build `.exe` | `Scripts/{Core, Stack, Effects, Camera, Net, Debug, Editor}`, `Scenes/Main.unity`, `GameAssets.asset`, `manifest.json`, `tools/` | File này |
| **Gemini** | Toàn bộ giao diện thật thay `DebugHud` (HUD `1080×1080`, cột thông báo Trái = Giúp / Phải = Phá, thanh hàng đợi var, `EndScreen` có nút Tiếp tục, chữ tượng thanh 2D, menu `F10`, font tiếng Việt) + tìm & nhập tài nguyên 3D / hoạt ảnh / âm thanh / nhạc miễn phí + ghi `CREDITS.md` | `Scripts/UI/**`, `Assets/_Game/UI/**`, `Resources/UI/**`, `Art/**`, `Audio/**`, `CREDITS.md` (làm trên nhánh riêng) | [BRIEF_GEMINI.md](BRIEF_GEMINI.md) |
| **ChatGPT** | Tạo hình ảnh & hiệu ứng 2D (23 icon hiệu ứng, khung thẻ thông báo Trái/Phải, khung HUD, sticker chữ tượng thanh, texture hạt/bánh, ảnh concept, thumbnail LIVE) + viết câu thông báo, dải hướng dẫn, caption & kịch bản dẫn live. **Không viết code** | Ảnh PNG gửi chủ dự án chép vào `UI/Icons/`, `UI/Sprites/`, `UI/Popups/`, `VFX/Textures/`, `Art/Textures/`, `concept/`, `promo/` + JSON chữ | [BRIEF_CHATGPT.md](BRIEF_CHATGPT.md) |

---

## 10. Lộ trình

| Giai đoạn | Việc | Kết quả |
| --- | --- | --- |
| 0. Khung | Tạo project Unity, copy `TikToolSource`, `BuildScript`, `tools/gen-manifest.js`, sinh `manifest.json` | Game mở được từ TikTool, nhận lệnh test |
| 1. Lõi xếp bánh | Trượt dễ-chậm (bánh to, sàn 50%), thả, cắt, 3 mạng, HP đế bánh, nghiêng trang trí không đổ, `goalFloors` động, số Win âm/dương + `targetWins`, màn thắng/thua có nút Tiếp tục. Dùng khối hộp greybox | Streamer chơi được bản trơn nhiều ván |
| 2. Hàng đợi + bộ hiệu ứng | `EffectQueue` (vô tận, cách 1s, chồng nhau, giữ qua ván mới) + 8 phá + 8 giúp + hàm cộng/trừ tầng, đập/sửa đế, ngẫu nhiên, quản trị `+/-` Win + 4 tương tác chéo dạng greybox. Phím `F1–F8` + `tools/test-scenario.js` | Test tự động đủ hiệu ứng qua TikTool |
| 3. Hình ảnh | Tầng bánh thật (gồm cả bánh chưng trang trí), đế bánh nứt/vỡ, nhân vật, con vật, phông nền theo tỉ lệ % độ cao, ảnh 2D ChatGPT (thông báo Trái/Phải, icon, chữ tượng thanh), hạt | Bản đẹp đầu tiên |
| 4. Âm thanh + UI | Nhạc, âm hiệu ứng, TTS loa làng, HUD gọn khung vuông `1080×1080`, cột thông báo Giúp (trái) / Phá (phải), thanh hàng đợi var, menu `F10`, màn thắng/thua có nút Tiếp tục | Bản live thử |
| 5. Cân bằng | Live thử 2–3 buổi, chỉnh `settings.json` (`goalFloors`, `baseMaxHp`, sát thương tầng dư, `queueIntervalSec`) | Bản phát hành |

---

## 11. Rủi ro

| Rủi ro | Cách xử lý |
| --- | --- |
| Hàng đợi dài hàng trăm/nghìn lệnh gây lag hình ảnh | Hàng đợi logic nhẹ (không giới hạn), còn số hiệu ứng hình ảnh/hạt hiển thị song song (ruồi, mảnh bánh rơi) có object pool và trần hiển thị để giữ 60 FPS |
| Tháp cao bị lỗi vật lý | Tháp tính bằng logic (nghiêng chỉ là trang trí bằng lò xo), chỉ miếng cắt và tầng rơi mới bật rigidbody và tự xóa sau 3 giây |
| Combo quà nhân sai tham số `min`/`max` của hàm ngẫu nhiên | Khai báo `"scale": false` cho `min`/`max` trong `manifest.json` |
| Buổi live dài 4–6 tiếng bị mất tiến độ nếu tắt game | Lưu số Win (cả số âm) và bảng xếp hạng xuống file theo ngày sau mỗi thay đổi |
| Avatar người xem tải chậm | Tải trước và lưu cache, có ảnh mặc định |
| Giống game khác hoặc từ ngữ nhạy cảm | Toàn bộ tên, nhân vật, bối cảnh tự dựng; cấm hoàn toàn từ ngữ body-shaming |

---

## 12. Quyết định đã chốt (không tự ý đổi ngược)

- **Tên game & nhân vật**: **Bánh Cưới 100 Tầng** (`wedding-cake-100`), Chef Bông, Bà Tám Bánh Mì, Bà Ngoại Nội Trợ, Ông Trưởng Thôn. Tuyệt đối không dùng từ ngữ body-shaming trong tên hiệu ứng/nhân vật.
- **Khung hình**: vuông **`1080×1080`** (ghép giữa cam streamer và khung chat trong OBS `1080×1920`).
- **Số tầng & số Win**: `goalFloors` chỉnh được tự do; không giới hạn thời gian; đặt `targetWins` tùy chọn (`0` = vô hạn); thắng `+1 Win`, thua `−1 Win` (cho phép **âm Win** như `−100/10`); có hàm quản trị `+` / `−` Win.
- **Thua & độ khó xếp bánh**: thua khi mất 3 mạng **hoặc** vỡ **HP Đế Đặt Bánh**; miếng bánh to (sàn 50%), gần như không đặt trượt, tốc độ tăng không đáng kể; tháp nghiêng cho đẹp nhưng **tuyệt đối không đổ vì nghiêng**; **không có checkpoint bánh chưng** (bánh chưng chỉ là 1 kiểu trang trí tầng bánh).
- **Nhịp ván & hàng đợi var**: kết ván chạy animation rồi **có nút ấn Tiếp tục** (không tự khởi động); thắng/thua chỉ `+/-` Win và reset hiệu ứng đang chạy trên sân, **giữ nguyên hàng đợi chưa chạy sang ván mới**; mọi hiệu ứng cách nhau **1 giây**, **chồng lên nhau**, **hàng đợi vô tận**, **không có miễn nhiễm**.
- **Hiệu ứng tinh gọn (3 hiệu ứng + 7 quản trị)**: chỉ giữ đúng **`giup_cong_tang`** (`+tầng`), **`pha_tru_tang`** (`−tầng`), và **`pha_quat_tran`** (Quạt trần số 5) cùng 7 hàm quản trị; bỏ toàn bộ thú/nhân vật rời rạc.
- **Bánh 3D thật & sân khấu sạch**: mọi tầng bánh dùng **mô hình bánh 3D thật** (không dùng khối hộp code tự vẽ), mảnh rơi là **lát bánh 3D thật**; camera **chính diện**, trượt ngang **Trái ↔ Phải (chỉ trục X)**, tạm dừng tầng trượt khi bị phá; phông nền **Candy Studio Gradient** sạch gọn đổi màu theo `%` độ cao.
- **Chia phe & mapping**: tính tự động vào Top Phá / Top Giúp theo hiệu ứng người xem kích hoạt; để trống `defaultMappings` cho streamer tự cài trong TikTool.
