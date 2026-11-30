// Đấu Trường — đảo bay 3D, ai gần thì đấm, đấm thì văng.
// Game chỉ nhận lệnh từ TikTool (onAction). Không có giao diện demo.
import * as THREE from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import * as SkeletonUtils from "three/addons/utils/SkeletonUtils.js";

// ---------------------------------------------------------------- cấu hình
const CFG = {
  maxFighters: 40,
  baseHp: 100,
  speed: 3.2,
  reach: 1.35,
  punchDamage: [7, 12],
  punchKnockback: 3.5,     // lực văng gốc (đã giảm một nửa), máu càng thấp văng càng xa
  critChance: 0.12,
  attackCooldown: [0.55, 0.95],
  edgeMargin: 1.6,         // võ sĩ tự tránh mép đảo trong khoảng này
  durations: { sword: 20, giant: 20, invincible: 10, superhero: 20, robot: 20, spin: 6, fire: 15, freeze: 4 },
};

const BOT_NAMES = ["Tèo", "Tí", "Sửu", "Dần", "Mão", "Bin", "Bon", "Mít", "Xoài", "Ổi", "Chuối", "Bưởi",
  "Cún", "Mèo", "Gấu", "Hổ Báo", "Bé Na", "Tý Quậy", "Đô Vật", "Lực Sĩ", "Võ Sư", "Cao Thủ"];
const SKIN = [0xffd2a8, 0xf1b98a, 0xd99a6c, 0xb57a50, 0xffe0c4];
const SHIRT = [0xff4d5e, 0x3d8bff, 0x36d07a, 0xffc531, 0xa66bff, 0xff8a3d, 0x2ed6d6, 0xff6fb5];
const PANTS = [0x2b2d42, 0x3a4a7a, 0x5a3e2b, 0x22303c, 0x444444];
const RANGER = [0xe8202a, 0x1f5fe0, 0xf5c400, 0x1fa83a, 0xff5fb0, 0x111111];
const HIT_WORDS = ["BỐP!", "BỤP!", "HỰ!", "BỘP!", "CHÁT!", "PHANG!", "BINH!"];

const rand = (a, b) => a + Math.random() * (b - a);
const pick = (arr) => arr[(Math.random() * arr.length) | 0];
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const nowSec = () => performance.now() / 1000;

