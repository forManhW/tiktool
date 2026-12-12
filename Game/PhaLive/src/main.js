/*
 * Nối Phá Live với TikTool.
 * - Cửa sổ chính (phủ lên màn hình streamer): có tiếng, nhận lệnh thật từ TikTool, vẽ làn chính.
 * - Browser Source OBS (?overlay=1): im lặng, đi theo cửa sổ chính.
 * - Browser Source webcam (?overlay=1&cam=1): chỉ vẽ hiệu ứng webcam (mặt nạ, mặt sưng), kéo trùng khung webcam trong OBS.
 *   Chỉnh chỗ mặt: &matX=0.5&matY=0.42&matCo=0.45 (tỉ lệ theo khung; matCo = chiều cao mặt / chiều cao khung).
 */
(function () {
  "use strict";
  var q = new URLSearchParams(location.search);
  var laOBS = q.get("overlay") === "1", laCam = q.get("cam") === "1";
  function so(ten) { var v = parseFloat(q.get(ten)); return Number.isFinite(v) ? v : undefined; }
  PhaLive.khoiDong({ tatTieng: laOBS, cam: laCam, mat: { x: so("matX"), y: so("matY"), co: so("matCo") } });

  // params.count = số lần TikTool đếm được (vd. tặng 5 bông hồng); hiệu ứng phá xếp hàng đúng ngần ấy lượt.
  function lam(action, params, nguoi) {
    params = params || {};
    if (action === "khien") return PhaLive.khien(params.seconds, nguoi);
    if (action === "xoa_hieu_ung") return PhaLive.xoa(params.amount, nguoi);
    return PhaLive.play(action, nguoi, params.count, params);
  }

  // Trang webcam: khi cửa sổ chính bắt đầu chạy "đá bay" thì mặt streamer sưng lên đúng lúc bàn chân trúng.
  var truocDo = null;
  function theoDoi(state) {
    var dang = state && state.dangChay;
    if (laCam && dang === "da_bay" && truocDo !== "da_bay") setTimeout(function () { PhaLive.play("mat_sung"); }, 1400);
    truocDo = dang;
  }

  var live = TikTool.connect({
    gameId: "pha-live",
    getState: function () { return PhaLive.trangThai(); },
    onAction: function (action, params, source) {
      var ok = lam(action, params, source && source.user && source.user.nickname);
      live.emit();
      return ok;
    },
    onEffect: function (action, params) { lam(action, params); },
    onState: function (state) { PhaLive.dongBo(state && state.dangChay); theoDoi(state); }
  });
  // Hiệu ứng bắt đầu/kết thúc thì báo ngay, để bản OBS và trang webcam theo kịp.
  PhaLive.onDoi(function () { live.emit(); });
  // TikTool (desktop.js) gọi vào đây khi streamer nhấn phím / click / di chuột: loai = key | click | mouse.
  window.PhaLiveInput = function (loai, a, b) { PhaLive.input(loai, a, b); };
  // Báo trạng thái đều đặn để bản OBS tắt đúng lúc cửa sổ chính tắt.
  setInterval(function () { live.emit(); }, 1000);
}());
