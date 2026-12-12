/* #17 Tận thế: còi báo động + chữ "TẬN THẾ", rồi cùng lúc: mưa cứt dày đặc, bầy gián (click đập được, tự đẻ thêm),
   sương mù, cửa sổ lỗi bật liên tục. 15 giây.
   Không vẽ lại gì: gọi đúng các hiệu ứng nem_cut, gian, suong_mu, ma_doc, mỗi cái trên một lớp con riêng. */
(function () {
  "use strict";

  var style = document.createElement("style");
  style.textContent =
    ".pha-tt-con{position:absolute;inset:0;overflow:hidden}" +
    ".pha-tt-do{position:absolute;inset:0;pointer-events:none;box-shadow:inset 0 0 18vh 4vh rgba(255,0,0,.75);animation:pha-tt-nhap .7s ease-in-out infinite alternate}" +
    ".pha-tt-chu{position:absolute;left:0;right:0;top:38%;text-align:center;font:900 13vh 'Segoe UI',Impact,sans-serif;color:#ff2a2a;" +
    "letter-spacing:.6vh;text-shadow:0 .7vh 0 #000,0 0 4vh #ff0000;-webkit-text-stroke:.35vh #fff}" +
    "@keyframes pha-tt-nhap{from{opacity:.25}to{opacity:1}}";
  document.head.appendChild(style);

  function coi(ctx) {
    var a = ctx.audio(); if (!a) return null;
    var o = a.createOscillator(), g = a.createGain(), lfo = a.createOscillator(), lg = a.createGain(), n = a.currentTime;
    o.type = "sawtooth"; o.frequency.value = 620;
    lfo.frequency.value = 0.9; lg.gain.value = 260; // hú lên xuống như còi báo động
    lfo.connect(lg); lg.connect(o.frequency);
    g.gain.setValueAtTime(0.0001, n); g.gain.exponentialRampToValueAtTime(0.07, n + 0.2);
    g.gain.setValueAtTime(0.07, n + 2.2); g.gain.exponentialRampToValueAtTime(0.0001, n + 3);
    o.connect(g); g.connect(a.destination); o.start(n); lfo.start(n); o.stop(n + 3.1); lfo.stop(n + 3.1);
    return function () { try { o.stop(); lfo.stop(); } catch (e) {} };
  }

  PhaLive.register({
    id: "tan_the", ten: "Tận thế", icon: "☢️", giay: 15,
    start: function (ctx) {
      var tim = function (id) { return PhaLive.danhSach().filter(function (d) { return d.id === id; })[0]; };
      var stops = [];

      // Lớp con theo thứ tự dưới → trên: sương mù, cửa sổ lỗi, cứt (bắn đè lên cửa sổ), gián (bò trên cùng để còn đập)
      function lop() { var el = document.createElement("div"); el.className = "pha-tt-con"; ctx.layer.appendChild(el); return el; }
      var lopSuong = lop(), lopLoi = lop(), lopCut = lop(), lopGian = lop();
      lopSuong.style.opacity = "0.55";

      // thamSo: tham số riêng cho hiệu ứng con (vd. gián đẻ nhiều hơn), không lấy từ quà tận thế
      function chay(id, layer, thamSo) {
        var def = tim(id);
        if (!def) return;
        var con = Object.create(ctx);
        con.layer = layer;
        con.thamSo = function (ten, macDinh, min, max) {
          var v = thamSo && Number.isFinite(thamSo[ten]) ? thamSo[ten] : macDinh;
          return Math.max(min == null ? -Infinity : min, Math.min(max == null ? Infinity : max, v));
        };
        con.ketThucSom = function () {}; // hiệu ứng con không được tắt cả tận thế
        con.videoTachNen = function (ten, o) { o = o || {}; o.layer = layer; return ctx.videoTachNen(ten, o); };
        try { var h = def.start(con); if (h && h.stop) stops.push(h.stop); } catch (e) { console.error("Tận thế:", id, e); }
      }

      var do_ = document.createElement("div"); do_.className = "pha-tt-do"; ctx.layer.appendChild(do_);
      var chu = document.createElement("div"); chu.className = "pha-tt-chu"; chu.textContent = "☢️ TẬN THẾ ☢️";
      ctx.layer.appendChild(chu);
      chu.animate([{ transform: "scale(3)", opacity: 0 }, { transform: "scale(.9)", opacity: 1, offset: .5 }, { transform: "scale(1)", opacity: 1 }], { duration: 500, easing: "ease-out" });
      ctx.after(1500, function () { chu.animate([{ opacity: 1 }, { opacity: 0, transform: "scale(1.4)" }], { duration: 400, fill: "forwards" }); });
      var tatCoi = coi(ctx);
      if (tatCoi) stops.push(tatCoi);

      ctx.after(900, function () { chay("suong_mu", lopSuong); });
      // Bầy gián: 10 con ngay, tự đẻ thêm mỗi 0,6 giây, tối đa 35 con; không hiện bộ đếm, không tự hết
      ctx.after(200, function () { chay("gian", lopGian, { soDau: 10, toiDa: 35, themMoi: 6, hienDem: 0, soCon: 9999 }); });
      // Mưa cứt: mỗi 0,45 giây một phát, thỉnh thoảng 2 phát; vết cũ giữ lại cho bẩn dần
      ctx.after(1500, function () {
        chay("nem_cut", lopCut);
        ctx.every(450, function () {
          if (ctx.conLai() < 1200) return;
          chay("nem_cut", lopCut);
          if (Math.random() < 0.35) chay("nem_cut", lopCut);
        });
      });
      // Cửa sổ lỗi: rải ngẫu nhiên 7 cái mỗi giây, dồn dần tới kín màn
      ctx.after(2200, function () { chay("ma_doc", lopLoi, { kinMan: 0, nhip: 7 }); });

      return { stop: function () { stops.forEach(function (fn) { try { fn(); } catch (e) {} }); } };
    }
  });
}());