// ---------------------------------------------------------------- scene
const stage = document.getElementById("stage");
const renderer = new THREE.WebGLRenderer({ antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.outputColorSpace = THREE.SRGBColorSpace;
stage.appendChild(renderer.domElement);

const scene = new THREE.Scene();
scene.background = new THREE.Color(0x8fd3ff);
scene.fog = new THREE.Fog(0x8fd3ff, 60, 120);
const camera = new THREE.PerspectiveCamera(42, 1, 0.1, 300);

scene.add(new THREE.HemisphereLight(0xffffff, 0x7d8fb0, 1.5));
const sun = new THREE.DirectionalLight(0xfff2dd, 2.3);
sun.position.set(10, 24, 10);
sun.castShadow = true;
sun.shadow.mapSize.set(2048, 2048);
Object.assign(sun.shadow.camera, { left: -18, right: 18, top: 18, bottom: -18, near: 1, far: 70 });
sun.shadow.bias = -0.0005;
scene.add(sun);

const matCache = new Map();
function mat(color, opts = {}) {
  const key = color + JSON.stringify(opts);
  if (!matCache.has(key)) matCache.set(key, new THREE.MeshStandardMaterial({ color, flatShading: true, roughness: 0.7, ...opts }));
  return matCache.get(key);
}
function mesh(geo, material, cast = true) {
  const m = new THREE.Mesh(geo, material);
  m.castShadow = cast; m.receiveShadow = true;
  return m;
}

// ---------------------------------------------------------------- tải tài nguyên
const loader = new GLTFLoader();
const ASSETS = { base: [], superhero: [], robot: [], sword: null, island: {} };
const ISLAND_PARTS = ["FloatingIsland_Aronia.glb", "trees_A_large", "trees_A_medium", "trees_B_large",  "tree_single_A", "tree_single_B",
  "rock_single_A", "rock_single_B",  "rock_single_D", "rock_single_E",  
   "flag_red", "flag_blue", "flag_yellow", "flag_green", "barrel", "crate_A_big", "weaponrack", "target",
  "tent", "sack", "building_windmill_red", "building_tower_A_blue", "building_home_A_red", "building_home_B_yellow",
    "fence_wood_straight"];

async function loadModelSet(list, defaults) {
  const out = await Promise.all((list || []).map(async (m) => {
    const def = { ...defaults, ...m, clips: { ...defaults?.clips, ...m.clips } };
    try {
      const gltf = await loader.loadAsync(def.url);
      gltf.scene.updateMatrixWorld(true);
      const box = new THREE.Box3().setFromObject(gltf.scene, true);
      return { def, gltf, scale: (def.height || 2) / ((box.max.y - box.min.y) || 1) };
    } catch (e) { console.warn("Không tải được model", def.url, e); return null; }
  }));
  return out.filter(Boolean);
}

async function loadAssets() {
  let cfg = {};
  try { cfg = await (await fetch("models/fighters.json", { cache: "no-cache" })).json(); } catch { /* dùng người khối */ }
  const { models: _m, ...heroDef } = cfg.transforms?.superhero || {};
  const { models: _r, ...robotDef } = cfg.transforms?.robot || {};
  const jobs = [
    cfg.enabled ? loadModelSet(cfg.models, cfg.defaults).then((x) => { ASSETS.base = x; }) : null,
    loadModelSet(_m, heroDef).then((x) => { ASSETS.superhero = x; }),
    loadModelSet(_r, robotDef).then((x) => { ASSETS.robot = x; }),
    cfg.sword ? loader.loadAsync(cfg.sword.url).then((g) => { ASSETS.sword = g.scene; }).catch(() => {}) : null,
    ...ISLAND_PARTS.map((f) => {
      const n = f.replace(/\.glb$/, ""), url = `models/island/${f.endsWith(".glb") ? f : f + ".gltf"}`;
      return loader.loadAsync(url).then((g) => { ASSETS.island[n] = g.scene; }).catch(() => {});
    }),
  ];
  await Promise.all(jobs);
}

function prop(name, scale = 1) {
  const src = ASSETS.island[name];
  if (!src) return new THREE.Group();
  const o = src.clone(true);
  o.scale.setScalar(scale);
  o.traverse((c) => { if (c.isMesh) { c.castShadow = true; c.receiveShadow = true; } });
  return o;
}

// ---------------------------------------------------------------- đảo bay
// Đảo chính là model "Floating Island" (AroniaStudios). Mặt sàn được đo bằng tia chiếu
// từ trên xuống thành bản đồ độ cao, nên mép rơi khớp đúng hình dáng model.
const GRID = { step: 0.4, min: -1, size: 0, h: null };
let ISLAND_R = 12;
function groundAt(x, z) {
  if (!GRID.h) return Math.hypot(x, z) <= ISLAND_R ? 0 : null;
  const i = Math.floor((x - GRID.min) / GRID.step), j = Math.floor((z - GRID.min) / GRID.step);
  if (i < 0 || j < 0 || i >= GRID.size || j >= GRID.size) return null;
  const v = GRID.h[j * GRID.size + i];
  return Number.isNaN(v) ? null : v;
}
const onIsland = (x, z) => groundAt(x, z) !== null;
// điểm có cách mép ít nhất `margin` hay không (xét theo hướng từ tâm ra)
function safeFromEdge(x, z, margin) {
  const d = Math.hypot(x, z) || 1;
  return onIsland(x + (x / d) * margin, z + (z / d) * margin);
}

function placeOnTop(obj, targetWidth, y = 0) {
  const box = new THREE.Box3().setFromObject(obj);
  const w = Math.max(box.max.x - box.min.x, box.max.z - box.min.z) || 1;
  const k = targetWidth / w;
  obj.scale.multiplyScalar(k);
  obj.updateMatrixWorld(true);
  const b2 = new THREE.Box3().setFromObject(obj);
  obj.position.x -= (b2.max.x + b2.min.x) / 2;
  obj.position.z -= (b2.max.z + b2.min.z) / 2;
  obj.position.y += y - b2.max.y;
  obj.updateMatrixWorld(true);
  return obj;
}

// bắn tia từ trên xuống để lấy mặt sàn đi được (chỉ lấy phần gần đỉnh, bỏ thác nước, sườn đá)
function measureSurface(obj) {
  const box = new THREE.Box3().setFromObject(obj);
  const top = box.max.y;
  const ext = Math.max(Math.abs(box.min.x), box.max.x, Math.abs(box.min.z), box.max.z);
  GRID.min = -ext; GRID.size = Math.ceil((ext * 2) / GRID.step);
  GRID.h = new Float32Array(GRID.size * GRID.size).fill(NaN);
  const ray = new THREE.Raycaster(), down = new THREE.Vector3(0, -1, 0), o = new THREE.Vector3();
  let maxR = 0;
  for (let j = 0; j < GRID.size; j++) for (let i = 0; i < GRID.size; i++) {
    const x = GRID.min + (i + 0.5) * GRID.step, z = GRID.min + (j + 0.5) * GRID.step;
    ray.set(o.set(x, top + 5, z), down);
    const hit = ray.intersectObject(obj, true)[0];
    if (hit && hit.point.y > top - 4 && hit.face && hit.face.normal.clone().transformDirection(hit.object.matrixWorld).y > 0.55) {
      GRID.h[j * GRID.size + i] = hit.point.y - top;
      maxR = Math.max(maxR, Math.hypot(x, z));
    }
  }
  // gọt 1 ô ở mép để chân không lơ lửng ngoài viền cỏ
  const keep = GRID.h.slice();
  for (let j = 1; j < GRID.size - 1; j++) for (let i = 1; i < GRID.size - 1; i++) {
    const k = j * GRID.size + i;
    if (Number.isNaN(keep[k])) continue;
    if (Number.isNaN(keep[k - 1]) || Number.isNaN(keep[k + 1]) || Number.isNaN(keep[k - GRID.size]) || Number.isNaN(keep[k + GRID.size])) GRID.h[k] = NaN;
  }
  ISLAND_R = maxR;
}

function buildWorld() {
  const src = ASSETS.island.FloatingIsland_Aronia;
  if (src) {
    const main = prop("FloatingIsland_Aronia");
    scene.add(main);
    placeOnTop(main, 25, 0);
    measureSurface(main);
  } else {
    const disc = mesh(new THREE.CylinderGeometry(ISLAND_R, ISLAND_R * 0.4, 6, 24), mat(0x7cc86a)); disc.position.y = -3; scene.add(disc);
  }
  // ---- trang trí trên đảo chính. Góc tính theo độ: -90 = phía sau (xa camera), 90 = phía trước.
  // [tên model, góc, lùi vào từ mép, độ phóng, bán kính vật cản (0 = đi xuyên được)]
  const DECO = [
    // làng phía sau
    ["building_windmill_red", -90, 2.0, 3.4, 1.4],
    ["building_tower_A_blue", -58, 1.8, 2.6, 1.1],
    ["building_home_A_red", -122, 1.8, 2.6, 1.2],
    ["building_home_B_yellow", -150, 1.6, 2.4, 1.1],
    ["trees_A_large", -32, 1.3, 1.9, 1.1],
    ["trees_B_large", -105, 0.6, 1.6, 0.9],
    ["tree_single_B", -74, 0.7, 2.0, 0.5],
    ["fence_wood_straight", -138, 0.4, 2.2, 0],
    ["fence_wood_straight", -42, 0.4, 2.2, 0],
    // trại lính bên trái
    ["tent", 178, 1.4, 2.6, 1.1],
    ["weaponrack", 160, 0.7, 2.6, 0.5],
    ["target", -168, 0.8, 3.0, 0.5],
    ["tree_single_A", 145, 0.6, 2.0, 0.5],
    // kho hàng bên phải
    ["crate_A_big", -8, 0.9, 2.6, 0.6],
    ["barrel", 6, 0.7, 3.0, 0.45],
    ["barrel", 14, 1.4, 2.6, 0.4],
    ["sack", 22, 0.7, 2.8, 0.4],
    ["trees_A_medium", -18, 0.8, 1.7, 0.8],
    // phía trước: chỉ để đồ thấp cho khỏi che
    ["rock_single_A", 62, 0.5, 5, 0.4],
    ["rock_single_D", 118, 0.5, 5, 0.4],
    ["rock_single_B", 92, 0.4, 4, 0],
    ["rock_single_E", 38, 0.5, 4, 0],
  ];
  const FLAGS = [["flag_red", 25], ["flag_blue", 50], ["flag_yellow", 75], ["flag_green", 105], ["flag_red", 130], ["flag_blue", 155], ["flag_yellow", -10], ["flag_green", -170]];
  const rimAt = (deg, inset) => {
    const a = (deg * Math.PI) / 180;
    let r = ISLAND_R;
    while (r > 2 && !onIsland(Math.cos(a) * r, Math.sin(a) * r)) r -= 0.15;
    const x = Math.cos(a) * (r - inset), z = Math.sin(a) * (r - inset);
    return { x, z, y: groundAt(x, z) ?? 0, face: Math.atan2(-Math.cos(a), -Math.sin(a)) };
  };
  for (const [name, deg, inset, k, block] of DECO) {
    const p = rimAt(deg, inset);
    const o = prop(name, k);
    o.position.set(p.x, p.y, p.z);
    o.rotation.y = name.startsWith("building") || name === "tent" || name === "weaponrack" || name === "target" ? p.face : rand(0, Math.PI * 2);
    scene.add(o);
    if (block) OBSTACLES.push({ x: p.x, z: p.z, r: block });
  }
  for (const [name, deg] of FLAGS) {
    const p = rimAt(deg, 0.15);
    const f = prop(name, 7); f.position.set(p.x, p.y, p.z); f.rotation.y = p.face;
    scene.add(f);
  }
}

// vật cản (nhà, cây, lều...): đẩy người ra khỏi vòng tròn của vật
const OBSTACLES = [];
function pushOutOfObstacles(pos, radius) {
  for (const o of OBSTACLES) {
    const dx = pos.x - o.x, dz = pos.z - o.z, d = Math.hypot(dx, dz), min = o.r + radius;
    if (d < min) {
      if (d < 0.001) { pos.x += min; continue; }
      pos.x = o.x + (dx / d) * min; pos.z = o.z + (dz / d) * min;
    }
  }
}

// ---------------------------------------------------------------- particles, tia, chữ nổ
const particles = [];
const pGeo = new THREE.BoxGeometry(1, 1, 1);
function burst(pos, color, n = 10, speed = 5, size = 0.18, life = 0.6, up = 2, gravity = 9) {
  for (let i = 0; i < n; i++) {
    const m = new THREE.Mesh(pGeo, new THREE.MeshBasicMaterial({ color, transparent: true }));
    m.position.copy(pos);
    m.scale.setScalar(size * rand(0.6, 1.3));
    const v = new THREE.Vector3(rand(-1, 1), rand(0, 1) * up, rand(-1, 1)).normalize().multiplyScalar(speed * rand(0.4, 1));
    scene.add(m);
    particles.push({ m, v, life, max: life, gravity });
  }
}
function updateParticles(dt) {
  for (let i = particles.length - 1; i >= 0; i--) {
    const p = particles[i];
    p.life -= dt;
    if (p.life <= 0) { scene.remove(p.m); p.m.material.dispose(); particles.splice(i, 1); continue; }
    p.v.y -= p.gravity * dt;
    p.m.position.addScaledVector(p.v, dt);
    p.m.rotation.x += dt * 6; p.m.rotation.y += dt * 4;
    p.m.material.opacity = p.life / p.max;
  }
}

const beams = [];
function beam(from, to, color, width = 0.14, life = 0.28) {
  const len = from.distanceTo(to);
  const m = new THREE.Mesh(new THREE.CylinderGeometry(width, width, len, 8, 1, true),
    new THREE.MeshBasicMaterial({ color, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false }));
  const core = new THREE.Mesh(new THREE.CylinderGeometry(width * 0.4, width * 0.4, len, 6, 1, true), new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true }));
  m.add(core);
  m.position.copy(from).lerp(to, 0.5);
  m.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), to.clone().sub(from).normalize());
  scene.add(m);
  beams.push({ m, life, max: life });
}
function updateBeams(dt) {
  for (let i = beams.length - 1; i >= 0; i--) {
    const b = beams[i];
    b.life -= dt;
    if (b.life <= 0) { scene.remove(b.m); b.m.geometry.dispose(); b.m.material.dispose(); b.m.children[0].geometry.dispose(); beams.splice(i, 1); continue; }
    b.m.material.opacity = b.life / b.max; b.m.children[0].material.opacity = b.life / b.max;
    b.m.scale.x = b.m.scale.z = 0.5 + b.life / b.max;
  }
}

