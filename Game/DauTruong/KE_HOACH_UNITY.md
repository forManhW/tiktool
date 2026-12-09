# Kế hoạch: chuyển Đấu Trường sang Unity

Bản gốc: web, Three.js (`game.js` khoảng 1.130 dòng, `manifest.json` v0.2.0). **Đã thay xong bằng bản Unity** (`manifest.json` v1.0.0, chạy `Build/DauTruong.exe`); file web đã gỡ khỏi thư mục game. Phần dưới giữ lại làm hồ sơ kế hoạch, trạng thái thật xem mục 6.
Mục tiêu: giữ nguyên luật chơi và cách TikTool điều khiển, nâng hình ảnh lên mức "bắt mắt" mà máy live vẫn chạy 60 khung hình/giây.

---

## 0. Môi trường

| Công cụ | Phiên bản | Ghi chú |
| --- | --- | --- |
| Unity Editor | **6000.3.29f1 (Unity 6.3 LTS)** | Cài ở `D:\Unity\Editors\6000.3.29f1`, cùng bản với Đại Chiến Xanh Đỏ và Bánh Kem |
| Module | Windows Build Support (Mono + IL2CPP) | IL2CPP dùng bộ C++ của Visual Studio Community 2026 (đã có) |
| Render | **URP** 17.3 | Không dùng HDRP: laptop làm game chỉ có Intel Iris Xe |
| Project | `Game/DauTruong/UnityProject` | Bản web (`game.js`, `index.html`) đã gỡ sau khi bản Unity chạy được hết các action |

Máy làm game (laptop Iris Xe) chỉ dùng để code và xem trước ở chất lượng thấp. **Đo FPS trên máy live**, không đo trên laptop.

---

## 1. Giữ nguyên những gì

TikTool và người xem không được thấy khác biệt nào ngoài việc đẹp hơn:

- **`id` game giữ là `dau-truong`.** Các mapping quà người dùng đã cài vẫn chạy.
- **Giữ đủ 15 action, cùng `id` và tham số:** `join`, `heal`, `heal_full`, `sword`, `giant`, `invincible`, `robot_laser`, `spin`, `fire_fist`, `ice_fist`, `lightning`, `bomb`, `shockwave`, `freeze`, `spawn_bots`. Giữ cả `defaultMappings`. (Kế hoạch gốc có `superhero`; đã bỏ, thay bằng `ice_fist`. Ngày 09/12/2026 bỏ tiếp `join`: quà hay tim nào cũng tự thả người vào đảo, còn 14 action.)
- **Giữ luật chơi:**
  - Vào đảo là đánh liên tục, không chia ván. Ai gần thì đánh người đó.
  - Có 12% chí mạng. (Kế hoạch gốc có luật máu càng thấp văng càng xa; đã bỏ ngày 09/12/2026, giờ văng đều.)
  - Võ sĩ tự tránh mép đảo, chỉ rơi khi bị đánh văng. Nhà, cây, lều là vật cản.
  - Bị văng khỏi đảo hoặc hết máu thì bị loại. Vào lại bằng tặng quà.
  - Người cuối cùng còn trên đảo được +1 **Sống** và nhảy ăn mừng.
  - Hiệu ứng cộng dồn thời gian. Người tặng quà chưa có trên đảo thì được thả vào rồi mới nhận hiệu ứng.
- **Giữ khung hình:** cửa sổ vuông 1080×1080, không có nút hay chỉ dẫn trên màn hình, chạy nền khi mất focus (để OBS ghi).
- **Giữ các thông số trong `CFG`** (máu 100, sau đổi thành 900 để trận dài hơn; tốc độ 3.2, tầm đánh 1.35, sát thương 7–12, lực văng 3.5, thời gian từng hiệu ứng…). Thực tế đưa vào `Core/Cfg.cs` (hằng số trong code), không làm `ArenaSettings`.

**Thay đổi duy nhất trong manifest:** `launch` đổi từ `web` sang `native`, chạy `Build/DauTruong.exe`. Bước này làm ở cuối, khi bản Unity đã đủ action.

---

## 2. Dùng lại từ Đại Chiến Xanh Đỏ

Chép sang rồi đổi namespace thành `DauTruong`. Không dùng chung file giữa hai game, để sửa game này không làm hỏng game kia.

