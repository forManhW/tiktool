# Phá Live: kế hoạch chốt

Chốt ngày 2026-12-12. Khán giả tặng quà để phá streamer đang chơi game bắn súng (game ngoài, không phải game của mình).

Phân công (đổi ngày 2026-12-12, vì Antigravity hết limit tuần):
- **Claude: toàn bộ code.**
- **ChatGPT: ảnh** → [GIAO_VIEC_CHATGPT.md](GIAO_VIEC_CHATGPT.md)
- **Antigravity: chỉ video**, khi có limit lại → [GIAO_VIEC_ANTIGRAVITY.md](GIAO_VIEC_ANTIGRAVITY.md)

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

| # | id | Hiệu ứng | Thời lượng | Cần nghe phím/chuột | Ảnh (ChatGPT) / video (Antigravity) | Trạng thái |
|---|---|---|---|---|---|---|
| 1 | `nem_cut` | Ném cứt: bay vào, vỡ bẹt, chảy xuống | 2s | | video `cut` | ✅ có `cut.mp4` thì tự phát video, chưa có thì vẽ bằng code |
| 2 | `ruoi` | Đàn ruồi bu, một con đậu tâm ngắm | 5s | | `ruoi.png` (đã có, chờ duyệt) | ✅ xong |
| 3 | `nhieu_tv` | Nhiễu sóng TV + tiếng rè | 5s | | | ✅ xong |
| 5 | `be_xiu` | Màn hình bé xíu: viền đen bóp vào giữa | 5s | | | ✅ xong |
| 6 | `mat_mang` | Mất mạng → trò khủng long, nhấn Space nhảy qua đủ số cây thì hết | tới khi xong | Space | khủng long, xương rồng | ✅ số cây chỉnh trong TikTool (mặc định 5); đụng thì choáng, trừ 1 |
| 7 | `ma_doc` | Mã độc giả: cửa sổ lỗi bật dồn dập, phủ kín màn hình trong ~2 giây | 5s | | khung cửa sổ, virus | ✅ một hình cửa sổ (khung + virus + 1 dòng chữ) vẽ sẵn rồi đóng dấu 45 cái/giây lên canvas |
| 8 | `khao_sat` | "Bạn có thấy mình gà không?" ô bấm được THẬT, nút Không né chuột | tới khi bấm | chuột thật | | ✅ cửa sổ phủ chỉ nhận chuột khi con trỏ nằm trên ô (core/vung-click.js); đã thử bằng chuột thật trên cửa sổ phủ |
| 9 | `o_khoa` | Ổ khóa bắt gõ mã (số hoặc chữ), gõ đúng đủ số mã thì mở | tới khi xong | phím chữ/số | ổ khóa | ✅ số mã chỉnh trong TikTool (mặc định 1); sai thì rung đỏ, gõ lại |
| 10 | `xich` | Bị xích, nhấn Space đủ số lần để phá | tới khi xong | Space | xích, ổ khóa móc | ✅ số lần chỉnh trong TikTool (mặc định 30) |
| 11 | `mang_nhen` | Mạng nhện giăng kín, streamer di chuột để giẻ lau sạch | tới khi xong | độ di chuột | mạng nhện, giẻ lau | ✅ % phải lau chỉnh trong TikTool (mặc định 70); còn phải thử trên game thật, không ổn thì bỏ |
| 14 | `gian` | Gián to bò ngang, click đập thì đẻ thêm gián nhỏ, đập đủ số con thì hết | tới khi xong | click | video `gian-to`, gián nhỏ | ✅ chưa có video thì gián nhỏ phóng to bò ngang; tối đa 15 con cùng lúc; số con phải đập chỉnh trong TikTool (mặc định 15) |
| 15 | `suong_mu` | Sương mù, chỉ chừa vòng quanh tâm | 5s | | | ✅ xong |
| 16 | `afk` | Màn hình chữ AFK, vòng loading quay, đếm ngược | 15s | | | ✅ xong |
| 17 | `tan_the` | Tận thế: mưa cứt + gián + sương mù + cửa sổ lỗi | 15s | | (dùng lại) | ✅ còi + chữ TẬN THẾ, rồi gọi lại 4 hiệu ứng trên lớp con: cứt 2-3 phát/giây, cửa sổ lỗi 7 cái/giây, bầy gián 10 con tự đẻ tới 35; gián vẫn click đập được |
| 19 | `da_bay` | Đá bay vào màn hình, xong thì mặt streamer trên webcam sưng lên | 2s | | video `da-bay` | ✅ chưa có video thì bàn chân vẽ tạm |

