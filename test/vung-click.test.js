const test = require("node:test");
const assert = require("node:assert/strict");
const { trongVung } = require("../core/vung-click");

test("con trỏ trong ô bấm được thì cửa sổ phủ nhận chuột, ngoài ô thì xuyên xuống game", () => {
  const vung = [{ x: 100, y: 50, w: 200, h: 100 }];
  assert.equal(trongVung(vung, 150, 80), true);
  assert.equal(trongVung(vung, 300, 150), true);   // mép
  assert.equal(trongVung(vung, 960, 540), false);  // tâm ngắm
  assert.equal(trongVung([], 150, 80), false);
  assert.equal(trongVung(null, 150, 80), false);
});