| File bên Đại Chiến | Dùng để | Cần sửa |
| --- | --- | --- |
| `Net/TikToolSource.cs` | Kết nối Game Gateway (`game_hello` → `game_action` → `command_result` → `game_state`) | `GameId = "dau-truong"`, `BuildState()` gửi số người trên đảo và top Sống |
| `Core/CommandRouter.cs` (khung) | Nhận lệnh, kiểm tra người gửi, trả kết quả | Thay bảng hiệu ứng bằng 15 action ở trên |
| `Core/GameBootstrap.cs`, `GameSettings.cs` | Cửa sổ vuông, chạy nền, 60 khung hình/giây, đọc `settings.json` | Gần như giữ nguyên |
| `UI/AvatarCache.cs`, `UI/FighterNameplatePool.cs` | Ảnh đại diện và tên trên đầu (gom thành pool, nhẹ) | Thêm thanh máu và icon hiệu ứng |
| `UI/GiftBannerView.cs`, `NoticeFeedView.cs` | Banner quà, dòng thông báo | Đổi chữ |
| `Editor/BuildScript.cs` | Build ra `Game/DauTruong/Build/DauTruong.exe` | Đổi tên menu và đường dẫn |
| `Editor/ProjectSetup*.cs` (cách làm) | Dựng scene, material, prefab bằng code | Viết bản riêng cho đảo bay |

Đại Chiến dựng scene bằng script Editor (`ProjectSetup`), không kéo thả tay. Đấu trường làm theo cách đó: Claude dựng được mà không cần ngồi trong Editor, và dựng lại được khi cần.

---

## 3. Tài nguyên 3D

| Nhóm | File hiện tại | Giấy phép | Cách đưa vào Unity |
| --- | --- | --- | --- |
| 5 võ sĩ (Knight, Barbarian, Mage, Rogue, Rogue_Hooded) | `models/kaykit/*.glb` | CC0 | Tải bản **FBX** gốc từ GitHub KayKit Adventurers (có sẵn), import kiểu Humanoid |
| Siêu nhân `Hero_Ranger`, 4 robot `Mech_*` | `models/transform/*.glb` | CC0 | Quaternius có bản FBX. Nếu không có thì dùng glTFast |
| Nhà, cây, đá, cờ, lều… | `models/island/*.gltf` | CC0 | Tải bản FBX của KayKit Medieval Hexagon |
| Đảo bay chính | `FloatingIsland_Aronia.glb` | **CC-BY 3.0, bắt buộc ghi tên tác giả** | Nhập bằng **glTFast** (`com.unity.cloud.gltfast`), hoặc thay bằng đảo tự dựng |
| Kiếm | `models/weapons/sword_1handed.gltf` | CC0 | FBX của KayKit |

**Ưu tiên FBX vì:** Unity import FBX có hoạt ảnh và cấu hình Humanoid ổn định nhất. Hoạt ảnh từ glb qua glTFast chạy được nhưng khó gom vào Animator.

**Tên clip hoạt ảnh:** giữ như trong `models/fighters.json` (`Unarmed_Idle`, `Running_A`, `Unarmed_Melee_Attack_Punch_A`, `Hit_A`, `Death_A`, `Cheer`…). Chuyển file này thành một `ScriptableObject` `FighterCatalog`.

**Ghi công:** giữ `CREDITS.md`. Dòng ghi tên AroniaStudios vẫn phải có trong mô tả video/live nếu còn dùng đảo đó.

---

## 4. Kiến trúc mã (`Assets/_Game/Scripts`)

Sơ đồ dưới là kế hoạch ban đầu. Thực tế gọn hơn: `Core/` (ArenaGame gom luật, hiệu ứng quà và chiêu lớn; Cfg; GameAssets; GameBootstrap), `Arena/` (Island, IslandAmbience), `Fighters/` (Fighter, FighterBody, BodyDefs), `Effects/Fx.cs`, `Camera/CameraRig.cs`, `Net/TikToolSource.cs`, `UI/` (Hud, IntroOverlay, UiArt), `Debug/AutoTest.cs`, `Editor/` (ProjectSetup, BuildScript).

```
Core/      ArenaSettings, CommandRouter, GameBootstrap, GameEvents, LivesStore (lưu Sống theo ngày)
Arena/     Island (mặt đất, mép, vật cản), SpawnPoints
Fighters/  Fighter, FighterBody (model + Animator), FighterBrain (chọn mục tiêu, tránh mép), FighterManager (pool 40 người)
Combat/    HitResolver (sát thương, chí mạng, lực văng), Buffs (cộng dồn thời gian), Projectiles (bom, laze)
Effects/   Fx (hạt, vòng xung kích, sét, chữ BỐP!), Sfx, CameraShake
Camera/    CameraDirector (Cinemachine)
Net/       TikToolSource
UI/        Nameplate, BuffIcons, GiftBanner, LivesBoard
Editor/    ProjectSetup, BuildScript
```

