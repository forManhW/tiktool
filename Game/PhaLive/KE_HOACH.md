# Phá Live: kế hoạch chốt

Chốt ngày 2026-12-12. Khán giả tặng quà để phá streamer đang chơi game bắn súng (game ngoài, không phải game của mình).

Giao việc chi tiết:
- ChatGPT (ảnh, video): [GIAO_VIEC_CHATGPT.md](GIAO_VIEC_CHATGPT.md)
- Antigravity (code hiệu ứng): [GIAO_VIEC_ANTIGRAVITY.md](GIAO_VIEC_ANTIGRAVITY.md)

## 1. Cách hoạt động

- TikTool mở một **lớp trong suốt phủ màn hình chính**, luôn nằm trên game. Chuột và phím vẫn vào game bình thường. Game phải để chế độ **Borderless / Windowed fullscreen**.
- Hiệu ứng **che mắt streamer thật**. Khán giả thấy qua OBS (Display Capture, hoặc Browser Source link overlay).
- Bàn phím và chuột của streamer chỉ được **nghe** (đếm Space, đếm click, đo độ di chuột), không bao giờ chặn hay đổi phím.
- **Không có nút bấm hay phím tắt nào trên màn hình.** Mọi điều khiển và mọi lần thử đều qua TikTool: tạo mapping rồi bấm **Test**.

## 2. Luật quà

- Mọi hiệu ứng phá xếp **một hàng**, chạy lần lượt từng cái, cùng loại hay khác loại cũng vậy. Không combo, không cộng dồn. Tặng 5 quà một lúc thì xếp 5 lượt.
- **Thời lượng** do hiệu ứng tự quy định. Streamer chỉ chọn quà nào ra hiệu ứng nào:
  - Nhỏ: 1–2 giây.
  - Vừa: khoảng 5 giây.
  - Tương tác và AFK: 10–15 giây.
- **Phe cứu streamer.** Quà nào và con số bao nhiêu do streamer đặt trong TikTool:
  1. **Khiên … giây:** xóa ngay hiệu ứng đang chạy và cả hàng chờ. Trong số giây đó, hiệu ứng phá mới tới cũng bị xóa.
  2. **Xóa … hiệu ứng:** xóa cái đang chạy trước, rồi tới đầu hàng chờ, không phân biệt lớn nhỏ.
- Mọi hiệu ứng hiện tên người tặng. Hiệu ứng bị khiên chặn cũng hiện "🛡️ Chặn: … của A". Góc phải màn hình hiện thời gian khiên còn lại và số lượt đang chờ.

## 3. Danh sách hiệu ứng chốt

Hàng chính (trên màn hình streamer):

| # | id | Hiệu ứng | Thời lượng | Cần nghe phím/chuột | Ảnh/video (ChatGPT) | Ai code | Trạng thái |
|---|---|---|---|---|---|---|---|
| 1 | `nem_cut` | Ném cứt: bay vào, vỡ bẹt, chảy xuống | 2s | | video `cut` | Claude | ✅ bản vẽ tạm, chờ video |
| 2 | `ruoi` | Đàn ruồi bu, một con đậu tâm ngắm | 5s | | (tùy chọn) | Claude | ✅ xong |
| 3 | `nhieu_tv` | Nhiễu sóng TV + tiếng rè | 5s | | | Antigravity GĐ1 | |
| 5 | `be_xiu` | Màn hình bé xíu: viền đen bóp vào giữa | 5s | | | Antigravity GĐ1 | |
| 6 | `mat_mang` | Mất mạng → trò khủng long, nhấn Space nhảy qua 5 chướng ngại thì hết | 15s | Space | khủng long, xương rồng | Antigravity GĐ2 | |
| 7 | `ma_doc` | Mã độc giả: cửa sổ lỗi hoạt hình bật liên tục, chữ ngớ ngẩn | 5s | | khung cửa sổ, virus | Antigravity GĐ1 | |
| 8 | `khao_sat` | "Bạn có thấy mình gà không?" hai nút đều là Có | 5s | | (dùng chung khung cửa sổ) | Antigravity GĐ1 | |
| 9 | `o_khoa` | Ổ khóa bắt gõ mã (số hoặc chữ), gõ đúng thì mở sớm | 15s | phím chữ/số | ổ khóa | Antigravity GĐ2 | |
| 10 | `xich` | Bị xích, nhấn Space liên tục để phá | 10s | Space | xích, ổ khóa móc | Antigravity GĐ2 | |
| 11 | `mang_nhen` | Mạng nhện giăng kín, streamer di chuột để giẻ lau sạch | 15s | độ di chuột | mạng nhện, giẻ lau | Claude | thử trên game thật; không ổn thì bỏ |
| 14 | `gian` | Gián to bò ngang, click đập thì đẻ thêm gián nhỏ | 10s | click | video `gian-to`, gián nhỏ | Antigravity GĐ2 | |
| 15 | `suong_mu` | Sương mù, chỉ chừa vòng quanh tâm | 5s | | | Claude | ✅ xong |
| 16 | `afk` | Màn hình chữ AFK, vòng loading quay, đếm ngược | 15s | | | Antigravity GĐ1 | |
| 17 | `tan_the` | Tận thế: mưa cứt + gián + sương mù + cửa sổ lỗi | 15s | | (dùng lại) | Claude GĐ3 | |
| 19 | `da_bay` | Đá bay vào màn hình, xong thì mặt streamer trên webcam sưng lên | 2s | | video `da-bay` | Antigravity GĐ2 | |

