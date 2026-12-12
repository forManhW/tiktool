"use strict";
/**
 * Cửa sổ phủ (Phá Live) bình thường để chuột bấm xuyên xuống game. Khi hiệu ứng có ô bấm được thật
 * (vd. khảo sát), trang khai báo vùng qua window.PhaLiveVungClick(); ở đây đọc vùng đều đặn và chỉ khi
 * con trỏ thật nằm trong vùng mới cho cửa sổ nhận chuột. Cửa sổ không lấy focus nên game vẫn là cửa sổ chính.
 */

/** rects: [{x, y, w, h}] theo toạ độ trong cửa sổ; (x, y) = con trỏ trong cửa sổ. */
function trongVung(rects, x, y) {
  return Array.isArray(rects) && rects.some((r) => r && x >= r.x && x <= r.x + r.w && y >= r.y && y <= r.y + r.h);
}

/** Bật theo dõi cho một BrowserWindow. Trả hàm tắt. */
function batVungClick(win, screen, { docMs = 150, chuotMs = 40 } = {}) {
  let rects = [], nhanChuot = false;
  const doc = setInterval(() => {
    if (win.isDestroyed()) return;
    win.webContents.executeJavaScript("window.PhaLiveVungClick ? window.PhaLiveVungClick() : []")
      .then((r) => { rects = Array.isArray(r) ? r : []; })
      .catch(() => { rects = []; });
  }, docMs);
  const chuot = setInterval(() => {
    if (win.isDestroyed()) return;
    const p = screen.getCursorScreenPoint(), b = win.getBounds();
    const vao = rects.length > 0 && trongVung(rects, p.x - b.x, p.y - b.y);
    if (vao !== nhanChuot) { nhanChuot = vao; win.setIgnoreMouseEvents(!vao); }
  }, chuotMs);
  return () => { clearInterval(doc); clearInterval(chuot); };
}

module.exports = { trongVung, batVungClick };