**Chuyển luật từ JS sang C#:**

| Trong `game.js` | Trong Unity |
| --- | --- |
| `groundAt(x,z)` dùng lưới đo sẵn | Raycast xuống `MeshCollider` của đảo. Cache theo lưới nếu tốn |
| `safeFromEdge`, `edgeMargin` | Giữ cách làm cũ: kiểm tra mặt đất trước mặt rồi quay đầu. Không cần NavMesh |
| `pushOutOfObstacles` | `CapsuleCollider` trên vật cản + `Physics.ComputePenetration`, hoặc giữ đẩy hình tròn như cũ |
| `separate()` (O(n²) với 40 người) | Giữ nguyên, 40 người vẫn rẻ |
| `vel` + trọng lực tự viết | Giữ chuyển động tự viết (không dùng Rigidbody). Dễ chỉnh cảm giác văng, và giống bản cũ |
| `hit()` | `HitResolver.Hit()`, cùng công thức |
| `fireLaser` | Raycast theo tia + `LineRenderer` |
| `burst`, `beam`, `shockRing`, `popText` | Prefab Particle System, LineRenderer, TextMeshPro có pool |
| `Fighter.state` (`out` / `drop` / `fight` / `falling` / `ko`) | Giữ nguyên các trạng thái này |

---

## 5. Nâng hình ảnh

Đây là lý do chính để chuyển sang Unity. Chia hai mức, chỉnh trong `settings.json`:

**Mức Thấp (laptop làm game):** tắt hậu kỳ, đổ bóng 1 tầng 1024, hạt giảm một nửa.
**Mức Cao (máy live):** đủ những thứ dưới đây.

| Hạng mục | Làm gì | Chi phí |
| --- | --- | --- |
| Phong cách | Toon shader (đổ bóng 2–3 bậc, viền nhân vật), màu bão hòa giống KayKit | Thấp |
| Bầu trời và nền | Skybox gradient, mây trôi bên dưới đảo, vài đảo nhỏ ở xa, thác nước chảy từ mép đảo | Thấp |
| Ánh sáng | Một đèn mặt trời có bóng mềm, Light Probe cho nhân vật, đảo bake lightmap một lần | Thấp khi chạy (bake lâu trên laptop) |
| Hậu kỳ | Bloom, Color Grading, Vignette nhẹ | Vừa |
| Cảm giác đánh | **Hit stop** 50–80 ms khi chí mạng, rung camera, chớp trắng nhân vật bị đánh, chữ BỐP!/CHÁT! nảy lên | Thấp |
| Văng khỏi đảo | Vệt khói theo người bay, có ngôi sao lấp lánh khi rơi khỏi mép, quay chậm 0,5 giây với cú K.O cuối | Thấp |
| Kiếm | Trail vệt chém | Thấp |
| Nắm đấm lửa | Lửa bám tay, đốm cháy trên người trúng đòn | Vừa |
| Sét | Tia zigzag (LineRenderer) + chớp sáng cả cảnh + vết cháy (decal) | Vừa |
| Bom | Bom bay vòng cung, nổ có khói, sóng xung kích, mảnh vụn | Vừa |
| Đóng băng | Khối băng trong suốt bọc nhân vật, vỡ thành mảnh khi bị đánh | Vừa |
| Khổng lồ, robot, siêu nhân | Hiệu ứng biến hình (cột sáng + khói), dậm đất mỗi bước | Vừa |
| Camera | Cinemachine: bình thường nhìn toàn đảo. Khi có quà lớn thì zoom vào người tặng 2–3 giây. Khi chỉ còn 1 người thì quay quanh người đó | Thấp |
| Ragdoll khi K.O | **Thử sau**, giới hạn 5 ragdoll cùng lúc | Cao |

**Ngân sách cho máy live (đặt trước, đo sau):** 40 võ sĩ, khoảng 300k tam giác trên màn hình, tối đa 2.000 hạt cùng lúc, 60 khung hình/giây trong lúc OBS đang mã hóa.

Mọi hình ảnh mới đều phải qua bạn duyệt trước khi coi là xong.

---

## 6. Lộ trình

