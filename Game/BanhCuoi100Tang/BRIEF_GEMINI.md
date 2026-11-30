# Brief cho Gemini: Giao diện (UI) + Tài nguyên 3D / Âm thanh miễn phí

> Gửi nguyên file này cho Gemini (Antigravity / Gemini agent). Đọc kèm [KE_HOACH.md](KE_HOACH.md) để nắm đầy đủ luật chơi và [HUONG_DAN_CAI_DAT.md](../DaiChienXanhDo/HUONG_DAN_CAI_DAT.md) để nắm quy ước repo.

---

## 1. Bối cảnh

- Game **Bánh Cưới 100 Tầng** (`wedding-cake-100`): game 3D Unity cho TikTok LIVE, xây trên cùng nền kỹ thuật với **Đại Chiến Xanh Đỏ**.
- Màn hình game **vuông `1080×1080`** (ghép giữa cam streamer và khung chat trong OBS `1080×1920`).
- Unity **`6000.3.29f1`** (Unity 6.3 LTS), URP 17.3, Input System 1.20.1 (**không** dùng Input Manager cũ), UGUI 2.0 + TextMeshPro, Newtonsoft JSON.
- Luật trọng tâm ảnh hưởng trực tiếp tới UI:
  - Số tầng mục tiêu (`goalFloors`) thay đổi được (mặc định 100).
  - Không có đồng hồ đếm ngược, không có checkpoint bánh chưng, không có thanh phạt nghiêng (tháp chỉ nghiêng trang trí).
  - Có **thanh HP Đế Đặt Bánh** (`baseHp / baseMaxHp`) và **3 mạng kem**.
  - Thắng `+1 Win`, thua `−1 Win` — **số Win có thể ÂM** (vd. `−100 / 10`).
  - Kết thúc ván (thắng/thua) chạy animation rồi **dừng chờ streamer bấm nút "Tiếp tục"** (không tự khởi động ván mới).
  - **Hàng đợi hiệu ứng dài vô tận**, cách nhau **1 giây**, cho phép **chồng lên nhau**, giữ nguyên các lệnh chưa chạy từ ván trước sang ván sau.
  - **Thông báo phe GIÚP ở bên TRÁI màn hình**, **thông báo phe PHÁ ở bên PHẢI màn hình**.
  - **Cấm tuyệt đối từ ngữ/hình ảnh body-shaming** trong mọi chữ hiển thị và tài nguyên.

---

## 2. Quy ước làm việc & nhánh Git

- Làm trên **nhánh riêng** (vd. `gemini/banhcuoi-ui-assets`), **không push thẳng `main`**; chủ dự án duyệt mới merge.
- Một project Unity chỉ mở bằng một Unity Editor tại một thời điểm (nếu máy đang chạy song song với bên code lõi thì dùng clone riêng).
- **Commit đứng tên `forManhW`**, **không** thêm `Co-Authored-By`, **không** ghi tên AI/công cụ trong commit, PR hay comment code.
- Trả lời chủ dự án bằng **tiếng Việt**, ngắn gọn; báo kết quả test bằng chữ, không gửi ảnh trừ khi được hỏi.
- Trước khi báo xong: build `.exe` + chạy kịch bản test tự động của game + `npm test`.

---

## 3. Vùng file sở hữu (QUAN TRỌNG)

**Được tạo / sửa:**
- `Game/BanhCuoi100Tang/UnityProject/Assets/_Game/Scripts/UI/**` (namespace `BanhCuoi100Tang.UI`)
- `Game/BanhCuoi100Tang/UnityProject/Assets/_Game/UI/**` (prefab UI, sprite, icon, sticker, font)
- `Game/BanhCuoi100Tang/UnityProject/Assets/_Game/Resources/UI/**` (`UIRoot.prefab` nạp lúc chạy)
- `Game/BanhCuoi100Tang/UnityProject/Assets/_Game/Art/**` (model 3D CC0 tải về)
- `Game/BanhCuoi100Tang/UnityProject/Assets/_Game/Audio/**` (SFX CC0 + nhạc nền CC-BY 4.0)
- `Game/BanhCuoi100Tang/CREDITS.md`