// vòng sóng xung kích trên mặt đất
const rings = [];
function shockRing(pos, color, maxR, life = 0.5) {
  const m = new THREE.Mesh(new THREE.RingGeometry(0.8, 1, 40), new THREE.MeshBasicMaterial({ color, transparent: true, side: THREE.DoubleSide, depthWrite: false }));
  m.rotation.x = -Math.PI / 2; m.position.copy(pos).setY(pos.y + 0.08);
  scene.add(m);
  rings.push({ m, life, max: life, maxR });
}
function updateRings(dt) {
  for (let i = rings.length - 1; i >= 0; i--) {
    const r = rings[i];
    r.life -= dt;
    if (r.life <= 0) { scene.remove(r.m); r.m.geometry.dispose(); r.m.material.dispose(); rings.splice(i, 1); continue; }
    const k = 1 - r.life / r.max;
    r.m.scale.setScalar(0.5 + k * r.maxR);
    r.m.material.opacity = 1 - k;
  }
}

const tagsEl = document.getElementById("tags");
const tmpV = new THREE.Vector3();
function popText(pos, text, cls = "") {
  tmpV.copy(pos).project(camera);
  if (tmpV.z > 1) return;
  const d = document.createElement("div");
  d.className = "pop " + cls; d.textContent = text;
  d.style.left = ((tmpV.x + 1) / 2 * innerWidth).toFixed(0) + "px";
  d.style.top = ((1 - tmpV.y) / 2 * innerHeight).toFixed(0) + "px";
  tagsEl.appendChild(d);
  setTimeout(() => d.remove(), 800);
}

let shake = 0;
const addShake = (v) => { shake = Math.min(1.2, shake + v); };

// ---------------------------------------------------------------- thân nhân vật
function makeHumanoid() {
  const skin = mat(pick(SKIN)), shirt = mat(pick(SHIRT)), pants = mat(pick(PANTS)), glove = mat(0xe0262f);
  const g = new THREE.Group();
  const hips = new THREE.Group(); hips.position.y = 0.85; g.add(hips);
  const legGeo = new THREE.BoxGeometry(0.24, 0.85, 0.26);
  const mkLeg = (x) => { const p = new THREE.Group(); p.position.set(x, 0, 0); const l = mesh(legGeo, pants); l.position.y = -0.42; p.add(l); hips.add(p); return p; };
  const legL = mkLeg(-0.16), legR = mkLeg(0.16);
  const torso = new THREE.Group(); hips.add(torso);
  const chest = mesh(new THREE.BoxGeometry(0.62, 0.72, 0.36), shirt); chest.position.y = 0.38; torso.add(chest);
  const head = mesh(new THREE.BoxGeometry(0.44, 0.44, 0.42), skin); head.position.y = 1.0; torso.add(head);
  const armGeo = new THREE.BoxGeometry(0.2, 0.62, 0.22);
  const mkArm = (x) => { const p = new THREE.Group(); p.position.set(x, 0.66, 0); const a = mesh(armGeo, shirt); a.position.y = -0.3; p.add(a); const hand = mesh(new THREE.BoxGeometry(0.26, 0.26, 0.26), glove); hand.position.y = -0.66; p.add(hand); torso.add(p); return { p, hand }; };
  const L = mkArm(-0.42), R = mkArm(0.42);
  return { group: g, kind: "proc", height: 2.1, parts: { hips, torso, legL, legR, armL: L.p, armR: R.p, handR: R.hand, handL: L.hand } };
}

// Động tác chạy 1 lần. Số > 0: ép chạy trong đúng số giây đó cho khớp nhịp đánh.
const ONE_SHOT = { punch: 0.5, swordAttack: 0.6, hit: 0.45, death: -1, cheer: -1, jump: -1, shoot: 0.6, dance: -1 };
function makeModelBody(entry) {
  const def = entry.def;
  const obj = SkeletonUtils.clone(entry.gltf.scene);
  obj.scale.setScalar(entry.scale);
  const hide = def.hide ? new RegExp(def.hide) : null;
  const ranger = pick(RANGER);
  const san = (n) => n && THREE.PropertyBinding.sanitizeNodeName(n); // GLTFLoader bỏ dấu "." trong tên xương
  const handName = san(def.hand), muzzleName = san(def.muzzle);
  let hand = null, handL = null, muzzle = null;
  obj.traverse((o) => {
    if (o.isMesh) {
      o.castShadow = true; o.receiveShadow = true;
      if (hide && hide.test(o.name)) o.visible = false; // vũ khí, khiên có sẵn: ẩn để đấm tay không
      if (def.tint) {
        o.material = Array.isArray(o.material) ? o.material.map((m) => m.clone()) : o.material.clone();
        for (const m of [].concat(o.material)) {
          const t = def.tint[m.name];
          if (t === "ranger") m.color.setHex(ranger);
          else if (t === "rangerDark") m.color.setHex(ranger).multiplyScalar(0.45);
          else if (t) m.color.set(t);
        }
      }
    }
    if (handName && o.name === handName) hand = o;
    if (/^(handslot\.?l|Wrist\.?L)$/i.test(o.name) && !handL) handL = o;
    if (muzzleName && o.name === muzzleName) muzzle = o;
  });
  const g = new THREE.Group(); g.add(obj);
  const mixer = new THREE.AnimationMixer(obj);
  const acts = {};
  for (const [k, v] of Object.entries(def.clips || {})) {
    const list = (Array.isArray(v) ? v : [v]).map((n) => THREE.AnimationClip.findByName(entry.gltf.animations, n)).filter(Boolean).map((c) => mixer.clipAction(c));
    if (!list.length) continue;
    if (k in ONE_SHOT) for (const a of list) {
      a.setLoop(THREE.LoopOnce, 1);
      a.clampWhenFinished = k === "death";
      if (ONE_SHOT[k] > 0) a.timeScale = a.getClip().duration / ONE_SHOT[k];
    }
    acts[k] = list;
  }
  const body = { group: g, kind: "glb", height: def.height || 2, mixer, acts, current: null, curKey: null, oneShot: null, parts: { handR: hand, handL, muzzle } };
  mixer.addEventListener("finished", (e) => { if (e.action === body.oneShot && body.curKey !== "death") { body.oneShot = null; body.curKey = null; } });
  glbPlay(body, "idle");
  return body;
}
function glbPlay(b, key, once = false) {
  if (b.kind !== "glb") return false;
  const list = b.acts[key];
  if (!list) return false;
  if (!once && b.curKey === key) return true;
  const a = pick(list);
  a.reset(); a.setEffectiveWeight(1); a.fadeIn(0.12).play();
  if (b.current && b.current !== a) b.current.fadeOut(0.12);
  b.current = a; b.curKey = key; b.oneShot = once ? a : null;
  return true;
}

// ---------------------------------------------------------------- đồ gắn lên người
function makeSword(targetLen) {
  if (ASSETS.sword) {
    const s = ASSETS.sword.clone(true);
    s.traverse((c) => { if (c.isMesh) c.castShadow = true; });
    s.userData.nativeLen = 1.78; s.userData.wantLen = targetLen;
    return s;
  }
  const g = new THREE.Group();
  const blade = mesh(new THREE.BoxGeometry(0.1, 1.3, 0.03), mat(0xdfefff, { metalness: 0.6, roughness: 0.3 })); blade.position.y = 0.85; g.add(blade);
  const guard = mesh(new THREE.BoxGeometry(0.42, 0.08, 0.1), mat(0xffc531)); guard.position.y = 0.18; g.add(guard);
  g.userData.nativeLen = 1.5; g.userData.wantLen = targetLen;
  return g;
}
function makeShield() {
  return new THREE.Mesh(new THREE.SphereGeometry(1, 18, 12),
    new THREE.MeshBasicMaterial({ color: 0xffd84a, transparent: true, opacity: 0.25, blending: THREE.AdditiveBlending, depthWrite: false }));
}
function makeCape(h) {
  const g = new THREE.Group();
  const c = mesh(new THREE.BoxGeometry(0.32 * h, 0.48 * h, 0.03), mat(0xe0262f, { side: THREE.DoubleSide }));
  c.position.y = -0.24 * h; g.add(c);
  g.position.set(0, 0.68 * h, -0.13 * h);
  return g;
}
function makeIce(h) {
  return new THREE.Mesh(new THREE.BoxGeometry(0.75 * h, 1.05 * h, 0.75 * h),
    new THREE.MeshStandardMaterial({ color: 0xbfefff, transparent: true, opacity: 0.55, roughness: 0.1, metalness: 0.1, flatShading: true }));
}

