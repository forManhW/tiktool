/* Webcam: dán mặt nạ ngẫu nhiên lên mặt streamer. 15 giây. Chỉ vẽ ở Browser Source webcam (?cam=1). */
(function () {
  "use strict";
  var MAT_NA = ["mat-na-heo.png", "mat-na-khi.png", "mat-na-he.png", "mat-na-kinh-rau.png"];
  var TAM = ["🐷", "🐵", "🤡", "🥸"];

  PhaLive.register({
    id: "mat_na", ten: "Mặt nạ", icon: "🎭", giay: 15, lan: "cam",
    start: function (ctx) {
      var i = Math.floor(Math.random() * MAT_NA.length), m = ctx.mat(), co = m.co * 1.25;
      var el = document.createElement("div");
      el.style.cssText = "position:absolute;left:" + (m.x - co / 2) + "px;top:" + (m.y - co / 2) + "px;width:" + co + "px;height:" + co + "px;" +
        "display:flex;align-items:center;justify-content:center;font-size:" + co * 0.85 + "px;line-height:1;will-change:transform";
      var img = new Image();
      img.style.cssText = "width:100%;height:100%;object-fit:contain";
      img.onerror = function () { img.remove(); el.textContent = TAM[i]; };
      img.src = ctx.anh(MAT_NA[i]);
      el.appendChild(img);
      ctx.layer.appendChild(el);
      // Bay từ trên xuống úp vào mặt
      el.animate([
        { transform: "translateY(" + -m.y * 1.6 + "px) rotate(-25deg) scale(.6)" },
        { transform: "translateY(0) rotate(6deg) scale(1.12)", offset: 0.7 },
        { transform: "translateY(0) rotate(0) scale(1)" }
      ], { duration: 520, easing: "cubic-bezier(.3,.7,.4,1)" });
      // Lắc nhẹ như đang đeo thật
      var t = 0;
      ctx.after(520, function () {
        ctx.frame(function (dt) {
          t += dt;
          el.style.transform = "rotate(" + Math.sin(t * 1.6) * 3 + "deg) translateY(" + Math.sin(t * 2.3) * co * 0.01 + "px)";
        });
      });
    }
  });
}());
