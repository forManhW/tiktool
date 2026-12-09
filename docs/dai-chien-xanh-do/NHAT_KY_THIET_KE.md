# Đại Chiến Xanh Đỏ: nhật ký thiết kế

> Game **chưa live thật**: mọi điều chỉnh dưới đây đến từ chạy thử bằng phím test và kịch bản test tự động. Mỗi mục theo dạng: **vấn đề → thay đổi → lý do**. Lấy từ lịch sử commit (21/11 → 30/11/2026), đối chiếu với code hiện tại.

## 1. Máu lính quá cao, trận lê thê

- **Vấn đề:** máu lính 300, hai lính đấu tay đôi mất 24 giây mới phân thắng bại. Khi chạy thử, sân gần như đứng yên, quà nhỏ không tạo ra khác biệt nhìn thấy được.
- **Thay đổi:** hạ máu xuống 170, còn khoảng 13,6 giây. Đã thử 100 nhưng lính bị vây 2–3 nhịp là chết, mất cảm giác "có lính của mình trên sân".
- **Lý do:** thời gian sống của một con lính phải đủ dài để người tặng kịp tìm thấy tên mình, và đủ ngắn để sân luôn biến động. (`61d1a69`, `GameSettings.fighterHp`)

## 2. Quà đắt kết thúc trận quá nhanh

- **Vấn đề:** thiên thạch từng trừ thẳng 80 máu lâu đài mỗi đợt. Một người tặng quà lớn có thể chốt ván một mình, người tặng nhỏ thấy mình vô nghĩa.
- **Thay đổi:** bỏ trừ thẳng. Chỉ viên rơi trong 8m quanh lâu đài mới trừ máu. Bù lại, mỗi viên trúng xe tăng hoặc robot địch trừ 250, và mỗi đợt dành 3 viên nhắm thẳng từng xe/robot địch.
- **Lý do:** đổi vai trò của quà đắt từ "phá lâu đài" sang "lật thế trận": xóa vũ khí lớn của đối phương, để quân của cả phe làm nốt. (`6907963`, `61d1a69`, `cae8773`)

## 3. Robot quá mạnh so với giá

- **Vấn đề:** robot ban đầu ở bậc 7 (quà đắt nhất), máu 2500, sống 25 giây, giẫm chết mọi lính trong 3,5m. Quà hiếm ai tặng nổi lại là thứ hấp dẫn nhất về hình ảnh.
- **Thay đổi:** robot xuống bậc 4 (quà lớn rẻ nhất). Máu 1200, sống 20 giây, chỉ giẫm lính ngay dưới chân. Thay đòn đấm bằng tia laze từ mắt, tầm 13m, 1,6 giây/phát.
- **Lý do:** robot là thứ người xem nhớ nhất về mặt hình ảnh. Đặt nó ở mức giá dễ chạm tới thì nhiều người được trải nghiệm hơn. Sức mạnh giảm, nhưng sức hút trình diễn giữ nguyên. (`978c037`)

## 4. Xe tăng cán lính, nhìn rối và vô lý

- **Vấn đề:** xe tăng lao vào giữa đám đông cán lính. Khó nhìn, và lính của người tặng nhỏ chết mà không hiểu vì sao.
- **Thay đổi (2 bước):** đầu tiên chuyển sang đánh xa, dừng cách mục tiêu 10–11m, bị áp sát thì lùi. Sau khi xem lại thì bỏ luôn đi lùi: xe tăng chỉ tiến tới khi mục tiêu vào tầm 14m rồi đứng yên bắn.
- **Lý do:** đi lùi làm xe tăng giật qua lại, nhìn như lỗi. Một hành vi đơn giản, đoán trước được, đọc trên điện thoại dễ hơn. (`edf904f`, `895e7ce`)

## 5. Quà lớn không đánh nhau với nhau

- **Vấn đề (phát hiện khi chạy thử, game chưa live thật):** xe tăng Xanh và robot Đỏ đi ngang nhau mà không đụng, cùng lao vào lâu đài. Người tặng không thấy "quà mình đấu với quà đối phương".
- **Thay đổi:** xe tăng và robot ưu tiên xe/robot địch trước, rồi mới tới lính, cuối cùng mới tới lâu đài. Lính thường cũng xông vào vây đánh xe/robot địch ở gần.
- **Lý do:** cuộc đối đầu giữa hai món quà lớn là khoảnh khắc đáng xem nhất. Thiết kế cho nó xảy ra thay vì để may rủi. (`57d3a38`, `f65bcf5`)

## 6. Sân trống thì không có gì để xem

- **Vấn đề:** đầu buổi live hoặc lúc vắng, sân trống. Người mới vào không hiểu đây là game gì.
- **Thay đổi:** thêm **Tướng tiên phong**. Sân không có lính thật và yên ắng 4 giây thì mỗi phe ra tối đa 3 tiên phong mang tên top người tặng gần đây. Tiên phong không bao giờ đánh lâu đài và rút lui sau 6 giây có lính thật.
- **Lý do:** sân lúc nào cũng có giao tranh để làm mẫu, đồng thời là lời cảm ơn công khai cho người tặng hôm trước. Không đánh lâu đài để không ảnh hưởng kết quả ván. Chỉ ra khi cả hai phe đều có người, vì không cho phép nhân vật vô danh. (`61d1a69`, `cae8773`)

## 7. Camera nhảy liên tục, chóng mặt

- **Vấn đề:** mỗi người vào là camera bay tới, sân đông thì camera giật liên tục và bỏ lỡ quà lớn.
- **Thay đổi:** nhịp chính là toàn cảnh. Cảnh nhỏ chỉ khoảng 1 giây, chỉ giữ cảnh mới nhất (không xếp hàng), nghỉ 2 giây toàn cảnh giữa hai cảnh nhỏ. Quà lớn giữ 1,5–2 giây. Rung màn hình chuyển sang Perlin, ngắn, nhỏ lại khi camera ở gần.
- **Lý do:** trên live, mất dấu sân còn tệ hơn bỏ lỡ một cảnh nhỏ. (`57d3a38`)

## 8. Bỏ cơ chế "X2 cho phe yếu"

- **Vấn đề:** sự kiện tự cho phe có lâu đài dưới 30% mạnh gấp đôi, nhằm giữ trận giằng co.
- **Thay đổi:** bỏ khỏi luật chơi.
- **Lý do:** game sinh ra để hai phe đấu nhau thật. Tự động buff phe yếu là phạt phe đang thắng: người tặng quà cho phe mạnh thấy công sức mình bị game lấy lại, và nản. Tôi muốn giữ cảm giác **áp đảo** là phần thưởng xứng đáng. Muốn lật kèo thì phe yếu phải tự gọi người vào cứu, nhờ cơ chế "hết lính thì lâu đài bị đánh thẳng", chứ game không đứng ra cứu hộ. (`34cb028`)

## 9. Chốt phong cách hình ảnh

- **Vấn đề:** model lấy từ nhiều bộ tài nguyên miễn phí khác nhau: lâu đài trung cổ, xe tăng quân sự, robot khoa học viễn tưởng. Đặt cạnh nhau thì lệch tông.
- **Thay đổi:** chốt phong cách "đồ chơi nhựa low-poly bày trên bàn". Sơn lại mọi model về màu phe + xám thép + vàng nhấn. Luật màu: cảnh vật không bao giờ dùng xanh dương hay đỏ tươi.
- **Lý do:** cùng "chất nhựa" thì lâu đài đứng cạnh robot vẫn hợp lý. Luật màu giúp nhìn một giây là biết đâu là quân phe nào. (`6907963`, `PHONG_CACH_DO_HOA.md`)

