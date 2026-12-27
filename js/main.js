import { h, t, getLang, setLang, soundButton, playMusic, store } from "./ui.js";
import { CHESS_SKINS, CARD_SKINS, asset, byId } from "./skins.js";
import { mountChess } from "./chess/view.js";
import { mountTamCuc } from "./tamcuc/view.js";

const app = document.querySelector("#app");
let leave = null;

// Hình Tết vẽ cùng nét mực với bộ hình Đông Hồ: đèn lồng, bánh chưng, cánh hoa.
const LANTERN = `<svg viewBox="0 0 100 190"><g stroke="#211B18" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"><path d="M50 0v26" fill="none"/><ellipse cx="50" cy="70" rx="44" ry="42" fill="#D8432B"/><path d="M50 28c-26 14-26 70 0 84M50 28c26 14 26 70 0 84M50 28v84" fill="none" stroke-width="2.5"/><path d="M32 22h36v12H32zM32 106h36v12H32z" fill="#EDB53A"/><path d="M40 118v50M50 118v62M60 118v50" fill="none" stroke="#EDB53A" stroke-width="5"/></g></svg>`;
const CAKE = `<svg viewBox="0 0 170 130"><g stroke="#211B18" stroke-width="4" stroke-linejoin="round"><path d="M8 48L72 14l90 24-62 42z" fill="#5C9A5F"/><path d="M8 48l92 32v44L10 88z" fill="#3E7A4B"/><path d="M100 80l62-42v42l-62 44z" fill="#2F6440"/></g><g fill="none" stroke="#F3E6C6" stroke-width="5"><path d="M38 32l92 28v42M54 64v40M103 22L40 59v40M131 60"/><path d="M72 23l91 30M8 66l92 34 62-43"/></g></svg>`;
const PETAL = `<svg viewBox="-12 -12 24 24"><g fill="currentColor" stroke="#211B18" stroke-width="1">${[0, 72, 144, 216, 288].map((a) => `<ellipse cx="0" cy="-6" rx="4" ry="5.2" transform="rotate(${a})"/>`).join("")}</g><circle r="2" fill="#211B18"/></svg>`;
const drawing = (svg, cls, style) => { const el = h("i", { class: cls, "aria-hidden": "true", style }); el.innerHTML = svg; return el; };
const tet = (name, cls) => h("img", { class: cls, src: asset(`tet/${name}.webp`), alt: "", "aria-hidden": "true" });

function home() {
  const chessSkin = byId(CHESS_SKINS, store.get("chess.skin", "dong_ho")), cardSkin = byId(CARD_SKINS, store.get("tamcuc.skin", "son_mai"));
  const pieces = `url("${asset(`chess/${chessSkin.id}/pieces.webp`)}")`, cards = `url("${asset(`cards/${cardSkin.id}.webp`)}")`;
  const disc = (col, row, cls) => h("i", { class: "disc " + cls, style: { "background-image": pieces, "background-position": `${(col / 6) * 100}% ${row * 100}%` } });
  const leaf = (col, row, i) => h("i", { class: "leaf", style: { "background-image": cards, "background-position": `${(col / 7) * 100}% ${row * 100}%`, "--i": i } });
  const langs = h("div", { class: "langs", role: "group", "aria-label": "Ngôn ngữ / Language" }, [["vi", "Tiếng Việt"], ["en", "English"]].map(([l, name]) =>
    h("button", { type: "button", lang: l, "aria-pressed": String(getLang() === l), onclick: () => { setLang(l); route(); } }, name)));
  const print = (href, cls, art, name, text, go) => h("a", { class: "print " + cls, href },
    h("div", { class: "scene", "aria-hidden": "true" }, art),
    h("div", { class: "print-text" }, h("h2", {}, name), h("p", {}, text), h("span", { class: "go" }, go)));
  app.replaceChildren(h("main", { class: "home" },
    h("div", { class: "petals", "aria-hidden": "true" }, Array.from({ length: 14 }, (_, i) => drawing(PETAL, "petal", {
      left: `${(i * 37 + 5) % 100}%`, color: i % 3 ? "#F2A3A0" : "#F2C14B", "--s": `${14 + (i * 5) % 12}px`, "--t": `${11 + (i * 3) % 9}s`, "--d": `${-i * 1.7}s`, "--x": `${(i % 2 ? 1 : -1) * (30 + (i * 13) % 60)}px`,
    }))),
    h("div", { class: "drum", "aria-hidden": "true", style: { "--drum": `url("${asset("tet/drum.webp")}")` } }),
    tet("dao_branch", "branch dao"), tet("mai_branch", "branch mai"),
    h("div", { class: "home-tools" }, langs, soundButton()),
    h("header", { class: "home-head" },
      drawing(LANTERN, "lantern"),
      h("div", {}, h("h1", {}, t("Chơi xuân", "Tết games")), h("p", {}, t("Mở chiếu, bày bàn, vui Tết cùng cả nhà.", "Roll out the mat, set the board, welcome the new year."))),
      drawing(LANTERN, "lantern late")),
    h("div", { class: "stall" },
      tet("couplet_left", "couplet"),
      print("#co-tuong", "print-chess", [disc(4, 1, "d3"), disc(0, 1, "d2"), disc(0, 0, "d1"), disc(3, 0, "d4")],
        t("Cờ tướng", "Chinese chess"), t("Đấu với máy hoặc với người ngồi cạnh.", "Play the computer or the person next to you."), t("Vào bàn cờ", "Open the board")),
      print("#tam-cuc", "print-cards", [[0, 0], [1, 0], [2, 0], [3, 1], [4, 1], [5, 1], [6, 0]].map(([c, r], i) => leaf(c, r, i - 3)),
        t("Tam cúc", "Tam cuc"), t("Bốn nhà, 32 lá, giữ đôi Tốt để chưng.", "Four players, 32 cards, one last pair."), t("Vào chiếu", "Take a seat")),
      tet("couplet_right", "couplet")),
    h("div", { class: "ground", "aria-hidden": "true" }, tet("dao_vase", "vase"), drawing(CAKE, "cake"), drawing(CAKE, "cake two"), tet("mai_pot", "pot"))));
  document.title = t("Cờ tướng & Tam cúc", "Chinese chess & Tam cuc");
  playMusic("menu");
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
