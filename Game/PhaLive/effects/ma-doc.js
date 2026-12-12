/* #7 Mã độc giả: cửa sổ lỗi hoạt hình bật liên tục với câu ngớ ngẩn. Vừa: 5 giây. */
(function () {
  "use strict";

  var CAU = [
    "Phát hiện kỹ năng quá yếu",
    "Tâm ngắm bị cận 8 độ",
    "Đã gửi clip thua cho mẹ bạn",
    "RAM của bạn đang ngủ trưa",
    "Cập nhật trình độ: THẤT BẠI",
    "Phát hiện 99+ con gà trong máy",
    "Tay bạn đang chạy chế độ tiết kiệm pin",
    "Chuột của bạn xin nghỉ phép",
    "Đạn bay đi đâu? Không rõ",
    "Hệ thống đề nghị chơi game nông trại",
    "Phát hiện đồng đội đang khóc",
    "Bàn phím báo cáo: bị bấm sai 1000 lần",
    "Lỗi 404: Không tìm thấy kỹ năng",
    "Phản xạ đang tải… 2%",
    "Virus GÀ.exe đã cài thành công",
    "Bạn có muốn gỡ cài đặt bản thân?",
    "Khuyến nghị: nhờ em gái chơi hộ",
    "Card màn hình thở dài",
    "Đã chặn 1 pha xử lý hay (không tìm thấy)",
    "Máy tính xin được đổi chủ"
  ];
  var VIRUS = ["virus-1.png", "virus-2.png", "virus-3.png"], VIRUS_TAM = ["🦠", "👾", "🤡"];
  var TOI_DA = 14;

  var style = document.createElement("style");
  style.textContent =
    ".pha-md{position:absolute;width:30vh;min-height:17vh;background:#fffef6;border:.45vh solid #222;border-radius:1.6vh;box-shadow:.8vh .8vh 0 rgba(0,0,0,.35);overflow:hidden;font-family:'Segoe UI',Arial,sans-serif}" +
    ".pha-md.anh{background:center/100% 100% no-repeat;border:0;box-shadow:none;border-radius:0;min-height:19vh;padding-top:4.2vh}" +
    ".pha-md-tieude{height:3.6vh;background:#d4f53c;border-bottom:.45vh solid #222;display:flex;align-items:center;padding:0 1vh;font:900 1.7vh 'Segoe UI',sans-serif;color:#222}" +
    ".pha-md.anh .pha-md-tieude{display:none}" +
    ".pha-md-x{margin-left:auto;width:2.4vh;height:2.4vh;border-radius:50%;background:#ff4d4d;border:.3vh solid #222;color:#fff;font-size:1.4vh;display:flex;align-items:center;justify-content:center}" +
    ".pha-md-than{display:flex;gap:1.2vh;align-items:center;padding:1.4vh 1.6vh;font-weight:800;font-size:2vh;color:#222;line-height:1.25}" +
    ".pha-md-virus{width:7vh;height:7vh;flex:none;display:flex;align-items:center;justify-content:center;font-size:5.5vh}" +
    ".pha-md-virus img{width:100%;height:100%;object-fit:contain}";
  document.head.appendChild(style);

  // Ảnh đã duyệt có thì dùng, chưa có thì giữ bản vẽ CSS
  var coKhung = null;
  function kiemKhung(ctx) {
    if (coKhung !== null) return;
    coKhung = false;
    var i = new Image(); i.onload = function () { coKhung = true; }; i.src = ctx.anh("khung-cua-so.png");
  }

  function bip(ctx) {
    var a = ctx.audio(); if (!a) return;
    var t = a.currentTime, o = a.createOscillator(), g = a.createGain();
    o.type = "square"; o.frequency.setValueAtTime(ctx.rand(700, 1000), t); o.frequency.exponentialRampToValueAtTime(300, t + 0.15);
    g.gain.setValueAtTime(0.06, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.18);
    o.connect(g); g.connect(a.destination); o.start(t); o.stop(t + 0.2);
  }

  function bat(ctx) {
    if (ctx.layer.children.length >= TOI_DA) ctx.layer.firstChild.remove();
    var cs = document.createElement("div"), so = Math.floor(Math.random() * 3);
    cs.className = "pha-md" + (coKhung ? " anh" : "");
    if (coKhung) cs.style.backgroundImage = "url(" + ctx.anh("khung-cua-so.png") + ")";
    cs.innerHTML = '<div class="pha-md-tieude">⚠ CẢNH BÁO<div class="pha-md-x">✕</div></div>' +
      '<div class="pha-md-than"><div class="pha-md-virus"></div><div class="pha-md-chu"></div></div>';
    cs.querySelector(".pha-md-chu").textContent = CAU[Math.floor(Math.random() * CAU.length)];
    var virus = cs.querySelector(".pha-md-virus"), img = new Image();
    img.onerror = function () { virus.textContent = VIRUS_TAM[so]; img.remove(); };
    img.src = ctx.anh(VIRUS[so]);
    virus.appendChild(img);
    var rong = ctx.h() * 0.3;
    cs.style.left = ctx.rand(0, ctx.w() - rong) + "px";
    cs.style.top = ctx.rand(0, ctx.h() * 0.78) + "px";
    var nghieng = ctx.rand(-6, 6);
    ctx.layer.appendChild(cs);
    cs.animate([
      { transform: "scale(.2) rotate(" + nghieng * 3 + "deg)", opacity: 0 },
      { transform: "scale(1.12) rotate(" + nghieng + "deg)", opacity: 1, offset: 0.6 },
      { transform: "scale(1) rotate(" + nghieng + "deg)", opacity: 1 }
    ], { duration: 260, easing: "ease-out", fill: "forwards" });
    bip(ctx);
  }

  PhaLive.register({
    id: "ma_doc", ten: "Mã độc giả", icon: "🦠", giay: 5,
    start: function (ctx) {
      kiemKhung(ctx);
      (function lap() { bat(ctx); ctx.after(ctx.rand(250, 450), lap); })();
    }
  });
}());
