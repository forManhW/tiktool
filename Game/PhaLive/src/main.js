/*
 * Nối Phá Live với TikTool.
 * - Cửa sổ chính (phủ lên màn hình streamer): có tiếng, nhận lệnh thật từ TikTool, vẽ làn chính.
 * - Browser Source OBS (?overlay=1): im lặng, đi theo cửa sổ chính.
 */
(function () {
  "use strict";
  var laOBS = new URLSearchParams(location.search).get("overlay") === "1";
  PhaLive.khoiDong({ tatTieng: laOBS });

  // params.count = số lần TikTool đếm được (vd. tặng 5 bông hồng); hiệu ứng phá xếp hàng đúng ngần ấy lượt.
  function lam(action, params, nguoi) {
    params = params || {};
    if (action === "khien") return PhaLive.khien(params.seconds, nguoi);
    if (action === "xoa_hieu_ung") return PhaLive.xoa(params.amount, nguoi);
    return PhaLive.play(action, nguoi, params.count, params);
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
    onState: function (state) { PhaLive.dongBo(state && state.dangChay); }
  });
  // Hiệu ứng bắt đầu/kết thúc thì báo ngay, để bản OBS theo kịp.
  PhaLive.onDoi(function () { live.emit(); });
  // TikTool (desktop.js) gọi vào đây khi streamer nhấn phím / click / di chuột: loai = key | click | mouse.
  window.PhaLiveInput = function (loai, a, b) { PhaLive.input(loai, a, b); };
  // Báo trạng thái đều đặn để bản OBS tắt đúng lúc cửa sổ chính tắt.
  setInterval(function () { live.emit(); }, 1000);
}());
