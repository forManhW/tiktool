/*
 * Phá Live: phần hiển thị. Mỗi hiệu ứng phá là 1 file trong effects/, tự đăng ký:
 *
 *   PhaLive.register({
 *     id: "suong_mu",            // trùng id action trong manifest.json
 *     ten: "Sương mù",           // hiện trên thông báo
 *     icon: "🌫️",
 *     giay: 5,                   // thời lượng: nhỏ 1-2s, vừa ~5s, AFK 15s
 *     voHan: true,               // (tuỳ chọn) hiệu ứng tương tác: không giới hạn thời gian, tự gọi ctx.ketThucSom() khi streamer làm đủ
 *     lan: "cam",                // (tuỳ chọn) hiệu ứng webcam: chỉ vẽ ở Browser Source webcam (?cam=1), hàng chờ riêng
 *     start(ctx) {               // chạy khi tới lượt
 *       // ctx.layer   : div phủ toàn khung, của riêng lượt này (tự xóa khi hết)
 *       // ctx.w(), ctx.h(), ctx.center() -> {x, y} (tâm ngắm = giữa màn hình)
 *       // ctx.mat() -> {x, y, co}: chỗ mặt streamer trong khung webcam (co = chiều cao mặt, px). Chỉnh bằng ?matX=&matY=&matCo=
 *       // ctx.after(ms, fn), ctx.every(ms, fn), ctx.frame(fn(dtGiay)) : tự hủy khi hết hiệu ứng
 *       // ctx.sound.splat(), ctx.sound.buzz() -> {set(vol), stop()} : âm thanh tổng hợp, tắt ở bản OBS
 *       // ctx.audio() -> AudioContext để tự tạo âm thanh WebAudio; null khi phải im (bản OBS). Tự dừng nguồn âm trong stop().
 *       // ctx.conLai() : số ms còn lại (Infinity nếu voHan); ctx.nguoi : tên người tặng
 *       // ctx.thamSo(ten, macDinh, min, max) : tham số chỉnh trong TikTool (manifest.json), vd. số lần nhấn Space
 *       // ctx.svg(chuoi) -> phần tử SVG; ctx.rand(a, b)
 *       // ctx.anh(ten) -> "assets/<ten>" (ảnh/video đã duyệt nằm ở Game/PhaLive/assets/)
 *       // ctx.videoTachNen(ten, { loi(), xong(), coTieng, layer }) -> { el, video }: phát video nền xanh #00FF00 trong suốt,
 *       //     phủ kín khung. Video chưa có (404) thì gọi loi() để hiệu ứng tự vẽ tạm.
 *       // Bàn phím/chuột của streamer (chỉ NGHE, không chặn; game vẫn nhận phím như thường):
 *       // ctx.onKey(fn(phim))      phim = "Space", "A".."Z", "0".."9", "Enter", "Backspace"...
 *       // ctx.onClick(fn())        click chuột trái
 *       // ctx.onMouse(fn(dx, dy))  chuột di chuyển (đơn vị: pixel tương đối, game FPS khóa con trỏ vẫn có)
 *       // ctx.ketThucSom()         tương tác xong (vd. gõ đúng mã) thì kết thúc trước hạn
 *       // ctx.vungClick(el)        cho phần tử này bấm chuột THẬT được: TikTool chỉ bắt chuột khi con trỏ nằm trên nó,
 *       //                          ngoài vùng đó chuột vẫn xuyên xuống game. Dùng sự kiện DOM thường (click, mouseenter).
 *       return { stop() {} };    // (tuỳ chọn) dọn dẹp riêng; lớp sẽ tự mờ đi 0,6s rồi bị xóa
 *     }
 *   });
 *
 * Hai làn, mỗi làn một hàng chờ chạy lần lượt (xem src/lich.js):
 *   - làn chính: hiện trên màn hình streamer (cửa sổ phủ) và Browser Source thường.
 *   - làn cam:   chỉ hiện ở Browser Source webcam (?cam=1). Không cản streamer chơi nên phe cứu không xóa.
 * Phe cứu (chỉ làn chính): PhaLive.khien(giay, nguoi), PhaLive.xoa(soLuong, nguoi).
 */
