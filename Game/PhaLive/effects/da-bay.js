/* #19 Đá bay vào màn hình: video assets/da-bay.mp4 (nền xanh); chưa có video thì một bàn chân vẽ tạm lao vào.
   Lúc trúng: rung màn + tiếng "bốp". Trang webcam tự bật "mặt sưng" khi thấy đá bay bắt đầu (src/main.js). Nhỏ: 2 giây. */
(function () {
  "use strict";
  var TRUNG_MS = 1400; // lúc bàn chân phủ màn

  var DE_GIAY = '<svg viewBox="0 0 200 300" width="100%" height="100%">' +
    '<path d="M100 8 C150 8 178 52 176 118 C174 170 160 205 158 240 C156 276 132 294 100 294 C68 294 44 276 42 240 C40 205 26 170 24 118 C22 52 50 8 100 8Z" fill="#f3f1ec" stroke="#2a2a2a" stroke-width="6"/>' +
    '<path d="M100 26 C140 26 160 62 158 118 C156 160 144 192 142 226 C140 258 124 274 100 274 C76 274 60 258 58 226 C56 192 44 160 42 118 C40 62 60 26 100 26Z" fill="#8a8f96"/>' +
    '<g stroke="#6c7178" stroke-width="7" stroke-linecap="round">' +
    '<path d="M62 80 H138"/><path d="M58 112 H142"/><path d="M60 144 H140"/><path d="M66 200 H134"/><path d="M70 232 H130"/></g></svg>';

  function trung(ctx) {
    ctx.layer.animate([
      { transform: "translate(0,0)" }, { transform: "translate(-2.5vh,1.5vh)" }, { transform: "translate(2vh,-2vh)" },
      { transform: "translate(-1.5vh,1vh)" }, { transform: "translate(0,0)" }
    ], { duration: 320 });
    var a = ctx.audio();
    if (!a) return;
    var n = a.currentTime, o = a.createOscillator(), g = a.createGain();
    o.frequency.setValueAtTime(180, n); o.frequency.exponentialRampToValueAtTime(45, n + 0.25);
    g.gain.setValueAtTime(0.6, n); g.gain.exponentialRampToValueAtTime(0.001, n + 0.3);
    o.connect(g); g.connect(a.destination); o.start(n); o.stop(n + 0.35);
    ctx.sound.splat();
  }

  function veTam(ctx) {
    var chan = document.createElement("div");
    var cao = ctx.h() * 1.4;
    chan.style.cssText = "position:absolute;left:50%;top:50%;width:" + cao * 0.66 + "px;height:" + cao + "px;margin:" + -cao / 2 + "px 0 0 " + -cao * 0.33 + "px";
    chan.innerHTML = DE_GIAY;
    ctx.layer.appendChild(chan);
    chan.animate([
      { transform: "translate(0,8vh) scale(.04) rotate(-20deg)", opacity: 0 },
      { transform: "translate(0,4vh) scale(.12) rotate(-10deg)", opacity: 1, offset: 0.45 },
      { transform: "translate(0,0) scale(1) rotate(0deg)", opacity: 1 }
    ], { duration: TRUNG_MS, easing: "cubic-bezier(.7,0,.9,.5)", fill: "forwards" });
  }

  PhaLive.register({
    id: "da_bay", ten: "Đá bay", icon: "🦶", giay: 2,
    start: function (ctx) {
      ctx.videoTachNen("da-bay.mp4", { loi: function () { veTam(ctx); } });
      ctx.after(TRUNG_MS, function () { trung(ctx); });
    }
  });
}());
