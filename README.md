# TikTool: game tương tác cho TikTok LIVE

**Người xem chơi game bằng cách tặng quà, thả tim và bình luận trên livestream.** Không cần tay cầm, không cần tải gì về máy.

TikTool nhận sự kiện từ TikTok LIVE, đổi thành lệnh theo cài đặt của streamer rồi gửi vào game. Dự án gồm phần mềm TikTool và 4 game tôi tự thiết kế.

**Vai trò của tôi:** thiết kế game (luật chơi, số liệu, sự kiện), duyệt hình ảnh, chạy live. Phần lập trình do Claude Code viết, hình 2D do ChatGPT vẽ, theo brief và dưới sự duyệt của tôi.

📄 **Tài liệu thiết kế:** [docs/THIET_KE_GAME.md](docs/THIET_KE_GAME.md)

---

## Các game

### Nga Mi Tu Tiên · đã live

<p>
  <img src="Game/NgaMi_TuTien/src/assets/game/luyenKhi.png" width="110" alt="Luyện Khí">
  <img src="Game/NgaMi_TuTien/src/assets/game/ketDan.png" width="110" alt="Kết Đan">
  <img src="Game/NgaMi_TuTien/src/assets/game/hoaThan.png" width="110" alt="Hóa Thần">
  <img src="Game/NgaMi_TuTien/src/assets/game/chanTien.png" width="110" alt="Chân Tiên">
</p>

Màn hình live là một tông môn tu tiên. Người xem thả tim, tặng quà để vào tông môn, tích tu vi, lên cảnh giới và đổi trang phục. Người tu vi cao nhất ngồi ghế Chưởng môn.

- 10 đại cảnh giới (42 bậc), 10 bộ trang phục. Có tỉ thí 2 phe, đánh rồng, nuôi pet, độ kiếp.
- **Đã live thật:** thường 10–20 người xem cùng lúc, có người lên tới cảnh giới cuối (Chân Tiên).
- **Sửa theo người xem:** họ muốn có thời gian nuôi pet, nên tôi kéo thời gian lưu điểm từ 1 lên 2 tuần.

[Tài liệu thiết kế](docs/nga-mi-tu-tien/GDD.md) · [Nhật ký chỉnh sửa](docs/nga-mi-tu-tien/NHAT_KY_THIET_KE.md) · [Bảng cân bằng game](docs/nga-mi-tu-tien/CAN_BANG_GAME.md)

### Đấu Trường · đang làm

Người xem vào một đảo bay, nhân vật tự đấm nhau. Hết máu hoặc bị đánh văng khỏi đảo là bị loại, người trụ lại cuối cùng thắng. Quà biến nhân vật thành siêu nhân, robot bắn laze, người khổng lồ...

- 3D, chạy trên trình duyệt (Three.js).
- Đã giảm lực văng một nửa: bản đầu vừa đánh nhau đã bay khỏi đảo, chưa kịp có pha giao tranh nào.

[Tài liệu thiết kế](docs/dau-truong/GDD.md) · [Bảng cân bằng game](docs/dau-truong/CAN_BANG_GAME.md)

### Đại Chiến Xanh Đỏ · đang làm

<img src="Game/DaiChienXanhDo/thumbnail_live.png" width="240" alt="Đại Chiến Xanh Đỏ">

Hai phe Xanh và Đỏ đánh nhau không ngừng, phe nào bị phá lâu đài thì thua. Mỗi người xem có nhân vật mang tên mình. Quà từ nhỏ tới lớn gọi ra lính, siêu chiến binh, robot, sấm sét, xe tăng, mưa thiên thạch.

- Unity 3D, phong cách đồ chơi nhựa.
- Chỉnh để quà lớn đổi được thế trận nhưng không thắng ván ngay, người tặng quà nhỏ vẫn có vai trò.

[Tài liệu thiết kế](docs/dai-chien-xanh-do/GDD.md) · [Nhật ký chỉnh sửa](docs/dai-chien-xanh-do/NHAT_KY_THIET_KE.md) · [Bảng cân bằng game](docs/dai-chien-xanh-do/CAN_BANG_GAME.md)

### Bánh Cưới 100 Tầng · đang làm

<img src="Game/BanhCuoi100Tang/promo/thumbnail_square.png" width="240" alt="Bánh Cưới 100 Tầng">

Streamer xếp tháp bánh cưới 100 tầng. Người xem chia hai phe: phe Giúp đẩy tháp cao lên, phe Phá đập tháp xuống. Đủ tầng thì streamer thắng, đế bánh vỡ thì thua.

- Unity 3D. Là phiên bản thứ 4 của cùng ý tưởng "Xây vs Phá", mỗi bản sửa một điểm chưa ổn của bản trước.

[Tài liệu thiết kế](docs/xay-vs-pha/GDD.md) · [Nhật ký qua 4 phiên bản](docs/xay-vs-pha/NHAT_KY_THIET_KE.md) · [Bảng cân bằng game](docs/xay-vs-pha/CAN_BANG_GAME.md)

> Ảnh Đại Chiến và Bánh Cưới là ảnh quảng bá. Video chơi thật sẽ cập nhật sau.

---

## Nguyên tắc thiết kế chung

1. **Mọi thứ trên màn hình mang tên người gọi ra nó.** Người xem tặng quà là để thấy tên mình.
2. **Không quà nào bị mất.** Quà gửi lúc nào cũng phải tạo ra kết quả nhìn thấy được.
3. **Không chặn hành động của người xem.** Không có khiên chặn quà của phe kia.
4. **Game chỉ đưa ra hành động, streamer tự định giá.** Quà nào ra hiệu ứng nào do streamer cài trong TikTool.

---

