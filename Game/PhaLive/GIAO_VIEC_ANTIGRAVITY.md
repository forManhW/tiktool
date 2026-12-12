# Giao việc Antigravity: video cho Phá Live

Antigravity **chỉ làm video** (code hiệu ứng do Claude làm, ảnh do ChatGPT làm). Đợi Antigravity có limit lại rồi giao.

Kết quả lưu vào `Game/PhaLive/raw/video/<tên file>`. Chủ dự án duyệt xong, Claude nối vào game: tách nền xanh ngay trong trang, không cần ffmpeg.

Trong lúc chờ video, các hiệu ứng dùng hình vẽ tạm bằng code, live vẫn chạy được:
- `nem_cut`: emoji 💩 bay vào rồi bẹt ra.
- `gian`: gián vẽ tạm.
- `da_bay`: bàn chân vẽ tạm.

## Video

Quy ước: **nền xanh lá đặc #00FF00**, máy quay đứng yên, không bóng đổ lên nền, 16:9, 1080p, MP4. Phong cách giống bộ ảnh ChatGPT (hoạt hình 3D kiểu đồ chơi nhựa bóng). Prompt viết tiếng Anh cho công cụ hiểu tốt hơn.

Đoạn đầu chung (dán trước mỗi prompt):
> Stylized 3D cartoon, glossy plastic toy look, bright saturated colors, clean edges. Solid pure green background (#00FF00), no shadows on background, static locked-off camera, no camera movement, 16:9, 1080p.

**`cut.mp4`** (2 giây)
> 2 seconds. A cartoon swirl-shaped brown poop emoji with a goofy face flies in fast from the far right edge, spinning, and slams flat against the camera lens in the center of the frame as if hitting glass. It splats into a flat brown blob, then starts dripping downward in thick streaks. Comedic, not realistic, no gore.

**`gian-to.mp4`** (4 giây)
> 4 seconds. A giant cartoon cockroach, as tall as half the frame, scuttles from the left edge to the right edge across the middle of the frame, legs moving fast, antennae waving, cheeky expression. Side view. It fully exits on the right at the end.

**`da-bay.mp4`** (2 giây)
> 2 seconds. A skinny cartoon man in a white tank top and shorts sprints toward the camera from deep in the background, leaps, and performs a flying kick straight at the viewer. His foot grows to fill the whole frame at the moment of impact; the clip ends on the sole of the foot covering the screen. Original character, comedic.

---

## Khi duyệt

- **Nền không đều màu, có bóng đổ lên nền, hoặc máy quay rung:** tạo lại, vì tách nền sẽ bị lem.
- **Nhân vật lệch phong cách so với ảnh ChatGPT đã duyệt:** đính kèm 1–2 ảnh đã duyệt làm mẫu rồi tạo lại.