// ---------------------------------------------------------------- võ sĩ
const fighters = new Map();   // id -> Fighter (kể cả người đã bị loại)

const BUFF_LABEL = { sword: "kiếm", giant: "khổng lồ", invincible: "bất tử", superhero: "siêu nhân", robot: "robot", spin: "lốc xoáy", fire: "đấm lửa", frozen: "đóng băng" };
const BUFF_ICON = { sword: "⚔️", giant: "⬆️", invincible: "🛡️", superhero: "🦸", robot: "🤖", spin: "🌀", fire: "🔥", frozen: "🧊" };

class Fighter {
  constructor(id, name, isBot) {
    this.id = id; this.name = name; this.isBot = isBot;
    this.wins = 0; this.deaths = 0;
    this.root = new THREE.Group();
    this.bodies = { base: ASSETS.base.length ? makeModelBody(pick(ASSETS.base)) : makeHumanoid() };
    this.bodyKey = "base"; this.body = this.bodies.base;
    this.root.add(this.body.group);
    this.vel = new THREE.Vector3();
    this.buffs = { sword: 0, giant: 0, invincible: 0, superhero: 0, robot: 0, spin: 0, fire: 0, frozen: 0 };
    this.gear = {};
    this.tag = document.createElement("div");
    this.tag.className = "tag";
    this.tag.innerHTML = `<div class="buffs"></div><div class="name"></div><div class="bar"><i></i></div>`;
    this.tag.querySelector(".name").textContent = name;
    this.state = "out";
  }

  get alive() { return this.state === "drop" || this.state === "fight"; }
  get scale() { return this.root.scale.x; }
  get height() { return this.body.height * this.scale; }
  get hasBuff() { return Object.entries(this.buffs).some(([k, v]) => v > 0 && k !== "frozen"); }

  spawn() {
    for (const k of Object.keys(this.buffs)) this.setBuff(k, 0);
    this.maxHp = CFG.baseHp; this.hp = this.maxHp;
    let x = 0, z = 0;
    for (let i = 0; i < 20; i++) { x = rand(-ISLAND_R, ISLAND_R) * 0.7; z = rand(-ISLAND_R, ISLAND_R) * 0.7; if (safeFromEdge(x, z, 2.5)) break; }
    this.root.position.set(x, rand(10, 15), z);
    this.root.rotation.set(0, rand(0, Math.PI * 2), 0);
    this.root.scale.setScalar(1); this.targetScale = 1;
    this.vel.set(0, 0, 0);
    this.state = "drop"; this.target = null; this.retarget = 0;
    this.attackCd = rand(0.3, 1); this.atkT = -1; this.hitT = 0; this.walk = 0; this.moveAmt = 0;
    this.lastHitBy = null; this.lastHitAt = 0; this.laserCd = 1; this.koT = 0; this.spinTick = 0;
    this.burnT = 0; this.burnBy = null; this.burnTick = 0; this.hopCd = 1;
    this.strafe = rand(-1, 1);
    if (this.body.kind === "glb") { this.body.oneShot = null; this.body.curKey = null; }
    if (!this.root.parent) scene.add(this.root);
    if (!this.tag.parentNode) tagsEl.appendChild(this.tag);
  }

  despawn() { this.state = "out"; scene.remove(this.root); this.tag.remove(); }

  // ---- chỉ số theo hiệu ứng
  get speed() { let s = CFG.speed; if (this.buffs.superhero) s *= 1.8; if (this.buffs.robot) s *= 0.85; if (this.buffs.giant) s *= 1.15; if (this.buffs.spin) s *= 1.3; return s; }
  get reach() { return (this.buffs.sword ? 2.2 : CFG.reach) * this.scale * (this.body.height / 2); }
  get dmgMul() { return (this.buffs.sword ? 2 : 1) * (this.buffs.giant ? 1.8 : 1) * (this.buffs.superhero ? 1.6 : 1) * (this.buffs.robot ? 1.5 : 1) * (this.buffs.fire ? 1.3 : 1); }
  get kbMul() { return (this.buffs.sword ? 1.6 : 1) * (this.buffs.giant ? 1.7 : 1) * (this.buffs.superhero ? 2 : 1) * (this.buffs.robot ? 1.4 : 1); }
  // người đang có hiệu ứng bị văng ngắn hơn
  get kbTaken() { return (this.hasBuff ? 0.6 : 1) * (this.buffs.giant ? 0.35 : 1) * (this.buffs.robot ? 0.15 : 1) * (this.buffs.superhero ? 0.5 : 1); }
  get dmgTaken() { return this.buffs.robot ? 0.5 : this.buffs.superhero ? 0.75 : 1; }

  // ---- đổi thân (biến hình). Ưu tiên robot > siêu nhân > người thường
  refreshBody() {
    const want = this.buffs.robot && ASSETS.robot.length ? "robot" : this.buffs.superhero && ASSETS.superhero.length ? "superhero" : "base";
    if (want === this.bodyKey) return;
    this.root.remove(this.body.group);
    if (!this.bodies[want]) this.bodies[want] = makeModelBody(pick(ASSETS[want]));
    this.bodyKey = want; this.body = this.bodies[want];
    if (this.body.kind === "glb") { this.body.oneShot = null; this.body.curKey = null; }
    this.root.add(this.body.group);
    // gắn lại đồ theo thân mới
    if (this.gear.sword) { this.gear.sword.removeFromParent(); this.gear.sword = null; if (this.buffs.sword) this.attachSword(); }
    if (this.gear.cape) { this.gear.cape.removeFromParent(); this.gear.cape = null; }
    if (this.buffs.superhero && want !== "robot") { this.gear.cape = makeCape(this.body.height); this.body.group.add(this.gear.cape); }
    if (this.gear.shield) this.gear.shield.scale.setScalar(this.body.height * 0.62);
    if (this.alive) {
      const p = this.root.position.clone().setY(this.root.position.y + this.height * 0.5);
      burst(p, want === "robot" ? 0x2ef2ff : want === "superhero" ? 0xffd84a : 0xffffff, 40, 8, 0.22, 0.8, 2);
      shockRing(this.root.position, 0xffffff, 5, 0.5);
      addShake(0.25);
    }
  }

  attachSword() {
    const hand = this.body.parts.handR;
    if (!hand || this.bodyKey === "robot") return;
    const s = makeSword(0.58 * this.body.height);
    hand.add(s);
    const ws = new THREE.Vector3(); hand.updateWorldMatrix(true, false); hand.getWorldScale(ws);
    s.scale.setScalar((s.userData.wantLen * this.scale) / (s.userData.nativeLen * ws.x));
    if (this.body.kind === "proc") s.rotation.x = Math.PI;
    this.gear.sword = s;
  }

  // ---- bật / tắt hiệu ứng (seconds = 0 là tắt)
  setBuff(kind, seconds) {
    const had = this.buffs[kind] > 0;
    this.buffs[kind] = seconds > 0 ? Math.max(this.buffs[kind], 0) + seconds : 0;
    const on = this.buffs[kind] > 0;
    if (on === had) return;
    if (kind === "sword") {
      if (on) this.attachSword(); else { this.gear.sword?.removeFromParent(); this.gear.sword = null; }
    }
    if (kind === "giant") {
      this.targetScale = on ? 2.1 : 1;
      const ratio = this.hp / this.maxHp;
      this.maxHp = on ? CFG.baseHp * 2 : CFG.baseHp;
      this.hp = on ? this.maxHp : Math.min(this.maxHp, Math.max(1, ratio * this.maxHp));
    }
    if (kind === "invincible") {
      if (on) { this.gear.shield = makeShield(); this.gear.shield.scale.setScalar(this.body.height * 0.62); this.gear.shield.position.y = this.body.height * 0.5; this.root.add(this.gear.shield); }
      else { this.gear.shield?.removeFromParent(); this.gear.shield = null; }
    }
    if (kind === "superhero" || kind === "robot") {
      if (on) this.hp = this.maxHp;
      this.refreshBody();
    }
    if (kind === "frozen") {
      if (on) { this.gear.ice = makeIce(this.body.height); this.gear.ice.position.y = this.body.height * 0.5; this.root.add(this.gear.ice); this.atkT = -1; }
      else { this.gear.ice?.removeFromParent(); this.gear.ice = null; if (this.alive) burst(this.root.position.clone().setY(1), 0xbfefff, 18, 5, 0.2); }
    }
  }

