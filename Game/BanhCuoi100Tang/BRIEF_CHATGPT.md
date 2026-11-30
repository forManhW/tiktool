# Brief cho ChatGPT: Hình ảnh 2D, hiệu ứng chữ & nội dung chữ

> Cách dùng: dán **mục 1 + mục 2** vào ChatGPT trước (để nó hiểu bối cảnh và quy tắc), sau đó dán từng yêu cầu ở mục 3 và mục 4.
> Ảnh nhận được: tải về, đổi tên đúng như bảng, chép vào thư mục ghi ở đầu mỗi bảng trong `Game/BanhCuoi100Tang/UnityProject/`. Chép xong thì báo bên phụ trách ghép vào game (xem mục 3.7).

---

## 1. Bối cảnh (dán cho ChatGPT)

Tôi đang làm game 3D tương tác cho TikTok LIVE tên **"Bánh Cưới 100 Tầng"**.

- Cốt truyện: **Làng Bánh Bông Lan**, đại tiệc cưới của **Ông Trưởng Thôn** và cô dâu. **Chef Bông** (nhân vật của streamer, thợ bánh vui tính đội nón đầu bếp siêu cao) phải xếp đủ số tầng bánh mục tiêu (mặc định 100 tầng, chỉnh được) để ghi **+1 Win**.
- Bên dưới tháp bánh là **Đế Đặt Bánh** có thanh máu HP. Nếu hết 3 mạng hoặc bị phá vỡ đế đặt bánh thì thua ván (**−1 Win**, số Win có thể âm như `−100 / 10`).
- Người xem tặng quà, follow, tim, comment, share bất cứ lúc nào để kéo co giữa 2 phe:
  - **Phe GIÚP (Hội Dân Làng Đói Bụng)**: cầm đầu bởi **Bà Ngoại Nội Trợ** cùng đám nhóc hò reo. Thông báo phe Giúp trượt ra ở **bên TRÁI màn hình** (tông xanh lá / vàng ấm).
  - **Phe PHÁ (Hội Ghen Ăn Tức Ở)**: cầm đầu bởi **Bà Tám Bánh Mì** (tiệm bánh đối thủ). Thông báo phe Phá trượt ra ở **bên PHẢI màn hình** (tông đỏ / cam).
- Phông nền đổi theo tỉ lệ độ cao: tiệm bánh → mái ngói làng → tháp nước & diều → máy bay → vũ trụ → mặt trăng có chú Cuội.
- Màn hình game **vuông 1080×1080**, người xem nhìn chủ yếu trên điện thoại, nên mọi hình phải **đậm, tương phản cao, nhìn rõ cả khi thu nhỏ**.

---

## 2. Quy tắc phong cách & nội dung (dán cho ChatGPT)

- Phong cách: **3D low-poly / hoạt hình kẹo ngọt tươi sáng**, khối bo tròn dễ thương, viền sáng, ánh sáng mềm, vui nhộn kiểu game mobile.
- Bảng màu chính:
  - Bánh & bối cảnh: hồng dâu `#FF8FB1`, kem vani `#FFF4D6`, xanh matcha `#8BC34A`, socola `#6D4C41`, vàng nhấn `#FFD43B`.
  - Phe GIÚP (trái): xanh ngọc / xanh lá tươi `#2ECC71`, vàng ấm `#FFD43B`.
  - Phe PHÁ (phải): đỏ san hô `#FF4757`, cam rực `#FF7F50`.
- Icon & sticker: **PNG nền trong suốt**, một vật thể ở giữa, chừa lề ~8%, **không có chữ** (trừ nhóm chữ tượng thanh ở mục 3.3 và logo).
- **QUY TẮC CẤM TUYỆT ĐỐI**:
  - **Không body-shaming** dưới bất kỳ hình thức nào trong cả hình vẽ lẫn câu chữ (cấm dùng các yếu tố/từ ngữ như béo, mập, lùn, da đen, miệt thị ngoại hình). Tất cả nhân vật, con vật, tên gọi đều đi theo hướng **hài hước, dễ thương hoặc ngầu** (ví dụ: Chef Bông vui tính đội nón siêu cao, Mèo Hoàng Thượng oai vệ đội vương miện, Chuột đặc vụ đeo kính râm).
  - **Không dùng hình/logo có bản quyền** (Outfit7, Talking Tom, Disney, Pokémon, logo TikTok, người thật).
- Ảnh có chữ tiếng Việt phải **đúng chính tả và đúng dấu**. Nếu ảnh bị sai dấu, tạo bản không chữ để game tự đè font tiếng Việt (`Baloo 2` / `Be Vietnam Pro`).