| Giai đoạn | Việc | Xong khi |
| --- | --- | --- |
| **0. Chuẩn bị** | Cài Unity (đang làm), mở thử project Đại Chiến, tạo `UnityProject` mới (URP), thêm Cinemachine, TextMeshPro, Newtonsoft, glTFast | Project mở được, scene trống chạy được |
| **1. Đảo và một võ sĩ** | Nhập đảo và vật cản, một võ sĩ KayKit chạy, đứng, đấm, tránh mép | Bấm Play thấy võ sĩ chạy quanh đảo không rơi |
| **2. Luật chơi gốc** | 40 võ sĩ, chọn mục tiêu, đánh, văng, rơi, K.O, Sống, ăn mừng, bot. `join`, `heal`, `heal_full`, `spawn_bots` | Thả 20 bot đánh nhau ra người thắng giống bản web |
| **3. Kết nối TikTool** | `TikToolSource`, `CommandRouter`, build `.exe`, thử với Test Lab của TikTool | Gửi sự kiện giả từ dashboard, game chạy đúng action |
| **4. Đủ 15 action** | `sword`, `giant`, `invincible`, `robot_laser`, `spin`, `fire_fist`, `ice_fist`, `lightning`, `bomb`, `shockwave`, `freeze` | Mọi action chạy được, đúng thời gian, cộng dồn đúng |
| **5. Giao diện** | Tên + avatar + máu trên đầu, icon hiệu ứng, banner quà, bảng Sống, font tiếng Việt | Bạn duyệt giao diện |
| **6. Đồ họa** | Mục 5, từ trên xuống. Mỗi hạng mục có ảnh/video để bạn duyệt | Bạn duyệt từng phần |
| **7. Thay bản web** | Đổi `manifest.json` sang `native`, đo FPS trên máy live, sửa ngân sách | Live thử 30 phút không lỗi |

**Trạng thái (2026-12-09):** giai đoạn 0–4 xong; giai đoạn 5 (giao diện) và 6 (đồ họa) làm được phần lớn, vẫn đang duyệt từng phần; giai đoạn 7 đã đổi manifest nhưng chưa đo FPS và live thử trên máy live.
- Đủ action, kết nối TikTool (còn 14 action sau khi bỏ `join` ngày 09/12). `manifest.json` đã chạy bản Unity (`native`, `Build/DauTruong.exe`). Không có phím tắt trong game (đã bỏ F3, F5–F9 ngày 09/12/2026), thử hoàn toàn bằng TikTool.
- Build: `Build/DauTruong.exe`. Thử tự động: `DauTruong.exe --autotest <thư mục ảnh>` (tự thả bot, tặng từng loại quà, chụp màn hình, ghi kết quả vào Player.log). Đạt khoảng 60 FPS trên laptop Iris Xe.
- **Khác kế hoạch:** model vẫn dùng file `.glb`/`.gltf` có sẵn, nhập bằng glTFast với hoạt ảnh Legacy, không cần tải FBX (riêng 4 robot là FBX của Quaternius). Đổi sang FBX chỉ khi gặp lỗi hoạt ảnh.
- Dựng lại scene và build: chạy `Unity.exe -batchmode -quit -projectPath Game/DauTruong/UnityProject -executeMethod DauTruong.EditorTools.BuildScript.SetupAndBuild`. Chỉ sửa code thì dùng `BuildWindows`.
- **Đã làm phần đồ họa:** tên + máu + nhãn hiệu ứng trên đầu (kèm số lượt chờ, ví dụ `ROBOT x2`), banner mỏng cho chiêu lớn, Bảng Vinh Danh; chiêu lớn dùng model 3D thay video intro (máy bay ném bom, mây giông, robot rơi từ trời, nữ pháp sư băng + bông tuyết + pha lê, quái Orc dậm đất); người bị đấm lửa có vòng lửa bao quanh; hiệu ứng tặng dồn xếp hàng.
- **Chưa làm:** mức chất lượng Thấp/Vừa/Cao và hiện FPS (mục 5, mục 10), đo FPS trên máy live, ragdoll.

Giai đoạn 1–4 là phần chuyển luật. Giai đoạn 5–6 là phần làm đẹp, chạy song song được sau khi xong giai đoạn 2.

---

## 7. Ai làm gì

Theo cách chia của Đại Chiến Xanh Đỏ (mỗi bên một vùng file):