  // ---- mỗi khung hình
  update(dt, now) {
    const pos = this.root.position;
    for (const k of Object.keys(this.buffs)) if (this.buffs[k] > 0 && (this.buffs[k] -= dt) <= 0) {
      this.setBuff(k, 0);
      if (this.alive && k !== "frozen") feed(`${this.name} hết ${BUFF_LABEL[k]}`);
    }
    const s = THREE.MathUtils.lerp(this.root.scale.x, this.targetScale, 1 - Math.exp(-5 * dt));
    this.root.scale.setScalar(s);

    if (this.state === "ko") {
      this.koT += dt;
      this.vel.y -= 14 * dt;
      pos.addScaledVector(this.vel, dt);
      this.root.rotation.x += dt * 9; this.root.rotation.z += dt * 6;
      if (this.koT > 2.5 || pos.y < -25) this.eliminate();
      this.animate(dt, now);
      return;
    }

    // cháy: mất máu từ từ
    if (this.burnT > 0 && this.alive) {
      this.burnT -= dt; this.burnTick -= dt;
      if (this.burnTick <= 0) {
        this.burnTick = 0.5;
        burst(pos.clone().setY(pos.y + this.height * 0.6), 0xff7a1a, 4, 2, 0.16, 0.5, 3, -2);
        if (this.buffs.invincible <= 0) { this.hp -= 2; if (this.hp <= 0) this.knockOut(this.burnBy, new THREE.Vector3(rand(-1, 1), 0, rand(-1, 1))); }
      }
    }

    const flying = this.buffs.superhero > 0;
    const frozen = this.buffs.frozen > 0;
    let moving = false;
    const lone = this.state === "fight" && aliveCount === 1;

    if (this.state === "fight" && !frozen) {
      if (lone) moving = this.celebrate(dt);
      else moving = this.fight(dt, now);
      // siêu nhân bị văng ra ngoài thì bay về
      if (flying && !safeFromEdge(pos.x, pos.z, 1)) { const d = Math.hypot(pos.x, pos.z) || 1; pos.x -= (pos.x / d) * 7 * dt; pos.z -= (pos.z / d) * 7 * dt; }
    }

    // vật lý: vận tốc văng, ma sát, trọng lực
    pos.addScaledVector(this.vel, dt);
    const gy = groundAt(pos.x, pos.z);
    this.groundY = gy ?? this.groundY ?? 0;
    const grounded = (gy !== null && pos.y <= gy + 0.001) || (flying && this.state === "fight");
    const fr = Math.exp(-(grounded ? 4 : 0.6) * dt);
    this.vel.x *= fr; this.vel.z *= fr;
    if (flying && this.state === "fight") {
      const hover = this.groundY + 0.8 + Math.sin(now * 3 + this.id.length) * 0.15;
      pos.y = THREE.MathUtils.lerp(pos.y, hover, 1 - Math.exp(-6 * dt)); this.vel.y = 0;
    } else {
      this.vel.y -= 22 * dt;
      if (gy !== null && pos.y + this.vel.y * dt <= gy && pos.y > gy - 0.6) {
        if (this.state === "drop") { this.state = "fight"; burst(pos.clone(), 0xfff1d6, 12, 4, 0.2); addShake(0.08 * this.scale); recount(); }
        else if (this.vel.y < -6) burst(pos.clone(), 0xe8dcc0, 6, 3, 0.15, 0.4);
        pos.y = gy; this.vel.y = 0;
      }
    }
    if (gy === null && pos.y < this.groundY - 1.2 && this.state === "fight") { this.state = "falling"; recount(); }
    if (this.state === "falling") {
      this.root.rotation.x += dt * 3;
      if (pos.y < -18) this.eliminate();
    }
    this.hitT = Math.max(0, this.hitT - dt * 4);
    this.moveAmt = THREE.MathUtils.lerp(this.moveAmt, moving ? 1 : 0, 1 - Math.exp(-10 * dt));
    if (this.buffs.spin > 0 && !frozen && this.alive) this.root.rotation.y += dt * 16;
    if (this.buffs.fire > 0 && this.alive && Math.random() < dt * 14) this.emitFire();
    if (!frozen) this.animate(dt, now);
  }

  // đi tới (dx, dz) nhưng không tự bước ra gần mép đảo
  step(dx, dz) {
    const p = this.root.position, nx = p.x + dx, nz = p.z + dz;
    const margin = CFG.edgeMargin * this.scale;
    if (safeFromEdge(nx, nz, margin) || !safeFromEdge(p.x, p.z, margin) && Math.hypot(nx, nz) < Math.hypot(p.x, p.z)) { p.x = nx; p.z = nz; return; }
    // bị mép chặn: trượt dọc mép (bỏ thành phần hướng ra ngoài)
    const d = Math.hypot(p.x, p.z) || 1, ox = p.x / d, oz = p.z / d;
    const out = dx * ox + dz * oz;
    const tx = dx - ox * Math.max(0, out), tz = dz - oz * Math.max(0, out);
    if (safeFromEdge(p.x + tx, p.z + tz, margin)) { p.x += tx; p.z += tz; }
    else { p.x -= ox * Math.hypot(dx, dz) * 0.5; p.z -= oz * Math.hypot(dx, dz) * 0.5; }
  }

  fight(dt, now) {
    const pos = this.root.position;
    let moving = false;
    this.retarget -= dt;
    if (!this.target || !this.target.alive || this.retarget <= 0) {
      this.target = chooseTarget(this);
      this.retarget = rand(1.5, 4); this.strafe = rand(-1, 1);
    }
    const t = this.target;
    if (!t) return false;
    const dx = t.root.position.x - pos.x, dz = t.root.position.z - pos.z;
    const dist = Math.hypot(dx, dz) || 0.001;
    if (this.buffs.spin <= 0) this.root.rotation.y = lerpAngle(this.root.rotation.y, Math.atan2(dx, dz), 1 - Math.exp(-10 * dt));
    const want = this.reach * 0.8 + 0.25 * t.scale * (t.body.height / 2);
    if ((dist > want || this.buffs.spin > 0) && this.atkT < 0) {
      const k = this.speed / dist;
      this.step((dx * k + (-dz / dist) * this.strafe * 0.8) * dt, (dz * k + (dx / dist) * this.strafe * 0.8) * dt);
      moving = true;
    }
    // lốc xoáy: quét trúng mọi người xung quanh
    if (this.buffs.spin > 0) {
      if ((this.spinTick -= dt) <= 0) {
        this.spinTick = 0.3;
        for (const f of fighters.values()) {
          if (f === this || !f.alive) continue;
          const d = f.root.position.clone().sub(pos).setY(0);
          if (d.length() < 2.2 * this.scale * (this.body.height / 2)) hit(this, f, 5, 4, d.lengthSq() ? d : new THREE.Vector3(1, 0, 0), now, { noPop: Math.random() < 0.6 });
        }
        burst(pos.clone().setY(pos.y + 1), 0xd8f6ff, 5, 6, 0.14, 0.35, 0.3, 0);
      }
      return true;
    }
    this.attackCd -= dt;
    if (dist <= this.reach + 0.3 * t.scale && this.attackCd <= 0 && this.atkT < 0) {
      this.atkT = 0; this.atkHit = false; this.punchSide = !this.punchSide;
      this.attackCd = rand(...CFG.attackCooldown) * (this.buffs.superhero ? 0.6 : 1);
      glbPlay(this.body, this.buffs.sword && this.body.acts?.swordAttack ? "swordAttack" : "punch", true);
    }
    // robot bắn laze
    if (this.bodyKey === "robot" && (this.laserCd -= dt) <= 0) { this.laserCd = 1.1; fireLaser(this, t); }
    if (this.atkT >= 0) {
      const glb = this.body.kind === "glb";
      this.atkT += dt / (this.buffs.sword ? (glb ? 0.6 : 0.42) : (glb ? 0.5 : 0.3));
      if (!this.atkHit && this.atkT >= 0.45) { this.atkHit = true; this.resolveMelee(now); }
      if (this.atkT >= 1) this.atkT = -1;
    }
    return moving;
  }