**Không được sửa** (thuộc bên code lõi):
- `Scripts/Core`, `Scripts/Stack`, `Scripts/Effects`, `Scripts/Camera`, `Scripts/Net`, `Scripts/Debug`, `Scripts/Editor`, `Scenes/Main.unity`, `Resources/GameAssets.asset`, `manifest.json`, mọi file ngoài `Game/BanhCuoi100Tang/`.

**Không sửa scene `Main.unity`.** UI phải tự gắn vào lúc chạy và tự tắt `DebugHud` giống mẫu của Đại Chiến Xanh Đỏ:

```csharp
namespace BanhCuoi100Tang.UI
{
    public static class UIBootstrap
    {
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var prefab = UnityEngine.Resources.Load<UnityEngine.GameObject>("UI/UIRoot");
            if (prefab == null) return;
            UnityEngine.Object.Instantiate(prefab);
            var debugHud = UnityEngine.Object.FindFirstObjectByType<BanhCuoi100Tang.DebugHud>();
            if (debugHud != null) debugHud.enabled = false;
        }
    }
}
```

Cần bên code lõi thêm event hoặc trường dữ liệu nào thì ghi rõ vào mục **"Cần bên lõi bổ sung"** trong PR, không tự sửa file ngoài vùng sở hữu.

---

## 4. Hợp đồng dữ liệu với lõi game (`BanhCuoi100Tang.GameEvents`)

UI chỉ **ĐỌC** trạng thái và gọi các hàm điều khiển hợp lệ do lõi cung cấp (nhớ hủy đăng ký event trong `OnDisable`):

| Event | Tham số | Dùng cho |
| --- | --- | --- |
| `WinsChanged` | `(int wins, int targetWins)` | Ô hiển thị `WIN -3/10` (hỗ trợ số âm & vô hạn khi `targetWins == 0`) |
| `FloorChanged` | `(int floor, int goalFloors)` | Tiến độ `Tầng 47/100` + thanh tiến độ `%` |
| `BaseHpChanged` | `(float hp, float maxHp)` | Thanh HP Đế Đặt Bánh, nháy/rung khi `< 35%` |
| `LivesChanged` | `(int lives, int maxLives)` | Hàng icon mạng kem |
| `EffectStarted` | `EffectNotice { Side (Help/Sabotage), EffectId, DisplayName, Tier, Amount, FloorDelta, BaseHpDelta, UserName, AvatarUrl }` | Thẻ thông báo **Trái (Giúp)** / **Phải (Phá)** + sticker 2D |
| `QueueChanged` | `(int totalCount, QueuePreviewItem[] nextItems)` | Thanh hàng đợi var vô tận + số lượng lệnh chờ |
| `PopupRequested` | `(string popupId, string fallbackText, Vector3 worldPos)` | Chữ tượng thanh 2D (`BẸP!`, `TING!`, `RỘP!`, `BỊCH!`, `TOANG!`, `VỠ ĐẾ!`) |
| `RoundEnded` | `RoundEndInfo { Won, Reason (GoalReached/OutOfLives/BaseDestroyed), Wins, TargetWins, SessionGoalReached }` | Chờ animation xong → hiện `EndScreen` + nút **"Tiếp tục"** |
| `RoundStarted` | | Ẩn `EndScreen`, làm mới HUD cho ván mới (không xóa thanh hàng đợi) |
| `LeaderboardChanged` | `(RankEntry[] topPha, RankEntry[] topGiup)` | Dải Top Phá / Top Giúp ở đáy màn hình |
| `HudVisibilityChanged` | `bool visible` | Phím `F2` ẩn/hiện toàn bộ UI |
| `SettingsMenuRequested` | | Phím `F10` bật/tắt menu cài đặt |
| `ConnectionStatusChanged` | `string status` | Chấm trạng thái kết nối TikTool nhỏ ở góc |

