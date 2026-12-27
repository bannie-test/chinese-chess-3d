import { h, t, pick, store, sfx, playMusic, button, soundButton, backLink, dialog, choice, skinPicker, iconButton, buzz, preload } from "../ui.js";
import { CHESS_SKINS, asset, byId } from "../skins.js";
import { Game, RED, BLACK, fromOf, toOf, encode, rowOf, colOf } from "./engine.js";

const NAMES = [null, ["Tướng", "General"], ["Sĩ", "Advisor"], ["Tượng", "Elephant"], ["Mã", "Horse"], ["Xe", "Chariot"], ["Pháo", "Cannon"], ["Tốt", "Soldier"]];
const sideName = (s) => (s === RED ? t("Đỏ", "Red") : t("Đen", "Black"));
const pieceName = (v) => (v ? `${pick(NAMES[Math.abs(v)])} ${sideName(Math.sign(v)).toLowerCase()}` : t("trống", "empty"));

/** Máy nghĩ trong Web Worker; nơi nào chặn worker thì tính thẳng trên trang. */
function createBrain() {
  let worker = null, id = 0, pending = null;
  const direct = async (msg) => { const { search } = await import("./ai.js"); await new Promise((r) => setTimeout(r, 30)); return search(msg.fen, msg.keys, msg.level); };
  const settle = (v) => { const p = pending; pending = null; p?.resolve(v); };
  const start = () => {
    try {
      worker = new Worker(new URL("./worker.js", import.meta.url), { type: "module" });
      worker.onmessage = ({ data }) => { if (pending && data.id === pending.msg.id) settle(data); };
      worker.onerror = () => { worker = false; if (pending) direct(pending.msg).then(settle); };
    } catch { worker = false; }
  };
  return {
    think(fen, keys, level) {
      if (worker === null) start();
      const msg = { id: ++id, fen, keys, level };
      if (!worker) return direct(msg);
      return new Promise((resolve) => { pending = { msg, resolve }; worker.postMessage(msg); });
    },
    /** Bỏ lượt nghĩ đang dở. */
    cancel() { if (!pending) return; pending = null; if (worker) { worker.terminate(); worker = null; } },
    close() { pending = null; if (worker) worker.terminate(); },
  };
}

const RESULTS = {
  checkmate: ["Chiếu bí.", "Checkmate."], stalemate: ["Hết nước đi.", "No legal moves left."], resign: ["Đối phương xin thua.", "Resignation."],
  perpetual: ["Bên kia chiếu dai nên bị xử thua.", "The other side lost by perpetual check."],
  repetition: ["Thế cờ lặp lại ba lần.", "The same position came up three times."],
  sixty: ["60 nước mỗi bên không ăn quân.", "60 moves each without a capture."], material: ["Hai bên hết quân tấn công.", "Neither side has attacking pieces left."],
};

