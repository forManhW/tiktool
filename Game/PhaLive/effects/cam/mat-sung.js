/* Webcam: mặt sưng sau khi bị đá (u đỏ trên trán, mắt bầm, băng dán, sao quay quanh đầu). 10 giây.
   Tự bật sau "đá bay" (xem src/main.js), cũng tặng riêng được. Chỉ vẽ ở Browser Source webcam (?cam=1). */
(function () {
  "use strict";

  function dan(ctx, ten, tam, x, y, rong, cao, xoay) {
    var el = document.createElement("div");
    el.style.cssText = "position:absolute;left:" + (x - rong / 2) + "px;top:" + (y - cao / 2) + "px;width:" + rong + "px;height:" + cao + "px;" +
      "display:flex;align-items:center;justify-content:center;font-size:" + cao * 0.8 + "px;line-height:1;transform:rotate(" + (xoay || 0) + "deg)";
    var img = new Image();
    img.style.cssText = "width:100%;height:100%;object-fit:contain";
    img.onerror = function () { img.remove(); el.textContent = tam; };
    img.src = ctx.anh(ten);
    el.appendChild(img);
    ctx.layer.appendChild(el);
    return el;
  }

  function bop(el, tre, xoay) {
    el.animate([
      { transform: "rotate(" + xoay + "deg) scale(0)" },
      { transform: "rotate(" + xoay + "deg) scale(1.35)", offset: 0.6 },
      { transform: "rotate(" + xoay + "deg) scale(1)" }
    ], { duration: 380, delay: tre, easing: "ease-out", fill: "backwards" });
  }

  PhaLive.register({
    id: "mat_sung", ten: "Mặt sưng", icon: "🤕", giay: 10, lan: "cam",
    start: function (ctx) {
      var m = ctx.mat(), c = m.co, benTrai = Math.random() < 0.5 ? -1 : 1;

      var u = dan(ctx, "u-sung.png", "🔴", m.x + benTrai * c * 0.12, m.y - c * 0.42, c * 0.42, c * 0.42, 0);
      var bam = dan(ctx, "mat-bam.png", "🟣", m.x - benTrai * c * 0.2, m.y - c * 0.06, c * 0.38, c * 0.38, 0);
      var bang = dan(ctx, "bang-dan.png", "🩹", m.x + benTrai * c * 0.26, m.y + c * 0.2, c * 0.36, c * 0.18, benTrai * 25);
      var sao = dan(ctx, "sao-quay.png", "💫", m.x, m.y - c * 0.72, c * 1.2, c * 0.6, 0);
      bop(u, 0, 0); bop(bam, 120, 0); bop(bang, 240, benTrai * 25); bop(sao, 300, 0);

      // Cục u phập phồng, vòng sao quay lắc lư trên đầu
      var t = 0;
      ctx.after(700, function () {
        ctx.frame(function (dt) {
          t += dt;
          u.style.transform = "scale(" + (1 + Math.sin(t * 7) * 0.07) + ")";
          sao.style.transform = "rotate(" + Math.sin(t * 3) * 8 + "deg) scaleX(" + (Math.sin(t * 2.2) > 0 ? 1 : -1) + ")";
        });
      });

      // Tiếng "bốp" lúc dính đòn
      var a = ctx.audio();
      if (a) {
        var n = a.currentTime, o = a.createOscillator(), g = a.createGain();
        o.frequency.setValueAtTime(220, n); o.frequency.exponentialRampToValueAtTime(60, n + 0.2);
        g.gain.setValueAtTime(0.4, n); g.gain.exponentialRampToValueAtTime(0.001, n + 0.25);
        o.connect(g); g.connect(a.destination); o.start(n); o.stop(n + 0.3);
      }
    }
  });
}());