**Lệnh UI được phép gọi về lõi:**
- `RoundManager.I.ContinueNextRound()` — gắn vào nút **"Tiếp tục"** trên `EndScreen` (và phím `Enter` khi đang ở trạng thái `waiting_continue`).
- `RoundManager.I.AdjustWins(int delta)` / `RoundManager.I.ResetWins()` — dùng cho nút `+1 Win` / `−1 Win` / `Reset Win` trong menu `F10`.
- `GameSettings.Save()` — lưu cấu hình từ menu `F10`.

---

## 5. Danh sách việc cần làm (theo thứ tự)

### Phần A — Giao diện (UI) trong Unity

#### UI-1. Font tiếng Việt
- Tải **Be Vietnam Pro** (Bold, ExtraBold) và **Baloo 2** (ExtraBold, cho chữ tiêu đề & tượng thanh) từ Google Fonts (giấy phép OFL), đặt vào `Assets/_Game/UI/Fonts/`.
- Import TMP Essential Resources, tạo TMP Font Asset chế độ **Dynamic** để hiện đúng mọi tên người xem có dấu tiếng Việt; ký tự không có trong font bỏ qua sạch, không hiện ô vuông.

#### UI-2. Khung `UIRoot.prefab` vuông `1080×1080`
- Canvas **Screen Space - Camera**, Canvas Scaler **Scale With Screen Size `1080×1080`**, match `0.5` để UI luôn gọn trong khung vuông kể cả khi cửa sổ bị kéo méo.
- EventSystem dùng `InputSystemUIInputModule`.
- Viết `UIBootstrap` tự gắn prefab và tắt `DebugHud`.

#### UI-3. HUD mép trên (gọn trong ~12% chiều cao trên cùng)
1. **Ô số Win** (góc trên trái): hiển thị `WIN 4 / 20` (hoặc `WIN 4` nếu `targetWins == 0`). Khi `wins < 0` đổi màu đỏ rực + nhún mạnh (`WIN -12 / 10`), khi tăng thì nhún xanh vàng.
2. **Ô tiến độ tầng** (góc trên phải): `Tầng 47 / 100` (cập nhật động theo `goalFloors`), kèm thanh tiến độ nhỏ.
3. **Hàng mạng kem** (dưới ô Win): hiện icon cupcake từ ChatGPT (fallback vòng tròn màu nếu chưa có ảnh).
4. **Thanh HP Đế Đặt Bánh** (dưới ô tiến độ tầng): hiện `HP Đế 80/100`, chuyển màu Xanh → Vàng → Đỏ và rung nhẹ khi dưới 35%.

#### UI-4. Cột thông báo 2 bên — GIÚP bên TRÁI, PHÁ bên PHẢI (trọng tâm thẩm mỹ)
- **Bên TRÁI màn hình**: danh sách thẻ trượt vào từ mép trái cho mọi `EffectStarted` có `Side == Help` (tông xanh lá/vàng, dùng `card_help_left.png`).
- **Bên PHẢI màn hình**: danh sách thẻ trượt vào từ mép phải cho mọi `EffectStarted` có `Side == Sabotage` (tông đỏ/cam, dùng `card_sabotage_right.png`).
- Mỗi thẻ gồm: avatar người xem (tải bất đồng bộ + cache, có ảnh mặc định nếu lỗi), icon hiệu ứng (nạp theo `EffectId`, fallback chữ nếu chưa có), tên người xem, tên hiệu ứng và nhãn tác dụng nổi bật (`+10 TẦNG`, `−20 TẦNG`, `−30 HP ĐẾ`…).
- **Pool sẵn thẻ** (tối đa 4 thẻ hiển thị đồng thời mỗi bên, thẻ cũ tự đẩy lên và mờ dần sau ~3 giây) để khi hàng đợi xả 1 lệnh/giây chồng lên nhau vẫn giữ 60 FPS, không cấp phát rác mỗi frame.

