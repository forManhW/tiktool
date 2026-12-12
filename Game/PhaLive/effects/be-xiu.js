/* #5 Màn hình bé xíu: viền đen bóp từ 4 mép vào, chừa một khung 16:9 nhỏ ở giữa. Vừa: 5 giây. */
(function () {
  "use strict";

  PhaLive.register({
    id: "be_xiu", ten: "Màn hình bé xíu", icon: "🔍", giay: 5,
    start: function (ctx) {
      var khung = document.createElement("div");
      khung.style.cssText =
        "position:absolute;left:50%;top:50%;width:100vw;height:100vh;border-radius:0;transform:translate(-50%,-50%);" +
        "box-shadow:0 0 0 200vmax #050505, inset 0 0 3vh rgba(0,0,0,.9);border:.6vh solid #1b1b1b;" +
        "transition:width .8s cubic-bezier(.6,0,.3,1),height .8s cubic-bezier(.6,0,.3,1),border-radius .8s;" +
        "background:repeating-linear-gradient(transparent 0 3px,rgba(0,0,0,.12) 3px 5px)";
      ctx.layer.appendChild(khung);

      var nho = ctx.w() * 0.3;
      requestAnimationFrame(function () {
        requestAnimationFrame(function () {
          khung.style.width = nho + "px";
          khung.style.height = nho * 9 / 16 + "px";
          khung.style.borderRadius = "2vh";
        });
      });

      var t = 0;
      ctx.frame(function (dt) {
        t += dt;
        var dx = Math.sin(t * 0.9) * ctx.w() * 0.015, dy = Math.cos(t * 1.3) * ctx.h() * 0.012;
        khung.style.transform = "translate(calc(-50% + " + dx + "px), calc(-50% + " + dy + "px))";
      });

      return {
        stop: function () {
          khung.style.width = "100vw";
          khung.style.height = "100vh";
          khung.style.borderRadius = "0";
        }
      };
    }
  });
}());
