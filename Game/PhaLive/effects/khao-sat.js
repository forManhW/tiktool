/* #8 Khảo sát bắt buộc: "Bạn có thấy mình gà không?", hai nút đều là Có, con trỏ giả tự bấm. Vừa: 5 giây. */
(function () {
  "use strict";

  var style = document.createElement("style");
  style.textContent =
    ".pha-ks{position:absolute;left:50%;top:50%;width:40vw;transform:translate(-50%,-50%);background:#fffef6;border:.5vh solid #222;border-radius:2vh;box-shadow:1vh 1vh 0 rgba(0,0,0,.35);overflow:hidden;font-family:'Segoe UI',Arial,sans-serif;text-align:center}" +
    ".pha-ks-tieude{background:#d4f53c;border-bottom:.5vh solid #222;padding:1vh;font:900 2.6vh 'Segoe UI',sans-serif;letter-spacing:.2vh;color:#222}" +
    ".pha-ks-hoi{font:900 4.4vh 'Segoe UI',sans-serif;color:#222;padding:4vh 2vh 3vh}" +
    ".pha-ks-nut{display:flex;gap:3vh;justify-content:center;padding:0 2vh 4vh}" +
    ".pha-ks-nut div{font:900 3vh 'Segoe UI',sans-serif;padding:1.4vh 4vh;border-radius:1.4vh;border:.45vh solid #222;background:#ffd23f;box-shadow:0 .7vh 0 #222;transition:transform .1s,box-shadow .1s}" +
    ".pha-ks-nut div.bam{transform:translateY(.7vh);box-shadow:0 0 0 #222;background:#ffb020}" +
    ".pha-ks-cam{font:900 4vh 'Segoe UI',sans-serif;color:#1a8f3a;padding:5vh 2vh 6vh;display:none}" +
    ".pha-ks-tro{position:absolute;left:0;top:0;width:5vh;height:5vh;z-index:2}";
  document.head.appendChild(style);

  var CON_TRO = '<svg viewBox="0 0 24 24" width="100%" height="100%"><path d="M3 2 L3 20 L8 15 L11.5 22 L14.5 20.6 L11 14 L18 14 Z" fill="#fff" stroke="#000" stroke-width="1.6" stroke-linejoin="round"/></svg>';

  PhaLive.register({
    id: "khao_sat", ten: "Khảo sát bắt buộc", icon: "🐔", giay: 5,
    start: function (ctx) {
      var bang = document.createElement("div");
      bang.className = "pha-ks";
      bang.innerHTML = '<div class="pha-ks-tieude">KHẢO SÁT BẮT BUỘC</div>' +
        '<div class="pha-ks-hoi">Bạn có thấy mình gà không?</div>' +
        '<div class="pha-ks-nut"><div>Có</div><div>Có, rất gà</div></div>' +
        '<div class="pha-ks-cam">Cảm ơn bạn đã thành thật 🐔 ✔</div>';
      ctx.layer.appendChild(bang);
      bang.animate([{ transform: "translate(-50%,-50%) scale(.3)", opacity: 0 }, { transform: "translate(-50%,-50%) scale(1.06)", opacity: 1, offset: .7 }, { transform: "translate(-50%,-50%) scale(1)", opacity: 1 }], { duration: 320, easing: "ease-out" });

      var nut = bang.querySelectorAll(".pha-ks-nut div")[Math.random() < 0.5 ? 0 : 1];
      var tro = document.createElement("div");
      tro.className = "pha-ks-tro";
      tro.innerHTML = CON_TRO;
      ctx.layer.appendChild(tro);
      tro.style.transform = "translate(" + ctx.w() * 1.05 + "px," + ctx.h() * 1.05 + "px)";

      ctx.after(1600, function () {
        var r = nut.getBoundingClientRect(), x = r.left + r.width * 0.5, y = r.top + r.height * 0.55;
        tro.animate([
          { transform: "translate(" + ctx.w() * 1.05 + "px," + ctx.h() * 1.05 + "px)" },
          { transform: "translate(" + (x + ctx.w() * 0.06) + "px," + (y - ctx.h() * 0.1) + "px)", offset: 0.6 },
          { transform: "translate(" + x + "px," + y + "px)" }
        ], { duration: 900, easing: "ease-in-out", fill: "forwards" });
      });
      ctx.after(2600, function () { nut.classList.add("bam"); });
      ctx.after(2900, function () {
        bang.querySelector(".pha-ks-hoi").style.display = "none";
        bang.querySelector(".pha-ks-nut").style.display = "none";
        bang.querySelector(".pha-ks-cam").style.display = "block";
        tro.remove();
      });
    }
  });
}());
