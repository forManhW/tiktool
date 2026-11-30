# Bộ ảnh 2D Bánh Cưới

Ảnh dựng bằng công cụ tạo ảnh tích hợp. Mỗi hàng là một PNG riêng. Toàn bộ bộ ảnh bỏ cụm chữ “100 tầng”. Không dùng yếu tố miệt thị ngoại hình hoặc logo thương hiệu.

Icon, sprite UI, sticker và texture hạt dùng PNG RGBA. Texture hạt được xuất lại sang straight alpha theo yêu cầu tách nền. Material cộng sáng đọc alpha của texture với kiểu hòa trộn `SrcAlpha One`. Concept, thumbnail và texture bề mặt phủ kín ảnh.

Các prompt dưới đây mô tả bản bàn giao để tái tạo cùng thông số.

## 23 icon hiệu ứng

Sprite một chủ thể, 3D hoạt hình kẹo ngọt, lề 8%, silhouette rõ ở 64 px, alpha ở bên ngoài, tránh nền màu và huy hiệu góc.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_ruoi.png` (512×512) — Chú ruồi hoạt hình mắt to dễ thương đeo kính phi công, cánh rung | Đỏ + vàng

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_ca_phe.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Ly cà phê sữa đá Việt Nam đổ nghiêng tóe tia sét năng lượng | Nâu cà phê + cam. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_banh_flan.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Miếng bánh flan caramel núng nính đang nhảy múa, có nốt nhạc quanh | Vàng caramel + đỏ. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_chuot.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Chú chuột đặc vụ đeo kính râm ngầu lòi, tay cầm mẩu bánh | Xám + đỏ. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_mat_dien.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Cần gạt cầu dao điện bật tắt kèm tia chớp nhỏ và bóng đèn tắt | Đen xanh + vàng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_quat_tran.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Cánh quạt trần quay vù vù tạo lốc gió xoáy màu trắng xanh | Xanh thép + đỏ. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_meo_hoang_thuong.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Chú mèo cam oai vệ đội vương miện vàng, giơ chân trước ra dáng gạt đồ | Cam + vàng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_sau_rieng.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Quả sầu riêng gai góc bốc lửa lao xuống như thiên thạch | Xanh gai + lửa đỏ cam. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_tru_tang.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Miếng bánh kem có mũi tên đỏ to chỉ xuống dưới, mảnh bánh văng ra | Đỏ + hồng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_dap_de.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Cây búa hơi hoạt hình đập vào đế đĩa bánh làm nứt tia sáng đỏ | Đỏ + xám kim loại. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_pha_ngau_nhien.png` (512×512) — Hộp quà bí ẩn màu tím đỏ có dấu "?" phát sáng lấp lánh, buộc nơ tinh nghịch | Tím + đỏ + vàng

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_ho_reo.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Chiếc loa cầm tay màu xanh vàng cùng lá cờ nhỏ cổ vũ rực rỡ | Xanh lá + vàng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_laser.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Chiếc nón cối nhỏ kết hợp tâm ngắm tia laser đỏ phát sáng chuẩn xác | Xanh bộ đội + tia đỏ. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_cot_tre.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Hai cây tre xanh buộc dây chéo tạo khung chống chắc chắn | Xanh tre + vàng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_kem_dinh.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Đui bắt kem đang bóp ra dải kem xanh phát sáng lấp lánh | Xanh mint + trắng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_long_ban.png` (512×512) — Chiếc lồng bàn lưới bo tròn màu xanh trong suốt phát ánh sáng khiên bảo vệ | Xanh ngọc + trắng

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_noi_banh.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Cây cán bột gỗ lấp lánh sao vàng kèm hai mũi tên nở rộng sang hai bên | Vàng gỗ + xanh lá. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_tho_phu.png` (512×512) — Chiếc nón đầu bếp trắng có tia chớp tốc độ và ngôi sao vàng | Trắng + xanh + vàng

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_phao_banh.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Khẩu thần công hoạt hình dễ thương đang bắn ra bánh kem và pháo hoa | Đỏ vàng + xanh. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_cong_tang.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Tầng bánh kem dâu lấp lánh có mũi tên xanh to chỉ lên trên | Xanh lá + hồng dâu. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_sua_de.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Cờ lê + búa gỗ phát sáng xanh đang sửa chiếc đĩa đế bánh lấp lánh | Xanh ngọc + vàng. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_them_mang.png` (512×512) — Chiếc bánh cupcake kem dâu có trái tim vàng phát sáng phía trên | Hồng + vàng

- `UnityProject/Assets/_Game/UI/Icons/icon_giup_ngau_nhien.png` (512×512) — One isolated centered 3D mobile game cutout icon only, rounded candy low-poly rendering. Subject and colors: Mâm cỗ phủ lồng vải đỏ vàng phát sáng với dấu "?" vui tươi | Vàng + xanh lá. Every pixel outside the subject and its specified small accents has zero alpha. No backdrop, colored badge, tile, frame, scene, landscape, other object, lettering, brand mark or number. Keep the single object crisp at 64px on an arbitrary HUD. Square transparent canvas, at least 8 percent clear margin.

## 12 sprite UI

Sprite HUD mặt trước, màu kẹo ngọt, alpha ở bên ngoài. Khung và nút để trống để game tự hiển thị chữ và số.

- `UnityProject/Assets/_Game/UI/Sprites/logo.png` (1024×1024) — Square transparent logotype, decorative strawberry wedding cake, small chef hat and small crown, exact lettering only «BÁNH CƯỚI», three words maximum counting only the two requested written words, round pink with golden outline; no other lettering, numerals or labels.

- `UnityProject/Assets/_Game/UI/Sprites/card_help_left.png` (520×160) — Thẻ ngọc xanh viền vàng kem. Ổ tròn trống bên trái cho avatar. Ô xanh phẳng trống bên phải.

- `UnityProject/Assets/_Game/UI/Sprites/card_sabotage_right.png` (520×160) — Thẻ đỏ san hô viền vàng kem. Ổ tròn trống bên phải cho avatar. Ô đỏ phẳng trống bên trái.

- `UnityProject/Assets/_Game/UI/Sprites/hud_win_frame.png` (420×110) — Thanh màu đỏ rượu viền kem, cúp vàng nhỏ sát trái. Ruột trống, đủ chỗ cho game render số Win âm.

- `UnityProject/Assets/_Game/UI/Sprites/hud_floor_frame.png` (420×110) — Thanh viền hồng dâu và kem vani, ô giữa màu be trơn.

- `UnityProject/Assets/_Game/UI/Sprites/base_hp_frame.png` (520×76) — Thanh dài viền bánh quy và vàng, huy hiệu đĩa đế bánh nhỏ bên trái, rãnh tối trống.

- `UnityProject/Assets/_Game/UI/Sprites/icon_life_cream.png` (128×128) — Một cupcake kem dâu tươi sáng, góc nhìn rõ, ngoại vi trong suốt.

- `UnityProject/Assets/_Game/UI/Sprites/icon_life_empty.png` (128×128) — Bóng cupcake tông xám nhạt, đứng một mình trên nền alpha.

- `UnityProject/Assets/_Game/UI/Sprites/queue_bar_frame.png` (960×96) — Thanh tím đậm rất dài, viền cam vàng, ngọn lửa nhỏ bên trái, phần còn lại trống.

- `UnityProject/Assets/_Game/UI/Sprites/banner_win.png` (960×320) — Dải ruy băng vàng hồng tỷ lệ 3:1. Bánh cưới kem dâu nhỏ ở mép trái, hoa cưới và tia sáng ở mép phải. Chính giữa trống để game hiện kết quả.

- `UnityProject/Assets/_Game/UI/Sprites/banner_lose.png` (960×320) — 3:1 horizontal coral orange comedic defeat ribbon, very broad flat empty center, cracked cake stand fragments and one whimsical cartoon house slipper at opposite outer corners, candy low-poly. Genuine transparent surround. No lettering, numbers, labels, words, or logos.

- `UnityProject/Assets/_Game/UI/Sprites/btn_continue.png` (440×120) — Nút lá xanh bo tròn bóng nhẹ, để trống toàn bộ phần giữa.

## 7 sticker chữ tượng thanh

Sticker nền alpha, chữ đậm dễ đọc, chỉ dùng đúng câu chữ và dấu đã chỉ định.

- `UnityProject/Assets/_Game/UI/Popups/pop_bep.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "BẸP!" with correct Vietnamese accents. Bold readable rounded bubble letters over pink and yellow frosting splat, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "BẸP!".

