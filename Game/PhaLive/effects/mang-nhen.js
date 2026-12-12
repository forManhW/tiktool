/* #11 Mạng nhện + giẻ lau: mạng nhện giăng kín màn hình, streamer DI CHUỘT để cái giẻ lau sạch. Không giới hạn thời gian.
   Game bắn súng khóa con trỏ nên giẻ đi theo độ di chuột thô (ctx.onMouse), không theo vị trí con trỏ.
   Lau đủ phần trăm màn hình (chỉnh trong TikTool, mặc định 70%) thì hết. */
(function () {
  "use strict";
  var NHAY = 0.9;      // độ di chuột → pixel giẻ đi
  var O = 24;          // chia màn hình 24 x 14 ô để tính đã lau bao nhiêu

  PhaLive.register({
    id: "mang_nhen", ten: "Mạng nhện", icon: "🕸️", voHan: true,
    start: function (ctx) {
      var CAN_SACH = ctx.thamSo("phanTram", 70, 10, 95) / 100; // phần màn hình phải lau
      var W = ctx.w(), H = ctx.h();
      var cv = document.createElement("canvas");
      cv.width = W; cv.height = H;
      cv.style.cssText = "position:absolute;inset:0;width:100%;height:100%";
      ctx.layer.appendChild(cv);
      var g = cv.getContext("2d");
      var mang = new Image();
      mang.onload = function () { g.drawImage(mang, 0, 0, W, H); };
      mang.onerror = function () { // chưa có ảnh: vẽ tạm vài sợi tơ
        g.strokeStyle = "rgba(235,240,245,.85)"; g.lineWidth = 3;
        for (var i = 0; i < 28; i++) { var a = i / 28 * Math.PI * 2; g.beginPath(); g.moveTo(W / 2, H / 2); g.lineTo(W / 2 + Math.cos(a) * W, H / 2 + Math.sin(a) * W); g.stroke(); }
        for (var r = 40; r < W; r += 55) { g.beginPath(); g.arc(W / 2, H / 2, r, 0, 7); g.stroke(); }
      };
      mang.src = ctx.anh("mang-nhen-1.png");
      cv.animate([{ opacity: 0, transform: "scale(1.15)" }, { opacity: 1, transform: "scale(1)" }], { duration: 400, easing: "ease-out" });

      var goi = document.createElement("div");
      goi.textContent = "DI CHUỘT ĐỂ LAU MẠNG NHỆN!";
      goi.style.cssText = "position:absolute;left:0;right:0;bottom:7vh;text-align:center;font:900 3.6vh 'Segoe UI',sans-serif;";
      goi.className = "pha-chu-vien";
      ctx.layer.appendChild(goi);

      var rG = H * 0.13; // bán kính giẻ
      var gie = document.createElement("div");
      gie.style.cssText = "position:absolute;left:0;top:0;width:" + rG * 2.2 + "px;height:" + rG * 2.2 + "px;margin:" + -rG * 1.1 + "px 0 0 " + -rG * 1.1 + "px;" +
        "background:url(" + ctx.anh("gie-lau.png") + ") center/contain no-repeat;will-change:transform";
      ctx.layer.appendChild(gie);

      var x = W / 2, y = H * 0.62, truocX = x, truocY = y, daLau = {}, soLau = 0, tong = O * Math.round(O * H / W), xong = false;
      function lau(tx, ty) {
        g.save();
        g.globalCompositeOperation = "destination-out";
        g.lineCap = "round"; g.lineWidth = rG * 1.7;
        g.beginPath(); g.moveTo(truocX, truocY); g.lineTo(tx, ty); g.stroke();
        g.restore();
        // đánh dấu các ô giẻ đã đi qua
        var buoc = Math.max(1, Math.ceil(Math.hypot(tx - truocX, ty - truocY) / (rG * 0.5)));
        for (var i = 0; i <= buoc; i++) {
          var px = truocX + (tx - truocX) * i / buoc, py = truocY + (ty - truocY) * i / buoc;
          for (var dx = -rG * 0.8; dx <= rG * 0.8; dx += rG * 0.4) for (var dy = -rG * 0.8; dy <= rG * 0.8; dy += rG * 0.4) {
            var ox = Math.floor((px + dx) / W * O), oy = Math.floor((py + dy) / H * (tong / O));
            if (ox < 0 || oy < 0 || ox >= O || oy >= tong / O) continue;
            var k = ox + "," + oy;
            if (!daLau[k]) { daLau[k] = 1; soLau++; }
          }
        }
        truocX = tx; truocY = ty;
      }
      function ve() { gie.style.transform = "translate(" + x + "px," + y + "px) rotate(" + ((x + y) * 0.15 % 30 - 15) + "deg)"; }
      ve();

      ctx.onMouse(function (dx, dy) {
        if (xong) return;
        x = Math.max(0, Math.min(W, x + dx * NHAY));
        y = Math.max(0, Math.min(H, y + dy * NHAY));
        lau(x, y); ve();
        goi.textContent = "DI CHUỘT ĐỂ LAU MẠNG NHỆN! " + Math.min(100, Math.round(soLau / tong / CAN_SACH * 100)) + "%";
        if (soLau / tong >= CAN_SACH) {
          xong = true;
          goi.textContent = "SẠCH BONG! ✨";
          cv.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 500, fill: "forwards" });
          ctx.after(700, ctx.ketThucSom);
        }
      });
    }
  });
}());
