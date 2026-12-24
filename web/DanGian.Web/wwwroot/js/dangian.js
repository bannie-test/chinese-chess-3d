// Phần trình duyệt của bản web: lưu cài đặt (localStorage), cỡ màn, âm thanh (Web Audio).
// Mọi luật, bot và bố cục chạy trong .NET (WebAssembly); file này chỉ làm những việc .NET không chạm được.
window.dg = (() => {
  const prefix = "dangian.";
  const prefs = {
    get: (k) => { try { return localStorage.getItem(prefix + k); } catch { return null; } },
    set: (k, v) => { try { localStorage.setItem(prefix + k, v); } catch { } },
  };

  // ---- Cỡ màn: báo .NET mỗi khi đổi cỡ cửa sổ hay xoay máy.
  let resizeRef = null;
  const coarse = () => window.matchMedia && window.matchMedia("(pointer: coarse)").matches;
  const viewport = () => [window.innerWidth, window.innerHeight, coarse() ? 1 : 0];
  let resizeTimer = 0;
  window.addEventListener("resize", () => {
    clearTimeout(resizeTimer);
    resizeTimer = setTimeout(() => { if (resizeRef) resizeRef.invokeMethodAsync("OnResize"); }, 60);
  });

  // ---- Âm thanh: nạp file WAV khi cần lần đầu, phát qua AudioContext (trình duyệt chỉ cho phát sau lần chạm đầu).
  let ctx = null, sfxGain = null, musicGain = null;
  const buffers = new Map(), loading = new Map();
  let music = null, musicName = "", wantMusic = "";
  function ensure() {
    if (ctx) return ctx;
    const C = window.AudioContext || window.webkitAudioContext;
    if (!C) return null;
    ctx = new C();
    sfxGain = ctx.createGain(); sfxGain.connect(ctx.destination);
    musicGain = ctx.createGain(); musicGain.connect(ctx.destination);
    return ctx;
  }
  function load(name) {
    if (buffers.has(name)) return Promise.resolve(buffers.get(name));
    if (loading.has(name)) return loading.get(name);
    const p = fetch("audio/" + name + ".wav").then(r => r.arrayBuffer())
      .then(b => new Promise((ok, bad) => ensure().decodeAudioData(b, ok, bad)))
      .then(buf => { buffers.set(name, buf); loading.delete(name); return buf; })
      .catch(e => { loading.delete(name); console.warn("audio", name, e); return null; });
    loading.set(name, p);
    return p;
  }
  function unlock() {
    if (!ensure()) return;
    if (ctx.state === "suspended") ctx.resume();
    if (wantMusic && !music) startMusic(wantMusic);
  }
  ["pointerdown", "keydown", "touchend"].forEach(t => window.addEventListener(t, unlock, { passive: true }));

  function play(name, volume, delay, pitch) {
    if (!ensure() || volume <= 0) return;
    load(name).then(buf => {
      if (!buf || ctx.state !== "running") return;
      const src = ctx.createBufferSource();
      src.buffer = buf;
      src.playbackRate.value = pitch || 1;
      const g = ctx.createGain(); g.gain.value = volume;
      src.connect(g); g.connect(sfxGain);
      src.start(ctx.currentTime + Math.max(0, delay || 0));
    });
  }
  function startMusic(name) {
    if (!ensure()) return;
    musicName = name;
    load(name).then(buf => {
      if (!buf || musicName !== name || ctx.state !== "running") return;
      if (music) { try { music.stop(); } catch { } }
      music = ctx.createBufferSource();
      music.buffer = buf; music.loop = true;
      music.connect(musicGain);
      music.start();
    });
  }
  function setMusic(name, volume) {
    wantMusic = name;
    if (!ensure()) return;
    musicGain.gain.value = volume;
    if (name === musicName && music) return;
    if (music) { try { music.stop(); } catch { } music = null; }
    musicName = "";
    if (name) startMusic(name);
  }
  function musicVolume(v) { if (ensure()) musicGain.gain.value = v; }

  return {
    prefs,
    viewport,
    onResize: (ref) => { resizeRef = ref; },
    audio: { play, music: setMusic, musicVolume, preload: (names) => names.forEach(n => load(n)) },
    // Toạ độ con trỏ trong phần tử (trừ phần cuộn), cho lưới skin và các vùng cuộn.
    focus: (el) => { if (el) el.focus(); },
  };
})();
