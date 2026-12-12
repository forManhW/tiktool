# Giao việc Antigravity: code hiệu ứng Phá Live

Chủ dự án giao **từng file một**, theo thứ tự dưới đây: dán phần "Luật chung" cùng phần của file đó.
Chỉ giao GĐ2 khi Claude đã báo xong bộ nghe phím/chuột, `ctx.videoTachNen` và `ctx.webcam`.

---

## Luật chung (dán kèm mọi task)

> Repo `D:\DuAnCaNhan\TikTool`. Game **Phá Live** ở `Game/PhaLive/`: lớp trong suốt phủ lên game bắn súng của streamer, khán giả tặng quà thì hiện hiệu ứng phá.
>
> Trước khi code, đọc:
> 1. `Game/PhaLive/KE_HOACH.md` (luật, danh sách hiệu ứng).
> 2. Chú thích đầu file `Game/PhaLive/src/core.js`: cách đăng ký hiệu ứng và mọi hàm của `ctx`.
> 3. Hai file mẫu: `Game/PhaLive/effects/suong-mu.js` và `Game/PhaLive/effects/ruoi.js`.
>
> Quy định:
> - **Chỉ tạo đúng file được giao** trong `Game/PhaLive/effects/`. Không sửa file khác: `index.html` và `manifest.json` đã nối sẵn, `src/` là của Claude.
> - Đăng ký bằng `PhaLive.register({ id, ten, icon, giay, start(ctx) })`. `id` và `giay` phải đúng như trong task.
> - **Thời lượng do lõi quản lý**: không tự hẹn giờ kết thúc. Muốn kết thúc sớm (tương tác xong) thì gọi `ctx.ketThucSom()`.
> - Mọi phần tử gắn vào `ctx.layer`. Hẹn giờ dùng `ctx.after`, `ctx.every`, `ctx.frame` để lõi tự dọn. Có âm thanh thì tắt trong `stop()`.
> - Kích thước tính theo `ctx.h()` / `ctx.w()` để đúng mọi độ phân giải. Tâm ngắm là `ctx.center()`.
> - Ảnh: `ctx.anh("ten.png")` (ảnh nằm ở `Game/PhaLive/assets/`). **Ảnh có thể chưa có**: gắn `onerror` để vẽ tạm bằng CSS/SVG/emoji, hiệu ứng vẫn chạy được.
> - Âm thanh: `ctx.audio()` trả AudioContext để tự tạo tiếng bằng WebAudio (âm lượng nhỏ). Trả `null` thì im lặng.
> - Không dùng thư viện ngoài, không tải gì từ mạng, không cookie/localStorage.
> - Máy chạy live yếu (GTX 1660, có khi máy quán net): tối đa 1 canvas toàn màn hình, không blur to trên cả màn hình mỗi khung hình.
> - Chữ hiện trên màn hình bằng **tiếng Việt có dấu**, giọng hài, không chửi tục.
> - **Không có nút bấm hay phím tắt trên màn hình.** Streamer không bấm được gì vào lớp phủ (chuột bấm xuyên qua).
>
> **Cách thử (chỉ qua TikTool):**
> 1. `npm run desktop` (muốn xem console thì chạy PowerShell `$env:TIKTOOL_DEVTOOLS=1; npm run desktop`, cửa sổ phủ sẽ tự mở DevTools).
> 2. Chọn game Phá Live → Start.
> 3. Tạo mapping (quà bất kỳ → hiệu ứng của bạn).
> 4. Bấm **Test** trên mapping đó.
>
> **Git:** làm trên nhánh `agy/pha-live-hieu-ung` (tạo từ `main` nếu chưa có). Mỗi file một commit, đứng tên `forManhW`, **không** thêm `Co-Authored-By`, không ghi tên AI. **Không push, không merge vào `main`.** Chủ dự án duyệt.
>
> Console sẽ có vài lỗi 404 của các file hiệu ứng chưa ai làm: bình thường, bỏ qua.
>
> **Xong** = hiệu ứng chạy đúng thời lượng, không lỗi console của file mình, hết giờ thì biến mất sạch, đã commit trên nhánh.

---

## GĐ1: không cần nghe phím (giao ngay)

### 1. `effects/nhieu-tv.js`: id `nhieu_tv`, giay 5, icon 📺, tên "Nhiễu sóng TV"
- Một canvas phủ toàn màn hình, nhiễu hạt đen trắng kiểu TV mất sóng, **độ đục khoảng 70%** để vẫn lờ mờ thấy game.
- Vẽ ở độ phân giải thấp (khoảng 1/4) rồi phóng to cho nhẹ máy.
- Thỉnh thoảng có dải sáng ngang chạy từ trên xuống. Góc trên trái có chữ "MẤT SÓNG" nhấp nháy, kiểu chữ TV cũ.
- Tiếng rè trắng (white noise qua lọc) nhỏ, tắt trong `stop()`.

### 2. `effects/be-xiu.js`: id `be_xiu`, giay 5, icon 🔍, tên "Màn hình bé xíu"
- Viền đen bóp từ 4 mép vào trong 0,8s, chừa một khung chữ nhật 16:9 ở giữa, rộng khoảng 30% màn hình.
- Viền khung có bo góc và hiệu ứng TV cũ (vạch quét mờ).
- Khung hơi trôi nhẹ quanh tâm. Lúc `stop()` thì viền nở ra.
- Viền là div đen dày hoặc box-shadow khổng lồ, không phải canvas.