export function mountChess(app) {
  let opts = store.get("chess.opts", { mode: "bot", level: "medium", side: RED });
  let game = new Game(), skin, selected = -1, targets = [], hint = null, thinking = false, epoch = 0, focusAt = 85, alive = true;
  const brain = createBrain();
  const els = new Map(); // ô -> phần tử quân cờ

  const piecesLayer = h("div", { class: "pieces", "aria-hidden": "true" }), marks = h("div", { class: "marks", "aria-hidden": "true" });
  const cells = Array.from({ length: 90 }, (_, s) => h("button", { type: "button", class: "cell", tabindex: "-1", onclick: () => tap(s), onkeydown: (e) => onKey(e, s) }));
  const grid = h("div", { class: "cells", role: "group", "aria-label": t("Bàn cờ, dùng phím mũi tên để di chuyển", "Board, use the arrow keys to move") }, cells);
  const board = h("div", { class: "board" }, marks, piecesLayer, grid);
  const status = h("p", { class: "status", role: "status" });
  const moves = h("ol", { class: "moves", tabindex: "0", "aria-label": t("Biên bản ván cờ", "Move record") });
  const lost = { [RED]: h("div", { class: "lost" }), [BLACK]: h("div", { class: "lost" }) };
  const title = h("p", { class: "skin-title" });
  const undoBtn = iconButton("undo", t("Đi lại", "Undo"), undo), hintBtn = iconButton("hint", t("Gợi ý", "Hint"), askHint), resignBtn = iconButton("flag", t("Xin thua", "Resign"), resign);

  const page = h("main", { class: "chess" },
    h("div", { class: "board-wrap" }, board),
    h("section", { class: "panel" },
      h("div", { class: "bar" }, backLink(), h("h1", {}, t("Cờ tướng", "Chinese chess")),
        iconButton("skins", t("Đổi bộ cờ", "Change set"), chooseSkin, "tool compact"), iconButton("book", t("Luật chơi", "Rules"), rules, "tool compact"), soundButton()),
      status, lost[RED], lost[BLACK],
      h("div", { class: "actions controls" }, undoBtn, hintBtn, resignBtn, iconButton("fresh", t("Ván mới", "New game"), setup, "primary")),
      moves,
      h("div", { class: "foot" }, title, h("div", { class: "actions" }, iconButton("skins", t("Đổi bộ cờ", "Change set"), chooseSkin), iconButton("book", t("Luật chơi", "Rules"), rules)))));
  app.replaceChildren(page);

  const flipped = () => opts.mode === "bot" && opts.side === BLACK;
  const view = (s) => (flipped() ? 89 - s : s);
  const place = (el, s) => { const v = view(s); el.style.left = `${10 + colOf(v) * 10}%`; el.style.top = `${((rowOf(v) + 1) / 11) * 100}%`; };
  const human = (side) => opts.mode === "two" || side === opts.side;

  function applySkin(s) {
    skin = s; store.set("chess.skin", s.id);
    for (const [k, v] of [["--ground", s.ground], ["--ink", s.ink], ["--pieces", `url("${asset(`chess/${s.id}/pieces.webp`)}")`], ["--board", `url("${asset(`chess/${s.id}/board.webp`)}")`]]) page.style.setProperty(k, v);
    title.replaceChildren(h("strong", {}, pick(s.name)), h("span", {}, pick(s.note)));
  }
  const face = (v) => h("i", { class: "piece", style: { "background-position": `${((Math.abs(v) - 1) / 6) * 100}% ${v > 0 ? 0 : 100}%` } });

  function layPieces() {
    piecesLayer.replaceChildren(); els.clear();
    // Màn hẹp: quân mỗi bên ăn được nằm sát phía bên đó, một hàng trên và một hàng dưới bàn.
    lost[flipped() ? BLACK : RED].dataset.at = "top"; lost[flipped() ? RED : BLACK].dataset.at = "bottom";
    game.pos.board.forEach((v, s) => { if (v) { const el = face(v); place(el, s); els.set(s, el); piecesLayer.append(el); } });
    cells.forEach((c, s) => place(c, s));
  }

  function refresh() {
    const last = game.log.at(-1), side = game.side;
    marks.replaceChildren();
    const mark = (s, cls) => { const m = h("i", { class: "mark " + cls }); place(m, s); marks.append(m); };
    if (last) { mark(fromOf(last.move), "from"); mark(toOf(last.move), "to"); }
    if (last?.check || game.result?.reason === "checkmate") mark(game.pos.kings[side], "check");
    if (selected >= 0) mark(selected, "sel");
    for (const s of targets) mark(s, game.pos.board[s] ? "take" : "dot");
    if (hint) { mark(fromOf(hint), "hint"); mark(toOf(hint), "hint"); }

    cells.forEach((c, s) => {
      c.tabIndex = s === focusAt ? 0 : -1;
      c.setAttribute("aria-label", `${t("cột", "file")} ${colOf(s) + 1}, ${t("hàng", "rank")} ${10 - rowOf(s)}: ${pieceName(game.pos.board[s])}${targets.includes(s) ? t(", đi được", ", can move here") : ""}`);
      c.setAttribute("aria-pressed", String(s === selected));
    });

    const over = game.result, check = last?.check ? t("Chiếu tướng! ", "Check! ") : "";
    status.textContent = over ? outcome() : thinking ? t(`${check}Máy đang nghĩ…`, `${check}The computer is thinking…`)
      : opts.mode === "two" ? t(`${check}Lượt bên ${sideName(side)}`, `${check}${sideName(side)} to move`)
      : t(`${check}Lượt bạn, quân ${sideName(side)}`, `${check}Your move, ${sideName(side)}`);
    for (const s of [RED, BLACK]) {
      const gone = game.log.filter((e) => e.captured && Math.sign(e.captured) === s).map((e) => e.captured).sort((a, b) => Math.abs(b) - Math.abs(a));
      lost[s].replaceChildren(h("span", {}, t(`Quân ${sideName(s)} đã mất`, `${sideName(s)} lost`)), h("span", { class: "lost-row" }, gone.length ? gone.map(face) : "0"));
      lost[s].setAttribute("aria-label", gone.map(pieceName).join(", "));
    }
    const rows = [];
    for (let i = 0; i < game.log.length; i += 2) rows.push(h("li", {}, h("span", {}, game.log[i].note), h("span", {}, game.log[i + 1]?.note || "")));
    moves.replaceChildren(...(rows.length ? rows : [h("li", { class: "empty" }, t("Nước đi sẽ ghi ở đây, ví dụ P2-5.", "Moves appear here, for example P2-5."))]));
    moves.scrollTop = moves.scrollHeight; moves.scrollLeft = moves.scrollWidth;
    undoBtn.disabled = !game.log.some((e) => human(e.side));
    hintBtn.disabled = resignBtn.disabled = !!over || thinking;
  }

  function outcome() {
    const { winner, reason } = game.result, why = reason === "resign" && opts.mode === "bot" ? t("Bạn xin thua.", "You resigned.") : pick(RESULTS[reason]);
    if (!winner) return `${t("Hoà cờ.", "Draw.")} ${why}`;
    const who = opts.mode === "bot" ? (winner === opts.side ? t("Bạn thắng!", "You win!") : t("Máy thắng.", "The computer wins.")) : t(`${sideName(winner)} thắng!`, `${sideName(winner)} wins!`);
    return `${who} ${why}`;
  }

  const save = () => store.set("chess.game", { opts, moves: game.log.map((e) => e.move), resigned: game.result?.reason === "resign" ? game.result.winner : 0 });

  function commit(m) {
    const e = game.play(m), from = fromOf(m), to = toOf(m), el = els.get(from), hit = els.get(to);
    if (hit) { hit.classList.add("gone"); setTimeout(() => hit.remove(), 260); }
    els.delete(from); els.set(to, el); piecesLayer.append(el);
    el.getBoundingClientRect(); // để trình duyệt nhận vị trí cũ trước khi trượt
    place(el, to);
    selected = -1; targets = []; hint = null;
    // Tiếng dằn quân rơi đúng lúc quân trượt tới ô; tiếng ăn quân đã có sẵn đoạn vút 0,17 giây ở đầu.
    const against = opts.mode === "bot" && e.side !== opts.side;
    if (e.captured) { sfx(against ? "PieceCaptured" : "PieceCapture", 0.85, 0.03); setTimeout(() => buzz(against ? [30, 40, 30] : 35), 180); }
    else setTimeout(() => sfx("PieceMove", 0.75, 0.05), 170);
    if (e.check && !game.result) setTimeout(() => { sfx(against ? "CheckReceived" : "CheckGiven", 0.7); buzz([20, 60, 40]); }, 430);
    save();
    if (game.result) finish(); else next();
  }

  async function next() {
    if (game.result || human(game.side)) return refresh();
    const mine = ++epoch;
    thinking = true; refresh();
    const [answer] = await Promise.all([brain.think(game.pos.fen(), game.keys, opts.level), new Promise((r) => setTimeout(r, 450))]);
    if (!alive || mine !== epoch) return;
    thinking = false;
    commit(answer.move);
  }
  function stopThinking() { epoch++; thinking = false; brain.cancel(); }

  function tap(s) {
    focusAt = s;
    if (game.result || thinking || !human(game.side)) return refresh();
    const v = game.pos.board[s];
    if (targets.includes(s)) return commit(encode(selected, s));
    hint = null;
    if (v * game.side > 0 && s !== selected) {
      selected = s; targets = game.legal().filter((m) => fromOf(m) === s).map(toOf);
      sfx("PiecePick", 0.6, 0.05);
    } else { selected = -1; targets = []; }
    refresh();
  }
  function onKey(e, s) {
    const step = { ArrowUp: -9, ArrowDown: 9, ArrowLeft: -1, ArrowRight: 1 }[e.key];
    if (e.key === "Escape") { selected = -1; targets = []; return refresh(); }
    if (!step) return;
    e.preventDefault();
    const v = view(s), n = v + step;
    if (n < 0 || n > 89 || (Math.abs(step) === 1 && rowOf(n) !== rowOf(v))) return;
    cells[s].tabIndex = -1; focusAt = view(n);
    cells[focusAt].tabIndex = 0; cells[focusAt].focus();
  }

  function undo() {
    stopThinking();
    do game.undo(); while (game.log.length && !human(game.side));
    selected = -1; targets = []; hint = null;
    save(); layPieces();
    next();
  }
  async function askHint() {
    const mine = ++epoch;
    thinking = true; refresh(); status.textContent = t("Đang tìm nước hay…", "Looking for a good move…");
    const r = await brain.think(game.pos.fen(), game.keys, "medium");
    if (!alive || mine !== epoch) return;
    thinking = false; hint = r.move; selected = -1; targets = [];
    refresh();
  }
  async function resign() {
    const ok = await dialog(t("Xin thua ván này?", "Resign this game?"), (close) => h("div", { class: "actions" }, button(t("Xin thua", "Resign"), () => close(true), "primary"), button(t("Chơi tiếp", "Keep playing"), () => close())));
    if (!ok || !alive || game.result) return;
    stopThinking(); game.resign(game.side); save(); finish();
  }

  function finish() {
    refresh();
    const w = game.result.winner;
    sfx(!w ? "GameDraw" : opts.mode === "bot" && w !== opts.side ? "GameLose" : "GameWin");
    setTimeout(() => {
      if (!alive || !game.result) return;
      dialog(t("Hết ván", "Game over"), (close) => [h("p", { class: "big" }, outcome()),
        h("div", { class: "actions" }, button(t("Ván mới", "New game"), () => { close(); setup(); }, "primary"), button(t("Xem lại bàn cờ", "Look at the board"), () => close()))]);
    }, 700);
  }

  function setup() {
    const draft = { ...opts };
    dialog(t("Ván mới", "New game"), (close) => {
      const extra = h("div", { class: "stack" },
        choice(t("Mức máy", "Computer level"), "level", [["easy", t("Dễ", "Easy")], ["medium", t("Vừa", "Medium")], ["hard", t("Khó", "Hard")]], draft.level, (v) => { draft.level = v; }),
        choice(t("Bạn cầm quân", "You play"), "side", [[RED, t("Đỏ, đi trước", "Red, moves first")], [BLACK, t("Đen", "Black")]], draft.side, (v) => { draft.side = v; }));
      extra.hidden = draft.mode === "two";
      return h("div", { class: "stack" },
        choice(t("Đối thủ", "Opponent"), "mode", [["bot", t("Máy", "Computer")], ["two", t("Hai người một máy", "Two players, one screen")]], draft.mode, (v) => { draft.mode = v; extra.hidden = v === "two"; }),
        extra, h("div", { class: "actions" }, button(t("Bắt đầu", "Start"), () => { close(); begin(draft); }, "primary")));
    });
  }
  function begin(next_) {
    stopThinking(); opts = next_; store.set("chess.opts", opts);
    game = new Game(); selected = -1; targets = []; hint = null; focusAt = flipped() ? 4 : 85;
    sfx("GameStart", 0.6);
    save(); layPieces(); next();
  }

  function chooseSkin() {
    skinPicker(t("Bộ cờ", "Chess sets"), CHESS_SKINS, skin.id, (s) => h("img", { src: asset(`chess/${s.id}/thumb.webp`), alt: "", width: 300, height: 330, loading: "lazy" }), applySkin);
  }
  function rules() {
    dialog(t("Luật cờ tướng", "How to play"), () => h("div", { class: "prose" },
      h("p", {}, t("Chiếu bí Tướng đối phương là thắng. Bên nào tới lượt mà hết nước đi cũng thua.", "Checkmate the enemy General to win. A side with no legal move also loses.")),
      h("dl", {}, [
        [1, t("Đi một ô ngang hoặc dọc, không ra khỏi cung. Hai Tướng không được nhìn thẳng nhau trên cùng một cột trống.", "One step straight, never leaving the palace. The two Generals may not face each other on an open file.")],
        [2, t("Đi chéo một ô trong cung.", "One step diagonally inside the palace.")],
        [3, t("Đi chéo đúng hai ô, không qua sông, bị cản nếu có quân ở giữa.", "Exactly two steps diagonally, never crossing the river, blocked by a piece in between.")],
        [4, t("Đi một ô thẳng rồi một ô chéo. Có quân sát bên theo hướng thẳng thì bị cản chân.", "One step straight, then one diagonally outward. A piece on that first step blocks it.")],
        [5, t("Đi ngang, dọc bao nhiêu ô cũng được.", "Any distance in a straight line.")],
        [6, t("Đi như Xe, nhưng muốn ăn phải nhảy qua đúng một quân làm ngòi.", "Moves like the Chariot, but captures by jumping exactly one piece.")],
        [7, t("Tiến một ô. Qua sông rồi được đi ngang. Không bao giờ lùi.", "One step forward. After crossing the river it may also step sideways. It never retreats.")],
      ].map(([p, text]) => [h("dt", {}, face(p), pick(NAMES[p])), h("dd", {}, text)])),
      h("p", {}, t("Thế cờ lặp ba lần là hoà, trừ khi một bên chiếu liên tục: bên chiếu dai thua. 60 nước mỗi bên không ăn quân cũng hoà.", "A position repeated three times is a draw, unless one side checked every time: that side loses. 60 moves each without a capture is also a draw."))), "wide");
  }

  applySkin(byId(CHESS_SKINS, store.get("chess.skin", "dong_ho")));
  document.title = t("Cờ tướng", "Chinese chess");
  playMusic("chess");
  preload(["PiecePick", "PieceMove", "PieceCapture", "PieceCaptured", "CheckGiven", "CheckReceived"]);
  const saved = store.get("chess.game", null);
  try {
    if (saved?.moves.length) {
      opts = saved.opts;
      for (const m of saved.moves) game.play(m);
      if (saved.resigned) game.resign(-saved.resigned);
    }
  } catch { game = new Game(); }
  if (flipped()) focusAt = 4;
  layPieces(); refresh();
  if (game.log.length) next(); else setup();
  return () => { alive = false; epoch++; brain.close(); };
}
