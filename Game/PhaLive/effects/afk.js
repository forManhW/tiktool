/* #16 Bị bắt AFK: nền tối, chữ AFK to, vòng loading quay, đếm ngược số giây. AFK: 15 giây. */
(function () {
  "use strict";

  var style = document.createElement("style");
  style.textContent =
    ".pha-afk{position:absolute;inset:0;background:rgba(8,8,16,.85);display:flex;flex-direction:column;align-items:center;justify-content:center;gap:2vh;font-family:'Segoe UI',Arial,sans-serif;color:#fff}" +
    ".pha-afk-chu{font:900 26vh/1 'Segoe UI',sans-serif;letter-spacing:2vh;text-shadow:0 1.2vh 0 #000}" +
    ".pha-afk-phu{font:800 4vh 'Segoe UI',sans-serif;letter-spacing:.6vh;opacity:.9}" +
    ".pha-afk-hang{display:flex;align-items:center;gap:3vh;margin-top:2vh}" +
    ".pha-afk-xoay{width:8vh;height:8vh;border-radius:50%;border:1.1vh solid rgba(255,255,255,.18);border-top-color:#ffd23f;animation:pha-afk-xoay .9s linear infinite}" +
    ".pha-afk-so{font:900 10vh/1 'Segoe UI',sans-serif;color:#ffd23f;min-width:14vh;text-align:left}" +
    "@keyframes pha-afk-xoay{to{transform:rotate(360deg)}}";
  document.head.appendChild(style);

  PhaLive.register({
    id: "afk", ten: "Bị bắt AFK", icon: "💤", giay: 15,
    start: function (ctx) {
      var man = document.createElement("div");
      man.className = "pha-afk";
      man.innerHTML = '<div class="pha-afk-chu">AFK</div><div class="pha-afk-phu">STREAMER ĐANG AFK</div>' +
        '<div class="pha-afk-hang"><div class="pha-afk-xoay"></div><div class="pha-afk-so"></div></div>';
      ctx.layer.appendChild(man);
      man.animate([{ opacity: 0 }, { opacity: 1 }], { duration: 300 });
      var so = man.querySelector(".pha-afk-so");
      function dem() { so.textContent = Math.ceil(ctx.conLai() / 1000) + "s"; }
      dem();
      ctx.every(200, dem);
    }
  });
}());
