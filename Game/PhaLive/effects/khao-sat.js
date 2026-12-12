/* #8 Khảo sát bắt buộc: ô "Bạn có thấy mình gà không?" bấm được THẬT. Không giới hạn thời gian:
   streamer phải đưa chuột thật vào bấm "Có" hoặc "Có, rất gà" mới hết. Nút "Không" né khi chuột lại gần.
   Ô nằm lệch về một góc, không đè tâm ngắm: game bắn súng giữ con trỏ ở giữa nên bắn không vô tình đóng được,
   streamer phải nhả chuột ra (Esc / Alt) rồi mới bấm. Cửa sổ phủ chỉ nhận chuột khi con trỏ nằm trên ô (core/vung-click.js). */
(function () {
  "use strict";

  var style = document.createElement("style");
  style.textContent =
    ".pha-ks{position:absolute;width:36vw;background:#fffef6;border:.5vh solid #222;border-radius:2vh;box-shadow:1vh 1vh 0 rgba(0,0,0,.35);overflow:hidden;font-family:'Segoe UI',Arial,sans-serif;text-align:center;cursor:default}" +
    ".pha-ks-tieude{background:#d4f53c;border-bottom:.5vh solid #222;padding:1vh;font:900 2.6vh 'Segoe UI',sans-serif;letter-spacing:.2vh;color:#222}" +
    ".pha-ks-hoi{font:900 4vh 'Segoe UI',sans-serif;color:#222;padding:3.4vh 2vh 1vh}" +
    ".pha-ks-goi{font:700 1.9vh 'Segoe UI',sans-serif;color:#555;padding-bottom:2.6vh}" +
    ".pha-ks-nut{position:relative;display:flex;gap:2vh;justify-content:center;padding:0 2vh 3.6vh;min-height:7vh}" +
    ".pha-ks-nut button{font:900 2.8vh 'Segoe UI',sans-serif;padding:1.3vh 3vh;border-radius:1.4vh;border:.45vh solid #222;background:#ffd23f;color:#222;box-shadow:0 .7vh 0 #222;cursor:pointer;transition:transform .1s,box-shadow .1s,left .15s,top .15s}" +
    ".pha-ks-nut button:hover{background:#ffe066}" +
    ".pha-ks-nut button:active{transform:translateY(.7vh);box-shadow:0 0 0 #222}" +
    ".pha-ks-nut .khong{position:relative;background:#ddd}" +
    ".pha-ks-cam{font:900 4vh 'Segoe UI',sans-serif;color:#1a8f3a;padding:5vh 2vh 6vh;display:none}";
  document.head.appendChild(style);

  PhaLive.register({
    id: "khao_sat", ten: "Khảo sát bắt buộc", icon: "🐔", voHan: true,
    start: function (ctx) {
      var bang = document.createElement("div");
      bang.className = "pha-ks";
      bang.innerHTML = '<div class="pha-ks-tieude">KHẢO SÁT BẮT BUỘC</div>' +
        '<div class="pha-ks-hoi">Bạn có thấy mình gà không?</div>' +
        '<div class="pha-ks-goi">Trả lời xong mới được chơi tiếp</div>' +
        '<div class="pha-ks-nut"><button class="co">Có</button><button class="co">Có, rất gà</button><button class="khong">Không</button></div>' +
        '<div class="pha-ks-cam">Cảm ơn bạn đã thành thật 🐔 ✔</div>';
      ctx.layer.appendChild(bang);
      ctx.vungClick(bang);

      // Đặt ở một góc ngẫu nhiên, tránh tâm màn hình
      var W = ctx.w(), H = ctx.h(), r = bang.getBoundingClientRect();
      var x = Math.random() < 0.5 ? ctx.rand(0.03, 0.08) * W : W - r.width - ctx.rand(0.03, 0.08) * W;
      var y = Math.random() < 0.5 ? ctx.rand(0.05, 0.1) * H : H - r.height - ctx.rand(0.05, 0.1) * H;
      bang.style.left = x + "px"; bang.style.top = y + "px";
      bang.animate([{ transform: "scale(.3)", opacity: 0 }, { transform: "scale(1.06)", opacity: 1, offset: .7 }, { transform: "scale(1)", opacity: 1 }], { duration: 320, easing: "ease-out" });

      // "Không" né: chuột lại gần là nhảy chỗ khác trong hàng nút
      var khong = bang.querySelector(".khong"), lech = 0;
      khong.addEventListener("mouseenter", function () {
        lech = lech > 0 ? -1 : 1;
        khong.style.left = lech * ctx.rand(8, 14) + "vh";
        khong.style.top = ctx.rand(-2, 1) + "vh";
      });
      khong.addEventListener("click", function () { khong.textContent = "Không được 😤"; });

      var xong = false;
      Array.prototype.forEach.call(bang.querySelectorAll(".co"), function (nut) {
        nut.addEventListener("click", function () {
          if (xong) return;
          xong = true;
          bang.querySelector(".pha-ks-hoi").style.display = "none";
          bang.querySelector(".pha-ks-goi").style.display = "none";
          bang.querySelector(".pha-ks-nut").style.display = "none";
          bang.querySelector(".pha-ks-cam").style.display = "block";
          ctx.after(1200, ctx.ketThucSom);
        });
      });
    }
  });
}());