Webcam (chỉ hiện ở Browser Source webcam trong OBS, chạy riêng, không chiếm hàng chính):

| id | Hiệu ứng | Thời lượng | Ảnh (ChatGPT) | Ai code |
|---|---|---|---|---|
| `mat_na` | Dán mặt nạ lên mặt streamer | 15s | mặt nạ | Claude |
| `mat_sung` | Mặt sưng: u đỏ, mắt bầm, băng dán, sao quay quanh đầu. Tự bật sau `da_bay`, cũng tặng riêng được | 10s | u, mắt bầm, băng dán, sao | Claude |

Webcam làm cách đơn giản: streamer kéo Browser Source `&cam=1` cho trùng khung webcam trong OBS. Hiệu ứng đặt ở giữa khung, chỗ mặt thường ngồi. Không cài plugin OBS, hợp máy quán net. Nếu lệch nhiều mới tính tới dò mặt tự động.

**Đã bỏ:**
- #12 Mèo đuổi chuột, #13 Khỉ cướp tâm, #18 Coffin Dance.
- Mọi hiệu ứng nghĩ thêm, trừ mặt nạ webcam.
- Combo, cộng dồn, thanh Hỗn Loạn.
- Phím khẩn cấp và trang nút bấm.

**Để sau:** #4 Lộn ngược. Phải điều khiển OBS (obs-websocket), và chỉ khán giả thấy, streamer không bị ảnh hưởng.

## 4. Chia thư mục (mỗi bên một chỗ, không đụng nhau)

| Ai | Được sửa | Không được sửa |
|---|---|---|
| **Claude** | `src/**`, `effects/cam/**`, `effects/mang-nhen.js`, `effects/tan-the.js`, `effects/nem-cut.js`, `effects/ruoi.js`, `effects/suong-mu.js`, `index.html`, `manifest.json`, `assets/**` (đổi video), `desktop.js`, `server.js` | |
| **Antigravity** | Chỉ các file hiệu ứng được giao trong `effects/` (xem file giao việc) | Mọi thứ khác. `index.html` và `manifest.json` đã nối sẵn |
| **ChatGPT** | Không sửa repo. Ảnh và video do chủ dự án lưu vào `raw/anh/`, `raw/video/` | |
| **Chủ dự án** | Duyệt `raw/` → chép ảnh đạt sang `assets/` đúng tên | |

Video nền xanh từ `raw/video/` do Claude nối vào: tách nền ngay trong trang bằng `ctx.videoTachNen`, không cần ffmpeg.

## 5. Các giai đoạn

**GĐ1 (làm song song ngay):**
- **ChatGPT:** toàn bộ ảnh và video.
- **Antigravity:** `nhieu-tv`, `be-xiu`, `ma-doc`, `khao-sat`, `afk`. Không cần nghe phím.
- **Claude:**
  - Bộ nghe phím/chuột (`ctx.onKey`, `ctx.onClick`, `ctx.onMouse`; khung đã có sẵn, chưa bắn sự kiện).
  - `ctx.videoTachNen(ten)` phát video nền xanh trong suốt.
  - `ctx.webcam(id)` và Browser Source webcam (`&cam=1`).
  - Hai hiệu ứng webcam.

**GĐ2 (sau khi Claude báo xong GĐ1):**
- **Antigravity:** `mat-mang`, `o-khoa`, `xich`, `gian`, `da-bay`.
- **Claude:** `mang-nhen` (giẻ lau), thay `nem-cut` bằng video.

**GĐ3:**
- **Claude:** `tan-the`, duyệt và gộp nhánh Antigravity.
- **Thử ở quán net trên game FPS thật:** borderless, anti-cheat, độ giật.

## 6. Rủi ro cần thử

- **Game để Fullscreen độc quyền** thì lớp phủ bị che. Bắt buộc Borderless.
- **Anti-cheat:** chỉ nghe phím/chuột thụ động, giống Discord hay OBS. Vẫn phải thử với game streamer hay chơi.
- **#11 giẻ lau:** game FPS khóa con trỏ. Phải đọc độ di chuột thô (Raw Input) từ chương trình chạy nền. Làm được về lý thuyết, nhưng phải thử trên game thật. Không ổn thì bỏ #11.
- **Khủng long (#6):** tự vẽ nhân vật riêng, không chép hình trò khủng long của Chrome.