### 3. `effects/ma-doc.js`: id `ma_doc`, giay 5, icon 🦠, tên "Mã độc giả"
- Cứ 0,25–0,45s bật thêm một cửa sổ lỗi hoạt hình ở vị trí ngẫu nhiên (có thể đè cả tâm), tối đa 14 cửa sổ.
- Mỗi cửa sổ nảy vào kèm tiếng "bíp" lỗi vui.
- Ảnh: khung `khung-cua-so.png`, một trong `virus-1/2/3.png` ở góc.
- Chưa có ảnh thì vẽ khung bằng CSS: thanh tiêu đề vàng chanh, nút X đỏ, bo góc.
- Chữ lấy ngẫu nhiên từ danh sách (tự thêm cho đủ khoảng 20 câu cùng kiểu):
  - "Phát hiện kỹ năng quá yếu"
  - "Tâm ngắm bị cận 8 độ"
  - "Đã gửi clip thua cho mẹ bạn"
  - "RAM của bạn đang ngủ trưa"
  - "Cập nhật trình độ: THẤT BẠI"
  - "Phát hiện 99+ con gà trong máy"
  - "Tay bạn đang chạy chế độ tiết kiệm pin"
- Phải trông rõ là đùa: hoạt hình, méo mó, không giống hộp thoại Windows thật.

### 4. `effects/khao-sat.js`: id `khao_sat`, giay 5, icon 🐔, tên "Khảo sát bắt buộc"
- Bảng giữa màn hình, rộng khoảng 40%, dùng `khung-cua-so.png` (chưa có thì CSS).
- Tiêu đề "KHẢO SÁT BẮT BUỘC". Câu hỏi "Bạn có thấy mình gà không?". Hai nút "Có" và "Có, rất gà".
- Khoảng giây 2–3: một con trỏ chuột giả bay vào bấm một nút, nút lún xuống. Hiện "Cảm ơn bạn đã thành thật 🐔" kèm dấu tích, rồi giữ đến hết.

### 5. `effects/afk.js`: id `afk`, giay 15, icon 💤, tên "Bị bắt AFK"
- Nền tối mờ khoảng 85% phủ toàn màn hình.
- Chữ **AFK** rất to giữa màn. Dưới là "STREAMER ĐANG AFK".
- Vòng tròn loading quay đều. **Số giây đếm ngược** lấy từ `ctx.conLai()`.
- Không ghi "đùa thôi".

---

## GĐ2: cần nghe phím/chuột, video, webcam (giao khi Claude báo xong)

Các hàm có sẵn (xem chú thích đầu `src/core.js`):
- `ctx.onKey(fn(phim))`, `ctx.onClick(fn())`: chỉ nghe, game vẫn nhận phím như thường.
- `ctx.videoTachNen(ten)`: phát video nền xanh trong `assets/`, trả phần tử đã tách nền.
- `ctx.webcam(id)`: bật hiệu ứng webcam.

### 6. `effects/mat-mang.js`: id `mat_mang`, giay 15, icon 📡, tên "Mất mạng"
- **0–1,5s:** màn hình xám "Không có kết nối Internet", biểu tượng wifi gạch chéo, kiểu hoạt hình.
- **Sau đó: trò khủng long** ở dải giữa màn hình (cao khoảng 30%).
  - Khủng long (`khung-long-chay-1/2.png`, `khung-long-nhay.png`) chạy tại chỗ, xương rồng (`xuong-rong.png`) chạy tới từ phải.
  - Streamer nhấn **Space** (`ctx.onKey`) thì nhảy.
  - Góc hiện "Qua 3/5". Đụng xương rồng thì khủng long choáng 0,5s, đếm về 0.
  - Qua đủ 5 cái thì hiện "CÓ MẠNG LẠI RỒI!" 1s rồi `ctx.ketThucSom()`.
- **Hình phải tự vẽ**, không chép hình khủng long của Chrome.

### 7. `effects/o-khoa.js`: id `o_khoa`, giay 15, icon 🔒, tên "Ổ khóa"
- Ổ khóa to giữa màn (`o-khoa.png`). Phía trên ghi "Gõ mã để mở khóa:".
- Mã ngẫu nhiên: 50% là 4 số, 50% là một chữ trong danh sách "TOIGA", "XINLOI", "NGUQUA", "BOTAY", "CUUTOI".
- Streamer gõ phím (`ctx.onKey`), các ô hiện ký tự đã gõ.
- Gõ sai thì rung đỏ và xóa. Gõ đúng thì ổ khóa bật mở, tiếng "cạch", rồi `ctx.ketThucSom()`.
- Hết giờ thì tự mở.

### 8. `effects/xich.js`: id `xich`, giay 10, icon ⛓️, tên "Bị xích"
- Hai sợi xích (`xich.png` lặp ngang) bắt chéo hình X qua màn hình, ổ khóa móc (`o-khoa-moc.png`) ở giữa.
- Thanh "Nhấn SPACE để phá xích!" có thanh tiến độ: mỗi lần Space +6%, tự tụt 10%/giây.
- Đầy thanh thì xích đứt văng ra hai bên, tiếng "keng", rồi `ctx.ketThucSom()`.

### 9. `effects/gian.js`: id `gian`, giay 10, icon 🪳, tên "Gián bò"
- Mở đầu: `ctx.videoTachNen("gian-to.mp4")` bò ngang màn.
- Sau đó 3 gián nhỏ (`gian-nho-1/2.png` đổi khung để bò) chạy lung tung.
- Mỗi lần click (`ctx.onClick`; game bắn súng ngắm ở giữa): con **gần tâm nhất** bị đập, để lại `vet-gian.png`, và 2 con nhỏ hơn chạy ra. Tối đa 15 con.

### 10. `effects/da-bay.js`: id `da_bay`, giay 2, icon 🦶, tên "Đá bay"
- Phát `ctx.videoTachNen("da-bay.mp4")` toàn màn.
- Lúc bàn chân phủ màn (gần cuối): rung cả lớp, tiếng "bốp", rồi gọi `ctx.webcam("mat_sung")`.
