/*
 * Phá Live: phần hiển thị. Mỗi hiệu ứng phá là 1 file trong effects/, tự đăng ký:
 *
 *   PhaLive.register({
 *     id: "suong_mu",            // trùng id action trong manifest.json
 *     ten: "Sương mù",           // hiện trên thông báo
 *     icon: "🌫️",
 *     giay: 5,                   // thời lượng: nhỏ 1-2s, vừa ~5s, tương tác/AFK 10-15s
 *     start(ctx) {               // chạy khi tới lượt
 *       // ctx.layer   : div phủ toàn màn hình, của riêng lượt này (tự xóa khi hết)
 *       // ctx.w(), ctx.h(), ctx.center() -> {x, y} (tâm ngắm = giữa màn hình)
 *       // ctx.after(ms, fn), ctx.every(ms, fn), ctx.frame(fn(dtGiay)) : tự hủy khi hết hiệu ứng
 *       // ctx.sound.splat(), ctx.sound.buzz() -> {set(vol), stop()} : âm thanh tổng hợp, tắt ở bản OBS
 *       // ctx.audio() -> AudioContext để tự tạo âm thanh WebAudio; null khi phải im (bản OBS). Tự dừng nguồn âm trong stop().
 *       // ctx.conLai() : số ms còn lại; ctx.nguoi : tên người tặng
 *       // ctx.svg(chuoi) -> phần tử SVG; ctx.rand(a, b)
 *       // ctx.anh(ten) -> "assets/<ten>" (ảnh/video đã duyệt nằm ở Game/PhaLive/assets/)
 *       // Bàn phím/chuột của streamer (chỉ NGHE, không chặn; game vẫn nhận phím như thường):
 *       // ctx.onKey(fn(phim))      phim = "Space", "A".."Z", "0".."9", "Enter", "Backspace"...
 *       // ctx.onClick(fn())        click chuột trái
 *       // ctx.onMouse(fn(dx, dy))  chuột di chuyển (đơn vị: pixel tương đối, game FPS khóa con trỏ vẫn có)
 *       // ctx.ketThucSom()         tương tác xong (vd. gõ đúng mã) thì kết thúc trước hạn
 *       return { stop() {} };    // (tuỳ chọn) dọn dẹp riêng; lớp sẽ tự mờ đi 0,6s rồi bị xóa
 *     }
 *   });
 *
 * Các hiệu ứng xếp một hàng, chạy lần lượt (xem src/lich.js).
 * Phe cứu: PhaLive.khien(giay, nguoi), PhaLive.xoa(soLuong, nguoi).
 */