#### UI-5. Thanh hàng đợi var vô tận & Top 2 phe (gọn trong ~12% đáy màn hình)
1. **Thanh hàng đợi (`QueueBar`)**: hiển thị tổng số lệnh đang chờ không giới hạn (vd. `Hàng đợi: 128 🔥`), màu nóng dần khi trên 20 / 50 / 100 lệnh, kèm tối đa 8 icon hiệu ứng kế tiếp sắp chạy (viền xanh = Giúp, viền đỏ = Phá).
2. **Dải Top Phá / Top Giúp**: một dòng gọn dưới cùng (`Top Phá: #1 @abc (45) | Top Giúp: #1 @xyz (38)`), luân phiên Top 1–3 hoặc hiển thị ngắn gọn.
3. **Chấm kết nối** siêu nhỏ ở góc dưới phải (mờ, không che nội dung).

#### UI-6. Màn kết thúc ván (`EndScreen`) có nút "Tiếp tục" & Chữ tượng thanh 2D (`PopText`)
- **Màn kết thúc ván**:
  - Sau khi animation thắng/thua xong (`waiting_continue`), hiện bảng kết quả dùng `banner_win.png` / `banner_lose.png`, lý do kết thúc (Đạt đỉnh / Hết mạng / Vỡ đế bánh), biến động Win (`+1 Win` hoặc `−1 Win`), số lệnh vẫn còn đang chờ trong hàng đợi cho ván sau (vd. `"Còn 42 hiệu ứng đang chờ ván sau!"`), và **nút bấm to "TIẾP TỤC"** (`RoundManager.I.ContinueNextRound()`). **Tuyệt đối không tự đếm ngược rồi tự sang ván.**
  - Nếu đạt `targetWins` (`SessionGoalReached == true`): hiện thêm màn tổng kết buổi live (Top 5 Phá + Top 5 Giúp) với 2 nút: **Chơi tiếp (vô hạn)** và **Reset Win về 0**.
- **Chữ tượng thanh 2D (`PopText`)**: pool 10 object bật nảy (squash & stretch) tại vị trí màn hình từ `PopupRequested`, ưu tiên ảnh 2D từ ChatGPT (`Assets/_Game/UI/Popups/pop_*.png`), chưa có ảnh thì dùng chữ TMP font `Baloo 2` viền dày.

#### UI-7. Menu cài đặt `F10`
- Bật/tắt khi nhận `SettingsMenuRequested`.
- Cho phép streamer chỉnh trực tiếp và bấm **Lưu** (`GameSettings.Save()`):
  - `goalFloors` (số tầng để thắng, vd. 20 / 50 / 100 / 200 hoặc nhập số tự do)
  - `targetWins` (mục tiêu số Win buổi live, `0` = vô hạn)
  - `baseMaxHp` (HP tối đa đế đặt bánh) và `baseDamagePerOverflowFloor` (sát thương mỗi tầng phá dư)
  - `livesPerRound` (số mạng kem mỗi ván)
  - `queueIntervalSec` (khoảng cách hàng đợi, mặc định `1.0` giây)
  - `windowSize` (`720` / `1080` / `1440`)
  - Thanh trượt âm lượng nhạc nền / SFX + công tắc bật/tắt **TTS loa làng**
  - Nút thao tác nhanh cho streamer: **`+1 Win`**, **`−1 Win`**, **`Reset Win`**, **`Xóa hàng đợi`**.

---

### Phần B — Tìm & nhập tài nguyên 3D, hoạt ảnh, âm thanh miễn phí (`A-1`)

**Nguyên tắc giấy phép bắt buộc:**
- Model 3D & SFX: chỉ lấy **CC0** (Kenney, Quaternius, Poly Pizza lọc CC0, Freesound lọc CC0) hoặc gói **free** chính thức Unity Asset Store (Cartoon FX Remaster Free, DOTween Free).
- Hoạt ảnh: **Mixamo** (tài khoản Adobe free, dùng thương mại được).
- Nhạc nền: **Kevin MacLeod (`incompetech.com`)** giấy phép **CC-BY 4.0** — **bắt buộc ghi đầy đủ credit** theo đúng chuẩn tác giả vào `Game/BanhCuoi100Tang/CREDITS.md`.
- Không dùng bản trả phí, bản dùng thử, "free for personal use", hay tài nguyên dính thương hiệu.

