# Phá Live: cài đặt khi live

1. **Game FPS để chế độ Borderless / Windowed Fullscreen** (không dùng Fullscreen độc quyền, nếu không cửa sổ phá bị che).
2. Trong TikTool chọn game **Phá Live** → Start. Một lớp trong suốt phủ lên màn hình chính; chuột/phím vẫn vào game bình thường.
3. Cài mapping quà → hiệu ứng. Hiệu ứng phá tự có thời lượng, xếp hàng chạy lần lượt.
   Phe cứu: action **Khiên** (đặt số giây) và **Xóa … hiệu ứng phá** (đặt số lượng). Chọn "nhân theo số quà" thì tặng nhiều quà một lúc được nhân lên.
4. OBS, chọn **một** trong hai:
   - Dùng **Display Capture** (quay cả màn hình): khán giả thấy hiệu ứng luôn, không cần thêm gì.
   - Dùng **Game Capture**: thêm Browser Source bằng link overlay của phiên live (1920×1080), đặt trên Game Capture. Bản này im lặng, tiếng đã có từ cửa sổ chính qua Desktop Audio.
   Đừng vừa Display Capture vừa Browser Source, sẽ thấy hiệu ứng 2 lần.
5. **Webcam** (mặt nạ, mặt sưng): thêm một Browser Source nữa bằng link overlay, thêm `&cam=1` vào cuối link, kéo cho trùng khung webcam. (Phần này chưa làm xong.)

**Thử hiệu ứng:** chỉ thử bằng TikTool. Start game Phá Live, tạo mapping cho hiệu ứng muốn thử, bấm nút **Test** của mapping đó trong TikTool. Không có nút bấm hay phím tắt nào trên màn hình live.