  // còn một mình trên sàn: nhảy lung tung ăn mừng
  celebrate(dt) {
    const pos = this.root.position;
    this.target = null; this.atkT = -1;
    if (pos.y > (this.groundY ?? 0) + 0.001 || this.buffs.superhero > 0) {
      if (this.hopDir) this.step(this.hopDir.x * dt, this.hopDir.z * dt);
      return false;
    }
    this.hopCd -= dt;
    if (this.hopCd > 0) return false;
    this.hopCd = rand(0.5, 1.4);
    // chọn điểm ngẫu nhiên an toàn trên đảo
    let tx = 0, tz = 0;
    for (let i = 0; i < 10; i++) { tx = rand(-ISLAND_R, ISLAND_R) * 0.6; tz = rand(-ISLAND_R, ISLAND_R) * 0.6; if (safeFromEdge(tx, tz, 3)) break; }
    const dx = tx - pos.x, dz = tz - pos.z, d = Math.hypot(dx, dz) || 1, sp = Math.min(4, d);
    this.hopDir = new THREE.Vector3(dx / d * sp, 0, dz / d * sp);
    this.root.rotation.y = Math.atan2(dx, dz);
    this.vel.y = rand(6, 9);
    if (Math.random() < 0.35) { this.vel.y = 0; this.hopDir = null; glbPlay(this.body, this.body.acts?.dance ? "dance" : "cheer", true); this.hopCd = 1.6; }
    else glbPlay(this.body, "jump", true) || glbPlay(this.body, "cheer", true);
    return false;
  }

  emitFire() {
    const hands = [this.body.parts.handR, this.body.parts.handL].filter(Boolean);
    const p = new THREE.Vector3();
    if (hands.length) pick(hands).getWorldPosition(p);
    else p.copy(this.root.position).setY(this.root.position.y + this.height * 0.55);
    burst(p, pick([0xff5a1a, 0xffb21a, 0xffe14a]), 1, 1.2, 0.14, 0.45, 3, -3);
  }

  resolveMelee(now) {
    const fwd = new THREE.Vector3(Math.sin(this.root.rotation.y), 0, Math.cos(this.root.rotation.y));
    let any = false;
    for (const f of fighters.values()) {
      if (f === this || !f.alive) continue;
      const d = f.root.position.clone().sub(this.root.position); d.y = 0;
      const dist = d.length();
      if (dist > this.reach + 0.5 * f.scale) continue;
      if (dist > 0.01 && d.normalize().dot(fwd) < 0.35) continue; // phải ở phía trước
      hit(this, f, rand(...CFG.punchDamage), CFG.punchKnockback, d.lengthSq() ? d : fwd.clone(), now);
      if (this.buffs.fire > 0) { f.burnT = 3; f.burnBy = this; }
      any = true;
      if (!this.buffs.sword && !this.buffs.giant && this.bodyKey !== "robot") break; // đấm tay chỉ trúng 1 người
    }
    if (!any) this.attackCd *= 0.5;
  }

  animate(dt, now) {
    const b = this.body;
    if (this.gear.shield) { const k = this.body.height * 0.62 * (1 + Math.sin(now * 8) * 0.04); this.gear.shield.scale.setScalar(k); this.gear.shield.position.y = this.body.height * 0.5; }
    if (this.gear.cape) this.gear.cape.rotation.x = 0.3 + this.moveAmt * 0.5 + Math.sin(now * 12) * 0.12;
    if (b.kind === "glb") {
      if (this.state === "ko") { if (b.curKey !== "death") glbPlay(b, "death", true); }
      else if (!b.oneShot) {
        const air = this.state === "drop" || this.state === "falling" || (this.buffs.superhero > 0 && this.bodyKey !== "robot");
        const key = this.buffs.spin > 0 && b.acts.spin ? "spin" : air ? "air" : this.moveAmt > 0.4 ? "run" : "idle";
        if (!glbPlay(b, key)) glbPlay(b, key === "air" ? "idle" : "idle");
      }
      b.mixer.update(dt);
      return;
    }
    // người khối (khi tắt model)
    const p = b.parts;
    this.walk += dt * 11 * this.moveAmt;
    const sw = Math.sin(this.walk) * 0.75 * this.moveAmt;
    p.legL.rotation.x = sw; p.legR.rotation.x = -sw;
    let aL = -1.0, aR = -1.0, twist = 0;
    if (this.atkT >= 0) {
      const e = Math.sin(clamp(this.atkT, 0, 1) * Math.PI);
      if (this.buffs.sword) { aR = -2.8 + clamp(this.atkT * 1.6, 0, 1) * 2.4; twist = -e * 0.5; }
      else if (this.punchSide) { aR = -1.0 - e * 0.6; twist = e * 0.45; } else { aL = -1.0 - e * 0.6; twist = -e * 0.45; }
    }
    if (this.state === "falling" || this.state === "ko") { aL = aR = -2.8; }
    p.armL.rotation.x = aL; p.armR.rotation.x = aR;
    p.torso.rotation.y = twist; p.torso.rotation.x = -this.hitT * 0.5;
  }

  knockOut(by, dir) {
    if (this.state === "ko") return;
    this.hp = 0; this.state = "ko"; this.koT = 0;
    this.vel.addScaledVector(dir.clone().setY(0).normalize(), 7).setY(rand(8, 11));
    this.koBy = by;
    feed(by && by !== this ? `${by.name} hạ gục ${this.name}!` : `${this.name} gục ngã!`);
    addShake(0.3);
    const at = this.root.position.clone().setY(this.root.position.y + this.height * 0.6);
    burst(at, 0xff4d5e, 20, 8, 0.22, 0.7);
    popText(at, "K.O!", "ko");
    recount();
  }

  eliminate() {
    const by = this.state === "ko" ? null : this.lastHitBy && nowSec() - this.lastHitAt < 5 ? this.lastHitBy : null;
    if (this.state !== "ko") feed(by ? `${by.name} đấm ${this.name} văng khỏi đảo!` : `${this.name} rơi khỏi đảo`);
    this.deaths++;
    this.despawn();
    recount();
    refreshBoard();
  }
}

function lerpAngle(a, b, t) {
  let d = ((b - a + Math.PI) % (Math.PI * 2)) - Math.PI;
  if (d < -Math.PI) d += Math.PI * 2;
  return a + d * t;
}

function chooseTarget(self) {
  let best = null, bestD = Infinity;
  const near = [];
  for (const f of fighters.values()) {
    if (f === self || !f.alive) continue;
    const d = f.root.position.distanceToSquared(self.root.position);
    if (d < bestD) { bestD = d; best = f; }
    if (d < 49) near.push(f);
  }
  if (near.length > 1 && Math.random() < 0.3) return pick(near);
  return best;
}

function hit(att, tgt, dmg, kb, dir, now, opts = {}) {
  dir = dir.clone().setY(0).normalize();
  const at = tgt.root.position.clone().setY(tgt.root.position.y + tgt.height * 0.6);
  if (tgt.buffs.invincible > 0) { burst(at, 0xffd84a, 8, 4, 0.15, 0.4); if (!opts.noPop && Math.random() < 0.3) popText(at, "MIỄN NHIỄM"); return; }
  const crit = !opts.noCrit && Math.random() < CFG.critChance;
  dmg = dmg * att.dmgMul * tgt.dmgTaken * (crit ? 1.8 : 1);
  tgt.hp -= dmg;
  tgt.hitT = 1;
  tgt.lastHitBy = att; tgt.lastHitAt = now;
  if (tgt.buffs.frozen > 0) { tgt.setBuff("frozen", 0); } // đánh vỡ băng
  if (!tgt.body.oneShot && tgt.bodyKey !== "robot") glbPlay(tgt.body, "hit", true);
  const lowHp = 1 - clamp(tgt.hp / tgt.maxHp, 0, 1);
  const force = kb * (0.8 + lowHp * 1.8) * att.kbMul * tgt.kbTaken * (crit ? 1.5 : 1) * rand(0.85, 1.2);
  tgt.vel.addScaledVector(dir, force);
  if (tgt.buffs.superhero <= 0) tgt.vel.y += force * 0.3;
  burst(at, att.buffs.fire ? 0xff8a1a : att.buffs.sword ? 0xbfe3ff : 0xffe28a, 8 + (crit ? 10 : 0), 5, 0.16, 0.45);
  if (crit) { popText(at, "CHÍ MẠNG!", "crit"); addShake(0.2); }
  else if (!opts.noPop && Math.random() < 0.4) popText(at, pick(HIT_WORDS));
  if (force > 8) addShake(Math.min(0.4, force / 40));
  if (tgt.hp <= 0) tgt.knockOut(att, dir);
}

