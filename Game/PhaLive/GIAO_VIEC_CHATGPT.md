# Giao việc ChatGPT: ảnh và video cho Phá Live

Chủ dự án dán từng phần dưới đây cho ChatGPT. Kết quả lưu vào:
- Ảnh: `Game/PhaLive/raw/anh/<tên file>`
- Video: `Game/PhaLive/raw/video/<tên file>`

Duyệt xong thì chép ảnh sang `Game/PhaLive/assets/`, **giữ nguyên tên file**. Code đã gọi sẵn đúng các tên này.

---

## Đoạn mở đầu (dán một lần đầu cuộc trò chuyện)

> Mình làm hiệu ứng "phá" cho livestream game bắn súng: khán giả tặng quà thì hình hoạt hình hiện đè lên màn hình streamer. Mọi ảnh trong cuộc trò chuyện này theo cùng một phong cách:
> **hoạt hình 3D kiểu đồ chơi nhựa bóng, màu tươi, viền rõ, khối đơn giản, vui nhộn, không ghê.**
> Ảnh PNG **nền trong suốt**, chỉ một vật thể, nhìn thẳng, không bóng đổ ra nền, không chữ (trừ khi mình yêu cầu), không logo, không giống nhân vật hay thương hiệu có thật.
> Mỗi lần mình gửi một yêu cầu, bạn trả đúng 1 ảnh, đặt tên file như mình ghi.

---

## Ảnh (PNG nền trong suốt)

| Tên file | Kích thước | Yêu cầu |
|---|---|---|
| `ruoi.png` | 256×256 | Con ruồi nhìn từ trên xuống, đầu hướng lên, cánh xòe, mắt đỏ to, mặt hơi tinh nghịch |
| `khung-cua-so.png` | 1024×640 | Khung cửa sổ máy tính **hoạt hình, méo mó, vui nhộn** (không giống Windows hay Mac thật): thanh tiêu đề màu vàng chanh, nút X đỏ to, góc bo tròn, phần giữa là vùng trắng trống để điền chữ sau |
| `virus-1.png` | 256×256 | Con virus hoạt hình tròn có gai, màu xanh lá, cười nhăn nhở, lè lưỡi |
| `virus-2.png` | 256×256 | Con bọ máy tính hoạt hình màu tím, đeo kính râm, khoanh tay |
| `virus-3.png` | 256×256 | Con virus màu cam, mặt hề, cầm cờ trắng ghi chữ "GÀ" |
| `o-khoa.png` | 768×768 | Ổ khóa số to kiểu két sắt, thân vàng đồng, có **4 ô số trống** ở giữa (để code điền số), móc khóa phía trên |
| `xich.png` | 1024×128 | Một đoạn xích sắt nằm ngang, mắt xích to, **nối liền được khi ghép hai đầu** (lặp ngang) |
| `o-khoa-moc.png` | 384×384 | Ổ khóa móc to bằng sắt, có mặt cười ngạo nghễ |
| `mang-nhen-1.png` | 1920×1080 | Mạng nhện **giăng kín cả khung**, trắng bạc, dày, có vài con nhện nhỏ dễ thương |
| `mang-nhen-2.png` | 1920×1080 | Cùng mạng nhện trên nhưng **rách khoảng một nửa** |
| `mang-nhen-3.png` | 1920×1080 | Cùng mạng nhện trên, **chỉ còn vài sợi** ở các góc |
| `gie-lau.png` | 384×384 | Cái giẻ lau vải màu xanh dương, nhăn nhúm, hơi bẩn |
| `gian-nho-1.png`, `gian-nho-2.png` | 192×192 | Con gián nhỏ nhìn từ trên xuống, đầu hướng lên. Hai ảnh là 2 tư thế chân khác nhau để làm chuyển động bò |
| `vet-gian.png` | 256×256 | Vết gián bị đập bẹp, kiểu hoạt hình (sao choáng nhỏ xung quanh), không ghê |
| `khung-long-chay-1.png`, `khung-long-chay-2.png` | 256×256 | Khủng long hoạt hình **tự thiết kế** (không giống khủng long của Chrome), nhìn ngang, hướng sang phải, 2 tư thế chân đang chạy |
| `khung-long-nhay.png` | 256×256 | Cùng khủng long đó, đang nhảy, hai chân co |
| `xuong-rong.png` | 192×256 | Cây xương rồng hoạt hình, mặt cáu |
| `mat-na-heo.png` | 512×512 | Mặt nạ đầu heo hồng nhìn thẳng, **lỗ mắt trong suốt**, vừa khít một khuôn mặt người |
| `mat-na-khi.png` | 512×512 | Mặt nạ mặt khỉ nhìn thẳng, lỗ mắt trong suốt |
| `mat-na-he.png` | 512×512 | Mặt nạ hề: mũi đỏ, tóc xù màu, lỗ mắt trong suốt |
| `mat-na-kinh-rau.png` | 512×512 | Kính đen to + mũi giả + ria mép rậm (kiểu đồ hóa trang) |
| `u-sung.png` | 256×256 | Cục u sưng đỏ trên trán, bóng loáng, có băng dán chữ thập dán chéo |
| `mat-bam.png` | 256×256 | Vết bầm tím quanh một con mắt (chỉ vết bầm, giữa trong suốt) |
| `bang-dan.png` | 256×128 | Miếng băng cá nhân màu da dán chéo |
| `sao-quay.png` | 512×256 | Vòng sao vàng và chim nhỏ bay vòng (kiểu choáng trong phim hoạt hình), nhìn hơi nghiêng |

---

## Video (dùng ChatGPT/Sora hoặc công cụ video khác)

Quy ước: **nền xanh lá đặc #00FF00**, máy quay đứng yên, không bóng đổ lên nền, 16:9, 1080p, MP4. Phong cách giống ảnh ở trên. Prompt viết tiếng Anh cho công cụ hiểu tốt hơn.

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

- **Ảnh lệch phong cách:** yêu cầu "vẽ lại cùng phong cách với ảnh `<tên ảnh đã duyệt>`" và đính kèm ảnh đó.
- **Ảnh không trong suốt thật** (nền caro trắng xám bị vẽ vào ảnh): bắt vẽ lại.
- **Video có nền không đều màu hoặc máy quay rung:** tạo lại, vì tách nền sẽ bị lem.