- **Bạn:** quyết luật và cân bằng, **duyệt mọi hình ảnh**, thử bằng Test Lab của TikTool, phát live thử.
- **Claude:** `Scripts/{Core, Arena, Fighters, Combat, Effects, Camera, Net, Editor}`, scene, `manifest.json`, build, phần TikTool.
- **Antigravity:** `Scripts/UI/**`, nhập và sắp xếp asset (tải FBX KayKit/Quaternius), `CREDITS.md`.
- **ChatGPT:** icon hiệu ứng, khung banner, thumbnail live, chữ thông báo.

---

## 8. Rủi ro

| Rủi ro | Cách giảm |
| --- | --- |
| Laptop Iris Xe giật khi xem trước | Mức chất lượng Thấp trong Editor; bake ánh sáng ít lần; build sớm để thử trên máy live |
| Hoạt ảnh từ glb không vào được Animator | Dùng FBX gốc của KayKit/Quaternius |
| Cảm giác đánh khác bản web (văng ít/nhiều quá) | Giữ chuyển động tự viết với cùng công thức, so hai bản cạnh nhau |
| 40 nhân vật có SkinnedMesh + tên trên đầu làm tụt FPS | GPU skinning, gom tên vào pool, tắt Animator người ở xa hoặc đang rơi |
| Ổ C còn ít chỗ, Unity đầy cache ở `AppData` | Chuyển GI Cache sang ổ D, dọn ổ C |
| Đảo AroniaStudios bắt buộc ghi tên tác giả | Giữ ghi công, hoặc dựng đảo mới từ mảnh KayKit (CC0) |

---

## 9. Việc còn mở (cần bạn chốt)

1. ~~Máy live là máy nào?~~ **Đã chốt: live ở quán net.** Xem mục 10.
2. **Giữ đảo AroniaStudios hay dựng đảo mới?** Đảo mới thì đẹp hơn, lớn hơn và không phải ghi công, nhưng thêm việc.
3. **Có muốn ragdoll khi K.O không?** Đẹp, nhưng nặng.
4. **Có thêm action mới khi chuyển không?** Đề xuất làm sau giai đoạn 7, để bản Unity khớp bản web trước đã.

---

## 10. Live ở quán net

**Chưa biết trước máy:** card ở quán net thường từ GTX 1660 tới RTX 3060/4060.
- **Lấy GTX 1660 làm mốc thấp nhất.** Mức Cao phải đạt 60 khung hình/giây trên card này khi OBS/TikTok LIVE Studio đang mã hóa.
- Thêm mức **Vừa** để hạ nhanh nếu máy yếu hơn dự kiến.
- **Hiện FPS ở góc màn hình** để vào máy lạ là biết ngay nên chạy mức nào.
- Game đã bỏ hết phím tắt, nên đổi mức và bật FPS sẽ làm qua `settings.json` hoặc lệnh từ TikTool (chưa làm).

**Mang game theo:**
- Bản build Unity là thư mục `.exe` chạy luôn, không cần cài. Chép cả thư mục `Build/` vào USB, hoặc tải từ Google Drive.
- TikTool cũng cần chạy được mà không cần cài: dùng bản portable trong `release`. **Thử trước một lần ở quán.**
- Đóng gói sẵn một file zip gồm TikTool, các game và hướng dẫn 5 bước. Giải nén ra là chạy.

**Máy quán net thường bị khôi phục sau mỗi lần khởi động lại (Deep Freeze):**
- Mọi thứ lưu trên máy (Sống theo ngày, `settings.json`, mapping quà trong TikTool) sẽ mất khi tắt máy.
- Cách xử lý: cho TikTool và game **lưu dữ liệu vào thư mục ngay cạnh file chạy** (trên USB), không lưu vào `AppData`. Hoặc xuất và nhập cấu hình bằng một file.
- Tài khoản TikTok LIVE Studio phải đăng nhập lại mỗi lần. Nhớ đăng xuất khi về.

**Các thứ khác cần kiểm tra ở quán:**
- Tường lửa Windows có thể hỏi quyền khi TikTool mở cổng `8765` (chỉ dùng trong máy, `127.0.0.1`). Nếu máy chặn hẳn thì phải hỏi quán.
- Tốc độ upload: live 1080p cần ổn định khoảng 6 Mbps trở lên. Quán đông giờ tối có thể bị giảm.
- Có tai nghe và micro không, có cho cắm USB không.
- Giờ thuê máy: một buổi live dài cần tính trước chi phí.

**Trước buổi live thật:** ra quán một lần, chỉ để chạy thử: giải nén, mở TikTool, mở game, xem FPS, phát live riêng tư 10 phút.