---

## 3. Hình ảnh cần làm

### 3.1 Icon hiệu ứng (512×512, PNG trong suốt) → `Assets/_Game/UI/Icons/`

#### A. Nhóm Phe PHÁ (11 icon)

| Tên file | Nội dung | Màu chủ đạo |
| --- | --- | --- |
| `icon_pha_ruoi.png` | Chú ruồi hoạt hình mắt to dễ thương đeo kính phi công, cánh rung | Đỏ + vàng |
| `icon_pha_ca_phe.png` | Ly cà phê sữa đá Việt Nam đổ nghiêng tóe tia sét năng lượng | Nâu cà phê + cam |
| `icon_pha_banh_flan.png` | Miếng bánh flan caramel núng nính đang nhảy múa, có nốt nhạc quanh | Vàng caramel + đỏ |
| `icon_pha_chuot.png` | Chú chuột đặc vụ đeo kính râm ngầu lòi, tay cầm mẩu bánh | Xám + đỏ |
| `icon_pha_mat_dien.png` | Cần gạt cầu dao điện bật tắt kèm tia chớp nhỏ và bóng đèn tắt | Đen xanh + vàng |
| `icon_pha_quat_tran.png` | Cánh quạt trần quay vù vù tạo lốc gió xoáy màu trắng xanh | Xanh thép + đỏ |
| `icon_pha_meo_hoang_thuong.png` | Chú mèo cam oai vệ đội vương miện vàng, giơ chân trước ra dáng gạt đồ | Cam + vàng |
| `icon_pha_sau_rieng.png` | Quả sầu riêng gai góc bốc lửa lao xuống như thiên thạch | Xanh gai + lửa đỏ cam |
| `icon_pha_tru_tang.png` | Miếng bánh kem có mũi tên đỏ to chỉ xuống dưới, mảnh bánh văng ra | Đỏ + hồng |
| `icon_pha_dap_de.png` | Cây búa hơi hoạt hình đập vào đế đĩa bánh làm nứt tia sáng đỏ | Đỏ + xám kim loại |
| `icon_pha_ngau_nhien.png` | Hộp quà bí ẩn màu tím đỏ có dấu "?" phát sáng lấp lánh, buộc nơ tinh nghịch | Tím + đỏ + vàng |

#### B. Nhóm Phe GIÚP (12 icon)

| Tên file | Nội dung | Màu chủ đạo |
| --- | --- | --- |
| `icon_giup_ho_reo.png` | Chiếc loa cầm tay màu xanh vàng cùng lá cờ nhỏ cổ vũ rực rỡ | Xanh lá + vàng |
| `icon_giup_laser.png` | Chiếc nón cối nhỏ kết hợp tâm ngắm tia laser đỏ phát sáng chuẩn xác | Xanh bộ đội + tia đỏ |
| `icon_giup_cot_tre.png` | Hai cây tre xanh buộc dây chéo tạo khung chống chắc chắn | Xanh tre + vàng |
| `icon_giup_kem_dinh.png` | Đui bắt kem đang bóp ra dải kem xanh phát sáng lấp lánh | Xanh mint + trắng |
| `icon_giup_long_ban.png` | Chiếc lồng bàn lưới bo tròn màu xanh trong suốt phát ánh sáng khiên bảo vệ | Xanh ngọc + trắng |
| `icon_giup_noi_banh.png` | Cây cán bột gỗ lấp lánh sao vàng kèm hai mũi tên nở rộng sang hai bên | Vàng gỗ + xanh lá |
| `icon_giup_tho_phu.png` | Chiếc nón đầu bếp trắng có tia chớp tốc độ và ngôi sao vàng | Trắng + xanh + vàng |
| `icon_giup_phao_banh.png` | Khẩu thần công hoạt hình dễ thương đang bắn ra bánh kem và pháo hoa | Đỏ vàng + xanh |
| `icon_giup_cong_tang.png` | Tầng bánh kem dâu lấp lánh có mũi tên xanh to chỉ lên trên | Xanh lá + hồng dâu |
| `icon_giup_sua_de.png` | Cờ lê + búa gỗ phát sáng xanh đang sửa chiếc đĩa đế bánh lấp lánh | Xanh ngọc + vàng |
| `icon_giup_them_mang.png` | Chiếc bánh cupcake kem dâu có trái tim vàng phát sáng phía trên | Hồng + vàng |
| `icon_giup_ngau_nhien.png` | Mâm cỗ phủ lồng vải đỏ vàng phát sáng với dấu "?" vui tươi | Vàng + xanh lá |

