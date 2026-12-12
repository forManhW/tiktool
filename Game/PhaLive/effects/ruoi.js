/* #2 Đàn ruồi bu: ruồi bay loạn, một con bay vào đậu ngay tâm ngắm. Hiệu ứng vừa: 5 giây.
   Ảnh assets/ruoi.png (nhìn từ trên, đầu hướng lên); thiếu ảnh thì dùng hình SVG vẽ tạm. */
(function () {
  "use strict";
  var style = document.createElement("style");
  style.textContent =
    ".pha-ruoi{position:absolute;left:0;top:0;will-change:transform}" +
    ".pha-ruoi .canh{transform-origin:20px 20px;animation:pha-vo-canh .045s infinite alternate}" +
    ".pha-ruoi.dau .canh{animation:none;transform:scaleX(.55)}" +
    ".pha-ruoi img{width:100%;height:100%;display:block;animation:pha-ruoi-rung .05s infinite alternate}" +
    ".pha-ruoi.dau img{animation:none}" +
    "@keyframes pha-ruoi-rung{from{transform:scale(1,1)}to{transform:scale(1.07,.95)}}" +
    "@keyframes pha-vo-canh{from{transform:scaleX(1)}to{transform:scaleX(.35)}}";
  document.head.appendChild(style);

  var HINH = '<svg viewBox="0 0 40 40" width="100%" height="100%">' +
    '<g class="canh" fill="#dfeaf2" fill-opacity=".75" stroke="#7a8a96" stroke-width=".8">' +
    '<ellipse cx="11" cy="17" rx="9" ry="5" transform="rotate(-25 11 17)"/><ellipse cx="29" cy="17" rx="9" ry="5" transform="rotate(25 29 17)"/></g>' +
    '<ellipse cx="20" cy="24" rx="6" ry="9" fill="#1d1f24"/><ellipse cx="20" cy="22" rx="3.5" ry="2.2" fill="#3c4f2e" opacity=".8"/>' +
    '<circle cx="20" cy="13" r="5.2" fill="#24262b"/><circle cx="17" cy="12" r="2.6" fill="#b3261e"/><circle cx="23" cy="12" r="2.6" fill="#b3261e"/></svg>';

  function taoRuoi(ctx, ds) {
    var el = document.createElement("div");
    var size = ctx.h() * ctx.rand(0.06, 0.085); // ảnh có lề trong suốt nên to hơn bản SVG một chút
    el.className = "pha-ruoi";
    el.style.width = el.style.height = size + "px";
    var img = new Image();
    img.onerror = function () { el.innerHTML = HINH; };
    img.src = ctx.anh("ruoi.png");
    el.appendChild(img);
    ctx.layer.appendChild(el);
    var canh = Math.random() < 0.5;
    ds.push({
      el: el, size: size, trangThai: "bay",
      x: canh ? -size : ctx.w() + size, y: ctx.rand(0.1, 0.9) * ctx.h(),
      vx: canh ? 300 : -300, vy: ctx.rand(-100, 100), goc: 0,
      henDau: ctx.rand(2, 7), dauCon: 0
    });
  }

  PhaLive.register({
    id: "ruoi", ten: "Đàn ruồi bu", icon: "🪰", giay: 5,
    start: function (ctx) {
      var ds = [], tieng = ctx.sound.buzz();
      for (var i = 0; i < 8; i++) taoRuoi(ctx, ds);
      ds[0].henDau = 0.8; // con đầu tiên vào tâm sớm, cho kịp trong 5 giây
      var tamDaCoRuoi = false;

      ctx.frame(function (dt) {
        var c = ctx.center(), w = ctx.w(), h = ctx.h();
        tamDaCoRuoi = ds.some(function (r) { return r.trangThai !== "bay"; });
        ds.forEach(function (r) {
          if (r.trangThai === "dau") {
            r.dauCon -= dt;
            r.goc += ctx.rand(-40, 40) * dt;
            if (r.dauCon <= 0) { r.trangThai = "bay"; r.el.classList.remove("dau"); r.henDau = ctx.rand(1, 2.5); r.vx = ctx.rand(-400, 400); r.vy = -350; }
          } else {
            var ax = ctx.rand(-1400, 1400), ay = ctx.rand(-1400, 1400);
            if (r.trangThai === "bay") {
              r.henDau -= dt;
              if (r.henDau <= 0 && !tamDaCoRuoi) { r.trangThai = "toi"; r.tx = c.x + ctx.rand(-12, 12); r.ty = c.y + ctx.rand(-12, 12); tamDaCoRuoi = true; }
              // Ở lại trong màn hình
              if (r.x < w * 0.05) ax += 1500; if (r.x > w * 0.95) ax -= 1500;
              if (r.y < h * 0.05) ay += 1500; if (r.y > h * 0.95) ay -= 1500;
            } else { // đang bay tới tâm
              var dx = r.tx - r.x, dy = r.ty - r.y, d = Math.hypot(dx, dy) || 1;
              if (d < 10) { r.trangThai = "dau"; r.dauCon = ctx.rand(1.2, 2); r.vx = r.vy = 0; r.el.classList.add("dau"); }
              ax = (dx / d) * 2600 - r.vx * 3; ay = (dy / d) * 2600 - r.vy * 3;
            }
            if (r.trangThai !== "dau") {
              r.vx += ax * dt; r.vy += ay * dt;
              var v = Math.hypot(r.vx, r.vy), vmax = 520;
              if (v > vmax) { r.vx *= vmax / v; r.vy *= vmax / v; }
              r.x += r.vx * dt; r.y += r.vy * dt;
              r.goc = Math.atan2(r.vy, r.vx) * 180 / Math.PI + 90;
            }
          }
          r.el.style.transform = "translate(" + (r.x - r.size / 2) + "px," + (r.y - r.size / 2) + "px) rotate(" + r.goc + "deg)";
        });
        tieng.set && tieng.set(Math.min(0.12, 0.02 + ds.length * 0.006));
      });

      return {
        stop: function () { tieng.stop(); }
      };
    }
  });
}());
