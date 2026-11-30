# Phong cách đồ họa: Đồ chơi nhựa low-poly (đã chốt)

> Mọi người/AI sửa hình ảnh game **đọc file này trước**. Mục tiêu: cả trận đấu trông như **một bộ đồ chơi bày trên bàn**: lính nhựa, lâu đài xếp hình, xe tăng và robot đồ chơi sơn màu phe. Vì cùng "chất nhựa" nên lâu đài trung cổ đứng cạnh xe tăng/robot vẫn hài hòa.

## 1. Chất liệu
- Mọi model: **nhựa mờ**, màu phẳng, bóng nhẹ (URP Lit, Smoothness ~0.3–0.4, Metallic 0). Không texture ảnh chụp (cỏ/đất/đá thật).
- Mặt đất (cỏ, đất, đá lát, tường đá) **không để màu trơn**: dùng texture **vẽ tay màu nước** (bộ CC0 của Jonas Voland), đã chỉnh về đúng bảng màu bên dưới. Viên đá lát sinh bằng code (`ProjectSetup.Lane.cs`).
- Model có texture chi tiết (robot, xe tăng) phải **sơn lại** về 3 màu: màu phe + xám thép `#8C939C` + vàng nhấn `#FFD43B`.
- Low-poly, cạnh rõ, khối to: nhìn trên điện thoại (khung 1080×1080 nằm giữa màn hình dọc) vẫn đọc được.

## 2. Bảng màu (luật quan trọng nhất)

| Nhóm | Màu | Chỉ dùng cho |
| --- | --- | --- |
| Phe Xanh | `#2D7DFF` | Thứ **thuộc phe Xanh**: lính, xe, robot, lâu đài Xanh, thanh máu, banner phe |
| Phe Đỏ | `#FF3B3B` | Tương tự cho phe Đỏ |
| Vàng nhấn | `#FFD43B` | Thứ **đặc biệt**: Siêu Chiến Binh, MVP, X2, viền quà lớn |
| Cỏ | `#8DBF5A`, bóng `#6FA048` | Nền sân |
| Đá lát làn | be xám `#C2B7A2`…`#A7A196`, mạch vữa `#6E6352` | Làn đường và sân quanh lâu đài |
| Đất | `#C9A46E` | Viền mờ hai bên làn, sân làng |
| Tường, đá xây | kem `#EADBBE`, bóng `#C9B48E` | Tường thành, chân lâu đài, quảng trường |
| Đá tự nhiên | `#9AA3AD` | Đá trang trí |
| Cây | `#4FA35B` / thân `#8A5A3B` | Cây, bụi |
| Hiệu ứng | lửa `#FF8A1E`, điện `#9FDCFF`, dung nham `#FF5A1F`, khói `#3A3A3A` | Chỉ trong hiệu ứng |

**Luật:** cảnh vật (cỏ, đất, tường, cây, đá, đồ trang trí) **không bao giờ** dùng xanh dương hay đỏ tươi. Thấy xanh/đỏ là biết ngay đó là quân. Vàng chỉ dành cho thứ đặc biệt.

## 3. Bối cảnh
- Một nơi duy nhất: **làn đường lâu đài giữa đồng cỏ**. Không có tường thành bao quanh sân.
- Ngoại cảnh kiểu tranh vẽ: cây **gom thành khóm** (cây to giữa, cây nhỏ + bụi ở rìa, nền rừng sẫm), xen bãi cỏ trống có **thảm hoa** (trắng, vàng, hồng, tím nhạt), 2 **hồ nước** màu xanh ngọc `#6DB8A8` có bờ đá, vài bãi đá, một xóm nhỏ bên trái. Không rải cây đều khắp nơi.
- **Một làn duy nhất** (kiểu bản đồ một đường của game MOBA): đường lát đá thẳng nối 2 lâu đài theo đường chéo, sân tròn lát đá quanh mỗi lâu đài, bờ đá + tường đá thấp + đuốc dọc 2 bên. Phần ngoài làn là rừng, lính không vào (`Arena.Clamp`).
- Cây cao chỉ đặt ở phía sau làn (trên-trái màn hình) hoặc xa làn; phía trước camera (dưới-phải) sát làn chỉ để bụi/đá thấp để không che lính.
- **Không** dùng đồ khoa học viễn tưởng (Kenney Space Kit: tinh thể, barie, trụ), không bệ ngôi sao, không vạch màu sặc sỡ trên sân.
- Thiên thạch là đá lửa, không phải đá vũ trụ.

## 3b. Đánh nhau và hiệu ứng va chạm
- **Lính thường / Siêu Chiến Binh**: cận chiến. Thỉnh thoảng (8%, Siêu Chiến Binh 16%) ra chiêu với đối thủ **cùng cấp**: đá bay, đấm móc, quét vòng, húc lao. Sát thương chỉ x1,2–1,5 để quà vẫn quyết định trận.
- **Xe tăng**: đánh **xa**. Tiến tới khi mục tiêu vào tầm thì dừng cách ~10–11m, đứng yên bắn đạn nổ; không đi lùi, không lao vào cán lính.
- **Robot** (quà lớn bậc thấp nhất, dưới sấm sét và thiên thạch): bắn **tia laze** từ mắt (quầng màu phe + lõi trắng, đầu tia tóe lửa). Chủ động nhắm xe tăng/robot địch > lính địch > lõi; đứng lại bắn khi mục tiêu vào tầm 13m.
- Va chạm "bùm chíu": sao nhỏ văng ra ở mọi cú đấm; cú mạnh thêm vòng sáng; chiêu đặc biệt thêm **chữ truyện tranh** ("BỐP!", "RẦM!", "HÚC!") trên khung nổ răng cưa (tối đa ~3 chữ/giây, không chồng nhau); lính gục xong phụt khói "pụp". Rung camera chỉ ở chiêu của Siêu Chiến Binh.
- Robot và xe tăng giữ hiệu ứng riêng như cũ.

## 4. Ánh sáng
- Một nguồn nắng ấm, bóng đổ mềm, trời gradient xanh nhạt. Không sương phủ ngả màu.
- Bloom vừa phải: chỉ lửa, điện, pha lê lõi phát sáng.

## 5. Giao diện 2D
- Khung bo tròn, nền xanh đen trong mờ, viền dày, chữ trắng viền tối, một dải màu phe. Font Be Vietnam Pro ExtraBold.
- Tránh trang trí rườm (ruy-băng, hộp quà, sao) chồng chất.
- Icon: **vẽ cùng một lượt, cùng câu lệnh**. Mẫu câu lệnh cho ChatGPT:
  > "Icon game 512×512 nền trong suốt, phong cách đồ chơi nhựa low-poly bóng nhẹ, viền đen dày, góc nhìn 3/4, khối to rõ, đọc được ở cỡ nhỏ. Chủ thể: <…>. Bảng màu: xanh #2D7DFF, đỏ #FF3B3B, vàng #FFD43B, xám #8C939C, lửa #FF8A1E. Không chữ."
- Thay icon thì giữ đúng tên file trong `Assets/_Game/UI/Icons/` hoặc `Assets/_Game/Resources/UI/Icons/`.