**Prompt mẫu cho icon** (đổi phần in nghiêng cho từng dòng):
> Tạo icon game 512x512, nền trong suốt, phong cách 3D hoạt hình kẹo ngọt dễ thương, ánh sáng mềm, viền sáng rõ, nhìn rõ khi thu nhỏ còn 64px. Nội dung: *chú mèo cam oai vệ đội vương miện vàng, giơ chân trước ra dáng gạt đồ, biểu cảm ngầu hài hước*. Một vật thể ở giữa, chừa lề 8%, không chữ, không logo thương hiệu.

---

### 3.2 Khung giao diện & Thẻ thông báo Trái / Phải (PNG trong suốt) → `Assets/_Game/UI/Sprites/`

| Tên file | Kích thước | Nội dung |
| --- | --- | --- |
| `logo.png` | 1024×1024 | Logo game "BÁNH CƯỚI 100 TẦNG" kiểu chữ hoạt hình kem dâu vàng, có nón đầu bếp và vương miện nhỏ trang trí. Kiểm tra kỹ dấu tiếng Việt |
| `card_help_left.png` | 520×160 | **Thẻ thông báo phe GIÚP (trượt từ bên TRÁI)**: khung bo tròn tông xanh lá/ngọc `#2ECC71` viền vàng kem, bên trái có vòng tròn gắn avatar/icon, phần phải trống để game viết tên người xem + tác dụng (`+10 tầng`) |
| `card_sabotage_right.png` | 520×160 | **Thẻ thông báo phe PHÁ (trượt từ bên PHẢI)**: khung bo tròn tông đỏ cam `#FF4757` viền vàng, bên phải có vòng tròn gắn avatar/icon, phần trái trống để game viết tên người xem + tác dụng (`-10 tầng`) |
| `hud_win_frame.png` | 420×110 | Khung hiển thị số Win (vd. `WIN -3/10`), bên trái có chiếc cúp vàng nhỏ, phần giữa trống nền tối nhẹ |
| `hud_floor_frame.png` | 420×110 | Khung hiển thị tiến độ tầng (`47/100`), viền kem hồng dâu, phần giữa trống |
| `base_hp_frame.png` | 520×76 | Khung thanh máu Đế Đặt Bánh kiểu viền bánh quy/kim loại tròn, bên trái có icon chiếc đĩa đế bánh, ruột trống |
| `icon_life_cream.png` | 128×128 | Icon 1 mạng kem còn nguyên: bánh cupcake dâu tươi sáng |
| `icon_life_empty.png` | 128×128 | Icon 1 mạng kem đã mất: khung bóng mờ màu xám nhạt của bánh cupcake |
| `queue_bar_frame.png` | 960×96 | Thanh ngang bo tròn hiển thị hàng đợi var ở gần đáy màn hình, tông tím đậm viền vàng cam, bên trái có ngọn lửa nhỏ, phần giữa trống |
| `banner_win.png` | 960×320 | Dải băng chúc mừng THẮNG VÁN màu vàng hồng, pháo hoa + hoa cưới 2 bên, trống ở giữa để game viết chữ |
| `banner_lose.png` | 960×320 | Dải băng THUA VÁN hài hước màu đỏ cam, mảnh đế vỡ + chiếc dép hoạt hình trang trí ở góc, trống ở giữa |
| `btn_continue.png` | 440×120 | Nút bấm 3D bóng bẩy màu xanh lá tươi bo tròn (không có chữ bên trong để game viết "TIẾP TỤC") |

---

### 3.3 Sticker chữ tượng thanh 2D (512×256, PNG trong suốt) → `Assets/_Game/UI/Popups/`

Dùng bật nảy lên ngay chỗ va chạm / hiệu ứng để tạo độ hài hoạt hình:

| Tên file | Chữ trên ảnh | Màu & cảm giác |
| --- | --- | --- |
| `pop_bep.png` | **BẸP!** | Kem hồng + vàng, giọt kem bắn xung quanh (khi cắt bánh) |
| `pop_ting.png` | **TING!** | Vàng sáng + sao lấp lánh (khi thả hoàn hảo) |
| `pop_rop.png` | **RỘP!** | Cam vàng kiểu truyện tranh (khi chuột đặc vụ gặm) |
| `pop_bich.png` | **BỊCH!** | Xanh ngọc + sóng tròn (khi hiệu ứng phá đập bật khỏi lồng bàn) |
| `pop_toang.png` | **TOANG!** | Đỏ cam rực kiểu truyện tranh nổ (khi bị trừ nhiều tầng) |
| `pop_vo_de.png` | **VỠ ĐẾ!** | Đỏ đen tia sét nứt vỡ (khi HP đế đặt bánh về 0) |
| `pop_cuu_kip.png` | **CỨU KỊP!** | Xanh lá + tia sáng vàng (khi phe Giúp hồi đế hoặc bơm tầng mạnh) |

