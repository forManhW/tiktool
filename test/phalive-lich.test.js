const test = require("node:test");
const assert = require("node:assert/strict");
const { taoLich, NGHI_MS } = require("../Game/PhaLive/src/lich.js");

const GIAY = { cut: 2, ruoi: 5, afk: 15 };
const lich = () => taoLich((id) => GIAY[id]);

test("chạy ngay, hết giờ thì kết thúc", () => {
  const l = lich();
  assert.equal(l.them("cut", "A", 0).batDau.id, "cut");
  assert.equal(l.nhip(1999).ketThuc, null);
  assert.equal(l.nhip(2000).ketThuc.id, "cut");
});

test("cùng loại hay khác loại đều xếp hàng lần lượt, có nghỉ giữa", () => {
  const l = lich();
  l.them("cut", "A", 0);
  assert.equal(l.them("cut", "B", 100).viTri, 1);
  assert.equal(l.them("ruoi", "C", 200).viTri, 2);
  const kq = l.nhip(2000);
  assert.equal(kq.ketThuc.nguoi, "A");
  assert.equal(kq.batDau, null);
  assert.equal(l.nhip(2000 + NGHI_MS).batDau.nguoi, "B");
  l.nhip(4000 + NGHI_MS);
  const c = l.nhip(4000 + 2 * NGHI_MS).batDau;
  assert.equal(c.id, "ruoi");
  assert.equal(c.ketThuc, 4000 + 2 * NGHI_MS + 5000);
});

test("khiên xóa cái đang chạy, hàng chờ, và chặn cái mới tới trong thời gian khiên", () => {
  const l = lich();
  l.them("afk", "A", 0); l.them("cut", "B", 0); l.them("ruoi", "C", 0);
  assert.deepEqual(l.khien(10, 1000).map((x) => x.nguoi), ["A", "B", "C"]);
  assert.equal(l.dangChay(), null);
  assert.equal(l.them("cut", "D", 5000).biChan.nguoi, "D");
  assert.equal(l.them("cut", "E", 11000).batDau.nguoi, "E");
});

test("khiên mới nối tiếp khiên cũ", () => {
  const l = lich();
  l.khien(10, 0); l.khien(5, 2000);
  assert.equal(l.khienConLai(2000), 13000);
});

test("xóa n: cái đang chạy trước rồi tới đầu hàng chờ", () => {
  const l = lich();
  l.them("afk", "A", 0); l.them("cut", "B", 0); l.them("cut", "C", 0); l.them("cut", "D", 0);
  assert.deepEqual(l.xoa(2, 100).map((x) => x.nguoi), ["A", "B"]);
  assert.deepEqual(l.hangCho().map((x) => x.nguoi), ["C", "D"]);
  assert.equal(l.nhip(100 + NGHI_MS).batDau.nguoi, "C");
  assert.equal(l.xoa(99, 200).length, 2);
});

test("hiệu ứng tương tác không giới hạn thời gian: chỉ hết khi tự xong (xoa 1) hoặc phe cứu xóa; mang theo tham số", () => {
  const l = taoLich((id) => (id === "xich" ? Infinity : GIAY[id]));
  const dau = l.them("xich", "A", 0, { soLan: 50 }).batDau;
  assert.equal(dau.thamSo.soLan, 50);
  assert.equal(l.them("cut", "B", 10, { count: 1 }).viTri, 1);
  assert.equal(l.nhip(10 * 60 * 1000).ketThuc, null); // 10 phút vẫn chạy
  assert.equal(l.xoa(1, 600000)[0].id, "xich");       // streamer làm đủ → hiệu ứng tự xoa(1)
  const sau = l.nhip(600000 + NGHI_MS).batDau;
  assert.equal(sau.id, "cut");
  assert.deepEqual(sau.thamSo, { count: 1 });
});
