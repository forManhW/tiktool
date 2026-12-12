/* #14 Gián bò: mở đầu gián to bò ngang (video assets/gian-to.mp4; chưa có thì gián vẽ to), rồi 3 gián nhỏ chạy lung tung.
   Mỗi lần CLICK (game bắn súng ngắm ở giữa): con gần tâm nhất bị đập bẹp, đẻ ra 2 con nhỏ hơn. Tối đa 15 con cùng lúc.
   Không giới hạn thời gian: đập đủ số con (chỉnh trong TikTool, mặc định 15) thì gián còn lại chạy mất và hết. */
(function () {
  "use strict";
  var GIAN_TO_MS = 2600;
  // Tham số nội bộ (tận thế dùng): soDau = số gián nhỏ lúc đầu (3), toiDa = tối đa cùng lúc (15),
  // themMoi = cứ ngần ấy phần mười giây tự đẻ thêm 1 con (0 = không), hienDem = 0 thì ẩn bộ đếm.

  var style = document.createElement("style");
  style.textContent =
    ".pha-gian-con{position:absolute;left:0;top:0;background:center/contain no-repeat;will-change:transform}" +
    ".pha-gian-bep{position:absolute;background:url(assets/vet-gian.png) center/contain no-repeat}";
  document.head.appendChild(style);

  function tao(ctx, ds, x, y, co) {
    if (ds.length >= ds.toiDa) return;
    var el = document.createElement("div");
    el.className = "pha-gian-con";
    el.style.width = el.style.height = co + "px";
    ctx.layer.appendChild(el);
    var a = Math.random() * Math.PI * 2, v = ctx.h() * ctx.rand(0.35, 0.55);
    ds.push({ el: el, x: x, y: y, co: co, vx: Math.cos(a) * v, vy: Math.sin(a) * v, v: v, t: Math.random() });
  }

  function gianTo(ctx) {
    var co = ctx.h() * 0.5, el = document.createElement("div");
    el.className = "pha-gian-con";
    el.style.cssText += ";width:" + co + "px;height:" + co + "px;top:" + (ctx.h() / 2 - co / 2) + "px";
    ctx.layer.appendChild(el);
    var t = 0;
    ctx.frame(function (dt) {
      t += dt;
      if (!el.isConnected) return;
      el.style.backgroundImage = "url(" + ctx.anh(Math.floor(t * 10) % 2 ? "gian-nho-2.png" : "gian-nho-1.png") + ")";
      // ảnh gián đầu hướng lên: xoay 90 độ để bò sang phải
      el.style.transform = "translateX(" + (-co + (ctx.w() + co * 2) * t / (GIAN_TO_MS / 1000)) + "px) rotate(90deg)";
    });
    ctx.after(GIAN_TO_MS, function () { el.remove(); });
  }

  function bop(ctx) {
    var a = ctx.audio(); if (!a) { return; }
    ctx.sound.splat();
  }

  PhaLive.register({
    id: "gian", ten: "Gián bò", icon: "🪳", voHan: true,
    start: function (ctx) {
      var ds = [], vetBep = 0, can = ctx.thamSo("soCon", 15, 1, 500), daDap = 0, xong = false;
      ds.toiDa = ctx.thamSo("toiDa", 15, 1, 60);
      var soDau = ctx.thamSo("soDau", 3, 1, 60), themMoi = ctx.thamSo("themMoi", 0, 0, 100);
      var dem = document.createElement("div");
      dem.style.cssText = "position:absolute;left:0;right:0;bottom:7vh;text-align:center;font:900 3.6vh 'Segoe UI',sans-serif;z-index:2";
      dem.className = "pha-chu-vien";
      dem.textContent = "CLICK ĐẬP GIÁN! 0/" + can;
      if (ctx.thamSo("hienDem", 1, 0, 1)) ctx.layer.appendChild(dem);
      ctx.videoTachNen("gian-to.mp4", { loi: function () { gianTo(ctx); } });
      ctx.after(1800, function () {
        if (themMoi) ctx.every(themMoi * 100, function () { if (!xong) tao(ctx, ds, Math.random() < 0.5 ? -20 : ctx.w() + 20, ctx.rand(0.1, 0.9) * ctx.h(), ctx.h() * ctx.rand(0.07, 0.11)); });
        for (var i = 0; i < soDau; i++) tao(ctx, ds, ctx.rand(0.2, 0.8) * ctx.w(), ctx.rand(0.2, 0.8) * ctx.h(), ctx.h() * 0.11);
      });

      ctx.onClick(function () {
        if (!ds.length || xong) return;
        var c = ctx.center(), gan = 0, dGan = Infinity;
        ds.forEach(function (g, i) { var d = Math.hypot(g.x - c.x, g.y - c.y); if (d < dGan) { dGan = d; gan = i; } });
        var g = ds.splice(gan, 1)[0];
        g.el.remove();
        bop(ctx);
        var bep = document.createElement("div");
        bep.className = "pha-gian-bep";
        bep.style.cssText = "left:" + (g.x - g.co * 0.7) + "px;top:" + (g.y - g.co * 0.7) + "px;width:" + g.co * 1.4 + "px;height:" + g.co * 1.4 + "px";
        ctx.layer.insertBefore(bep, ctx.layer.firstChild);
        bep.animate([{ transform: "scale(.3)" }, { transform: "scale(1.15)" }, { transform: "scale(1)" }], { duration: 200 });
        if (++vetBep > 12) ctx.layer.querySelector(".pha-gian-bep").remove();
        daDap++;
        dem.textContent = "CLICK ĐẬP GIÁN! " + daDap + "/" + can;
        if (daDap >= can) {
          // Đủ rồi: gián còn lại chạy tán loạn ra ngoài, xong thì hết
          xong = true;
          dem.textContent = "SẠCH GIÁN! 🧹";
          ds.forEach(function (g) { g.v *= 3; g.chay = true; });
          ctx.after(1000, ctx.ketThucSom);
          return;
        }
        var coMoi = Math.max(ctx.h() * 0.045, g.co * 0.75);
        tao(ctx, ds, g.x, g.y, coMoi); tao(ctx, ds, g.x, g.y, coMoi);
      });

      ctx.frame(function (dt) {
        var w = ctx.w(), h = ctx.h();
        ds.forEach(function (g) {
          g.t += dt;
          // đổi hướng lắt léo như gián thật
          var goc = Math.atan2(g.vy, g.vx) + ctx.rand(-4, 4) * dt;
          if (g.chay) goc = Math.atan2(g.y - h / 2, g.x - w / 2);
          else if (g.x < g.co || g.x > w - g.co || g.y < g.co || g.y > h - g.co) goc = Math.atan2(h / 2 - g.y, w / 2 - g.x) + ctx.rand(-0.6, 0.6);
          g.vx = Math.cos(goc) * g.v; g.vy = Math.sin(goc) * g.v;
          g.x += g.vx * dt; g.y += g.vy * dt;
          g.el.style.backgroundImage = "url(" + ctx.anh(Math.floor(g.t * 12) % 2 ? "gian-nho-2.png" : "gian-nho-1.png") + ")";
          g.el.style.transform = "translate(" + (g.x - g.co / 2) + "px," + (g.y - g.co / 2) + "px) rotate(" + (goc * 180 / Math.PI + 90) + "deg)";
        });
      });
    }
  });
}());
