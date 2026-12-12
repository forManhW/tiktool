/* #7 Mã độc giả: cửa sổ lỗi bật ra dồn dập như máy nhiễm virus thật, phủ kín màn hình. Vừa: 5 giây.
   Chỉ một hình cửa sổ (khung-cua-so.png + virus-1.png + một dòng chữ) vẽ sẵn một lần, rồi đóng dấu lặp lại
   lên một canvas phủ toàn màn hình: vài trăm cửa sổ vẫn nhẹ.
   Tham số nội bộ (tận thế dùng): kinMan = 1 phủ kín theo lưới (mặc định), 0 = rải ngẫu nhiên; nhip = số cửa sổ mỗi giây. */
(function () {
  "use strict";
  var CAU = "Máy bạn đã nhiễm 99+ con GÀ!";

  // Tải sẵn ảnh ngay khi trang mở để lần đầu đã có ảnh
  function tai(ten) { var i = new Image(); i.src = "assets/" + ten; return i; }
  var KHUNG = tai("khung-cua-so.png"), VIRUS = tai("virus-1.png");
  function coAnh(i) { return i.complete && i.naturalWidth > 0; }

  // Vẽ 1 cửa sổ lỗi ra canvas riêng (con dấu)
  function taoDau(rong) {
    var cao = Math.round(rong * 0.63), c = document.createElement("canvas");
    c.width = rong; c.height = cao;
    var g = c.getContext("2d"), dau = Math.round(cao * 0.22);
    if (coAnh(KHUNG)) g.drawImage(KHUNG, 0, 0, rong, cao);
    else {
      var vien = Math.max(2, rong * 0.015);
      g.fillStyle = "#222"; g.fillRect(0, 0, rong, cao);
      g.fillStyle = "#fffef6"; g.fillRect(vien, vien, rong - vien * 2, cao - vien * 2);
      g.fillStyle = "#d4f53c"; g.fillRect(vien, vien, rong - vien * 2, dau - vien);
      g.fillStyle = "#222"; g.font = "900 " + Math.round(dau * 0.5) + "px 'Segoe UI',sans-serif"; g.textBaseline = "middle";
      g.fillText("⚠ CẢNH BÁO", vien * 3, dau / 2 + vien / 2);
    }
    var vs = cao * 0.42, vx = rong * 0.07, vy = dau + (cao - dau - vs) / 2;
    if (coAnh(VIRUS)) g.drawImage(VIRUS, vx, vy, vs, vs);
    else { g.font = Math.round(vs * 0.8) + "px sans-serif"; g.textBaseline = "top"; g.fillText("🦠", vx, vy); }
    // Chữ: tự xuống dòng trong phần bên phải con virus
    var cx = vx + vs + rong * 0.05, rongChu = rong - cx - rong * 0.07, co = Math.round(cao * 0.1);
    g.fillStyle = "#222"; g.font = "800 " + co + "px 'Segoe UI',Arial,sans-serif"; g.textBaseline = "top";
    var dong = [], hien = "";
    CAU.split(" ").forEach(function (t) {
      var thu = hien ? hien + " " + t : t;
      if (g.measureText(thu).width > rongChu && hien) { dong.push(hien); hien = t; } else hien = thu;
    });
    dong.push(hien);
    var y0 = dau + (cao - dau - dong.length * co * 1.25) / 2;
    dong.forEach(function (d, i) { g.fillText(d, cx, y0 + i * co * 1.25); });
    return c;
  }

  function bip(ctx) {
    var a = ctx.audio(); if (!a) return;
    var t = a.currentTime, o = a.createOscillator(), g = a.createGain();
    o.type = "square"; o.frequency.setValueAtTime(ctx.rand(700, 1000), t); o.frequency.exponentialRampToValueAtTime(300, t + 0.12);
    g.gain.setValueAtTime(0.05, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.14);
    o.connect(g); g.connect(a.destination); o.start(t); o.stop(t + 0.15);
  }

  PhaLive.register({
    id: "ma_doc", ten: "Mã độc giả", icon: "🦠", giay: 5,
    start: function (ctx) {
      var W = ctx.w(), H = ctx.h(), kinMan = ctx.thamSo("kinMan", 1, 0, 1), nhip = ctx.thamSo("nhip", 45, 1, 120);
      var cv = document.createElement("canvas");
      cv.width = W; cv.height = H;
      cv.style.cssText = "position:absolute;inset:0;width:100%;height:100%";
      ctx.layer.appendChild(cv);
      var g = cv.getContext("2d"), dau = taoDau(Math.round(H * 0.34)), dw = dau.width, dh = dau.height;

      // Phủ kín: lưới đè lên nhau 1/4, xáo trộn thứ tự; xong lưới thì rải ngẫu nhiên tiếp
      var cho = [];
      if (kinMan) {
        for (var y = -dh * 0.25; y < H; y += dh * 0.72) for (var x = -dw * 0.25; x < W; x += dw * 0.72) cho.push([x + ctx.rand(-dw, dw) * 0.12, y + ctx.rand(-dh, dh) * 0.12]);
        for (var i = cho.length - 1; i > 0; i--) { var j = Math.floor(Math.random() * (i + 1)), t = cho[i]; cho[i] = cho[j]; cho[j] = t; }
      }
      var no = 0, dem = 0;
      ctx.frame(function (dt) {
        no += nhip * dt;
        while (no >= 1) {
          no--;
          var p = cho.length ? cho.shift() : [ctx.rand(-dw * 0.3, W - dw * 0.7), ctx.rand(-dh * 0.3, H - dh * 0.7)];
          g.save();
          g.shadowColor = "rgba(0,0,0,.35)"; g.shadowOffsetX = g.shadowOffsetY = dh * 0.04;
          g.drawImage(dau, p[0], p[1]);
          g.restore();
          if (dem++ % 3 === 0) bip(ctx);
        }
      });
    }
  });
}());