(function (global) {
  "use strict";

  var dinhNghia = {};
  var tatTieng = false, cheDoCam = false, matCfg = { x: 0.5, y: 0.42, co: 0.45 };
  var root, thongBao, huy, lanChinh, lanCam, nghe = [];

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

  function laCam(id) { return dinhNghia[id] && dinhNghia[id].lan === "cam"; }
  function tenHieuUng(id) { var d = dinhNghia[id]; return d ? (d.icon ? d.icon + " " : "") + (d.ten || id) : id; }

  function bao(chu, loai) {
    if (!thongBao || cheDoCam) return;
    var el = document.createElement("div");
    el.className = "pha-tb" + (loai ? " " + loai : "");
    el.textContent = chu;
    thongBao.appendChild(el);
    setTimeout(function () { el.classList.add("het"); }, 2600);
    setTimeout(function () { el.remove(); }, 3200);
    while (thongBao.children.length > 4) thongBao.firstChild.remove();
  }

  /* ---------- Video nền xanh → trong suốt (WebGL) ---------- */
  var VS = "attribute vec2 p;varying vec2 uv;void main(){uv=vec2(p.x*.5+.5,.5-p.y*.5);gl_Position=vec4(p,0.,1.);}";
  var FS = "precision mediump float;varying vec2 uv;uniform sampler2D t;void main(){vec4 c=texture2D(t,uv);" +
    "float k=c.g-max(c.r,c.b);float a=1.-smoothstep(.06,.22,k);" + // càng xanh lá càng trong suốt
    "c.g=min(c.g,max(c.r,c.b)+.04);" +                               // khử viền xanh còn sót
    "gl_FragColor=vec4(c.rgb*a,a);}";

  var videoThieu = {}; // tên video đã 404: lần sau gọi loi() ngay, khỏi tải lại
  function videoTachNen(h, ten, opts) {
    opts = opts || {};
    if (videoThieu[ten]) { if (opts.loi) opts.loi(); return { el: null, video: null }; }
    var video = document.createElement("video");
    video.muted = !(opts.coTieng && !tatTieng);
    video.playsInline = true;
    video.preload = "auto";
    var cv = document.createElement("canvas");
    cv.style.cssText = "position:absolute;inset:0;width:100%;height:100%;object-fit:cover";
    (opts.layer || h.layer).appendChild(cv);
    var gl = cv.getContext("webgl", { premultipliedAlpha: true, alpha: true }), tex = null, sanSang = false;
    if (gl) {
      var mk = function (type, src) { var s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); return s; };
      var pr = gl.createProgram();
      gl.attachShader(pr, mk(gl.VERTEX_SHADER, VS)); gl.attachShader(pr, mk(gl.FRAGMENT_SHADER, FS)); gl.linkProgram(pr); gl.useProgram(pr);
      gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
      var loc = gl.getAttribLocation(pr, "p"); gl.enableVertexAttribArray(loc); gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);
      tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    }
    var daLoi = false;
    function loi() { if (daLoi) return; daLoi = true; if (video.error) videoThieu[ten] = true; cv.remove(); if (opts.loi) opts.loi(); }
    video.addEventListener("error", loi);
    video.addEventListener("loadeddata", function () {
      if (!gl) return loi();
      cv.width = video.videoWidth; cv.height = video.videoHeight;
      gl.viewport(0, 0, cv.width, cv.height);
      sanSang = true;
      video.play().catch(function () { video.muted = true; video.play().catch(loi); });
    });
    video.addEventListener("ended", function () { if (opts.xong) opts.xong(); });
    h.frames.push(function () {
      if (!sanSang || video.readyState < 2) return;
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, video);
      gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    });
    h.donDep.push(function () { video.pause(); video.removeAttribute("src"); video.load(); });
    video.src = /^(blob|https?):/.test(ten) ? ten : "assets/" + ten; // blob:/http: dùng khi thử
    return { el: cv, video: video };
  }

  /* ---------- Một làn = một hàng chờ + hiệu ứng đang hiện ---------- */
  function taoLan(ten, coPheCuu) {
    var lan = { ten: ten, hienTai: null, lich: global.PhaLiveLich.taoLich(function (id) { var d = dinhNghia[id]; return d && (d.voHan ? Infinity : d.giay); }) };

    function batDau(muc) {
      var def = dinhNghia[muc.id];
      if (!def) return;
      dom();
      var layer = document.createElement("div");
      layer.className = "pha-lop pha-" + muc.id;
      root.appendChild(layer);
      var h = { id: muc.id, layer: layer, timers: [], frames: [], donDep: [], handle: {}, vung: [], nghe: { key: [], click: [], mouse: [] } };
      var ctx = {
        layer: layer,
        nguoi: muc.nguoi,
        thamSo: function (ten, macDinh, min, max) {
          var v = Math.round(Number(muc.thamSo && muc.thamSo[ten]));
          if (!Number.isFinite(v)) v = macDinh;
          return Math.max(min == null ? -Infinity : min, Math.min(max == null ? Infinity : max, v));
        },
        w: function () { return global.innerWidth; },
        h: function () { return global.innerHeight; },
        center: function () { return { x: global.innerWidth / 2, y: global.innerHeight / 2 }; },
        mat: function () { return { x: global.innerWidth * matCfg.x, y: global.innerHeight * matCfg.y, co: global.innerHeight * matCfg.co }; },
        conLai: function () { return Math.max(0, muc.ketThuc - nowMs()); },
        after: function (ms, fn) { h.timers.push(setTimeout(fn, ms)); },
        every: function (ms, fn) { h.timers.push(setInterval(fn, ms)); },
        frame: function (fn) { h.frames.push(fn); },
        rand: function (a, b) { return a + Math.random() * (b - a); },
        sound: global.PhaLiveAmThanh ? global.PhaLiveAmThanh.taoBo(function () { return tatTieng; }) : { splat: function () {}, buzz: function () { return { set: function () {}, stop: function () {} }; } },
        audio: function () { return tatTieng || !global.PhaLiveAmThanh ? null : global.PhaLiveAmThanh.ctx(); },
        anh: function (ten) { return "assets/" + ten; },
        videoTachNen: function (ten, opts) { return videoTachNen(h, ten, opts); },
        onKey: function (fn) { h.nghe.key.push(fn); },
        onClick: function (fn) { h.nghe.click.push(fn); },
        onMouse: function (fn) { h.nghe.mouse.push(fn); },
        vungClick: function (el) { el.style.pointerEvents = "auto"; h.vung.push(el); return el; },
        ketThucSom: function () { if (lan.hienTai === h) apNhip({ ketThuc: lan.lich.xoa(1, nowMs())[0] }); },
        svg: function (chuoi) { var t = document.createElement("div"); t.innerHTML = chuoi.trim(); return t.firstChild; }
      };
      lan.hienTai = h;
      try { h.handle = def.start(ctx) || {}; } catch (e) { console.error("Hiệu ứng lỗi:", muc.id, e); }
      doi();
    }

    function ketThuc() {
      var h = lan.hienTai;
      if (!h) return;
      lan.hienTai = null;
      try { if (h.handle.stop) h.handle.stop(); } catch (e) { console.error(e); }
      h.layer.classList.add("het");
      setTimeout(function () {
        h.timers.forEach(function (t) { clearTimeout(t); clearInterval(t); });
        h.frames.length = 0;
        h.donDep.forEach(function (fn) { try { fn(); } catch (e) {} });
        h.layer.remove();
      }, 650);
      doi();
    }

    function apNhip(kq) {
      if (kq.ketThuc) ketThuc();
      (kq.biChan || []).forEach(function (m) { bao("🛡️ Chặn: " + tenHieuUng(m.id) + (m.nguoi ? " của " + m.nguoi : ""), "cuu"); });
      if (kq.batDau) batDau(kq.batDau);
    }

    lan.nhip = function () { apNhip(lan.lich.nhip(nowMs())); };
    lan.them = function (id, nguoi, thamSo) {
      var kq = lan.lich.them(id, nguoi, nowMs(), thamSo);
      if (kq.biChan) { apNhip({ biChan: [kq.biChan] }); return 0; }
      if (kq.batDau) { if (lan.hienTai) ketThuc(); batDau(kq.batDau); }
      return kq.viTri;
    };
    lan.boDi = function (ds) { if (ds.some(function (m) { return m.batDau !== undefined; })) ketThuc(); }; // cái đang chạy có batDau
    lan.dungHienTai = function () { lan.lich.xoa(1, nowMs()); ketThuc(); };
    lan.coPheCuu = coPheCuu;
    return lan;
  }

  function doi() { nghe.forEach(function (fn) { try { fn(); } catch (e) {} }); }

  function veHuy() {
    if (!huy || !lanChinh || cheDoCam) return;
    var now = nowMs(), k = lanChinh.lich.khienConLai(now), cho = lanChinh.lich.hangCho().length, chu = [];
    if (k > 0) chu.push("🛡️ Khiên " + Math.ceil(k / 1000) + "s");
    if (cho > 0) chu.push("⏳ Chờ " + cho);
    huy.textContent = chu.join("   ");
    huy.style.display = chu.length ? "" : "none";
  }

  function khoiDong(options) {
    options = options || {};
    tatTieng = !!options.tatTieng;
    cheDoCam = !!options.cam;
    if (options.mat) for (var k in options.mat) if (Number.isFinite(options.mat[k])) matCfg[k] = options.mat[k];
    dom();
    if (cheDoCam) document.body.classList.add("pha-che-do-cam");
    lanChinh = taoLan("chinh", true);
    lanCam = taoLan("cam", false);
    setInterval(function () { lanChinh.nhip(); lanCam.nhip(); veHuy(); }, 100);
    var truoc = performance.now();
    (function vong(t) {
      var dt = Math.min(0.1, (t - truoc) / 1000); truoc = t;
      [lanChinh, lanCam].forEach(function (lan) { if (lan.hienTai) lan.hienTai.frames.forEach(function (fn) { try { fn(dt); } catch (e) { console.error(e); } }); });
      requestAnimationFrame(vong);
    })(truoc);
  }

  /**
   * Người xem tặng quà phá. soLan: số lần (vd. tặng 5 bông hồng = 5 lượt xếp hàng). Trả true nếu nhận.
   * Mỗi trang chỉ VẼ làn của mình: trang thường vẽ làn chính, trang webcam (?cam=1) vẽ làn cam.
   * Làn không vẽ ở trang này vẫn nhận (trả true) để TikTool không báo lỗi; trang thường hiện tên người tặng.
   */
  function play(id, nguoi, soLan, thamSo) {
    if (!dinhNghia[id] || !lanChinh) return false;
    soLan = Math.max(1, Math.min(30, Math.floor(Number(soLan) || 1)));
    var cam = laCam(id);
    if (cam !== cheDoCam) {
      if (cam) bao(tenHieuUng(id) + (nguoi ? ": " + nguoi : "") + (soLan > 1 ? " x" + soLan : ""));
      return true;
    }
    var lan = cam ? lanCam : lanChinh, viTri = 0;
    for (var i = 0; i < soLan; i++) viTri = lan.them(id, nguoi, thamSo);
    bao(tenHieuUng(id) + (nguoi ? ": " + nguoi : "") + (soLan > 1 ? " x" + soLan : "") + (viTri ? " (chờ " + viTri + ")" : ""));
    veHuy();
    return true;
  }

  /** Phe cứu 1: trong `giay` giây, mọi hiệu ứng phá (làn chính) đều bị xóa. */
  function khien(giay, nguoi) {
    if (!lanChinh) return false;
    giay = Math.max(1, Number(giay) || 5);
    var ds = lanChinh.lich.khien(giay, nowMs());
    bao("🛡️ " + (nguoi ? nguoi + " " : "") + "bảo vệ streamer " + Math.round(giay) + "s", "cuu");
    lanChinh.boDi(ds);
    if (ds.length) bao("🛡️ xóa " + ds.length + " hiệu ứng", "cuu");
    veHuy();
    return true;
  }

  /** Phe cứu 2: xóa `soLuong` hiệu ứng phá làn chính (đang chạy trước, rồi tới hàng chờ). */
  function xoa(soLuong, nguoi) {
    if (!lanChinh) return false;
    var ds = lanChinh.lich.xoa(Math.max(1, Number(soLuong) || 1), nowMs());
    lanChinh.boDi(ds);
    bao("🧹 " + (nguoi ? nguoi + " " : "") + (ds.length ? "xóa " + ds.length + " hiệu ứng" : "không có gì để xóa"), "cuu");
    veHuy();
    return true;
  }

  /** Bản OBS đi theo cửa sổ chính: cửa sổ chính không còn chạy gì thì tắt; hiệu ứng tương tác (voHan) thì tắt
   *  ngay khi cửa sổ chính đã chuyển sang cái khác (streamer làm xong bên đó, bản OBS không nghe được phím). */
  function dongBo(dangChayChinh) {
    var h = lanChinh && lanChinh.hienTai;
    if (!h || cheDoCam) return;
    if (!dangChayChinh || (dinhNghia[h.id] && dinhNghia[h.id].voHan && dangChayChinh !== h.id)) lanChinh.dungHienTai();
  }

  /** Bộ nghe phím/chuột (tools/nghe-phim → desktop.js → window.PhaLiveInput) gọi vào đây: loai = "key" | "click" | "mouse". */
  function input(loai, a, b) {
    var h = lanChinh && lanChinh.hienTai;
    if (!h || !h.nghe[loai]) return;
    h.nghe[loai].forEach(function (fn) { try { fn(a, b); } catch (e) { console.error(e); } });
  }

  function trangThai() {
    var d = lanChinh && lanChinh.lich.dangChay();
    return { dangChay: d ? d.id : null, hangCho: lanChinh ? lanChinh.lich.hangCho().length : 0, khienConLai: lanChinh ? lanChinh.lich.khienConLai(nowMs()) : 0 };
  }

  /** TikTool (core/vung-click.js) hỏi đều: các vùng bấm được của hiệu ứng đang chạy, toạ độ CSS px trong cửa sổ. */
  global.PhaLiveVungClick = function () {
    var h = lanChinh && lanChinh.hienTai;
    if (!h || cheDoCam) return [];
    return h.vung.filter(function (el) { return el.isConnected; }).map(function (el) {
      var r = el.getBoundingClientRect();
      return { x: r.left, y: r.top, w: r.width, h: r.height };
    }).filter(function (r) { return r.w > 0 && r.h > 0; });
  };

  global.PhaLive = {
    register: register, khoiDong: khoiDong, play: play, khien: khien, xoa: xoa, dongBo: dongBo, input: input, trangThai: trangThai,
    onDoi: function (fn) { nghe.push(fn); },
    danhSach: function () { return Object.keys(dinhNghia).map(function (k) { return dinhNghia[k]; }); }
  };
}(window));
