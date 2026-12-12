/* #3 Nhiễu sóng TV: nhiễu hạt đen trắng đục ~70%, dải sáng chạy dọc, chữ MẤT SÓNG, tiếng rè. Vừa: 5 giây. */
(function () {
  "use strict";

  PhaLive.register({
    id: "nhieu_tv", ten: "Nhiễu sóng TV", icon: "📺", giay: 5,
    start: function (ctx) {
      // Vẽ ở 1/4 độ phân giải rồi phóng to cho nhẹ máy
      var cw = Math.max(160, Math.round(ctx.w() / 4)), ch = Math.max(90, Math.round(ctx.h() / 4));
      var cv = document.createElement("canvas");
      cv.width = cw; cv.height = ch;
      cv.style.cssText = "position:absolute;inset:0;width:100%;height:100%;opacity:0.7";
      ctx.layer.appendChild(cv);
      var g = cv.getContext("2d"), img = g.createImageData(cw, ch), px = new Uint32Array(img.data.buffer);

      var dai = document.createElement("div");
      dai.style.cssText = "position:absolute;left:0;right:0;height:14vh;background:linear-gradient(transparent,rgba(255,255,255,.35),transparent)";
      ctx.layer.appendChild(dai);

      var chu = document.createElement("div");
      chu.textContent = "MẤT SÓNG";
      chu.style.cssText = "position:absolute;left:4vh;top:4vh;font:900 7vh 'Courier New',monospace;color:#fff;letter-spacing:.5vh;text-shadow:.4vh 0 #f0f,-.4vh 0 #0ff";
      ctx.layer.appendChild(chu);
      ctx.every(450, function () { chu.style.visibility = chu.style.visibility === "hidden" ? "" : "hidden"; });

      var y = -0.2, t = 0;
      ctx.frame(function (dt) {
        t += dt;
        for (var i = 0; i < px.length; i++) { var v = (Math.random() * 255) | 0; px[i] = 0xff000000 | (v << 16) | (v << 8) | v; }
        g.putImageData(img, 0, 0);
        y += dt * 0.6; if (y > 1.1) y = -0.2;
        dai.style.top = (y * 100) + "%";
        cv.style.transform = "translateY(" + (Math.random() < 0.08 ? ctx.rand(-1, 1) * ctx.h() * 0.01 : 0) + "px)";
      });

      // Tiếng rè: tiếng ồn trắng lặp qua lọc
      var a = ctx.audio(), nguon = null;
      if (a) {
        var buf = a.createBuffer(1, a.sampleRate, a.sampleRate), d = buf.getChannelData(0);
        for (var k = 0; k < d.length; k++) d[k] = Math.random() * 2 - 1;
        nguon = a.createBufferSource(); nguon.buffer = buf; nguon.loop = true;
        var loc = a.createBiquadFilter(); loc.type = "bandpass"; loc.frequency.value = 2500; loc.Q.value = 0.6;
        var gain = a.createGain(); gain.gain.setValueAtTime(0.0001, a.currentTime); gain.gain.exponentialRampToValueAtTime(0.05, a.currentTime + 0.2);
        nguon.connect(loc); loc.connect(gain); gain.connect(a.destination); nguon.start();
      }
      return {
        stop: function () {
          if (!nguon) return;
          gain.gain.setTargetAtTime(0.0001, a.currentTime, 0.1);
          nguon.stop(a.currentTime + 0.5);
        }
      };
    }
  });
}());
