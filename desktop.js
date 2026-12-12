const { app, BrowserWindow, ipcMain, dialog, screen, shell } = require("electron");
const fs = require("fs");
const path = require("path");
const { spawn } = require("child_process");
const { resolveNativeLaunch } = require("./core/native-launch");
const { batNghe } = require("./core/nghe-phim");
const { batVungClick } = require("./core/vung-click");

const HUB = `http://127.0.0.1:${Number(process.env.PORT || 3090)}`;
const windows = new Map();
let mainWindow, hub;

// Bản cài đặt: thư mục cài (Program Files, app.asar) chỉ đọc, nên dữ liệu (mapping, session, DB, ảnh) nằm ở %APPDATA%/TikTool.
// Chạy dev (`npm run desktop`) giữ ./data như cũ.
const DATA_DIR = app.isPackaged ? app.getPath("userData") : path.join(__dirname, "data");
// Bộ nghe phím/chuột cho game phủ màn hình (tools/nghe-phim, build: scripts/build-nghe-phim.ps1).
const NGHE_PHIM = app.isPackaged ? path.join(process.resourcesPath, "nghe-phim", "nghe-phim.exe") : path.join(__dirname, "vendor", "nghe-phim", "nghe-phim.exe");
const ADAPTER = app.isPackaged ? path.join(process.resourcesPath, "tiktok-adapter", "tiktok-adapter.exe") : path.join(__dirname, "vendor", "tiktok-adapter", "tiktok-adapter.exe");
process.env.TIKTOOL_DATA_DIR = DATA_DIR;
if (fs.existsSync(ADAPTER)) process.env.TIKTOOL_ADAPTER = ADAPTER;
// Dữ liệu khởi đầu (danh sách quà + ảnh quà, mapping, ảnh hiệu ứng) chỉ dùng cho bản cài; dev đã có ./data.
if (app.isPackaged) process.env.TIKTOOL_SEED_DIR = path.join(process.resourcesPath, "seed");
// Giọng đọc AI (Piper + model giọng), nằm ngoài asar vì piper.exe phải chạy như file thật.
process.env.TIKTOOL_TTS_DIR = app.isPackaged ? path.join(process.resourcesPath, "tts") : path.join(__dirname, "vendor", "tts");

// Ghi log ra file để người dùng gửi khi cần hỗ trợ: %APPDATA%/TikTool/logs/main.log
const LOG_FILE = path.join(DATA_DIR, "logs", "main.log");
fs.mkdirSync(path.dirname(LOG_FILE), { recursive: true });
try { if (fs.statSync(LOG_FILE).size > 5 * 1024 * 1024) fs.renameSync(LOG_FILE, `${LOG_FILE}.old`); } catch {}
const writeLog = (level, args) => { try { fs.appendFileSync(LOG_FILE, `${new Date().toISOString()} [${level}] ${args.map((a) => (a instanceof Error ? a.stack : typeof a === "string" ? a : JSON.stringify(a))).join(" ")}\n`); } catch {} };
for (const level of ["log", "info", "warn", "error"]) { const original = console[level].bind(console); console[level] = (...args) => { writeLog(level, args); original(...args); }; }
process.on("uncaughtException", (e) => {
  writeLog("fatal", [e]);
  if (e?.code === "EADDRINUSE") { dialog.showErrorBox("TikTool", `Cổng ${e.port || "3090/8765"} đang bị chương trình khác dùng.\nHãy tắt chương trình đó (hoặc TikTool đang mở) rồi mở lại.`); app.exit(1); }
});

if (!app.requestSingleInstanceLock()) app.quit();
app.on("second-instance", () => { if (mainWindow) { if (mainWindow.isMinimized()) mainWindow.restore(); mainWindow.focus(); } });

