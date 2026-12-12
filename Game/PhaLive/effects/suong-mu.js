/* #15 Sương mù: màn hình mờ trắng, chỉ chừa một vòng nhìn quanh tâm ngắm. Hiệu ứng vừa: 5 giây. */
(function () {
  "use strict";
  var MAU = "226,230,236";

  PhaLive.register({
    id: "suong_mu", ten: "Sương mù", icon: "🌫️", giay: 5,
    start: function (ctx) {
      var mu = document.createElement("div");
      mu.style.cssText = "position:absolute;inset:0;opacity:0;transition:opacity 0.8s ease";
      ctx.layer.appendChild(mu);
      // Vài đám mây trôi ngang cho sương có chuyển động
      var may = [];
      for (var i = 0; i < 5; i++) {
        var m = document.createElement("div"), r = ctx.h() * ctx.rand(0.25, 0.45);
        m.style.cssText = "position:absolute;left:0;top:0;width:" + r * 2 + "px;height:" + r * 2 + "px;border-radius:50%;background:rgba(" + MAU + ",.45);filter:blur(" + r * 0.35 + "px)";
        ctx.layer.appendChild(m);
        may.push({ el: m, r: r, x: ctx.rand(0, ctx.w()), y: ctx.rand(0, ctx.h()), v: ctx.rand(20, 60) * (Math.random() < 0.5 ? -1 : 1) });
      }
      requestAnimationFrame(function () { mu.style.opacity = "1"; });

      var banKinh = 0.17, t = 0;
      ctx.frame(function (dt) {
        t += dt;
        var R = ctx.h() * banKinh * (1 + 0.06 * Math.sin(t * 1.7));
        mu.style.background = "radial-gradient(circle at 50% 50%, rgba(" + MAU + ",0) 0px, rgba(" + MAU + ",0) " + R * 0.7 + "px, rgba(" + MAU + ",.92) " + (R * 1.25) + "px, rgba(" + MAU + ",.985) " + (R * 2.2) + "px)";
        may.forEach(function (m) {
          m.x += m.v * dt;
          if (m.x < -m.r * 2) m.x = ctx.w(); if (m.x > ctx.w()) m.x = -m.r * 2;
          m.el.style.transform = "translate(" + m.x + "px," + m.y + "px)";
        });
      });
    }
  });
}());