- `UnityProject/Assets/_Game/UI/Popups/pop_ting.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "TING!" with correct Vietnamese accents. Bold readable rounded bubble letters over yellow stars and sparkling gold highlight, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "TING!".

- `UnityProject/Assets/_Game/UI/Popups/pop_rop.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "RỘP!" with correct Vietnamese accents. Bold readable rounded bubble letters over orange-gold jagged comic bite burst, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "RỘP!".

- `UnityProject/Assets/_Game/UI/Popups/pop_bich.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "BỊCH!" with correct Vietnamese accents. Bold readable rounded bubble letters over mint jade and circular shockwave ripples, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "BỊCH!".

- `UnityProject/Assets/_Game/UI/Popups/pop_toang.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "TOANG!" with correct Vietnamese accents. Bold readable rounded bubble letters over red and orange explosive jagged shapes, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "TOANG!".

- `UnityProject/Assets/_Game/UI/Popups/pop_vo_de.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "VỠ ĐẾ!" with correct Vietnamese accents. Bold readable rounded bubble letters over dark coral red lightning and stand plate cracks, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "VỠ ĐẾ!".

- `UnityProject/Assets/_Game/UI/Popups/pop_cuu_kip.png` (512×256) — Wide horizontal 2:1 isolated cartoon impact word sticker. The only typography must be exactly "CỨU KỊP!" with correct Vietnamese accents. Bold readable rounded bubble letters over vivid leaf green and bright gold rays, centered, compact, crisp cream outline, clear wide margins. True transparent exterior; no frames, other words, type, digits, labels, scenes, logos, brand or unrelated pictures. The main and ONLY text must be "CỨU KỊP!".

## 8 texture hạt

Chủ thể ở giữa, alpha trong suốt và mờ dần về mép, không bóng đổ. PNG xuất theo straight alpha.

- `UnityProject/Assets/_Game/VFX/Textures/fx_cream_splat.png` (512×512) — A single neutral white soft cartoon cream splat with droplets, pure whites and pale grays only, no color tint, no props. Square standalone additive particle texture for a 3D engine, center the visual with broad unused margin on every edge. Background pure RGB #000000, no transparency, no figures, text, numbers, lettering, decoration, cast shadow or borders.

- `UnityProject/Assets/_Game/VFX/Textures/fx_glow.png` (512×512) — A single perfectly circular white glow sprite, brightness smoothly and radially fading from a small white center to pure black, no hard edge, no ring, no object. Square standalone additive particle texture for a 3D engine, center the visual with broad unused margin on every edge. Background pure RGB #000000, no transparency, no figures, text, numbers, lettering, decoration, cast shadow or borders.

- `UnityProject/Assets/_Game/VFX/Textures/fx_star.png` (512×512) — A single rounded 5-point golden yellow #FFD43B star, flat animated visual, no face, no extra rays or decorations. Square standalone particle texture for a 3D engine. Center it with broad empty margins all around. Black canvas #000000 for conversion to straight RGBA alpha, no scene, character, cake, numbers, lettering, frame, shadow or additional artwork.

- `UnityProject/Assets/_Game/VFX/Textures/fx_confetti.png` (512×512) — Twelve individual small colorful paper confetti flecks floating loosely in a single centered cluster, only paper flecks. Square standalone particle texture for a 3D engine. Center it with broad empty margins all around. Black canvas #000000 for conversion to straight RGBA alpha, no scene, character, cake, numbers, lettering, frame, shadow or additional artwork.

- `UnityProject/Assets/_Game/VFX/Textures/fx_smoke.png` (512×512) — One low density diffuse grayscale soft rounded smoke cloud, subtle billows, no hard lines. Square standalone particle texture for a 3D engine. Center it with broad empty margins all around. Black canvas #000000 for conversion to straight RGBA alpha, no scene, character, cake, numbers, lettering, frame, shadow or additional artwork.

- `UnityProject/Assets/_Game/VFX/Textures/fx_fire.png` (512×512) — One isolated upright soft teardrop-shaped flame with orange red edge and white hot center, no objects, fuel or projectile. Square standalone particle texture for a 3D engine. Center it with broad empty margins all around. Black canvas #000000 for conversion to straight RGBA alpha, no scene, character, cake, numbers, lettering, frame, shadow or additional artwork.

- `UnityProject/Assets/_Game/VFX/Textures/fx_impact_ring.png` (512×512) — One white circular shockwave outline viewed straight on, hollow black center, thin softly feathered ring, geometrically circular. Square standalone particle texture for a 3D engine. Center it with broad empty margins all around. Black canvas #000000 for conversion to straight RGBA alpha, no scene, character, cake, numbers, lettering, frame, shadow or additional artwork.

- `UnityProject/Assets/_Game/VFX/Textures/fx_crack_decal.png` (512×512) — Mạng vết nứt hình mạng nhện, nét đậm rõ (nền trong suốt PNG) | Phủ lên mặt Đế Đặt Bánh khi HP dưới 50% và 25%

## 4 texture bề mặt

Texture vuông phủ kín, góc nhìn thẳng, ánh sáng đều, khớp từng cặp cạnh đối diện.

- `UnityProject/Assets/_Game/Art/Textures/tex_cake_sponge.png` (1024×1024) — Square seamless tileable texture, pale warm vanilla yellow #FFF4D6 baked sponge cake cut surface, unobtrusive irregular tiny air pockets, pastel stylized texture. Color-only diffuse albedo map, top-down orthographic, equal light, no cast shadows, no border, no lettering or numbers.

- `UnityProject/Assets/_Game/Art/Textures/tex_cake_dalon.png` (1024×1024) — Square seamless tileable texture, horizontally repeating layers of Vietnamese bánh da lợn with alternating pandan green and mung bean yellow stripes, bright cartoon colors and subtly soft transitions. Uniform from left to right; repeat the first color at bottom seamlessly. Flat front-on diffuse albedo map, no lighting gradient, shadows, stripes framing edges, lettering or numbers.

- `UnityProject/Assets/_Game/Art/Textures/tex_cake_banhchung.png` (1024×1024) — Square seamless repeat tile, orthographic stylized deep green dong leaves with a pale flat bamboo tie pattern forming a rectilinear grid, tiny leaf veins, bright low-poly game material, flat diffuse albedo, no cast shadows, text or numbers.

- `UnityProject/Assets/_Game/Art/Textures/tex_base_pedestal.png` (1024×1024) — Square diffuse material tile, golden inlay strips in warm smooth honey wedding-table wood, subtle stylized grain and flat ornamental gold inlay bands, repeatable at all edges, straight top-down orthographic. No physical plate silhouette, just the seamless material surface, no text, digits or shadows.

## 3 concept và 2 thumbnail

Minh họa low-poly màu kẹo ngọt. Concept không có chữ. Chữ thumbnail đúng dấu như chỉ định.

- `concept/concept_cast.png` — : Chef Bông (vui tính, nón đầu bếp siêu cao), Bà Tám Bánh Mì (khăn rằn, chống nạnh tinh nghịch), Bà Ngoại Nội Trợ (áo bà ba, cầm cây cán bột) đứng cạnh nhau, phong cách 3D low-poly kẹo ngọt.

- `concept/concept_animals.png` — : Mèo Hoàng Thượng (mèo cam đội vương miện), chuột đặc vụ đeo kính râm, ruồi phi công mắt to — cùng phong cách 3D hoạt hình.

- `concept/concept_scene.png` — Wide reference illustration, three-quarter view of a towering colorful tiers wedding cake on a round gold-rimmed pedestal in a Vietnamese village bakery, rounded candy low-poly shapes, soft morning light. No lettering, numbers, words, signage, labels, branding or logos.

- `promo/thumbnail_live.png` (1080×1920) — 9:16 full-bleed vertical game livestream cover. Tower of colorful wedding cakes rises toward a moon. Left side a crowned ginger cat and flaming falling durian, right side Vietnamese grandmother in an áo bà ba and confetti pastry cannon. Strong playful candy low-poly mobile game render. Only text: «BÁNH CƯỚI» and «PHÁ HAY GIÚP?», printed verbatim with correct Vietnamese accents. No numerals or other text.

- `promo/thumbnail_square.png` (1080×1080) — Square full-bleed game livestream cover. Tower of colorful wedding cakes rises toward a moon. Left side a crowned ginger cat and flaming falling durian, right side Vietnamese grandmother in an áo bà ba and confetti pastry cannon. Strong playful candy low-poly mobile game render. Only text: «BÁNH CƯỚI» and «PHÁ HAY GIÚP?», printed verbatim with correct Vietnamese accents. No numerals or other text.

