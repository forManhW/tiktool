/* #6 Mất mạng: 1,5s màn hình "Không có kết nối Internet", rồi trò khủng long: nhấn SPACE để nhảy qua xương rồng.
   Không giới hạn thời gian: qua đủ số cây (chỉnh trong TikTool, mặc định 5) thì "CÓ MẠNG LẠI RỒI!" và hết.
   Đụng thì choáng 0,5s và bị trừ 1 cây.
   Khủng long và xương rồng là hình tự thiết kế (assets/khung-long-*.png, xuong-rong.png), không phải hình của Chrome. */
(function () {
  "use strict";

  var style = document.createElement("style");
  style.textContent =
    ".pha-mm-mat{position:absolute;inset:0;background:#e9ebee;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:2vh;font-family:'Segoe UI',Arial,sans-serif;color:#3a3f47}" +
    ".pha-mm-mat b{font:900 4.6vh 'Segoe UI',sans-serif}" +
    ".pha-mm-mat span{font-size:2.6vh;opacity:.75}" +
    ".pha-mm-san{position:absolute;left:0;right:0;top:35vh;height:30vh;background:#f6f4ee;border-top:.5vh solid #3a3f47;border-bottom:.5vh solid #3a3f47;overflow:hidden}" +
    ".pha-mm-dat{position:absolute;left:0;right:0;bottom:4vh;height:.5vh;background:#3a3f47}" +
    ".pha-mm-kl,.pha-mm-xr{position:absolute;bottom:4vh;background:center bottom/contain no-repeat}" +
    ".pha-mm-kl{left:12vw;width:15vh;height:15vh}" +
    ".pha-mm-kl.choang{animation:pha-mm-nhay .1s steps(2) infinite}" +
    ".pha-mm-xr{width:9vh;height:12vh;background-image:url(assets/xuong-rong.png)}" +
    ".pha-mm-dem{position:absolute;right:3vh;top:2vh;font:900 3.4vh 'Segoe UI',sans-serif;color:#3a3f47}" +
    ".pha-mm-goi{position:absolute;left:0;right:0;top:2vh;text-align:center;font:800 2.6vh 'Segoe UI',sans-serif;color:#3a3f47}" +
    ".pha-mm-xong{position:absolute;inset:0;display:flex;align-items:center;justify-content:center;font:900 7vh 'Segoe UI',sans-serif;color:#1a8f3a;background:rgba(246,244,238,.92)}" +
    "@keyframes pha-mm-nhay{50%{opacity:.2}}";
  document.head.appendChild(style);

  var WIFI = "<svg viewBox='0 0 100 100' width='18vh' height='18vh'><g fill='none' stroke='#3a3f47' stroke-width='8' stroke-linecap='round'>" +
    "<path d='M14 40 Q50 8 86 40'/><path d='M27 55 Q50 34 73 55'/><path d='M40 69 Q50 61 60 69'/></g><circle cx='50' cy='82' r='6' fill='#3a3f47'/>" +
    "<path d='M15 15 L85 88' stroke='#e5484d' stroke-width='9' stroke-linecap='round'/></svg>";

  function bip(ctx, f, dai) {
    var a = ctx.audio(); if (!a) return;
    var n = a.currentTime, o = a.createOscillator(), g = a.createGain();
    o.type = "square"; o.frequency.setValueAtTime(f, n);
    g.gain.setValueAtTime(0.05, n); g.gain.exponentialRampToValueAtTime(0.001, n + dai);
    o.connect(g); g.connect(a.destination); o.start(n); o.stop(n + dai);
  }

  PhaLive.register({
    id: "mat_mang", ten: "Mất mạng", icon: "📡", voHan: true,
    start: function (ctx) {
      var CAN_QUA = ctx.thamSo("soCay", 5, 1, 200);
      var mat = document.createElement("div");
      mat.className = "pha-mm-mat";
      mat.innerHTML = WIFI + "<b>Không có kết nối Internet</b><span>Thử: rút dây mạng ra cắm lại · cầu nguyện · nhảy qua xương rồng</span>";
      ctx.layer.appendChild(mat);

      var san = null, kl, dem, choi = false;
      var y = 0, vy = 0, choang = 0, qua = 0, xongCa = false, chan = 0, khung = 0;
      var xr = [], henXr = 0.6;

      ctx.after(1500, function () {
        mat.remove();
        san = document.createElement("div");
        san.className = "pha-mm-san";
        san.innerHTML = "<div class='pha-mm-dat'></div><div class='pha-mm-kl'></div><div class='pha-mm-goi'>Nhấn SPACE để nhảy · qua " + CAN_QUA + " cây là có mạng</div><div class='pha-mm-dem'></div>";
        ctx.layer.appendChild(san);
        kl = san.querySelector(".pha-mm-kl");
        dem = san.querySelector(".pha-mm-dem");
        dem.textContent = "Qua 0/" + CAN_QUA;
        choi = true;
      });

      ctx.onKey(function (k) {
        if (k !== "Space" || !choi || xongCa || choang > 0 || y > 0) return;
        vy = 2.65; // đơn vị: chiều cao sân / giây → nhảy cao ~0,5 sân, bay ~0,75s
        bip(ctx, 660, 0.08);
      });

      ctx.frame(function (dt) {
        if (!choi || xongCa) return;
        var cao = san.clientHeight, rong = san.clientWidth;
        // Khủng long: nhảy + trọng lực
        if (y > 0 || vy > 0) { y += vy * dt; vy -= 7 * dt; if (y <= 0) { y = 0; vy = 0; } }
        if (choang > 0) { choang -= dt; if (choang <= 0) kl.classList.remove("choang"); }
        chan += dt;
        var hinh = y > 0 ? "khung-long-nhay.png" : (Math.floor(chan * 8) % 2 ? "khung-long-chay-2.png" : "khung-long-chay-1.png");
        if (hinh !== khung) { kl.style.backgroundImage = "url(assets/" + hinh + ")"; khung = hinh; }
        kl.style.transform = "translateY(" + (-y * cao) + "px)";
        // Xương rồng chạy tới
        henXr -= dt;
        if (henXr <= 0) {
          var el = document.createElement("div");
          el.className = "pha-mm-xr";
          san.appendChild(el);
          xr.push({ el: el, x: rong + 20, qua: false });
          henXr = ctx.rand(1.05, 1.7);
        }
        var klTrai = rong * 0.12 + cao * 0.12, klPhai = rong * 0.12 + cao * 0.38, klDay = y * cao;
        xr = xr.filter(function (c) {
          c.x -= rong * 0.42 * dt;
          c.el.style.transform = "translateX(" + c.x + "px)";
          var xrTrai = c.x + cao * 0.08, xrPhai = c.x + cao * 0.22, xrCao = cao * 0.32;
          if (!c.qua && choang <= 0 && xrPhai > klTrai && xrTrai < klPhai && klDay < xrCao) {
            // Đụng: choáng, trừ 1 cây
            c.qua = true; choang = 0.5; qua = Math.max(0, qua - 1); kl.classList.add("choang"); bip(ctx, 150, 0.25);
            dem.textContent = "Qua " + qua + "/" + CAN_QUA;
          } else if (!c.qua && xrPhai < klTrai) {
            c.qua = true; qua++; bip(ctx, 990, 0.06);
            dem.textContent = "Qua " + qua + "/" + CAN_QUA;
            if (qua >= CAN_QUA) {
              xongCa = true;
              var ok = document.createElement("div");
              ok.className = "pha-mm-xong"; ok.textContent = "CÓ MẠNG LẠI RỒI! 📶";
              san.appendChild(ok);
              bip(ctx, 1320, 0.3);
              ctx.after(1000, ctx.ketThucSom);
            }
          }
          if (c.x < -cao * 0.3) { c.el.remove(); return false; }
          return true;
        });
      });
    }
  });
}());
