const test = require("node:test");
const assert = require("node:assert/strict");
const { docDong } = require("../core/nghe-phim");

test("đọc dòng của bộ nghe phím", () => {
  assert.deepEqual(docDong("k Space"), { loai: "key", a: "Space" });
  assert.deepEqual(docDong("k 7\r"), { loai: "key", a: "7" });
  assert.deepEqual(docDong("c"), { loai: "click" });
  assert.deepEqual(docDong("m -40 10"), { loai: "mouse", a: -40, b: 10 });
  assert.equal(docDong("san-sang"), null);
  assert.equal(docDong("m x 1"), null);
  assert.equal(docDong(""), null);
});