// Chỉ cho các cửa sổ ở lại trong hub local; link ngoài mở bằng trình duyệt mặc định.
function lockNavigation(win) {
  win.webContents.setWindowOpenHandler(({ url }) => { if (/^https?:\/\//.test(url) && !url.startsWith(HUB)) shell.openExternal(url); return { action: "deny" }; });
  win.webContents.on("will-navigate", (event, url) => { if (!url.startsWith(HUB)) { event.preventDefault(); if (/^https?:\/\//.test(url)) shell.openExternal(url); } });
}

function createMainWindow() {
  mainWindow = new BrowserWindow({ width: 1320, height: 860, minWidth: 1040, minHeight: 680, title: "TikTool", backgroundColor: "#f7f5ef", autoHideMenuBar: true, webPreferences: { contextIsolation: true, nodeIntegration: false, sandbox: true, preload: path.join(__dirname, "preload.js") } });
  lockNavigation(mainWindow);
  mainWindow.on("closed", () => { mainWindow = null; });
  mainWindow.loadURL(HUB);
}
const hubUp = () => fetch(`${HUB}/api/status`).then((r) => r.ok, () => false);
async function waitForHub(tries = 0) { if (await hubUp() || tries >= 40) return createMainWindow(); await new Promise((r) => setTimeout(r, 250)); return waitForHub(tries + 1); }

app.whenReady().then(async () => {
  writeLog("info", [`TikTool ${app.getVersion()} start, data=${DATA_DIR}, adapter=${process.env.TIKTOOL_ADAPTER || "python"}`]);
  // Hub đã chạy sẵn (vd. `npm start` khi dev) thì dùng luôn; không thì chạy hub ngay trong main process.
  if (!(await hubUp())) hub = require("./server.js");
  waitForHub();
});
app.on("window-all-closed", () => { if (process.platform !== "darwin") app.quit(); });
app.on("before-quit", () => { try { hub?.shutdown(); } catch {} });

// manifest.window = { width, height }: kích thước thiết kế của game (vd. dọc 1080x1920). Thu nhỏ giữ tỉ lệ cho vừa màn hình.
function gameWindowSize(size) {
  const w = Number(size?.width), h = Number(size?.height);
  if (!(w > 0 && h > 0)) return { width: 1280, height: 800, minWidth: 900, minHeight: 600 };
  const area = screen.getPrimaryDisplay().workAreaSize, scale = Math.min(1, (area.width * 0.95) / w, (area.height * 0.95) / h);
  return { width: Math.round(w * scale), height: Math.round(h * scale), minWidth: Math.min(360, Math.round(w * scale)), minHeight: Math.min(360, Math.round(h * scale)), useContentSize: true };
}
// Game dạng .exe (manifest.launch.type = "native", vd. game Unity): chạy file exe với --session/--token/--ws.
// Bản cài: Game/**/Build/** nằm ngoài asar (asarUnpack) vì Windows không chạy được exe trong app.asar.
const GAME_ROOT = path.join(__dirname, "Game").replace(`app.asar${path.sep}`, `app.asar.unpacked${path.sep}`);
const nativeGames = new Map();
async function launchNative(gameId, url) {
  const games = await fetch(`${HUB}/api/games`).then((r) => r.json());
  const game = (Array.isArray(games) ? games : games.games || []).find((g) => g.id === gameId);
  const plan = game && resolveNativeLaunch({ gameRoot: GAME_ROOT, folder: game.folder, launch: game.launch, url, gamePort: Number(process.env.GAME_PORT || 8765) });
  if (!plan) return false;
  if (!fs.existsSync(plan.exe)) throw new Error(`Chưa có bản build của game: ${plan.exe}`);
  const old = nativeGames.get(gameId);
  if (old && old.exitCode === null) old.kill(); /* Start Game lại: tắt bản cũ, mở bản mới với session mới */
  const child = spawn(plan.exe, plan.args, { cwd: plan.cwd, stdio: "ignore", windowsHide: false });
  child.on("error", (e) => console.error(`Không chạy được game ${gameId}:`, e));
  child.on("exit", () => { if (nativeGames.get(gameId) === child) nativeGames.delete(gameId); });
  nativeGames.set(gameId, child);
  return true;
}
app.on("will-quit", () => { for (const child of nativeGames.values()) try { child.kill(); } catch {} });

ipcMain.handle("launch-game", async (_, { gameId, url, window: size }) => {
  if (!String(url).startsWith(HUB)) throw new Error("Game URL phải nằm trên hub local");
  if (await launchNative(gameId, url)) return;
  if (windows.has(gameId)) { const open = windows.get(gameId); open.loadURL(url); if (!size?.overlay) open.focus(); return; } /* Start Game lại: nạp session mới + code game mới */
  if (size?.overlay) return openOverlay(gameId, url, size);
  const game = new BrowserWindow({ ...gameWindowSize(size), title: "TikTool Game", autoHideMenuBar: true, webPreferences: { contextIsolation: true, nodeIntegration: false, sandbox: true } });
  lockNavigation(game);
  windows.set(gameId, game); game.on("closed", () => windows.delete(gameId)); game.loadURL(url);
});
// Game dạng phủ màn hình (manifest.window.overlay, vd. Phá Live): cửa sổ trong suốt, luôn nằm trên cùng, chuột bấm xuyên qua,
// phủ màn hình chính để vẽ đè lên game khác. Game phía dưới phải để chế độ Borderless/Windowed fullscreen.
function openOverlay(gameId, url, size) {
  const { bounds } = screen.getPrimaryDisplay();
  const win = new BrowserWindow({ ...bounds, show: false, transparent: true, frame: false, resizable: false, movable: false, focusable: false, skipTaskbar: true, hasShadow: false, alwaysOnTop: true, backgroundColor: "#00000000", title: "TikTool Overlay", webPreferences: { contextIsolation: true, nodeIntegration: false, sandbox: true, autoplayPolicy: "no-user-gesture-required", backgroundThrottling: false } });
  win.setAlwaysOnTop(true, "screen-saver");
  win.setIgnoreMouseEvents(true);
  win.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: true });
  lockNavigation(win);
  // Game toàn màn hình có thể đẩy cửa sổ xuống dưới; đều đặn kéo lại lên trên (không lấy focus).
  const giuTren = setInterval(() => { if (!win.isDestroyed()) win.moveTop(); }, 3000);
  windows.set(gameId, win);
  // manifest.window.ngheBanPhim: chuyển phím/click/độ di chuột của streamer vào trang (chỉ nghe, game vẫn nhận phím).
  let tatNghe = () => {};
  if (size?.ngheBanPhim) {
    if (fs.existsSync(NGHE_PHIM)) tatNghe = batNghe(NGHE_PHIM, ({ loai, a, b }) => {
      if (!win.isDestroyed()) win.webContents.executeJavaScript(`window.PhaLiveInput && window.PhaLiveInput(${JSON.stringify(loai)}, ${JSON.stringify(a ?? null)}, ${JSON.stringify(b ?? null)})`).catch(() => {});
    });
    else console.warn(`Chưa có bộ nghe phím: ${NGHE_PHIM} (chạy scripts/build-nghe-phim.ps1)`);
  }
  // Ô bấm được thật (vd. khảo sát): chỉ nhận chuột khi con trỏ nằm trên ô đó.
  const tatVung = batVungClick(win, screen);
  win.on("closed", () => { clearInterval(giuTren); tatNghe(); tatVung(); windows.delete(gameId); });
  win.loadURL(url);
  win.showInactive();
  if (process.env.TIKTOOL_DEVTOOLS) win.webContents.openDevTools({ mode: "detach" }); /* thử hiệu ứng: cửa sổ phủ không nhận phím nên mở DevTools bằng biến môi trường */
}
ipcMain.handle("pick-image", async () => { const result = await dialog.showOpenDialog({ title: "Chọn ảnh", properties: ["openFile"], filters: [{ name: "Images", extensions: ["png", "jpg", "jpeg", "webp"] }] }); if (result.canceled) return null; const source = result.filePaths[0], ext = path.extname(source).toLowerCase(), name = `${Date.now()}-${Math.random().toString(16).slice(2)}${ext}`, target = path.join(DATA_DIR, "assets", name); fs.mkdirSync(path.dirname(target), { recursive: true }); fs.copyFileSync(source, target); return { url: `/assets/${name}`, name: path.basename(source) }; });