## Dành cho lập trình viên

**Công nghệ:** Node.js + Electron (TikTool), Unity 6 + C# (Đại Chiến, Bánh Cưới), JavaScript thuần (Nga Mi), Three.js (Đấu Trường). Game nói chuyện với TikTool qua WebSocket.

```
TikTok LIVE → TikTool (mapping quà → lệnh) → WebSocket → game → trả kết quả và trạng thái về TikTool
```

> **Dùng hằng ngày:** cài `release\TikTool-Setup-0.3.2.exe` rồi mở bằng biểu tượng TikTool, không cần terminal. Hướng dẫn: [docs/HUONG_DAN_SU_DUNG.md](docs/HUONG_DAN_SU_DUNG.md).

### Chạy TikTool Desktop

```powershell
npm run desktop
```

TikTool tự chạy Hub local, sau đó mở ứng dụng desktop. Chọn game trong app, sang trang Hiệu ứng rồi nhấn **Start Game** để tự mở game chính. Game Gateway lắng nghe tại `ws://127.0.0.1:8765`.

### Đóng gói bộ cài Windows

```powershell
npm run build:adapter
npm run dist
```

Ra file `release\TikTool-Setup-<version>.exe` để gửi cho người khác cài. Máy người dùng không cần Node hay Python. Chi tiết: [docs/DONG_GOI_VA_CAI_DAT.md](docs/DONG_GOI_VA_CAI_DAT.md).

### Chạy Clock demo

Mở terminal thứ hai:

```powershell
npm run clock
```

### Chạy Tháp PK demo

Mở terminal thứ hai:

```powershell
npm run tower
```

Chọn **Tháp PK: Xây vs Phá** trong dashboard, tạo Live Session rồi mở Game URL. Map `build_block` cho phe Xây, `sabotage` cho phe Phá, và `shield` cho quà hiếm của phe Xây. Phe Xây thắng khi tháp đạt 12 khối; phe Phá giữ tháp ở mặt đất.

Sau đó mở URL Clock mà static server hiển thị. Khi Clock hiện `TOOL CONNECTED`, chọn Clock Overlay trong dashboard rồi dùng Test Lab để gửi `add_time` hoặc `subtract_time`.

### Phạm vi hiện có

- Tự đọc `Game/*/manifest.json`.
- Game WebSocket handshake và command ACK.
- Game Library, Event Mapping, Test Lab, Event Injector và System Log realtime (SSE).
- Mapping có CRUD theo `id`; thao tác với một game không còn ghi đè mapping của game khác.
- Rule engine (`core/live-events.js`) xử lý `gift`, `like` (cộng dồn theo mốc tim), `comment` (từ khóa, không phân biệt dấu), `follow` (1 lần/người/phiên), `share`. Có cooldown chung và theo từng người, nhân tham số theo combo. Chi tiết: [docs/GAME_EVENT_API.md](docs/GAME_EVENT_API.md).
- SDK cho game: `/sdk/tiktool-game.js`.
- Dashboard có mục **Giả lập sự kiện LIVE** để test không cần lên live.
- Một Live Session duy nhất chạy một game authoritative; OBS overlay chỉ mirror `game_state`.
- Mapping lưu local trong `data/mappings.json`.

### Fake LIVE event

Dashboard có Event Injector để demo toàn pipeline. Hoặc gọi API trực tiếp:

```powershell
Invoke-RestMethod http://127.0.0.1:3090/api/events -Method Post -ContentType 'application/json' -Body '{"type":"gift","giftId":"5655","giftName":"Rose","user":{"username":"demo"}}'
```

TikTok Listener A (`tiktok-live-connector`) đã được nối qua nút **Kết nối LIVE**. Đây là connector unofficial; TikTool chỉ dùng local trên `127.0.0.1`, không được expose ra LAN hoặc Internet.

### P1: Live Session và authoritative game

Tạo một Live Session từ dashboard, mở **Game URL** đúng một lần, rồi dùng **OBS URL** làm Browser Source. Game URL là nguồn state duy nhất; OBS URL chỉ là mirror read-only. Cả hai URL có session token ngắn hạn riêng.

Gateway chỉ chấp nhận một client `role: "game"` cho mỗi session; các client `role: "overlay"` chỉ nhận `game_state`. Command được xếp hàng một-at-a-time, timeout ACK sau 5 giây và có audit log latency.

Gift combo được tính theo phần tăng thêm (`x1`, `x2`, `x3` đều tạo effect job) thay vì đợi combo kết thúc. Với quà và comment, rule engine chỉ chọn mapping active có priority cao nhất; với tim, follow, share thì mọi mapping khớp đều chạy.

### Tài liệu kỹ thuật

- [docs/GAME_EVENT_API.md](docs/GAME_EVENT_API.md): cách game nhận sự kiện quà, tim, comment, follow, share.
- [docs/KE_HOACH_NEN_TANG.md](docs/KE_HOACH_NEN_TANG.md): kế hoạch đóng gói, phát hành và bảo vệ game (V1 → V3).
- [docs/NGHIEP_VU_TAI_KHOAN_VA_MUA_BAN.md](docs/NGHIEP_VU_TAI_KHOAN_VA_MUA_BAN.md): tài khoản, VIP, thanh toán, license (V2).

### Test

```powershell
npm test
```

### Ghi công

- Tower Game (`Game/TowerGameTrial`) sửa từ mã nguồn mở [iamkun/tower_game](https://github.com/iamkun/tower_game), giấy phép MIT.
- Tài nguyên 3D, âm thanh, font: xem `CREDITS.md` trong thư mục từng game.
- Giọng đọc AI Piper `vi_VN-vais1000` chỉ dùng cá nhân, không dùng thương mại.