Webcam (chỉ hiện ở Browser Source webcam trong OBS, chạy riêng, không chiếm hàng chính):

| id | Hiệu ứng | Thời lượng | Ảnh (ChatGPT) | Trạng thái |
|---|---|---|---|---|
| `mat_na` | Dán mặt nạ lên mặt streamer | 15s | mặt nạ | ✅ xong |
| `mat_sung` | Mặt sưng: u đỏ, mắt bầm, băng dán, sao quay quanh đầu. Tự bật sau `da_bay`, cũng tặng riêng được | 10s | u, mắt bầm, băng dán, sao | ✅ xong |

Webcam làm cách đơn giản: streamer kéo Browser Source `&cam=1` cho trùng khung webcam trong OBS. Hiệu ứng đặt ở giữa khung, chỗ mặt thường ngồi. Không cài plugin OBS, hợp máy quán net. Chỗ mặt chỉnh bằng tham số link `&matX=0.5&matY=0.42&matCo=0.45`. Nếu vẫn lệch nhiều mới tính tới dò mặt tự động. Phe cứu không xóa hiệu ứng webcam, vì chúng không cản streamer chơi.

**Đã bỏ:**
- #12 Mèo đuổi chuột, #13 Khỉ cướp tâm, #18 Coffin Dance.
- Mọi hiệu ứng nghĩ thêm, trừ mặt nạ webcam.
- Combo, cộng dồn, thanh Hỗn Loạn.
- Phím khẩn cấp và trang nút bấm.

**Để sau:** #4 Lộn ngược. Phải điều khiển OBS (obs-websocket), và chỉ khán giả thấy, streamer không bị ảnh hưởng.

## 4. Chia việc

| Ai | Làm gì | Ở đâu |
|---|---|---|
| **Claude** | Toàn bộ code | `Game/PhaLive/**` (trừ `raw/`), `desktop.js`, `server.js` |
| **ChatGPT** | Ảnh PNG nền trong suốt | Chủ dự án lưu vào `raw/anh/` |
| **Antigravity** | Video nền xanh | Chủ dự án lưu vào `raw/video/` |
| **Chủ dự án** | Duyệt `raw/`, ảnh đạt thì chép sang `assets/` giữ nguyên tên | |

Code gọi ảnh bằng đúng tên file trong GIAO_VIEC_CHATGPT. Ảnh chưa có thì hiệu ứng tự vẽ tạm, nên ảnh về lúc nào cũng được.

## 5. Các giai đoạn

**GĐ1 (Claude, đang làm):**
- ✅ nhiễu TV, bé xíu, mã độc, khảo sát, AFK.
- ✅ Bộ nghe phím/chuột: `tools/nghe-phim/NghePhim.cs` (Raw Input, chỉ nghe) → `core/nghe-phim.js` → `ctx.onKey`, `ctx.onClick`, `ctx.onMouse`. Đã thử: phím, click, độ di chuột tới được hiệu ứng.
- ✅ `ctx.videoTachNen(ten)`: phát video nền xanh trong suốt (WebGL). Đã thử bằng video nền xanh tự tạo: nền xanh biến mất, không còn viền xanh.
- ✅ Webcam: Browser Source `&cam=1` (hàng chờ riêng), mặt nạ, mặt sưng, đá bay → mặt sưng.

**GĐ2 (Claude):** ✅ xong cả 6 (thử bằng phím/chuột giả trong trình duyệt). Còn: thử trên game thật, thay video vào khi Antigravity làm xong.

**GĐ3:**
- ✅ Claude làm tận thế.
- Thử ở quán net trên game FPS thật: borderless, anti-cheat, độ giật.

## 6. Rủi ro cần thử

- **Game để Fullscreen độc quyền** thì lớp phủ bị che. Bắt buộc Borderless.
- **Anti-cheat:** chỉ nghe phím/chuột thụ động, giống Discord hay OBS. Vẫn phải thử với game streamer hay chơi.
- **#11 giẻ lau:** game FPS khóa con trỏ. Phải đọc độ di chuột thô (Raw Input) từ chương trình chạy nền. Làm được về lý thuyết, nhưng phải thử trên game thật. Không ổn thì bỏ #11.
- **Khủng long (#6):** tự vẽ nhân vật riêng, không chép hình trò khủng long của Chrome.
