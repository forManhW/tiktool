// Chạy bộ nghe phím/chuột (vendor/nghe-phim/nghe-phim.exe, nguồn ở tools/nghe-phim) cho game phủ màn hình.
// Chỉ nghe, không chặn phím. Chương trình con tự thoát khi stdin đóng.
const { spawn } = require("child_process");

/** Một dòng của nghe-phim.exe → { loai, a, b } hoặc null. */
function docDong(dong) {
  const p = String(dong).trim().split(/\s+/);
  if (p[0] === "k" && p[1]) return { loai: "key", a: p[1] };
  if (p[0] === "c") return { loai: "click" };
  if (p[0] === "m" && p.length === 3) {
    const dx = Number(p[1]), dy = Number(p[2]);
    if (Number.isFinite(dx) && Number.isFinite(dy)) return { loai: "mouse", a: dx, b: dy };
  }
  return null;
}

/** Bật nghe. onSuKien({loai, a, b}). Trả hàm tắt. */
function batNghe(exe, onSuKien, log = console) {
  let child;
  try { child = spawn(exe, [], { stdio: ["pipe", "pipe", "ignore"], windowsHide: true }); }
  catch (e) { log.error("Không chạy được bộ nghe phím:", e); return () => {}; }
  let du = "";
  child.stdout.setEncoding("utf8");
  child.stdout.on("data", (chunk) => {
    du += chunk;
    const dong = du.split(/\r?\n/);
    du = dong.pop();
    for (const d of dong) {
      if (d.startsWith("loi")) log.error("Bộ nghe phím:", d);
      const sk = docDong(d);
      if (sk) onSuKien(sk);
    }
  });
  child.on("error", (e) => log.error("Bộ nghe phím lỗi:", e));
  return () => { try { child.stdin.end(); } catch {} setTimeout(() => { try { if (child.exitCode === null) child.kill(); } catch {} }, 1500); };
}

module.exports = { docDong, batNghe };
