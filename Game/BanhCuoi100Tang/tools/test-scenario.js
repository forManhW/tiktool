// Kịch bản test tự động + showcase Phase 5 cho Bánh Cưới 100 Tầng (wedding-cake-100):
// Manifest tinh gọn 10 hàm (giup_cong_tang, pha_tru_tang, pha_quat_tran + 7 hàm quản trị) & tầng bánh 3D thật.
// Chạy (từ thư mục gốc repo, sau khi build .exe):
//   node Game/BanhCuoi100Tang/tools/test-scenario.js . test-out-banhcuoi
// Nếu TikTool Desktop đang chạy ở 3090/8765, đặt biến môi trường PORT và GAME_PORT (vd. PORT=3190 GAME_PORT=8865).

const { spawn } = require("child_process");
const fs = require("fs");
const path = require("path");

const repo = path.resolve(process.argv[2] || ".");
const out = path.resolve(process.argv[3] || "test-out-banhcuoi");
const PORT = Number(process.env.PORT || 3090);
const GAME_PORT = Number(process.env.GAME_PORT || 8765);
const BASE = `http://127.0.0.1:${PORT}`;
const WS = `ws://127.0.0.1:${GAME_PORT}`;
const GAME_ID = "wedding-cake-100";
const PLAYER_LOG = path.join(
  process.env.USERPROFILE || process.env.HOME || "",
  "AppData",
  "LocalLow",
  "TikTool",
  "BanhCuoi100Tang",
  "Player.log"
);

const EXPECTED_ACTIONS = [
  "giup_cong_tang",
  "pha_tru_tang",
  "pha_quat_tran",
  "admin_add_win",
  "admin_sub_win",
  "admin_reset_round",
  "admin_reset_wins",
  "admin_pause",
  "admin_clear_queue",
  "admin_reset_board",
];

const { WebSocket } = require(path.join(repo, "node_modules", "ws"));

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const log = (...a) => console.log(`[${new Date().toISOString().slice(11, 19)}]`, ...a);

fs.rmSync(out, { recursive: true, force: true });
fs.mkdirSync(path.join(out, "data"), { recursive: true });

async function api(p, body) {
  const res = await fetch(
    BASE + p,
    body === undefined
      ? {}
      : {
          method: "POST",
          headers: { "content-type": "application/json; charset=utf-8" },
          body: JSON.stringify(body),
        }
  );
  const text = await res.text();
  let data;
  try {
    data = JSON.parse(text);
  } catch {
    data = text;
  }
  return { status: res.status, ok: res.ok, data };
}

const playerLog = () => (fs.existsSync(PLAYER_LOG) ? fs.readFileSync(PLAYER_LOG, "utf8") : "");

async function waitLog(pattern, ms, from = 0) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    const m = playerLog().slice(from).match(pattern);
    if (m) return m[0];
    await sleep(250);
  }
  return null;
}