| Nhóm | Cần tìm | Nguồn gợi ý | Đặt vào |
| --- | --- | --- | --- |
| Đồ ăn & bánh | Bánh kem, dâu, cherry, quầy, lò nướng, bàn đĩa đế bánh | Kenney Food Kit, Kenney Furniture Kit (CC0) | `Art/Food/`, `Art/Furniture/` |
| Nhân vật người (rig Humanoid) | Chef Bông (vui tính), Bà Tám, Bà Ngoại, Ông Trưởng Thôn, cô dâu, thợ phụ, đám nhóc | Quaternius Ultimate Modular Men & Women (CC0) | `Art/Characters/` |
| Con vật | Mèo cam (Mèo Hoàng Thượng), chuột, ruồi | Quaternius Ultimate Animated Animals, Poly Pizza (CC0) | `Art/Animals/` |
| Phông nền 6 chặng | Nhà ngói làng, mây, diều, máy bay, vệ tinh, hành tinh/mặt trăng | Kenney Nature / City / Space Kit, Quaternius (CC0) | `Art/Environment/` |
| Hoạt ảnh | Đứng chờ, hò reo, ôm đầu hoảng hốt, cười chống nạnh, nhảy ăn mừng, ném dép | Mixamo | `Art/Animations/` |
| Âm thanh SFX | Ting hoàn hảo, bẹp cắt bánh, rắc/vỡ đế bánh, rầm rơi tầng, ruồi vo ve, chuột rộp rộp, mèo meo, còi báo động, pháo bắn, nút bấm UI | Kenney Audio, Freesound (lọc CC0) | `Audio/SFX/` |
| Nhạc nền | 2–3 bản vui nhộn lặp mượt (bình thường + cao trào) | Kevin MacLeod (`Monkeys Spinning Monkeys`, `Sneaky Snitch`, `Run Amok` — CC-BY 4.0) | `Audio/Music/` |

- **Mỗi gói tải về ghi ngay 1 dòng vào `Game/BanhCuoi100Tang/CREDITS.md`**: tên gói/bài, tác giả, link gốc, giấy phép, ngày tải.
- **Chỉ import sạch vào thư mục trên (kèm `.meta`), không tự sửa `GameAssets.asset` hay scene `Main.unity`**; liệt kê rõ đường dẫn từng prefab/clip trong mô tả PR để bên code lõi gắn vào game.

---

## 6. Tiêu chí nghiệm thu

- Play scene `Main`: không lỗi đỏ Console, `DebugHud` tự tắt, `UIRoot` hiện gọn trong khung vuông `1080×1080` kể cả khi kéo méo cửa sổ Game view.
- Bấm `F1–F8` (Phá) hiện thẻ trượt từ **bên PHẢI**, bấm `Shift+F1–F8` (Giúp) hiện thẻ trượt từ **bên TRÁI**, tên người xem có dấu tiếng Việt hiển thị chuẩn.
- Thử spam 50+ lệnh liên tiếp: thanh hàng đợi tăng mượt, đếm đúng tổng lệnh, giữ ≥ 60 FPS.
- Thử thua ván (hết mạng hoặc vỡ HP đế): số Win giảm xuống số âm (`-1 / 10`), hiện `EndScreen`, game **dừng chờ bấm nút "Tiếp tục"** (không tự chạy lại), bấm "Tiếp tục" thì các lệnh còn trong hàng đợi chạy tiếp sang ván mới.
- Mở `F10`: đổi `goalFloors` (vd. 20 tầng), đổi `targetWins`, thử nút `+1 Win` / `−1 Win`, bấm Lưu — HUD cập nhật đúng.
- `F2` ẩn/hiện toàn bộ UI sạch sẽ.
- `CREDITS.md` ghi đủ nguồn, giấy phép và credit CC-BY 4.0 cho mọi bản nhạc Kevin MacLeod.
- Build `.exe` thành công 0 lỗi, chạy kịch bản test tự động và `npm test` xanh toàn bộ.