function fireLaser(f, t) {
  const tip = new THREE.Vector3();
  const fwd = new THREE.Vector3(Math.sin(f.root.rotation.y), 0, Math.cos(f.root.rotation.y));
  if (f.body.parts.muzzle) f.body.parts.muzzle.getWorldPosition(tip); else tip.copy(f.root.position).setY(f.height * 0.6);
  tip.addScaledVector(fwd, 0.6 * f.scale);
  const aim = t.root.position.clone().setY(t.root.position.y + t.height * 0.5);
  const dir = aim.clone().sub(tip).normalize();
  const end = tip.clone().addScaledVector(dir, 30);
  glbPlay(f.body, "shoot", true);
  beam(tip, end, 0xff2e4d, 0.18 * f.scale);
  burst(tip, 0xff8a9a, 6, 3, 0.12, 0.25);
  const now = nowSec(), seg = end.clone().sub(tip);
  for (const g of fighters.values()) {
    if (g === f || !g.alive) continue;
    const c = g.root.position.clone().setY(g.root.position.y + g.height * 0.5);
    const tt = clamp(c.clone().sub(tip).dot(seg) / seg.lengthSq(), 0, 1);
    if (tip.clone().addScaledVector(seg, tt).distanceTo(c) < 0.5 * g.height) hit(f, g, 14, 6, dir, now);
  }
  addShake(0.1);
}

function separate() {
  const arr = [...fighters.values()].filter((f) => f.alive && f.root.position.y > -0.5);
  for (let i = 0; i < arr.length; i++) for (let j = i + 1; j < arr.length; j++) {
    const A = arr[i], B = arr[j], a = A.root.position, b = B.root.position;
    const ra = 0.22 * A.height, rb = 0.22 * B.height, min = ra + rb;
    const dx = b.x - a.x, dz = b.z - a.z, d = Math.hypot(dx, dz);
    if (d > 0.0001 && d < min) {
      const push = min - d, nx = dx / d, nz = dz / d, wa = rb / min, wb = ra / min;
      a.x -= nx * push * wa; a.z -= nz * push * wa;
      b.x += nx * push * wb; b.z += nz * push * wb;
    }
  }
}

// ---------------------------------------------------------------- vào sàn, người cuối cùng
let aliveCount = 0, wasCrowded = false;
function recount() {
  const alive = [...fighters.values()].filter((f) => f.state === "fight");
  const inPlay = [...fighters.values()].filter((f) => f.alive || f.state === "ko");
  aliveCount = alive.length;
  // từ 2 người trở lên mà chỉ còn 1: người đó trụ lại, +1 lần sống
  if (inPlay.length >= 2) wasCrowded = true;
  if (wasCrowded && inPlay.length === 1 && alive.length === 1) {
    wasCrowded = false;
    const w = alive[0];
    w.wins++;
    showBanner(w.name, "TRỤ LẠI CUỐI CÙNG!");
    burst(w.root.position.clone().setY(2), 0xffc531, 40, 9, 0.25, 1.2, 3);
    refreshBoard();
  }
}

function cleanName(raw) {
  // giữ mọi ký tự hiển thị được (chữ kiểu, ký hiệu, emoji), chỉ bỏ ký tự điều khiển
  const s = String(raw ?? "").replace(/[\u0000-\u001f\u007f-\u009f‪-‮⁦-⁩]/g, "").trim();
  const chars = Array.from(s);
  return chars.length > 20 ? chars.slice(0, 20).join("") + "…" : s || "Ẩn danh";
}

function addFighter(id, name, isBot) {
  let f = fighters.get(id);
  if (!f) {
    const onRing = [...fighters.values()].filter((x) => x.state !== "out");
    if (onRing.length >= CFG.maxFighters) {
      const bot = onRing.find((x) => x.isBot);
      if (!bot || isBot) return null;
      bot.despawn(); fighters.delete(bot.id);
    }
    f = new Fighter(id, name, isBot);
    fighters.set(id, f);
  }
  return f;
}

function joinUser(user) {
  const id = String(user.id || user.userId || user.uniqueId || user.nickname || "khach");
  const name = cleanName(user.nickname || user.uniqueId || id);
  const f = addFighter(id, name, false);
  if (!f) { feed(`Đảo đã đầy, ${name} chờ chút`); return null; }
  f.name = name; f.tag.querySelector(".name").textContent = name;
  if (f.state === "out") { f.spawn(); feed(`${name} nhảy vào đảo!`); recount(); }
  refreshBoard();
  return f;
}

function spawnBots(n) {
  for (let i = 0; i < n; i++) {
    const id = "bot-" + Math.random().toString(36).slice(2, 8);
    const f = addFighter(id, pick(BOT_NAMES), true);
    if (f) f.spawn();
  }
  recount();
  refreshBoard();
}

// ---------------------------------------------------------------- vật phóng (bom)
const projectiles = [];
function updateProjectiles(dt) {
  for (let i = projectiles.length - 1; i >= 0; i--) {
    const p = projectiles[i];
    p.t += dt / p.dur;
    const k = Math.min(1, p.t);
    p.m.position.lerpVectors(p.from, p.to, k);
    p.m.position.y += Math.sin(k * Math.PI) * p.arc;
    p.m.rotation.x += dt * 8;
    if (Math.random() < 0.6) burst(p.m.position.clone().setY(p.m.position.y + 0.5), 0xffd84a, 1, 1, 0.1, 0.3, 1, 0);
    if (k >= 1) { scene.remove(p.m); projectiles.splice(i, 1); p.onLand(p.to); }
  }
}
function makeBomb() {
  const g = new THREE.Group();
  const ball = mesh(new THREE.IcosahedronGeometry(0.5, 1), mat(0x22252e, { roughness: 0.4 })); g.add(ball);
  const fuse = mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.35, 5), mat(0x8a6a4a)); fuse.position.y = 0.55; g.add(fuse);
  return g;
}

// ---------------------------------------------------------------- hiệu ứng quà tặng
// Mỗi hàm nhận võ sĩ của người tặng (đã được thả vào đảo nếu chưa có) và tham số.
function others(f) { return [...fighters.values()].filter((x) => x !== f && x.alive); }
const EFFECTS = {
  heal_full(f) {
    f.hp = f.maxHp;
    burst(f.root.position.clone().setY(0.5), 0x36d07a, 26, 5, 0.2, 1, 3);
    return "HỒI FULL MÁU";
  },
  heal(f, p) {
    const amount = clamp(Number(p.amount) || 30, 1, 1000);
    f.hp = Math.min(f.maxHp, f.hp + amount);
    burst(f.root.position.clone().setY(0.5), 0x36d07a, 10, 3, 0.16, 0.8, 3);
    popText(f.root.position.clone().setY(f.height + 0.4), "+" + Math.round(amount));
    return null; // hồi máu nhỏ: không hiện banner để khỏi rối màn hình khi thả tim
  },
  sword(f, p) { f.setBuff("sword", p.seconds ?? CFG.durations.sword); burst(f.root.position.clone().setY(1.5), 0xbfe3ff, 18, 5); return "RÚT KIẾM"; },
  giant(f, p) { f.setBuff("giant", p.seconds ?? CFG.durations.giant); addShake(0.4); burst(f.root.position.clone(), 0xfff1d6, 30, 8, 0.3); return "HÓA KHỔNG LỒ"; },
  invincible(f, p) { f.setBuff("invincible", p.seconds ?? CFG.durations.invincible); burst(f.root.position.clone().setY(1.2), 0xffd84a, 24, 6); return "BẤT TỬ"; },
  superhero(f, p) { f.setBuff("superhero", p.seconds ?? CFG.durations.superhero); f.vel.y = 8; return "HÓA SIÊU NHÂN"; },
  robot_laser(f, p) { f.setBuff("robot", p.seconds ?? CFG.durations.robot); return "LÁI ROBOT BẮN LAZE"; },
  spin(f, p) { f.setBuff("spin", p.seconds ?? CFG.durations.spin); return "LỐC XOÁY"; },
  fire_fist(f, p) { f.setBuff("fire", p.seconds ?? CFG.durations.fire); burst(f.root.position.clone().setY(1), 0xff7a1a, 30, 6, 0.2, 0.8, 3, -2); return "NẮM ĐẤM LỬA"; },
  // sét đánh vào vài người ngẫu nhiên
  lightning(f, p) {
    const n = clamp(Math.round(p.amount) || 3, 1, 10);
    const list = others(f).sort(() => Math.random() - 0.5).slice(0, n);
    list.forEach((t, i) => setTimeout(() => {
      if (!t.alive) return;
      const ground = t.root.position.clone();
      let prev = ground.clone().setY(24);
      for (let k = 1; k <= 6; k++) {
        const next = ground.clone().setY(24 - k * 4).add(new THREE.Vector3(rand(-1, 1), 0, rand(-1, 1)).multiplyScalar(k < 6 ? 1.2 : 0));
        if (k === 6) next.y = ground.y + 0.2;
        beam(prev, next, 0x9fd8ff, 0.16, 0.35); prev = next;
      }
      burst(ground.clone().setY(0.3), 0xe8f6ff, 24, 7, 0.18, 0.6);
      shockRing(ground, 0x9fd8ff, 3, 0.4);
      addShake(0.3);
      const out = ground.clone().setY(0); out.lengthSq() < 0.01 ? out.set(1, 0, 0) : 0;
      hit(f, t, 22, 4, out, nowSec(), { noCrit: true });
    }, i * 180));
    return "GỌI SÉT";
  },
  // ném bom vào chỗ đông người nhất
  bomb(f) {
    const list = others(f);
    let best = null, bestN = -1;
    for (const a of list) {
      const n = list.filter((b) => b.root.position.distanceTo(a.root.position) < 3.5).length;
      if (n > bestN) { bestN = n; best = a; }
    }
    const to = best ? best.root.position.clone().setY(0) : new THREE.Vector3(rand(-3, 3), 0, rand(-3, 3));
    const m = makeBomb();
    scene.add(m);
    projectiles.push({ m, from: f.root.position.clone().setY(f.height), to, t: 0, dur: 0.9, arc: 6, onLand(at) {
      burst(at.clone().setY(0.5), 0xff8a1a, 40, 10, 0.3, 0.9, 2);
      burst(at.clone().setY(0.5), 0x555555, 20, 5, 0.4, 1.2, 2, 1);
      shockRing(at, 0xffb21a, 6, 0.5);
      addShake(0.6);
      popText(at.clone().setY(1.5), "BÙM!", "crit");
      for (const t of fighters.values()) {
        if (t === f || !t.alive) continue;
        const d = t.root.position.clone().sub(at).setY(0), dist = d.length();
        if (dist < 4.5) hit(f, t, 28 * (1 - dist / 6), 8 * (1 - dist / 6), dist > 0.05 ? d : new THREE.Vector3(rand(-1, 1), 0, rand(-1, 1)), nowSec(), { noPop: true, noCrit: true });
      }
    } });
    return "NÉM BOM";
  },
  // dậm đất: sóng xung kích đẩy mọi người ra xa
  shockwave(f) {
    const at = f.root.position.clone().setY(0);
    shockRing(at, 0xfff1d6, 9, 0.6);
    shockRing(at, 0xffc531, 6, 0.45);
    burst(at.clone().setY(0.3), 0xe8dcc0, 30, 8, 0.25, 0.7, 1);
    addShake(0.6);
    glbPlay(f.body, "cheer", true);
    for (const t of others(f)) {
      const d = t.root.position.clone().sub(at).setY(0), dist = d.length();
      if (dist < 7) hit(f, t, 10, 6 * (1 - dist / 9) + 2, dist > 0.05 ? d : new THREE.Vector3(1, 0, 0), nowSec(), { noPop: true, noCrit: true });
    }
    return "DẬM ĐẤT";
  },
  // đóng băng tất cả người khác
  freeze(f, p) {
    const sec = p.seconds ?? CFG.durations.freeze;
    for (const t of others(f)) if (t.buffs.invincible <= 0) t.setBuff("frozen", sec);
    burst(f.root.position.clone().setY(1), 0xbfefff, 40, 9, 0.22, 0.9, 2);
    shockRing(f.root.position, 0xbfefff, 12, 0.7);
    return "ĐÓNG BĂNG CẢ ĐẢO";
  },
};