(async () => {
  const hub = spawn(process.execPath, ["server.js"], {
    cwd: repo,
    env: {
      ...process.env,
      PORT: String(PORT),
      GAME_PORT: String(GAME_PORT),
      TIKTOOL_DATA_DIR: path.join(out, "data"),
    },
    stdio: "ignore",
  });

  let game = null;
  let overlayWs = null;
  let latestState = null;
  const stateWaiters = [];
  const shots = [];
  const assertions = [];

  function recordPass(name, detail = "") {
    assertions.push({ ok: true, name, detail });
    log(`PASS: ${name}${detail ? " — " + detail : ""}`);
  }

  function assertCond(cond, name, detail = "") {
    if (!cond) {
      assertions.push({ ok: false, name, detail });
      throw new Error(`FAIL [${name}]: ${detail || "assertion failed"}`);
    }
    recordPass(name, detail);
  }

  function notifyWaiters() {
    for (let i = stateWaiters.length - 1; i >= 0; i--) {
      const w = stateWaiters[i];
      if (latestState && w.pred(latestState)) {
        stateWaiters.splice(i, 1);
        clearTimeout(w.timer);
        w.resolve(latestState);
      }
    }
  }

  function waitState(desc, pred, timeoutMs = 15000) {
    if (latestState && pred(latestState)) return Promise.resolve(latestState);
    return new Promise((resolve, reject) => {
      const w = {
        pred,
        resolve,
        timer: setTimeout(() => {
          const idx = stateWaiters.indexOf(w);
          if (idx >= 0) stateWaiters.splice(idx, 1);
          reject(
            new Error(
              `Timeout (${timeoutMs}ms) cho state [${desc}]. State gan nhat: ${JSON.stringify(latestState)}`
            )
          );
        }, timeoutMs),
      };
      stateWaiters.push(w);
    });
  }

  try {
    // 0. Doi TikTool hub san sang
    let hubReady = false;
    for (let i = 0; i < 40; i++) {
      try {
        const r = await fetch(BASE + "/api/status");
        if (r.ok) {
          hubReady = true;
          break;
        }
      } catch {}
      await sleep(250);
    }
    assertCond(hubReady, "TikTool hub khoi dong", BASE);

    // 1. Kiem tra manifest wedding-cake-100 co dung 10 ham (3 hieu ung + 7 quan tri)
    const gamesRes = await api("/api/games");
    assertCond(gamesRes.ok && Array.isArray(gamesRes.data), "GET /api/games", `count=${gamesRes.data?.length}`);
    const gameManifest = gamesRes.data.find((g) => g.id === GAME_ID);
    assertCond(Boolean(gameManifest), "Manifest wedding-cake-100 ton tai", gameManifest?.name || "missing");
    assertCond(
      gameManifest.launch?.type === "native" && gameManifest.launch?.exe === "Build/BanhCuoi100Tang.exe",
      "Manifest launch native dung exe",
      JSON.stringify(gameManifest.launch)
    );
    assertCond(
      Array.isArray(gameManifest.defaultMappings) && gameManifest.defaultMappings.length === 0,
      "defaultMappings rong theo KE_HOACH",
      `len=${gameManifest.defaultMappings?.length}`
    );

    const actionIds = (gameManifest.actions || []).map((a) => a.id);
    const expectedSorted = [...EXPECTED_ACTIONS].sort().join(",");
    const actualSorted = [...actionIds].sort().join(",");
    assertCond(
      actionIds.length === 10 && actualSorted === expectedSorted,
      "Manifest co dung 10 ham tinh gon (3 hieu ung + 7 quan tri)",
      `count=${actionIds.length} [${actionIds.join(", ")}]`
    );

    // Tao session va khoi chay game .exe --test-dir
    const sessRes = await api("/api/sessions", { gameId: GAME_ID, username: "test_banhcuoi" });
    assertCond(sessRes.status === 201 && sessRes.data?.id, "Tao live session", sessRes.data?.id || "");
    const session = sessRes.data;
    const q = new URL(session.gameUrl).searchParams;
    const sid = session.id;
    const token = q.get("token");

    const exe = path.join(repo, "Game", "BanhCuoi100Tang", "Build", "BanhCuoi100Tang.exe");
    assertCond(fs.existsSync(exe), "File BanhCuoi100Tang.exe ton tai", exe);

    const logOffsetStart = playerLog().length;
    game = spawn(
      exe,
      ["--session", q.get("session"), "--token", token, "--ws", WS, "--test-dir", out],
      { cwd: path.dirname(exe), stdio: "ignore" }
    );

    // Doi game ket noi WebSocket
    let online = false;
    for (let i = 0; i < 60 && !online; i++) {
      await sleep(500);
      const list = await api("/api/sessions");
      online = Array.isArray(list.data) && list.data.some((x) => x.id === sid && x.gameOnline);
    }
    assertCond(online, "Game ket noi TikTool WebSocket", `session=${sid}`);

    // Ket noi overlay WS de nhan game_state theo thoi gian thuc
    await new Promise((resolve, reject) => {
      overlayWs = new WebSocket(WS);
      const t = setTimeout(() => reject(new Error("Overlay WS hello timeout")), 8000);
      overlayWs.on("open", () => {
        overlayWs.send(
          JSON.stringify({
            type: "game_hello",
            sessionId: sid,
            token,
            gameId: GAME_ID,
            role: "overlay",
          })
        );
      });
      overlayWs.on("message", (raw) => {
        try {
          const msg = JSON.parse(raw.toString());
          if (msg.type === "game_hello_ack") {
            clearTimeout(t);
            resolve();
          } else if (msg.type === "game_state" && msg.state && Object.keys(msg.state).length > 0) {
            latestState = msg.state;
            notifyWaiters();
          }
        } catch {}
      });
      overlayWs.on("error", (err) => {
        clearTimeout(t);
        reject(err);
      });
    });

    const testCmd = async (action, params = {}) => {
      const r = await api("/api/test", { sessionId: sid, action, params });
      if (!r.ok) throw new Error(`POST /api/test ${action} failed (${r.status}): ${JSON.stringify(r.data)}`);
      return r.data;
    };

    const shot = async (alias) => {
      await testCmd("debug_screenshot");
      const idx = shots.length + 1;
      const rawName = `shot_${String(idx).padStart(2, "0")}.png`;
      shots.push({ rawName, alias });
      log(`Anh #${idx}: ${alias} (${rawName})`);
      await sleep(500);
      const src = path.join(out, rawName);
      if (alias && alias.endsWith(".png")) {
        for (let w = 0; w < 10 && !fs.existsSync(src); w++) await sleep(150);
        if (fs.existsSync(src)) fs.copyFileSync(src, path.join(out, alias));
      }
    };

    // Doi state ban dau & reset ve trang thai sach
    await waitState("initial game_state", (s) => typeof s.phase === "string" && typeof s.goalFloors === "number", 10000);
    await testCmd("admin_clear_queue");
    await testCmd("admin_reset_wins");
    await testCmd("admin_reset_board");
    await testCmd("admin_reset_round");
    const initState = await waitState(
      "clean start (playing, wins=0, floor=0)",
      (s) => s.phase === "playing" && s.wins === 0 && s.floor === 0 && s.baseHp === s.baseMaxHp,
      8000
    );
    recordPass(
      "Trang thai khoi dau sach",
      `phase=${initState.phase} wins=${initState.wins} floor=${initState.floor}/${initState.goalFloors} hp=${initState.baseHp}/${initState.baseMaxHp} lives=${initState.lives}`
    );

    // 2. Test debug_drop x3 (tang 3 -> Banh 3D that thap) + debug_state
    const logBeforeDrop = playerLog().length;
    await testCmd("debug_drop");
    await sleep(450);
    await testCmd("debug_drop");
    await sleep(450);
    await testCmd("debug_drop");
    const afterDrop = await waitState("floor >= 3 after debug_drop", (s) => s.floor >= 3, 6000);
    await testCmd("debug_state");
    const stateLogLine = await waitLog(/\[Test\].*floor=/i, 4000, logBeforeDrop);
    assertCond(afterDrop.floor >= 3, "debug_drop xep tang thanh cong (X-axis)", `floor=${afterDrop.floor}`);
    assertCond(Boolean(stateLogLine), "debug_state ghi Player.log", stateLogLine || "not found");
    await sleep(400);
    await shot("shot_cakes_low.png");

    // 3. Test giup_cong_tang (+10 -> chup shot_push_up.png luc dang day len, roi +15 -> tang 28 chup shot_cakes_mid.png)
    await sleep(700);
    const floorBeforePush = latestState.floor;
    await testCmd("giup_cong_tang", { amount: 10 });
    await sleep(320);
    await shot("shot_push_up.png");
    const afterPush = await waitState(
      "giup_cong_tang +10",
      (s) => s.floor >= floorBeforePush + 10 && s.queueLength === 0,
      8000
    );
    assertCond(
      afterPush.floor === floorBeforePush + 10,
      "giup_cong_tang +10 tang chinh xac",
      `${floorBeforePush} -> ${afterPush.floor}`
    );

    await testCmd("giup_cong_tang", { amount: 15 });
    const afterMid = await waitState(
      "giup_cong_tang +15 to floor 28",
      (s) => s.floor >= afterPush.floor + 15 && s.queueLength === 0,
      8000
    );
    assertCond(
      afterMid.floor === afterPush.floor + 15,
      "giup_cong_tang +15 tang len giua thap",
      `${afterPush.floor} -> ${afterMid.floor}`
    );
    await sleep(500);
    await shot("shot_cakes_mid.png");

    // 4. Test pha_quat_tran (quat tran so 5 quay + thoi bay tang + rung thap)
    await sleep(700);
    const floorBeforeFan = latestState.floor;
    const logBeforeFan = playerLog().length;
    await testCmd("pha_quat_tran", { amount: 1 });
    await sleep(450);
    await shot("shot_fan.png");
    const afterFan = await waitState(
      "pha_quat_tran blows off layers",
      (s) => s.floor < floorBeforeFan && s.queueLength === 0,
      8000
    );
    const fanPauseLogged = await waitLog(/sabPause=1/i, 2000, logBeforeFan);
    assertCond(
      afterFan.floor < floorBeforeFan,
      "pha_quat_tran thoi roi tang banh",
      `${floorBeforeFan} -> ${afterFan.floor}`
    );
    assertCond(Boolean(fanPauseLogged), "pha_quat_tran tam dung truot (sabPause=1)", fanPauseLogged || "not seen");

    // 5. Test pha_tru_tang (dap vo tang banh -> mieng banh 3D bay ra, sabPause=1, roi tha banh lai sau pause)
    await sleep(1300);
    const floorBeforeSmash = latestState.floor;
    const logBeforeSmash = playerLog().length;
    await testCmd("pha_tru_tang", { amount: 10 });
    await sleep(300);
    await shot("shot_smash_down.png");
    const afterSmash = await waitState(
      "pha_tru_tang -10 floors",
      (s) => s.floor <= floorBeforeSmash - 10 && s.queueLength === 0,
      8000
    );
    const smashPauseLogged = await waitLog(/sabPause=1/i, 2000, logBeforeSmash);
    assertCond(
      afterSmash.floor === Math.max(0, floorBeforeSmash - 10),
      "pha_tru_tang tru dung 10 tang",
      `${floorBeforeSmash} -> ${afterSmash.floor}`
    );
    assertCond(Boolean(smashPauseLogged), "pha_tru_tang tam dung truot (sabPause=1)", smashPauseLogged || "not seen");

    // Doi het sabotage pause (~1.3s) roi kiem tra streamer tha banh lai binh thuong
    await sleep(1400);
    const floorBeforeResume = latestState.floor;
    await testCmd("debug_drop");
    const afterResume = await waitState(
      "debug_drop resumes after sabotage pause",
      (s) => s.floor >= floorBeforeResume + 1,
      6000
    );
    assertCond(
      afterResume.floor === floorBeforeResume + 1,
      "Streamer tha banh lai binh thuong sau sabotage pause",
      `${floorBeforeResume} -> ${afterResume.floor}`
    );

    // 6. Test pha_tru_tang tran qua tang 0 -> dap vo Base HP ve 0 -> wins=-1, waiting_continue, giu hang doi sang van moi
    const overflowKill = Math.min(50, latestState.floor + Math.ceil(latestState.baseHp / 10) + 2);
    await testCmd("pha_tru_tang", { amount: overflowKill });
    await testCmd("giup_cong_tang", { amount: 3 });
    await testCmd("giup_cong_tang", { amount: 3 });
    await testCmd("giup_cong_tang", { amount: 3 });

    const loseWaiting = await waitState(
      "waiting_continue after overflow base destroy",
      (s) => s.phase === "waiting_continue",
      15000
    );
    assertCond(loseWaiting.wins === -1, "Thua van ghi Win am (wins == -1)", `wins=${loseWaiting.wins}`);
    assertCond(loseWaiting.baseHp <= 0, "Overflow pha_tru_tang dap vo de ve 0 HP", `baseHp=${loseWaiting.baseHp}`);
    assertCond(
      loseWaiting.queueLength >= 3,
      "Hang doi duoc giu nguyen khi thua van",
      `queueLength=${loseWaiting.queueLength}`
    );

    await sleep(3500);
    assertCond(
      latestState.phase === "waiting_continue",
      "Khong tu dong khoi dong lai sau 3.5 giay",
      `phase=${latestState.phase} queueLength=${latestState.queueLength}`
    );
    await shot("shot_lose_end.png");

    // Bam Tiep tuc bang debug_continue -> van moi + 3 lenh trong hang doi tu dong chay tiep
    await testCmd("debug_continue");
    await waitState("phase playing after debug_continue (lose)", (s) => s.phase === "playing", 6000);
    const afterCarryOver = await waitState(
      "carried-over queue executed (+9 floors)",
      (s) => s.phase === "playing" && s.queueLength === 0 && s.floor >= 9,
      10000
    );
    assertCond(
      afterCarryOver.floor >= 9 && afterCarryOver.baseHp === afterCarryOver.baseMaxHp,
      "Hang doi con lai chay tiep sang van moi & de hoi day HP",
      `floor=${afterCarryOver.floor} baseHp=${afterCarryOver.baseHp}/${afterCarryOver.baseMaxHp} wins=${afterCarryOver.wins}`
    );

    // 7. Len 100/100 bang giup_cong_tang -> Thang van (+1 Win: -1 -> 0), waiting_continue, debug_continue
    const winsBeforeWin = latestState.wins; // -1
    let rem = Math.max(1, latestState.goalFloors - latestState.floor);
    while (rem > 0) {
      const chunk = Math.min(50, rem);
      await testCmd("giup_cong_tang", { amount: chunk });
      rem -= chunk;
    }

    const winWaiting = await waitState(
      "waiting_continue after reaching goalFloors",
      (s) => s.phase === "waiting_continue" || s.phase === "session_complete",
      20000
    );
    assertCond(
      winWaiting.wins === winsBeforeWin + 1,
      "Thang van cong +1 Win",
      `wins ${winsBeforeWin} -> ${winWaiting.wins}`
    );
    assertCond(
      winWaiting.floor >= winWaiting.goalFloors,
      "Dat du goalFloors",
      `floor=${winWaiting.floor}/${winWaiting.goalFloors}`
    );

    await sleep(3500);
    assertCond(
      latestState.phase === "waiting_continue" || latestState.phase === "session_complete",
      "Thang van khong tu dong khoi dong lai",
      `phase=${latestState.phase}`
    );
    await shot("shot_win_end.png");

    await testCmd("debug_continue");
    const afterWinContinue = await waitState(
      "playing after debug_continue (win)",
      (s) => s.phase === "playing" && s.floor === 0,
      8000
    );
    assertCond(
      afterWinContinue.floor === 0 && afterWinContinue.baseHp === afterWinContinue.baseMaxHp,
      "debug_continue sau thang reset thap ve 0 & hoi day HP",
      `floor=${afterWinContinue.floor} hp=${afterWinContinue.baseHp}/${afterWinContinue.baseMaxHp}`
    );

    // 8. Test admin_add_win & admin_sub_win
    const winsBeforeAdmin = latestState.wins; // 0
    await testCmd("admin_add_win", { amount: 3 });
    const afterAddWin = await waitState("admin_add_win +3", (s) => s.wins === winsBeforeAdmin + 3, 6000);
    assertCond(afterAddWin.wins === winsBeforeAdmin + 3, "admin_add_win +3", `wins=${afterAddWin.wins}`);

    await testCmd("admin_sub_win", { amount: 5 });
    const afterSubWin = await waitState("admin_sub_win -5", (s) => s.wins === winsBeforeAdmin - 2, 6000);
    assertCond(afterSubWin.wins === winsBeforeAdmin - 2, "admin_sub_win -5 (xuong am)", `wins=${afterSubWin.wins}`);

    // 9. Test 1 mapping qua TikTool (/api/mappings + /api/events) dung giup_cong_tang
    const mapRes = await api("/api/mappings", {
      gameId: GAME_ID,
      eventType: "gift",
      giftId: "9901",
      action: "giup_cong_tang",
      params: { amount: 2 },
    });
    assertCond(mapRes.status === 201, "Tao mapping gift cho wedding-cake-100", mapRes.data?.id || "");
    const evRes = await api("/api/events", {
      sessionId: sid,
      type: "gift",
      giftId: "9901",
      giftName: "BanhCuoi",
      count: 1,
      diamondCount: 5,
      user: { id: "viewer_test_1", nickname: "Nguyễn Thảo Uyên" },
    });
    assertCond(evRes.status === 202, "Gui live event gift qua TikTool", JSON.stringify(evRes.data?.matches || []));
    const afterMappedGift = await waitState("mapped giup_cong_tang executed", (s) => s.floor >= 2, 8000);
    assertCond(afterMappedGift.floor >= 2, "Mapping gift kich hoat hieu ung trong game", `floor=${afterMappedGift.floor}`);

    // Reset wins ve 0 cho sach
    await testCmd("admin_reset_wins");
    await waitState("admin_reset_wins -> 0", (s) => s.wins === 0, 6000);
    await testCmd("debug_state");
    await sleep(400);

    // Kiem tra tat ca 7 file anh showcase Phase 5 da duoc luu
    const requiredShowcase = [
      "shot_cakes_low.png",
      "shot_push_up.png",
      "shot_cakes_mid.png",
      "shot_fan.png",
      "shot_smash_down.png",
      "shot_lose_end.png",
      "shot_win_end.png",
    ];
    const missingShots = requiredShowcase.filter((f) => !fs.existsSync(path.join(out, f)));
    assertCond(
      missingShots.length === 0,
      "Tat ca screenshot showcase Phase 5 da duoc luu",
      missingShots.length === 0 ? `${requiredShowcase.length}/${requiredShowcase.length} showcase files` : `missing: ${missingShots.join(", ")}`
    );

    // Kiem tra Player.log khong co Exception / NullReferenceException
    const logSlice = playerLog().slice(logOffsetStart);
    const badLines = logSlice
      .split(/\r?\n/)
      .filter((l) => /Exception|NullReference|MissingReference|UnassignedReference/i.test(l));
    assertCond(badLines.length === 0, "Khong co Exception trong Player.log", badLines.slice(0, 3).join(" | "));
  } catch (e) {
    log("LOI:", e.message);
    process.exitCode = 1;
  } finally {
    await sleep(400);
    try {
      overlayWs && overlayWs.close();
    } catch {}
    try {
      game && game.kill();
    } catch {}
    try {
      hub.kill();
    } catch {}
  }

  const lines = playerLog()
    .split(/\r?\n/)
    .filter((l) => /\[(Test|Round|Stack|Effect|TikTool|Tts|BanhCuoi)\]|Exception|NullReference|Error/i.test(l));
  fs.writeFileSync(path.join(out, "player-summary.txt"), lines.join("\n"));

  const passed = assertions.filter((a) => a.ok).length;
  const failed = assertions.filter((a) => !a.ok).length;
  console.log(`\n=== KET QUA TEST BANH CUOI 100 TANG: ${passed} PASS, ${failed} FAIL ===`);
  console.log("\n--- Player.log (rut gon, 40 dong cuoi) ---\n" + lines.slice(-40).join("\n"));
  console.log("\n--- Anh chup ---\n" + shots.map((s) => `${s.rawName} -> ${s.alias}`).join("\n"));
})();
