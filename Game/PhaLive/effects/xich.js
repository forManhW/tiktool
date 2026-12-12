/* #10 Bị xích: hai sợi xích bắt chéo qua màn hình, ổ khóa móc ở giữa. Không giới hạn thời gian:
   nhấn SPACE đủ số lần (chỉnh trong TikTool, mặc định 30) thì xích đứt văng ra và hết. */
(function () {
  "use strict";
  var style = document.createElement("style");
  style.textContent =
    ".pha-xich-soi{position:absolute;left:50%;top:50%;height:11vh;background:url(assets/xich.png) repeat-x center/auto 100%;transform-origin:50% 50%}" +
    ".pha-xich-khoa{position:absolute;left:50%;top:50%;width:26vh;height:26vh;margin:-13vh 0 0 -13vh;background:url(assets/o-khoa-moc.png) center/contain no-repeat}" +
    ".pha-xich-bang{position:absolute;left:50%;bottom:9vh;transform:translateX(-50%);text-align:center;font:900 3.6vh 'Segoe UI',sans-serif;color:#fff;text-shadow:-.3vh -.3vh 0 #000,0 -.3vh 0 #000,.3vh -.3vh 0 #000,.3vh 0 0 #000,.3vh .3vh 0 #000,0 .3vh 0 #000,-.3vh .3vh 0 #000,-.3vh 0 0 #000,0 .6vh .2vh #000}" +
    ".pha-xich-thanh{width:46vh;height:3.2vh;margin:1.2vh auto 0;border:.45vh solid #fff;border-radius:2vh;background:rgba(0,0,0,.55);overflow:hidden}" +
    ".pha-xich-day{height:100%;width:0;background:linear-gradient(90deg,#ffd23f,#ff7a1a)}";
  document.head.appendChild(style);

  function keng(ctx) {
    var a = ctx.audio(); if (!a) return;
    var n = a.currentTime;
    [1320, 1980, 2640].forEach(function (f, i) {
      var o = a.createOscillator(), g = a.createGain();
      o.type = "triangle"; o.frequency.value = f;
      g.gain.setValueAtTime(0.18 / (i + 1), n); g.gain.exponentialRampToValueAtTime(0.001, n + 0.9);
      o.connect(g); g.connect(a.destination); o.start(n); o.stop(n + 0.9);
    });
  }

  PhaLive.register({
    id: "xich", ten: "Bị xích", icon: "⛓️", voHan: true,
    start: function (ctx) {
      var dai = Math.hypot(ctx.w(), ctx.h()) * 1.1, goc = Math.atan2(ctx.h(), ctx.w()) * 180 / Math.PI;
      var soi = [goc, -goc].map(function (g) {
        var s = document.createElement("div");
        s.className = "pha-xich-soi";
        s.style.width = dai + "px"; s.style.marginLeft = -dai / 2 + "px"; s.style.marginTop = "-5.5vh";
        s.style.transform = "rotate(" + g + "deg)";
        ctx.layer.appendChild(s);
        s.animate([{ transform: "rotate(" + g + "deg) scaleX(0)" }, { transform: "rotate(" + g + "deg) scaleX(1)" }], { duration: 350, easing: "ease-out" });
        return { el: s, goc: g };
      });
      var khoa = document.createElement("div");
      khoa.className = "pha-xich-khoa";
      ctx.layer.appendChild(khoa);
      khoa.animate([{ transform: "scale(0)" }, { transform: "scale(1.2)", offset: .7 }, { transform: "scale(1)" }], { duration: 400, delay: 250, fill: "backwards" });

      var bang = document.createElement("div");
      bang.className = "pha-xich-bang";
      bang.innerHTML = "Nhấn SPACE để phá xích! <span class='pha-xich-so'></span><div class='pha-xich-thanh'><div class='pha-xich-day'></div></div>";
      ctx.layer.appendChild(bang);
      var day = bang.querySelector(".pha-xich-day"), so = bang.querySelector(".pha-xich-so");

      var can = ctx.thamSo("soLan", 30, 1, 1000), da = 0, xong = false;
      function ve() { day.style.width = (da / can * 100) + "%"; so.textContent = da + "/" + can; }
      ve();
      ctx.onKey(function (k) {
        if (k !== "Space" || xong) return;
        da++; ve();
        if (da >= can) return pha();
        khoa.animate([{ transform: "rotate(-8deg)" }, { transform: "rotate(8deg)" }, { transform: "rotate(0)" }], { duration: 120 });
      });
      function pha() {
          xong = true;
          day.style.width = "100%";
          keng(ctx);
          bang.innerHTML = "PHÁ XÍCH THÀNH CÔNG!";
          soi.forEach(function (s, i) {
            var huong = i ? 1 : -1;
            s.el.animate([
              { transform: "rotate(" + s.goc + "deg) translateY(0)", opacity: 1 },
              { transform: "rotate(" + (s.goc + huong * 30) + "deg) translateY(" + huong * 60 + "vh)", opacity: 0 }
            ], { duration: 700, easing: "ease-in", fill: "forwards" });
          });
          khoa.animate([{ transform: "translateY(0) rotate(0)", opacity: 1 }, { transform: "translateY(70vh) rotate(160deg)", opacity: 0 }], { duration: 700, easing: "ease-in", fill: "forwards" });
          ctx.after(900, ctx.ketThucSom);
      }
    }
  });
}());
