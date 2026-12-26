// Đồ nghề chung: tạo phần tử, ngôn ngữ, lưu cài đặt, âm thanh, hộp thoại.
export function h(tag, attrs = {}, ...kids) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (v == null || v === false) continue;
    if (k.startsWith("on")) el.addEventListener(k.slice(2), v);
    else if (k === "style" && typeof v === "object") for (const [p, x] of Object.entries(v)) el.style.setProperty(p, x);
    else el.setAttribute(k, v === true ? "" : v);
  }
  el.append(...kids.flat(9).filter((k) => k != null && k !== false));
  return el;
}

const mem = new Map();
export const store = {
  get(key, fallback) {
    try { const raw = localStorage.getItem("dangian." + key); return raw == null ? fallback : JSON.parse(raw); }
    catch { return mem.has(key) ? mem.get(key) : fallback; }
  },
  set(key, value) { mem.set(key, value); try { localStorage.setItem("dangian." + key, JSON.stringify(value)); } catch { /* chế độ riêng tư */ } },
};

let lang = store.get("lang", (navigator.language || "vi").toLowerCase().startsWith("vi") ? "vi" : "en");
document.documentElement.lang = lang;
export const getLang = () => lang;
export function setLang(l) { lang = l; store.set("lang", l); document.documentElement.lang = l; }
export const t = (vi, en) => (lang === "vi" ? vi : en);
export const pick = (pair) => pair[lang === "vi" ? 0 : 1];

// ---- Âm thanh: nạp khi cần; trình duyệt chỉ cho phát sau thao tác đầu tiên của người chơi.
let ctx, soundOn = store.get("sound", true), wanted = null;
const buffers = new Map();
const music = new Audio();
music.loop = true; music.volume = 0.22; music.preload = "none";
export const isSoundOn = () => soundOn;
export function setSound(on) { soundOn = on; store.set("sound", on); if (on) playMusic(wanted); else music.pause(); }
export async function sfx(name, volume = 0.6) {
  if (!soundOn) return;
  try {
    ctx ??= new AudioContext();
    if (ctx.state === "suspended") await ctx.resume();
    if (!buffers.has(name)) {
      buffers.set(name, fetch(new URL(`../assets/audio/${name}.wav`, import.meta.url)).then((r) => r.arrayBuffer()).then((b) => ctx.decodeAudioData(b)));
    }
    const src = ctx.createBufferSource(), gain = ctx.createGain();
    src.buffer = await buffers.get(name); gain.gain.value = volume;
    src.connect(gain).connect(ctx.destination); src.start();
  } catch { buffers.delete(name); }
}
export function playMusic(name) {
  wanted = name;
  if (!name) return music.pause();
  const url = new URL(`../assets/audio/music-${name}.mp3`, import.meta.url).href;
  if (music.src !== url) music.src = url;
  if (soundOn) music.play().catch(() => { /* chờ thao tác đầu tiên */ });
}
addEventListener("pointerdown", () => { if (wanted && soundOn && music.paused) playMusic(wanted); });
document.addEventListener("visibilitychange", () => { if (document.hidden) music.pause(); else if (wanted) playMusic(wanted); });

const ICONS = {
  back: "M15 5l-7 7 7 7", close: "M6 6l12 12M18 6L6 18",
  sound: "M4 10v4h4l5 4V6l-5 4zM16.5 9a4 4 0 010 6M19 6.5a8 8 0 010 11", mute: "M4 10v4h4l5 4V6l-5 4zM17 10l4 4M21 10l-4 4",
};
export function icon(name) {
  const s = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  s.setAttribute("viewBox", "0 0 24 24"); s.setAttribute("aria-hidden", "true"); s.setAttribute("class", "icon");
  const p = document.createElementNS(s.namespaceURI, "path");
  p.setAttribute("d", ICONS[name]); s.append(p);
  return s;
}
export const button = (label, onclick, cls = "", attrs = {}) => h("button", { type: "button", class: "btn " + cls, onclick, ...attrs }, label);
export function soundButton() {
  const b = h("button", { type: "button", class: "btn icon-btn", onclick: () => { setSound(!soundOn); paint(); } });
  const paint = () => { b.replaceChildren(icon(soundOn ? "sound" : "mute")); b.setAttribute("aria-label", soundOn ? t("Tắt âm thanh", "Mute sound") : t("Bật âm thanh", "Turn sound on")); };
  paint();
  return b;
}
export const backLink = () => h("a", { class: "btn icon-btn", href: "#", "aria-label": t("Về trang chính", "Back to home") }, icon("back"));

/** Hộp thoại; build(close) trả về nội dung. Promise xong khi đóng, kèm giá trị truyền cho close. */
export function dialog(title, build, cls = "") {
  return new Promise((done) => {
    let value;
    const box = h("dialog", { class: "dialog " + cls, tabindex: "-1", autofocus: true, "aria-labelledby": "dlg-title" });
    const close = (v) => { value = v; box.close(); };
    box.append(
      h("header", { class: "dialog-head" }, h("h2", { id: "dlg-title" }, title),
        h("button", { type: "button", class: "btn icon-btn", "aria-label": t("Đóng", "Close"), onclick: () => close() }, icon("close"))),
      h("div", { class: "dialog-body" }, build(close)));
    box.addEventListener("click", (e) => { if (e.target === box) close(); });
    box.addEventListener("close", () => { box.remove(); done(value); });
    document.querySelector("#app").firstElementChild.append(box);
    box.showModal();
  });
}

/** Nhóm nút chọn một. options: [[giá trị, nhãn]] */
export function choice(legend, name, options, value, onchange) {
  return h("fieldset", { class: "choice" }, h("legend", {}, legend),
    h("div", { class: "choice-row" }, options.map(([v, label]) => h("label", {},
      h("input", { type: "radio", name, value: v, checked: v === value, onchange: () => onchange(v) }), h("span", {}, label)))));
}

export function skinPicker(title, skins, current, thumb, onpick) {
  return dialog(title, (close) => h("div", { class: "skins" }, skins.map((s) => h("button", {
    type: "button", class: "skin", "aria-pressed": String(s.id === current), onclick: () => { onpick(s); close(); },
  }, thumb(s), h("span", { class: "skin-name" }, pick(s.name)), h("span", { class: "skin-note" }, pick(s.note))))), "wide");
}