> Nếu ảnh bị lỗi dấu tiếng Việt (như dấu nặng ở "BẸP!", "RỘP!", "BỊCH!"), nhờ ChatGPT làm **khung bong bóng truyện tranh không chữ** (màu đỏ nổ / vàng sao / xanh bật nảy) để Gemini ghép chữ bằng font `Baloo 2` trong Unity — vừa chuẩn 100% dấu vừa sắc nét!

---

### 3.4 Texture hiệu ứng hạt 3D (512×512, nền ĐEN tuyền `#000000`) → `Assets/_Game/VFX/Textures/`

**Quy tắc bắt buộc dán kèm khi tạo texture hạt:**
- **Nền đen tuyền `#000000`** (không dùng nền trong suốt kẻ caro). Game dùng chế độ cộng sáng (Additive) nên nền đen tự biến mất.
- Vật thể nằm giữa ảnh, **mờ dần về mép**, không chạm cạnh, không chữ, không khung, không bóng đổ.

| Tên file | Nội dung | Dùng cho |
| --- | --- | --- |
| `fx_cream_splat.png` | Giọt kem tròn mềm bắn tia, màu trắng (game tự tô theo vị bánh) | Kem văng khi cắt bánh, thả tầng |
| `fx_glow.png` | Chấm sáng tròn mềm, sáng nhất ở tâm | Kem dính phát sáng, hào quang hoàn hảo, laser |
| `fx_star.png` | Ngôi sao 5 cánh bo tròn hoạt hình, vàng `#FFD43B` | Thả hoàn hảo, thợ phụ xếp bánh, ăn mừng |
| `fx_confetti.png` | 12 mảnh pháo giấy màu sắc tươi sáng rải rác | Pháo hoa thắng ván, đại pháo bánh kem |
| `fx_smoke.png` | Cụm khói tròn mềm xám trắng | Bột mì khi Bà Ngoại cán bánh, đế bánh sắp vỡ |
| `fx_fire.png` | Ngọn lửa đơn hình giọt nước, lõi trắng | Đuôi thiên thạch sầu riêng |
| `fx_impact_ring.png` | Vòng sóng xung kích tròn viền sáng trắng, tâm rỗng | Sầu riêng đáp, đập đế bánh, lồng bàn chặn |
| `fx_crack_decal.png` | Mạng vết nứt hình mạng nhện, nét đậm rõ (nền trong suốt PNG) | Phủ lên mặt Đế Đặt Bánh khi HP dưới 50% và 25% |

---

### 3.5 Texture bánh & đế (1024×1024, liền mạch / seamless) → `Assets/_Game/Art/Textures/`

Nhìn thẳng từ trên xuống, ánh sáng đều, **không bóng đổ**, 4 cạnh khớp nhau khi lặp:

| Tên file | Nội dung |
| --- | --- |
| `tex_cake_sponge.png` | Bề mặt bánh bông lan mềm xốp màu vàng kem nhạt `#FFF4D6` |
| `tex_cake_dalon.png` | Sọc ngang xen kẽ xanh lá dứa và vàng đậu xanh của bánh da lợn, màu tươi hoạt hình |
| `tex_cake_banhchung.png` | Lá dong xanh buộc lạt tre vuông vức kiểu bánh chưng hoạt hình dễ thương |
| `tex_base_pedestal.png` | Mặt đĩa / đế gỗ khảm viền vàng kiểu bàn tiệc cưới làng quê |

---

### 3.6 Ảnh concept (tham khảo tìm model 3D, không đưa vào game) & Thumbnail

**Concept** → `Game/BanhCuoi100Tang/concept/`:
- `concept_cast.png`: Chef Bông (vui tính, nón đầu bếp siêu cao), Bà Tám Bánh Mì (khăn rằn, chống nạnh tinh nghịch), Bà Ngoại Nội Trợ (áo bà ba, cầm cây cán bột) đứng cạnh nhau, phong cách 3D low-poly kẹo ngọt.
- `concept_animals.png`: Mèo Hoàng Thượng (mèo cam đội vương miện), chuột đặc vụ đeo kính râm, ruồi phi công mắt to — cùng phong cách 3D hoạt hình.
- `concept_scene.png`: Tháp bánh cưới nhiều tầng đầy màu sắc đặt trên đế bánh có viền vàng, giữa tiệm bánh làng quê nhìn góc 3/4.