(function (global) {
  "use strict";

  var dinhNghia = {};
  var hienTai = null; // { id, layer, timers, frames, handle }
  var lich = null;
  var tatTieng = false;
  var root, thongBao, huy;

  function nowMs() { return Date.now(); }

  function dom() {
    if (root) return;
    root = document.createElement("div"); root.id = "pha-live"; document.body.appendChild(root);
    thongBao = document.createElement("div"); thongBao.id = "pha-thong-bao"; document.body.appendChild(thongBao);
    huy = document.createElement("div"); huy.id = "pha-huy"; document.body.appendChild(huy);
  }

  function register(def) {
    if (!def || !def.id || typeof def.start !== "function") throw new Error("Hiệu ứng thiếu id hoặc start()");
    dinhNghia[def.id] = def;
  }

  function tenHieuUng(id) { var d = dinhNghia[id]; return d ? (d.icon ? d.icon + " " : "") + (d.ten || id) : id; }

  function bao(chu, loai) {
    if (!thongBao) return;
    var el = document.createElement("div");
    el.className = "pha-tb" + (loai ? " " + loai : "");
    el.textContent = chu;
    thongBao.appendChild(el);
    setTimeout(function () { el.classList.add("het"); }, 2600);
    setTimeout(function () { el.remove(); }, 3200);
    while (thongBao.children.length > 4) thongBao.firstChild.remove();
  }

  function batDau(muc) {
    var def = dinhNghia[muc.id];
    if (!def) return;
    dom();
    var layer = document.createElement("div");
    layer.className = "pha-lop pha-" + muc.id;
    root.appendChild(layer);
    var h = { id: muc.id, layer: layer, timers: [], frames: [], handle: {}, nghe: { key: [], click: [], mouse: [] } };
    var ctx = {
      layer: layer,
      nguoi: muc.nguoi,
      w: function () { return global.innerWidth; },
      h: function () { return global.innerHeight; },
      center: function () { return { x: global.innerWidth / 2, y: global.innerHeight / 2 }; },
      conLai: function () { return Math.max(0, muc.ketThuc - nowMs()); },
      after: function (ms, fn) { h.timers.push(setTimeout(fn, ms)); },
      every: function (ms, fn) { h.timers.push(setInterval(fn, ms)); },
      frame: function (fn) { h.frames.push(fn); },
      rand: function (a, b) { return a + Math.random() * (b - a); },
      sound: global.PhaLiveAmThanh ? global.PhaLiveAmThanh.taoBo(function () { return tatTieng; }) : { splat: function () {}, buzz: function () { return { set: function () {}, stop: function () {} }; } },
      audio: function () { return tatTieng || !global.PhaLiveAmThanh ? null : global.PhaLiveAmThanh.ctx(); },
      anh: function (ten) { return "assets/" + ten; },
      onKey: function (fn) { h.nghe.key.push(fn); },
      onClick: function (fn) { h.nghe.click.push(fn); },
      onMouse: function (fn) { h.nghe.mouse.push(fn); },
      ketThucSom: function () { if (hienTai === h) apNhip({ ketThuc: lich.xoa(1, nowMs())[0] }); },
      svg: function (chuoi) { var t = document.createElement("div"); t.innerHTML = chuoi.trim(); return t.firstChild; }
    };
    hienTai = h;
    try { h.handle = def.start(ctx) || {}; } catch (e) { console.error("Hiệu ứng lỗi:", muc.id, e); }
  }

  function ketThuc() {
    var h = hienTai;
    if (!h) return;
    hienTai = null;
    try { if (h.handle.stop) h.handle.stop(); } catch (e) { console.error(e); }
    h.layer.classList.add("het");
    setTimeout(function () {
      h.timers.forEach(function (t) { clearTimeout(t); clearInterval(t); });
      h.frames.length = 0;
      h.layer.remove();
    }, 650);
  }

  function apNhip(kq) {
    if (kq.ketThuc) ketThuc();
    (kq.biChan || []).forEach(function (m) { bao("🛡️ Chặn: " + tenHieuUng(m.id) + (m.nguoi ? " của " + m.nguoi : ""), "cuu"); });
    if (kq.batDau) batDau(kq.batDau);
  }

  function veHuy() {
    if (!huy || !lich) return;
    var now = nowMs(), k = lich.khienConLai(now), cho = lich.hangCho().length, chu = [];
    if (k > 0) chu.push("🛡️ Khiên " + Math.ceil(k / 1000) + "s");
    if (cho > 0) chu.push("⏳ Chờ " + cho);
    huy.textContent = chu.join("   ");
    huy.style.display = chu.length ? "" : "none";
  }

  function khoiDong(options) {
    options = options || {};
    tatTieng = !!options.tatTieng;
    dom();
    lich = global.PhaLiveLich.taoLich(function (id) { return dinhNghia[id] && dinhNghia[id].giay; });
    setInterval(function () { apNhip(lich.nhip(nowMs())); veHuy(); }, 100);
    var truoc = performance.now();
    (function vong(t) {
      var dt = Math.min(0.1, (t - truoc) / 1000); truoc = t;
      if (hienTai) hienTai.frames.forEach(function (fn) { try { fn(dt); } catch (e) { console.error(e); } });
      requestAnimationFrame(vong);
    })(truoc);
  }

  /** Người xem tặng quà phá. soLan: số lần (vd. tặng 5 bông hồng = 5 lượt xếp hàng). Trả true nếu nhận. */
  function play(id, nguoi, soLan) {
    if (!dinhNghia[id] || !lich) return false;
    soLan = Math.max(1, Math.min(30, Math.floor(Number(soLan) || 1)));
    var viTri = 0;
    for (var i = 0; i < soLan; i++) {
      var kq = lich.them(id, nguoi, nowMs());
      if (kq.biChan) { apNhip({ biChan: [kq.biChan] }); continue; }
      if (kq.batDau) { if (hienTai) ketThuc(); batDau(kq.batDau); }
      viTri = kq.viTri;
    }
    bao(tenHieuUng(id) + (nguoi ? ": " + nguoi : "") + (soLan > 1 ? " x" + soLan : "") + (viTri ? " (chờ " + viTri + ")" : ""));
    veHuy();
    return true;
  }

  function boDi(ds, nguoi, kieu) {
    if (ds.some(function (m) { return m.batDau !== undefined; })) ketThuc(); // cái đang chạy có batDau, cái trong hàng chờ thì không
    if (ds.length) bao(kieu + (nguoi ? " " + nguoi : "") + " xóa " + ds.length + " hiệu ứng", "cuu");
  }

  /** Phe cứu 1: trong `giay` giây, mọi hiệu ứng phá đều bị xóa. */
  function khien(giay, nguoi) {
    if (!lich) return false;
    giay = Math.max(1, Number(giay) || 5);
    var ds = lich.khien(giay, nowMs());
    bao("🛡️ " + (nguoi ? nguoi + " " : "") + "bảo vệ streamer " + Math.round(giay) + "s", "cuu");
    boDi(ds, "", "🛡️");
    veHuy();
    return true;
  }

  /** Phe cứu 2: xóa `soLuong` hiệu ứng phá (đang chạy trước, rồi tới hàng chờ). */
  function xoa(soLuong, nguoi) {
    if (!lich) return false;
    var ds = lich.xoa(Math.max(1, Number(soLuong) || 1), nowMs());
    if (ds.length) boDi(ds, nguoi, "🧹"); else bao("🧹 " + (nguoi ? nguoi + ": " : "") + "không có gì để xóa", "cuu");
    veHuy();
    return true;
  }

  /** Bản OBS: cửa sổ chính không còn chạy gì thì bản OBS cũng tắt (vd. streamer bấm xóa hết). */
  function dongBo(dangChayChinh) {
    if (!lich || dangChayChinh || !hienTai) return;
    lich.xoa(1, nowMs()); ketThuc();
  }

  /** Bộ nghe phím/chuột (tools/nghe-phim → desktop.js → window.PhaLiveInput) gọi vào đây: loai = "key" | "click" | "mouse". */
  function input(loai, a, b) {
    if (!hienTai || !hienTai.nghe[loai]) return;
    hienTai.nghe[loai].forEach(function (fn) { try { fn(a, b); } catch (e) { console.error(e); } });
  }

  function trangThai() {
    var d = lich && lich.dangChay();
    return { dangChay: d ? d.id : null, hangCho: lich ? lich.hangCho().length : 0, khienConLai: lich ? lich.khienConLai(nowMs()) : 0 };
  }

  global.PhaLive = { register: register, khoiDong: khoiDong, play: play, khien: khien, xoa: xoa, dongBo: dongBo, input: input, trangThai: trangThai, danhSach: function () { return Object.keys(dinhNghia).map(function (k) { return dinhNghia[k]; }); } };
}(window));
