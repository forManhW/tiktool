/* Âm thanh tổng hợp bằng WebAudio (chưa cần file âm thanh). Bản OBS tắt tiếng để không kêu 2 lần. */
(function (global) {
  "use strict";
  var ac = null;
  function ctx() {
    if (!ac) { var C = global.AudioContext || global.webkitAudioContext; if (!C) return null; ac = new C(); }
    if (ac.state === "suspended") ac.resume();
    return ac;
  }

  function tiengOn(a, giay) {
    var buf = a.createBuffer(1, Math.floor(a.sampleRate * giay), a.sampleRate), d = buf.getChannelData(0);
    for (var i = 0; i < d.length; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / d.length, 2);
    var src = a.createBufferSource(); src.buffer = buf; return src;
  }

  function splat(vol) {
    var a = ctx(); if (!a) return;
    var t = a.currentTime, on = tiengOn(a, 0.45), loc = a.createBiquadFilter(), g = a.createGain();
    loc.type = "lowpass"; loc.frequency.setValueAtTime(1800, t); loc.frequency.exponentialRampToValueAtTime(200, t + 0.4);
    g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.45);
    on.connect(loc); loc.connect(g); g.connect(a.destination); on.start(t);
    var o = a.createOscillator(), g2 = a.createGain();
    o.frequency.setValueAtTime(160, t); o.frequency.exponentialRampToValueAtTime(50, t + 0.25);
    g2.gain.setValueAtTime(vol * 0.8, t); g2.gain.exponentialRampToValueAtTime(0.001, t + 0.3);
    o.connect(g2); g2.connect(a.destination); o.start(t); o.stop(t + 0.3);
  }

  function buzz(vol) {
    var a = ctx(); if (!a) return { stop: function () {} };
    var t = a.currentTime, o = a.createOscillator(), lfo = a.createOscillator(), lg = a.createGain(), loc = a.createBiquadFilter(), g = a.createGain();
    o.type = "sawtooth"; o.frequency.value = 190;
    lfo.frequency.value = 7; lg.gain.value = 25; lfo.connect(lg); lg.connect(o.frequency);
    loc.type = "bandpass"; loc.frequency.value = 900; loc.Q.value = 1.2;
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol, t + 0.4);
    o.connect(loc); loc.connect(g); g.connect(a.destination); o.start(t); lfo.start(t);
    return {
      set: function (v) { g.gain.setTargetAtTime(Math.max(0.0001, v), a.currentTime, 0.1); },
      stop: function () { var n = a.currentTime; g.gain.setTargetAtTime(0.0001, n, 0.15); o.stop(n + 0.8); lfo.stop(n + 0.8); }
    };
  }

  global.PhaLiveAmThanh = {
    ctx: ctx,
    taoBo: function (tat) {
      return {
        splat: function () { if (!tat()) splat(0.5); },
        buzz: function () { return tat() ? { set: function () {}, stop: function () {} } : buzz(0.05); }
      };
    }
  };
}(window));
