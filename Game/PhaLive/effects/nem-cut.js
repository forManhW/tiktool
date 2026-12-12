/* #1 Ném cứt: video assets/cut.mp4 (nền xanh); chưa có video thì vẽ bằng code. Hiệu ứng nhỏ: 2 giây. */
(function () {
  "use strict";
  var MAU = "#5b3516", MAU_SANG = "#7d4c23";

  function blobPath(r, gai) {
    var n = 14, pts = [];
    for (var i = 0; i < n; i++) {
      var a = (i / n) * Math.PI * 2, k = 0.72 + Math.random() * 0.4;
      if (gai && Math.random() < 0.35) k = 1.15 + Math.random() * 0.3;
      pts.push([Math.cos(a) * r * k, Math.sin(a) * r * k]);
    }
    var mid = function (p, q) { return [(p[0] + q[0]) / 2, (p[1] + q[1]) / 2]; };
    var m0 = mid(pts[n - 1], pts[0]), d = "M" + m0[0].toFixed(1) + " " + m0[1].toFixed(1);
    for (var j = 0; j < n; j++) { var m = mid(pts[j], pts[(j + 1) % n]); d += " Q" + pts[j][0].toFixed(1) + " " + pts[j][1].toFixed(1) + " " + m[0].toFixed(1) + " " + m[1].toFixed(1); }
    return d + "Z";
  }

  function vetBe(ctx, x, y) {
    var s = ctx.h() * 0.34;
    var nhom = document.createElement("div");
    nhom.style.cssText = "position:absolute;left:" + x + "px;top:" + y + "px;width:0;height:0;";
    // Vệt chảy (nằm dưới vết bẹt)
    var soVet = 3 + Math.floor(Math.random() * 3);
    for (var i = 0; i < soVet; i++) {
      var v = document.createElement("div"), rong = ctx.rand(0.018, 0.04) * ctx.h();
      v.style.cssText = "position:absolute;left:" + (ctx.rand(-0.32, 0.28) * s) + "px;top:" + (ctx.rand(0, 0.25) * s) + "px;width:" + rong + "px;height:0;background:" + MAU + ";border-radius:0 0 " + rong + "px " + rong + "px;";
      nhom.appendChild(v);
      v.animate([{ height: "0px" }, { height: ctx.rand(0.15, 0.5) * ctx.h() + "px" }], { duration: 1600, easing: "cubic-bezier(.3,.6,.4,1)", fill: "forwards" });
    }
    var svg = ctx.svg('<svg width="' + s * 2 + '" height="' + s * 2 + '" viewBox="' + -s + " " + -s + " " + s * 2 + " " + s * 2 + '" style="position:absolute;left:' + -s + "px;top:" + -s + 'px;overflow:visible">' +
      '<path d="' + blobPath(s * 0.5, true) + '" fill="' + MAU + '"/>' +
      '<path d="' + blobPath(s * 0.33, false) + '" fill="' + MAU_SANG + '"/>' +
      '<ellipse cx="' + -s * 0.12 + '" cy="' + -s * 0.14 + '" rx="' + s * 0.1 + '" ry="' + s * 0.05 + '" fill="#fff" opacity="0.28" transform="rotate(-25)"/></svg>');
    nhom.appendChild(svg);
    svg.animate([{ transform: "scale(0.2)" }, { transform: "scale(1.12)" }, { transform: "scale(1)" }], { duration: 220, easing: "ease-out" });
    ctx.layer.appendChild(nhom);
  }

  function nem(ctx) {
    var c = ctx.center(), tx = c.x + ctx.rand(-0.25, 0.25) * ctx.w(), ty = c.y + ctx.rand(-0.2, 0.15) * ctx.h();
    var tuTrai = Math.random() < 0.5, sx = tuTrai ? -0.15 * ctx.w() : 1.15 * ctx.w(), sy = ctx.rand(0.1, 0.9) * ctx.h();
    var cuc = document.createElement("div");
    cuc.textContent = "💩";
    cuc.style.cssText = "position:absolute;left:0;top:0;font-size:" + ctx.h() * 0.14 + "px;line-height:1;";
    ctx.layer.appendChild(cuc);
    var quay = (tuTrai ? 1 : -1) * 900;
    var a = cuc.animate([
      { transform: "translate(" + sx + "px," + sy + "px) translate(-50%,-50%) scale(0.5) rotate(0deg)" },
      { transform: "translate(" + tx + "px," + ty + "px) translate(-50%,-50%) scale(1.8) rotate(" + quay + "deg)" }
    ], { duration: 480, easing: "cubic-bezier(.5,0,.9,.6)", fill: "forwards" });
    a.onfinish = function () { cuc.remove(); ctx.sound.splat(); vetBe(ctx, tx, ty); };
  }

  PhaLive.register({
    id: "nem_cut", ten: "Ném cứt", icon: "💩", giay: 2,
    start: function (ctx) {
      // Có video assets/cut.mp4 (nền xanh) thì phát video, chưa có thì vẽ bằng code như cũ
      ctx.videoTachNen("cut.mp4", { loi: function () { nem(ctx); } });
    }
  });
}());
