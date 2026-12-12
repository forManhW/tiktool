# Phá Live: cài đặt khi live

1. **Game FPS để chế độ Borderless / Windowed Fullscreen** (không dùng Fullscreen độc quyền, nếu không cửa sổ phá bị che).
2. Trong TikTool chọn game **Phá Live** → Start. Một lớp trong suốt phủ lên màn hình chính; chuột/phím vẫn vào game bình thường.
3. Cài mapping quà → hiệu ứng. Hiệu ứng phá tự có thời lượng, xếp hàng chạy lần lượt.
   Phe cứu: action **Khiên** (đặt số giây) và **Xóa … hiệu ứng phá** (đặt số lượng). Chọn "nhân theo số quà" thì tặng nhiều quà một lúc được nhân lên.
4. OBS, chọn **một** trong hai:
   - Dùng **Display Capture** (quay cả màn hình): khán giả thấy hiệu ứng luôn, không cần thêm gì.
   - Dùng **Game Capture**: thêm Browser Source bằng link overlay của phiên live (1920×1080), đặt trên Game Capture. Bản này im lặng, tiếng đã có từ cửa sổ chính qua Desktop Audio.
   Đừng vừa Display Capture vừa Browser Source, sẽ thấy hiệu ứng 2 lần.
5. **Webcam** (mặt nạ, mặt sưng, đá bay xong mặt sưng): thêm một Browser Source nữa bằng link overlay, thêm `&cam=1` vào cuối link, đặt trên nguồn webcam và kéo cho trùng khung webcam.
   Mặt nạ lệch thì thêm vào link: `&matX=0.5` (ngang, 0 = mép trái, 1 = mép phải), `&matY=0.42` (dọc, 0 = mép trên), `&matCo=0.45` (mặt cao bằng bao nhiêu phần khung). Bấm Test mặt nạ trong TikTool để chỉnh tới khi vừa.

**Thử hiệu ứng:** chỉ thử bằng TikTool. Start game Phá Live, tạo mapping cho hiệu ứng muốn thử, bấm nút **Test** của mapping đó trong TikTool. Không có nút bấm hay phím tắt nào trên màn hình live.

**Bàn phím và chuột:** khi Phá Live chạy, TikTool bật một chương trình nhỏ (`nghe-phim.exe`) để biết streamer nhấn Space, gõ phím, click hay di chuột. Chương trình này chỉ nghe, không chặn phím, không ghi lại, không gửi đi đâu, và tự tắt khi đóng Phá Live. Cần thử trước với game hay chơi để chắc anti-cheat không kêu.

**Khảo sát bắt buộc** là ô bấm được thật: streamer phải đưa chuột thật vào bấm "Có". Ô nằm lệch về một góc, không đè tâm ngắm, nên trong game bắn súng (con trỏ bị giữ ở giữa) streamer phải nhả chuột ra (Esc mở menu game, hoặc Alt) rồi mới bấm được. Cửa sổ phủ chỉ nhận chuột khi con trỏ nằm trên ô; ngoài ô, chuột vẫn bấm xuyên xuống game, game không mất focus.

**Hiệu ứng tương tác** (xích, khủng long, ổ khóa, gián, mạng nhện, khảo sát) không giới hạn thời gian: streamer làm đủ mức mới hết, trong lúc đó các hiệu ứng khác phải chờ. Mức này chỉnh ngay trong ô gắn quà của TikTool (vd. "Số lần nhấn Space" = 30). Nếu bộ nghe phím không chạy (thiếu `nghe-phim.exe`, game chặn) thì hiệu ứng sẽ kẹt: dùng quà phe cứu (xóa hiệu ứng / khiên) hoặc bấm Test hành động cứu trong TikTool để gỡ.

**OBS cho hiệu ứng tương tác** (xích, khủng long, ổ khóa, gián, mạng nhện): nên dùng **Display Capture**. Bản Browser Source không nhận phím, nên khán giả sẽ không thấy thanh phá xích tăng lên.

**Máy dev:** chạy `npm run build:nghe-phim` một lần để có `vendor/nghe-phim/nghe-phim.exe`. Bộ cài (`npm run dist`) tự build.
