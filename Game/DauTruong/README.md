# Đấu Trường

Game 3D Unity (`Build/DauTruong.exe`) cho TikTool. Một đảo bay, người xem tặng quà hoặc thả tim là có nhân vật trên đảo, nhân vật tự đấm nhau liên tục, không chia ván.
Luật chi tiết, con số và ý đồ thiết kế: [`docs/dau-truong/GDD.md`](../../docs/dau-truong/GDD.md).
Ai gần thì đánh người đó, đánh trúng thì văng (văng đều, không phụ thuộc máu còn lại). Người đang mang hiệu ứng (kiếm, lửa, băng, lốc xoáy, khổng lồ, robot) chỉ văng 30% quãng đường; người vừa gọi sét, bom, dậm đất, đóng băng, robot văng 50% trong 4 giây.
Võ sĩ tự tránh mép đảo, chỉ rơi khi bị đánh văng. Nhà, cây, lều, hốc suối trên đảo là vật cản.
Bị văng khỏi đảo hoặc hết máu thì bị loại; vào lại bằng bất kỳ quà hay lượt tim nào (không có lệnh vào đảo riêng).
Khi đảo chỉ còn 1 người, người đó được +1 **Sống** và nhảy lung tung ăn mừng cho tới khi có người mới vào.

Game chạy native từ TikTool (`manifest.json` → `Build/DauTruong.exe`). Game không có phím tắt nào: mọi lệnh (quà, tim, thả bot) thử bằng Test Lab của TikTool. Chạy thử tự động: `DauTruong.exe --autotest <thư mục ảnh>`.

## Action

| id | Hiệu ứng | Tham số (thời gian do TikTool đặt, số trong ngoặc là gợi ý khi không đặt) |
|---|---|---|
| `heal` | Hồi máu (không hiện banner, hợp để map với thả tim) | `amount` (gợi ý 30) |
| `heal_full` | Hồi full máu | |
| `sword` | Rút kiếm (×2 kích thước): đánh xa hơn, sát thương x2, chém trúng nhiều người | `seconds` (gợi ý 20) |
| `giant` | Hóa khổng lồ: to x2.1, máu x2, gần như không bị văng | `seconds` (gợi ý 20) |
| `invincible` | Bất tử: không mất máu, không bị văng | `seconds` (gợi ý 10) |
| `robot_laser` | Vòng triệu hồi xanh dưới chân, cột sáng rọi xuống, robot 3D rơi từ trời đáp đất rồi biến hình (4 mẫu Quaternius Mech, không dùng video), bắn laze xuyên hàng | `seconds` (gợi ý 20) |
| `spin` | Lốc xoáy: xoay tròn quét trúng mọi người xung quanh | `seconds` (gợi ý 6) |
| `fire_fist` | Nắm đấm lửa: đấm mạnh hơn, người bị đấm bốc cháy 3 giây (vòng lửa bao quanh người) và mất máu từ từ | `seconds` (gợi ý 15) |
| `ice_fist` | Nắm đấm băng: cú nào trúng cũng đóng băng người bị đấm 1,6 giây, không có thời gian miễn (vừa tan mà bị đấm tiếp là băng lại ngay). Cộng dồn được với lửa, kiếm, lốc xoáy | `seconds` (gợi ý 15) |
| `lightning` | 3 đám mây giông 3D sà xuống trên đảo, giáng 8–10 tia sét vàng xuống người chơi và rải khắp sân (không dùng video) | `amount` = số tia (TikTool cho chọn 1–10; dưới 8 game vẫn giáng 8) |
| `bomb` | Tốp 3 máy bay 2 tầng (mô hình 3D, không dùng video) bay ngang qua đảo, thả 7 quả bom rải khắp sân, quả đầu vào chỗ đông người nhất | |
| `shockwave` | Quái Orc 3D khổng lồ cầm chùy trồi lên ở mép đảo, nhảy vọt rồi nện chùy xuống đúng lúc dậm đất (tiếng phát từ video cũ, không hiện hình). Dậm đất: nhảy lên tụ lực, đáp khụy gối đấm nứt mặt đất (vết nứt màu đất, nằm sát mặt sân) đẩy văng xung quanh | |
| `freeze` | Nữ pháp sư băng 3D (áo trắng xanh, cầm quyền trượng pha lê băng) trồi lên ở mép đảo, vung trượng và phả luồng hơi lạnh quét ngang đảo; bông tuyết khổng lồ quay trên trời; pha lê băng mọc dần theo luồng hơi và bọc quanh từng người; đóng băng cả đảo (trừ người tặng), bất động hoàn toàn; bị đánh vẫn mất máu nhưng không bị văng, hết giờ thì băng vỡ. Tiếng phát từ video cũ (không hiện hình) | `seconds` (gợi ý 4) |
| `spawn_bots` | Thả thêm bot | `amount` |

Robot, chiêu toàn sân và người trụ lại cuối cùng hiện một banner mỏng ở phía trên màn hình trong 2,3 giây; các quà khác chỉ hiện dòng thông báo bên trái.

Người tặng quà chưa có trên đảo (hoặc đã bị loại) sẽ được thả vào đảo rồi nhận hiệu ứng. Tặng lại hiệu ứng đang chạy (robot, kiếm, khổng lồ, bất tử, lốc xoáy, đấm lửa, đấm băng) thì xếp hàng: hết lượt trước mới tới lượt sau, lượt mới như mới (robot, khổng lồ đầy máu; robot bị phá mà còn lượt chờ thì robot mới rơi xuống thay, không bị loại). Trên đầu hiện số lượt, ví dụ `ROBOT x2`. Chiêu toàn sân (sét, bom, dậm đất, đóng băng) đè lên nhau; cùng một chiêu tặng dồn thì lượt sau chạy trễ 0,7 giây so với lượt trước. Hết giờ thì hiệu ứng tự tắt sạch.

Nguồn và giấy phép: xem `CREDITS.md`.