function handleAction(action, params = {}, source = {}) {
  const user = source.user || { id: "khach", nickname: "Khách" };
  if (action === "join") { joinUser(user); return true; }
  if (action === "spawn_bots") { spawnBots(clamp(Math.round(params.amount || 1), 1, 20)); return true; }
  const fx = EFFECTS[action];
  if (!fx) throw new Error("Lệnh không hỗ trợ: " + action);
  const f = joinUser(user);
  if (!f) return false;
  if (f.buffs.frozen > 0) f.setBuff("frozen", 0); // người tặng quà được phá băng
  const p = { ...params };
  if (p.seconds != null) p.seconds = clamp(Number(p.seconds), 1, 300);
  const label = fx(f, p);
  if (label) { feed(`${f.name}: ${label}!`, true); showBanner(f.name, label); }
  live?.emit();
  return true;
}

// ---------------------------------------------------------------- HUD
const feedEl = document.getElementById("feed"), bannerEl = document.getElementById("banner"), boardEl = document.getElementById("board");
function feed(text, gift = false) {
  const d = document.createElement("div");
  d.textContent = text; if (gift) d.className = "gift";
  feedEl.prepend(d);
  while (feedEl.children.length > 7) feedEl.lastChild.remove();
  setTimeout(() => d.remove(), 7000);
}
let bannerTimer;
function showBanner(big, small) {
  bannerEl.textContent = big;
  const s = document.createElement("small"); s.textContent = small; bannerEl.append(s);
  bannerEl.classList.add("show");
  clearTimeout(bannerTimer); bannerTimer = setTimeout(() => bannerEl.classList.remove("show"), 2200);
}
function refreshBoard() {
  const list = [...fighters.values()].filter((f) => !f.isBot || f.wins).sort((a, b) => b.wins - a.wins || a.deaths - b.deaths).slice(0, 8);
  boardEl.replaceChildren(...list.map((f) => {
    const li = document.createElement("li");
    const n = document.createElement("span"); n.className = "n"; n.textContent = f.name;
    const s = document.createElement("span"); s.className = "s"; s.textContent = `Sống ${f.wins}`;
    const d = document.createElement("span"); d.className = "d"; d.textContent = `Chết ${f.deaths}`;
    li.append(n, s, d);
    return li;
  }));
}
function updateTags() {
  const w = innerWidth, h = innerHeight;
  for (const f of fighters.values()) {
    if (f.state === "out") continue;
    tmpV.copy(f.root.position); tmpV.y += f.height + 0.25;
    tmpV.project(camera);
    const vis = tmpV.z < 1 && f.state !== "ko";
    f.tag.style.display = vis ? "" : "none";
    if (!vis) continue;
    f.tag.style.left = ((tmpV.x + 1) / 2 * w).toFixed(1) + "px";
    f.tag.style.top = ((1 - tmpV.y) / 2 * h).toFixed(1) + "px";
    const pct = clamp(f.hp / f.maxHp, 0, 1);
    f.tag.querySelector(".bar i").style.width = (pct * 100).toFixed(0) + "%";
    f.tag.classList.toggle("low", pct < 0.3);
    f.tag.querySelector(".buffs").textContent = Object.keys(f.buffs).filter((k) => f.buffs[k] > 0).map((k) => BUFF_ICON[k]).join(" ");
  }
}

// ---------------------------------------------------------------- camera cố định + vòng lặp
function resize() {
  const w = innerWidth, h = innerHeight;
  renderer.setSize(w, h); camera.aspect = w / h;
  const far = Math.max(1, 1.2 / camera.aspect);
  camera.position.set(0, 21 * far, 28 * far);
  camera.lookAt(0, -1.5, -1);
  camera.updateProjectionMatrix();
}
addEventListener("resize", resize); resize();

const clock = new THREE.Clock();
function frame() {
  const dt = Math.min(clock.getDelta(), 0.05), now = clock.elapsedTime;
  for (const f of [...fighters.values()]) if (f.state !== "out") f.update(dt, now);
  separate();
  for (const f of fighters.values()) if (f.alive && f.root.position.y < (f.groundY ?? 0) + 3) pushOutOfObstacles(f.root.position, 0.22 * f.height);
  updateParticles(dt); updateBeams(dt); updateRings(dt); updateProjectiles(dt);
  if (shake > 0) {
    const ox = rand(-1, 1) * shake * 0.6, oy = rand(-1, 1) * shake * 0.6;
    camera.position.x += ox; camera.position.y += oy;
    renderer.render(scene, camera);
    camera.position.x -= ox; camera.position.y -= oy;
    shake = Math.max(0, shake - dt * 2.5);
  } else renderer.render(scene, camera);
  updateTags();
  requestAnimationFrame(frame);
}

// ---------------------------------------------------------------- kết nối TikTool
let live = null;
await loadAssets();
buildWorld();
if (window.TikTool) {
  live = window.TikTool.connect({
    gameId: "dau-truong",
    getState: () => ({ alive: aliveCount, top: [...fighters.values()].sort((a, b) => b.wins - a.wins).slice(0, 5).map((f) => [f.name, f.wins, f.deaths]) }),
    onAction: handleAction,
  });
}
window.handleAction = handleAction; // để TikTool/console gọi thử
window.__arena = { fighters, get aliveCount() { return aliveCount; } }; // xem trạng thái khi gỡ lỗi
refreshBoard();
frame();
