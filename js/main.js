import { h, t, getLang, setLang, soundButton, playMusic, store } from "./ui.js";
import { CHESS_SKINS, CARD_SKINS, asset, byId } from "./skins.js";
import { mountChess } from "./chess/view.js";
import { mountTamCuc } from "./tamcuc/view.js";

const app = document.querySelector("#app");
let leave = null;

function home() {
  const chessSkin = byId(CHESS_SKINS, store.get("chess.skin", "dong_ho")), cardSkin = byId(CARD_SKINS, store.get("tamcuc.skin", "son_mai"));
  const pieces = `url("${asset(`chess/${chessSkin.id}/pieces.webp`)}")`, cards = `url("${asset(`cards/${cardSkin.id}.webp`)}")`;
  const disc = (col, row, cls) => h("i", { class: "disc " + cls, style: { "background-image": pieces, "background-position": `${(col / 6) * 100}% ${row * 100}%` } });
  const leaf = (col, row, i) => h("i", { class: "leaf", style: { "background-image": cards, "background-position": `${(col / 7) * 100}% ${row * 100}%`, "--i": i } });
  const langs = h("div", { class: "langs", role: "group", "aria-label": "Ngôn ngữ / Language" }, [["vi", "Tiếng Việt"], ["en", "English"]].map(([l, name]) =>
    h("button", { type: "button", lang: l, "aria-pressed": String(getLang() === l), onclick: () => { setLang(l); route(); } }, name)));
  app.replaceChildren(h("main", { class: "home" },
    h("h1", { class: "sr" }, t("Trò chơi dân gian Việt Nam", "Traditional Vietnamese games")),
    h("a", { class: "half half-chess", href: "#co-tuong", style: { "--ground": chessSkin.ground, "--ink": chessSkin.ink } },
      h("div", { class: "art", "aria-hidden": "true" }, disc(0, 0, "d1"), disc(0, 1, "d2"), disc(4, 0, "d3"), disc(3, 1, "d4")),
      h("div", { class: "half-text" }, h("h2", {}, t("Cờ tướng", "Chinese chess")),
        h("p", {}, t("Hai bên, 32 quân, một con sông. Đấu với máy hoặc với người ngồi cạnh.", "Two sides, 32 pieces, one river. Play the computer or the person next to you.")),
        h("span", { class: "go" }, t("Vào bàn cờ", "Open the board")))),
    h("a", { class: "half half-cards", href: "#tam-cuc" },
      h("div", { class: "art", "aria-hidden": "true" }, [[0, 0], [1, 0], [2, 0], [3, 1], [4, 1], [5, 1], [6, 0]].map(([c, r], i) => leaf(c, r, i - 3))),
      h("div", { class: "half-text" }, h("h2", {}, t("Tam cúc", "Tam cuc")),
        h("p", {}, t("Bốn nhà, 32 lá, tám lượt. Giữ đôi Tốt đen tới lượt chót để chưng.", "Four players, 32 cards, eight tricks. Save a black Soldier pair for the last one.")),
        h("span", { class: "go" }, t("Vào chiếu", "Take a seat")))),
    h("div", { class: "home-tools" }, langs, soundButton())));
  document.title = t("Cờ tướng & Tam cúc", "Chinese chess & Tam cuc");
  playMusic(null);
}

function route() {
  leave?.(); leave = null;
  const at = location.hash.slice(1);
  if (at === "co-tuong") leave = mountChess(app);
  else if (at === "tam-cuc") leave = mountTamCuc(app);
  else home();
  scrollTo(0, 0);
}
addEventListener("hashchange", route);
route();