**Thumbnail quảng bá LIVE** → `Game/BanhCuoi100Tang/promo/`:
- `thumbnail_live.png` (1080×1920): Tháp bánh cưới cao chọc trời tới mặt trăng, một bên Mèo Hoàng Thượng & quả sầu riêng bốc lửa lao xuống, một bên Bà Ngoại & đại pháo bánh kem bắn lên, chữ "BÁNH CƯỚI 100 TẦNG" + "PHÁ HAY GIÚP?".
- `thumbnail_square.png` (1080×1080): Bản vuông cùng nội dung.

---

### 3.7 Tóm tắt ai ghép ảnh nào

| Nhóm ảnh | Có trong game? | Ai ghép vào |
| --- | --- | --- |
| Icon hiệu ứng, khung UI, thẻ Trái/Phải, sticker 2D (3.1, 3.2, 3.3) | Có, lớp UI 2D | Gemini (code UI) |
| Texture hạt & bánh (3.4, 3.5) | Có, cảnh 3D | Bên code lõi game |
| Concept (3.6) | Không, để tham khảo | Gemini tham khảo tìm model 3D |
| Thumbnail (3.6) | Không, đăng TikTok | Chủ dự án |

---

## 4. Nội dung chữ cần viết (dán từng yêu cầu cho ChatGPT)

### 4.1 Câu thông báo Trái (Giúp) / Phải (Phá) & giọng đọc loa làng TTS
> Viết bộ câu thông báo siêu ngắn (tối đa 42 ký tự, tiếng Việt có dấu, hài hước, dễ thương/ngầu, TUYỆT ĐỐI không có từ ngữ body-shaming) dùng biến `{ten}` cho tên người xem và `{n}` cho số tầng/số lượng:
> - Mỗi hiệu ứng viết 3 biến thể cho: `pha_ruoi`, `pha_ca_phe`, `pha_banh_flan`, `pha_chuot`, `pha_mat_dien`, `pha_quat_tran`, `pha_meo_hoang_thuong`, `pha_sau_rieng`, `pha_tru_tang`, `pha_dap_de`, `giup_ho_reo`, `giup_laser`, `giup_cot_tre`, `giup_kem_dinh`, `giup_long_ban`, `giup_noi_banh`, `giup_tho_phu`, `giup_phao_banh`, `giup_cong_tang`, `giup_sua_de`, `giup_them_mang`.
> - Thêm 5 câu khi thắng ván (+1 Win), 5 câu khi vỡ đế bánh (−1 Win), 5 câu khi số Win đang bị âm.
> Trả về đúng một object JSON hợp lệ.

### 4.2 Dải hướng dẫn chạy đáy màn hình
> Viết 10 câu hướng dẫn ngắn (tối đa 38 ký tự, tiếng Việt có dấu, có thể kèm 1 emoji) cho người xem TikTok LIVE game "Bánh Cưới 100 Tầng": mời tặng quà/comment/follow để phá hoặc giúp Chef Bông; nhắc có thanh máu đế bánh có thể làm âm Win; hàng đợi không giới hạn càng gửi càng kịch tính. Không nhắc tên quà cụ thể, không hứa thưởng tiền/quà thật. Trả về mảng JSON các chuỗi.

### 4.3 Caption TikTok & kịch bản dẫn live
> 1. Viết 10 caption ngắn (<100 ký tự) + 5 hashtag quảng bá buổi live "Bánh Cưới 100 Tầng" (kéo co xếp bánh, có kèo âm Win cực vui).
> 2. Viết 20 câu nói ngắn cho streamer dẫn live: mở màn đặt mục tiêu Win, lúc bị đẩy xuống âm Win, lúc Mèo Hoàng Thượng / Thiên thạch sầu riêng rơi, lúc đế bánh sắp vỡ, lúc Đại pháo bánh kem cứu nguy, lúc chuẩn bị bấm nút Tiếp tục sang ván mới. Giọng hài hước, văn minh, không body-shaming, không hứa thưởng tiền.

---

## 5. Không nhờ ChatGPT làm

- **Code C# / JS** cho project Unity và TikTool.
- **Model 3D** (Gemini tìm nguồn CC0 hợp lệ).
- **Âm thanh, nhạc nền** (Gemini tìm nguồn CC0 / CC-BY 4.0 có credit rõ ràng).
