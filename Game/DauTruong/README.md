# Đấu Trường

Game 3D (Three.js) cho TikTool. Một đảo bay, người xem vào đảo rồi tự đấm nhau liên tục, không chia ván.
Ai gần thì đánh người đó, đánh trúng thì văng (máu càng thấp văng càng xa, người đang có hiệu ứng văng ngắn hơn).
Võ sĩ tự tránh đi ra mép đảo, chỉ rơi khi bị đánh văng. Nhà, cây, lều trên đảo là vật cản.
Bị văng khỏi đảo hoặc hết máu thì bị loại; vào lại bằng `join` hoặc bất kỳ quà nào.
Khi đảo chỉ còn 1 người, người đó được +1 **Sống** và nhảy lung tung ăn mừng cho tới khi có người mới vào.

Game không có nút hay chỉ dẫn trên màn hình. Mọi thứ điều khiển qua TikTool (dashboard → Giả lập sự kiện LIVE để thử).
Gõ trong console để thử nhanh: `handleAction("sword", {}, { user: { id: "a", nickname: "An" } })`.

## Action

| id | Hiệu ứng | Tham số |
|---|---|---|
| `join` | Vào đảo (người đã bị loại được thả vào lại ngay) | |
| `heal` | Hồi máu (không hiện banner, hợp để map với thả tim) | `amount` (mặc định 30) |
| `heal_full` | Hồi full máu | |
| `sword` | Rút kiếm: đánh xa hơn, sát thương x2, chém trúng nhiều người | `seconds` (20) |
| `giant` | Hóa khổng lồ: to x2.1, máu x2, gần như không bị văng | `seconds` (20) |
| `invincible` | Bất tử: không mất máu, không bị văng | `seconds` (10) |
| `superhero` | Biến hình siêu nhân (đổi model, màu giáp ngẫu nhiên, áo choàng), bay, bị văng ra ngoài tự bay về | `seconds` (20) |
| `robot_laser` | Biến hình robot (1 trong 4 con mech), bắn laze xuyên hàng | `seconds` (20) |
| `spin` | Lốc xoáy: xoay tròn quét trúng mọi người xung quanh | `seconds` (6) |
| `fire_fist` | Nắm đấm lửa: đấm mạnh hơn, đốt cháy đối thủ mất máu từ từ | `seconds` (15) |
| `lightning` | Gọi sét đánh vào vài người ngẫu nhiên | `amount` = số tia (3) |
| `bomb` | Ném bom vào chỗ đông người nhất | |
| `shockwave` | Dậm đất: sóng xung kích đẩy mọi người xung quanh ra xa | |
| `freeze` | Đóng băng cả đảo (trừ người tặng). Đánh trúng sẽ vỡ băng | `seconds` (4) |
| `spawn_bots` | Thả thêm bot | `amount` |

Người tặng quà chưa có trên đảo (hoặc đã bị loại) sẽ được thả vào đảo rồi nhận hiệu ứng. Hiệu ứng cộng dồn thời gian.
Kích thước: người thường < siêu nhân < robot. Ngoài ra mỗi cú đánh có 12% chí mạng, có chữ BỐP!/CHÁT!/K.O! bật lên.

Gợi ý map tim trên TikTool: một mapping `like` → `join`, một mapping `like` → `heal`.

## Model

Khai báo trong `models/fighters.json`:
- `models`: nhân vật thường (KayKit Adventurers). Vũ khí/khiên có sẵn được ẩn bằng `hide`.
- `transforms.superhero`, `transforms.robot`: model biến hình, tên động tác, màu (`tint`).
- `sword`: kiếm gắn vào xương tay khi rút kiếm.

Đảo và đồ trang trí nạp trong `game.js` (`ISLAND_PARTS`, bảng `DECO` trong `buildWorld`). Mặt đảo được đo tự động
bằng tia chiếu từ trên xuống, nên đổi model đảo khác thì mép rơi vẫn khớp.

Nguồn và giấy phép: xem `CREDITS.md`.
