// Sinh Game/BanhCuoi100Tang/manifest.json: 3 hiệu ứng trọng tâm (+ tầng, - tầng, quạt trần) + 7 hàm quản trị.
// Chạy: node Game/BanhCuoi100Tang/tools/gen-manifest.js Game/BanhCuoi100Tang/manifest.json
const fs = require("fs");
const path = require("path");

const out = process.argv[2] || path.join(__dirname, "..", "manifest.json");

const amountParam = (min, max, label, scale = true) => ({
  amount: {
    type: "number",
    minimum: min,
    maximum: max,
    step: 1,
    label,
    ...(scale === false ? { scale: false } : {}),
  },
});

const actions = [
  // 3 hiệu ứng người xem trọng tâm
  { id: "giup_cong_tang", name: "GIÚP: Xây thêm tầng bánh", parameters: amountParam(1, 50, "Số tầng thêm") },
  { id: "pha_tru_tang", name: "PHÁ: Đập vỡ tầng bánh", parameters: amountParam(1, 50, "Số tầng phá") },
  { id: "pha_quat_tran", name: "PHÁ: Quạt trần số 5", parameters: amountParam(1, 3, "Mức gió quạt") },

  // 7 hàm quản trị
  { id: "admin_add_win", name: "QUẢN TRỊ: Cộng số Win", parameters: amountParam(1, 100, "Số Win cộng", false) },
  { id: "admin_sub_win", name: "QUẢN TRỊ: Trừ số Win", parameters: amountParam(1, 100, "Số Win trừ", false) },
  { id: "admin_reset_round", name: "QUẢN TRỊ: Reset ván hiện tại", parameters: {} },
  { id: "admin_reset_wins", name: "QUẢN TRỊ: Reset số Win buổi live", parameters: {} },
  { id: "admin_pause", name: "QUẢN TRỊ: Tạm dừng / chạy tiếp", parameters: {} },
  { id: "admin_clear_queue", name: "QUẢN TRỊ: Xóa hàng đợi hiệu ứng", parameters: {} },
  { id: "admin_reset_board", name: "QUẢN TRỊ: Reset bảng xếp hạng", parameters: {} },
];

const manifest = {
  id: "wedding-cake-100",
  name: "Bánh Cưới 100 Tầng",
  version: "0.2.0",
  launch: { type: "native", exe: "Build/BanhCuoi100Tang.exe" },
  connection: { transport: "websocket", port: 8765 },
  window: { width: 1080, height: 1080 },
  triggers: ["gift", "like", "comment", "follow", "share"],
  liveEvents: [],
  actions,
  defaultMappings: [],
};

fs.writeFileSync(out, JSON.stringify(manifest, null, 2) + "\n", "utf8");
console.log(`${actions.length} actions -> ${out}`);
