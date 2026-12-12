/* #9 Ổ khóa: ổ khóa to giữa màn, bắt gõ mã (4 số hoặc một chữ). Sai thì rung đỏ, gõ lại; đúng thì ra mã mới.
   Không giới hạn thời gian: gõ đúng đủ số mã (chỉnh trong TikTool, mặc định 1) thì khóa bật ra và hết. */
(function () {
  "use strict";
  var CHU = ["TOIGA", "XINLOI", "NGUQUA", "BOTAY", "CUUTOI"];

  var style = document.createElement("style");
  style.textContent =
    ".pha-ok{position:absolute;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:1.6vh;background:rgba(10,10,20,.45);font-family:'Segoe UI',Arial,sans-serif}" +
    ".pha-ok-de{font:900 3.6vh 'Segoe UI',sans-serif;color:#fff;text-shadow:-.3vh -.3vh 0 #000,0 -.3vh 0 #000,.3vh -.3vh 0 #000,.3vh 0 0 #000,.3vh .3vh 0 #000,0 .3vh 0 #000,-.3vh .3vh 0 #000,-.3vh 0 0 #000,0 .6vh .2vh #000}" +
    ".pha-ok-ma{font:900 7vh 'Courier New',monospace;letter-spacing:1.4vh;color:#ffd23f;text-shadow:0 .5vh 0 #000}" +
    ".pha-ok-khoa{width:40vh;height:40vh;background:url(assets/o-khoa.png) center/contain no-repeat}" +
    ".pha-ok-o{display:flex;gap:1vh}" +
    ".pha-ok-o div{width:6.4vh;height:8vh;border-radius:1.2vh;border:.45vh solid #222;background:#fffef6;font:900 5.4vh/8vh 'Courier New',monospace;text-align:center;color:#222}" +
    ".pha-ok-o.sai div{background:#ff6b6b;border-color:#7a0000}" +
    ".pha-ok-o.dung div{background:#7dff8a;border-color:#0a5a17}";
  document.head.appendChild(style);

  function tieng(ctx, f1, f2, dai, loai) {
    var a = ctx.audio(); if (!a) return;
    var n = a.currentTime, o = a.createOscillator(), g = a.createGain();
    o.type = loai || "square"; o.frequency.setValueAtTime(f1, n); o.frequency.exponentialRampToValueAtTime(f2, n + dai);
    g.gain.setValueAtTime(0.08, n); g.gain.exponentialRampToValueAtTime(0.001, n + dai);
    o.connect(g); g.connect(a.destination); o.start(n); o.stop(n + dai);
  }

  PhaLive.register({
    id: "o_khoa", ten: "Ổ khóa", icon: "🔒", voHan: true,
    start: function (ctx) {
      function maMoi(cu) {
        var m;
        do { m = Math.random() < 0.5 ? String(1000 + Math.floor(Math.random() * 9000)) : CHU[Math.floor(Math.random() * CHU.length)]; } while (m === cu);
        return m;
      }
      var can = ctx.thamSo("soMa", 1, 1, 20), daDung = 0, ma = maMoi();
      var man = document.createElement("div");
      man.className = "pha-ok";
      man.innerHTML = "<div class='pha-ok-de'>Gõ mã để mở khóa<span class='pha-ok-dem'></span>:</div><div class='pha-ok-ma'></div><div class='pha-ok-khoa'></div><div class='pha-ok-o'></div>";
      var hang = man.querySelector(".pha-ok-o"), khoa = man.querySelector(".pha-ok-khoa");
      function datMa() {
        man.querySelector(".pha-ok-ma").textContent = ma;
        man.querySelector(".pha-ok-dem").textContent = can > 1 ? " (" + (daDung + 1) + "/" + can + ")" : "";
        hang.innerHTML = "";
        for (var i = 0; i < ma.length; i++) hang.appendChild(document.createElement("div"));
      }
      datMa();
      ctx.layer.appendChild(man);
      khoa.animate([{ transform: "translateY(-60vh)" }, { transform: "translateY(2vh)", offset: .8 }, { transform: "translateY(0)" }], { duration: 450, easing: "ease-in" });

      var go = "", xong = false;
      function ve() { for (var j = 0; j < ma.length; j++) hang.children[j].textContent = go[j] || ""; }
      ctx.onKey(function (k) {
        if (xong) return;
        if (k === "Backspace") { go = go.slice(0, -1); return ve(); }
        if (k.length !== 1) return;
        go += k; ve(); tieng(ctx, 900, 900, 0.04);
        if (go.length < ma.length) return;
        if (go === ma && ++daDung < can) {
          // đúng nhưng chưa đủ: ra mã mới
          xong = true;
          hang.classList.add("dung");
          tieng(ctx, 700, 1100, 0.15, "triangle");
          ctx.after(450, function () { ma = maMoi(ma); go = ""; xong = false; hang.classList.remove("dung"); datMa(); });
        } else if (go === ma) {
          xong = true;
          hang.classList.add("dung");
          tieng(ctx, 600, 1500, 0.25, "triangle");
          khoa.animate([{ transform: "rotate(0) scale(1)" }, { transform: "rotate(-15deg) scale(1.15)", offset: .3 }, { transform: "rotate(25deg) translateY(80vh)", opacity: 0 }], { duration: 800, easing: "ease-in", fill: "forwards" });
          ctx.after(900, ctx.ketThucSom);
        } else {
          hang.classList.add("sai");
          tieng(ctx, 220, 120, 0.25);
          hang.animate([{ transform: "translateX(0)" }, { transform: "translateX(-2vh)" }, { transform: "translateX(2vh)" }, { transform: "translateX(-1vh)" }, { transform: "translateX(0)" }], { duration: 300 });
          ctx.after(350, function () { go = ""; ve(); hang.classList.remove("sai"); });
        }
      });
    }
  });
}());
