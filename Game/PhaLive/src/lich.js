/*
 * Lịch hiệu ứng Phá Live: không đụng DOM, test được bằng node.
 *
 * Luật (chốt 2026-12-12):
 * - Mọi hiệu ứng phá xếp MỘT hàng, chạy lần lượt từng cái, cùng loại hay khác loại cũng vậy. Không combo, không cộng dồn.
 * - Thời lượng do từng hiệu ứng tự quy định (nhỏ 1-2s, vừa ~5s, AFK 15s).
 *   Hiệu ứng tương tác không giới hạn thời gian (thoiGianCua trả Infinity): chạy tới khi streamer làm đủ
 *   (hiệu ứng tự gọi xoa(1)) hoặc phe cứu xóa.
 * - Giữa hai hiệu ứng nghỉ NGHI_MS cho khỏi dính nhau.
 * - Phe cứu streamer:
 *     khien(giay): trong số giây đó mọi hiệu ứng phá (đang chạy, đang chờ, mới tới) đều bị xóa.
 *     xoa(n): xóa n hiệu ứng phá: cái đang chạy trước, rồi tới đầu hàng chờ.
 */
(function (root) {
  "use strict";

  var NGHI_MS = 300;

  function taoLich(thoiGianCua) {
    var dang = null;     // { id, nguoi, thamSo, batDau, ketThuc }
    var hangCho = [];    // { id, nguoi, thamSo }
    var khienDen = -Infinity;
    var ranhTu = -Infinity; // không bắt đầu cái mới trước lúc này

    function giay(id) { var g = Number(thoiGianCua(id)); return g === Infinity ? Infinity : Math.max(0.5, g || 2); }
    function coKhien(now) { return now < khienDen; }

    /** Thêm 1 lần phá. Trả { batDau: muc|null, biChan: muc|null, viTri: số thứ tự trong hàng chờ (0 = chạy ngay) }. */
    function them(id, nguoi, now, thamSo) {
      var muc = { id: id, nguoi: nguoi || "", thamSo: thamSo || {} };
      if (coKhien(now)) return { batDau: null, biChan: muc, viTri: 0 };
      hangCho.push(muc);
      var kq = nhip(now);
      return { batDau: kq.batDau, biChan: null, viTri: kq.batDau === muc ? 0 : hangCho.length };
    }

    /** Gọi đều đặn (vd. 4 lần/giây). Trả { ketThuc: muc|null, batDau: muc|null, biChan: [] }. */
    function nhip(now) {
      var kq = { ketThuc: null, batDau: null, biChan: [] };
      if (dang && now >= dang.ketThuc) { kq.ketThuc = dang; dang = null; ranhTu = now + NGHI_MS; }
      if (coKhien(now) && hangCho.length) { kq.biChan = hangCho; hangCho = []; }
      if (!dang && hangCho.length && now >= ranhTu) {
        var muc = hangCho.shift();
        dang = { id: muc.id, nguoi: muc.nguoi, thamSo: muc.thamSo, batDau: now, ketThuc: now + giay(muc.id) * 1000 };
        kq.batDau = dang;
      }
      return kq;
    }

    /** Bật khiên trong `s` giây (khiên mới nối tiếp khiên cũ). Trả danh sách bị xóa ngay. */
    function khien(s, now) {
      khienDen = Math.max(khienDen, now) + Math.max(0, Number(s) || 0) * 1000;
      return xoa(Infinity, now);
    }

    /** Xóa n hiệu ứng phá (đang chạy trước, rồi đầu hàng chờ). Trả danh sách bị xóa. */
    function xoa(n, now) {
      n = Math.max(0, Math.floor(Number(n) || 0));
      var bo = [];
      if (n > 0 && dang) { bo.push(dang); dang = null; ranhTu = now + NGHI_MS; n--; }
      while (n > 0 && hangCho.length) { bo.push(hangCho.shift()); n--; }
      return bo;
    }

    return {
      them: them, nhip: nhip, khien: khien, xoa: xoa,
      dangChay: function () { return dang; },
      hangCho: function () { return hangCho.slice(); },
      khienConLai: function (now) { return Math.max(0, khienDen - now); }
    };
  }

  var api = { taoLich: taoLich, NGHI_MS: NGHI_MS };
  if (typeof module !== "undefined" && module.exports) module.exports = api;
  else root.PhaLiveLich = api;
}(typeof window !== "undefined" ? window : this));
