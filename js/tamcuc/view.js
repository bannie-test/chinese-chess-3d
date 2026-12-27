import { h, t, pick, store, sfx, playMusic, button, soundButton, backLink, dialog, choice, skinPicker, iconButton } from "../ui.js";
import { CARD_SKINS, asset, byId } from "../skins.js";
import { Deal, TYPE, IS_RED, chungLevel, settle, viewOf } from "./engine.js";
import { choose } from "./ai.js";

const RANKS = [["Tướng", "General"], ["Sĩ", "Advisor"], ["Tượng", "Elephant"], ["Xe", "Chariot"], ["Pháo", "Cannon"], ["Mã", "Horse"], ["Tốt", "Soldier"]];
const cardName = (c) => (c == null ? t("Lá úp", "Face-down card") : `${pick(RANKS[TYPE[c]])} ${IS_RED[c] ? t("đỏ", "red") : t("đen", "black")}`);
const BOTS = [null, "Cô Ba", "Ông đồ", "Bà cụ"];
const seatName = (s) => (s ? BOTS[s] : t("Bạn", "You"));
const calm = matchMedia("(prefers-reduced-motion: reduce)");
const wait = (ms) => new Promise((r) => setTimeout(r, ms));

export function mountTamCuc(app) {
  let deal = null, chosen = new Set(), skin, alive = true, run = 0, showing = null, fresh = false, hinted = false;
  let level = store.get("tamcuc.level", "medium"), session = store.get("tamcuc.session", { totals: [0, 0, 0, 0], deals: 0, leader: -1 });

  const seats = h("div", { class: "seats" }), hand = h("div", { class: "hand", role: "group", "aria-label": t("Bài trên tay", "Your hand") });
  const status = h("p", { class: "status", role: "status" }), actions = h("div", { class: "actions" });
  const page = h("main", { class: "tamcuc" },
    h("div", { class: "bar" }, backLink(), h("h1", {}, t("Tam cúc", "Tam cuc")),
      h("div", { class: "actions" }, iconButton("skins", t("Đổi bộ bài", "Change deck"), chooseSkin, "tool"), iconButton("book", t("Luật chơi", "Rules"), rules, "tool"), iconButton("fresh", t("Chiếu mới", "New table"), setup, "tool"), soundButton())),
    seats, h("div", { class: "prompt" }, status, actions), hand);
  app.replaceChildren(page);

  function applySkin(s) { skin = s; store.set("tamcuc.skin", s.id); page.style.setProperty("--cards", `url("${asset(`cards/${s.id}.webp`)}")`); }
  /** Lá bài: số lá, hoặc null là mặt lưng. */
  const at = (c) => (c == null ? "100% 0%" : `${(TYPE[c] / 7) * 100}% ${IS_RED[c] ? 0 : 100}%`);
  const card = (c, tag = "i", attrs = {}) => h(tag, { class: "card", ...attrs, style: { "background-position": at(c), ...attrs.style } });

  function drawSeats() {
    const plays = showing ? showing.plays : deal.plays, best = showing ? plays.findIndex((p) => p.seat === showing.winner) : deal.best;
    seats.replaceChildren(...[0, 1, 2, 3].map((s) => {
      const i = plays.findIndex((p) => p.seat === s), p = plays[i], n = deal.hands[s].length, turn = !showing && deal.turn === s;
      const cards = p ? p.cards.map((c) => (p.down && s !== 0 ? null : c)) : [];
      return h("section", { class: `seat${turn ? " turn" : ""}${p && i === best ? " best" : ""}`, "aria-label": seatName(s) },
        h("div", { class: "backs", "aria-hidden": "true", style: { "--n": Math.max(n, 1) } }, s ? Array.from({ length: n }, () => card(null)) : null),
        h("div", { class: "who" }, h("strong", {}, seatName(s)), h("span", {}, t(`ăn ${deal.tricks[s]}`, `won ${deal.tricks[s]}`))),
        h("div", { class: `laid${p?.down ? " down" : ""}${i === plays.length - 1 && !showing ? " new" : ""}`, style: { "--n": Math.max(cards.length, 1) } },
          cards.map((c) => card(c, "i", { role: "img", "aria-label": p.down ? t(`${cardName(c)}, úp`, `${cardName(c)}, folded`) : cardName(c) }))),
        h("p", { class: "tag" }, p ? (i === best ? (showing ? t("Ăn lượt này", "Takes the trick") : t("Đang ăn", "Winning")) : p.down ? t("Úp bài", "Folded") : t("Bị chặn", "Beaten")) : turn ? (s ? t("Đang nghĩ…", "Thinking…") : t("Tới lượt", "Your turn")) : ""));
    }));
  }

  function drawHand() {
    const focused = hand.contains(document.activeElement) ? [...hand.children].indexOf(document.activeElement) : -1;
    hand.replaceChildren(...deal.hands[0].map((c, i) => card(c, "button", {
      type: "button", "aria-label": cardName(c), "aria-pressed": String(chosen.has(c)),
      class: `card${fresh ? " dealt" : ""}`, style: { "--i": i },
      onclick: () => { if (chosen.has(c)) chosen.delete(c); else chosen.add(c); hinted = false; sfx("CardPick", 0.5); drawHand(); drawPrompt(); },
    })));
    fresh = false; // chỉ chạy hoạt ảnh chia bài một lần
    if (focused >= 0) hand.children[Math.min(focused, hand.children.length - 1)]?.focus();
  }

  function drawPrompt() {
    actions.replaceChildren();
    if (showing) { status.textContent = t(`${seatName(showing.winner)} ăn lượt ${deal.history.length}.`, `${seatName(showing.winner)} ${showing.winner ? "takes" : "take"} trick ${deal.history.length}.`); return; }
    if (deal.over) { status.textContent = t("Hết ván.", "Deal over."); return; }
    if (deal.turn !== 0) { status.textContent = t(`Chờ ${seatName(deal.turn)} ra bài…`, `Waiting for ${seatName(deal.turn)}…`); return; }
    const cards = [...chosen], lead = !deal.plays.length, why = deal.problem(0, cards), foldable = !lead && !deal.problem(0, cards, { down: true });
    const chung = lead && deal.canChung(0);
    const say = {
      cards: lead ? t("Bạn dẫn lượt: chọn một lá, một đôi hoặc một bộ.", "You lead: choose a single, a pair or a set.") : t(`Chọn ${deal.need} lá để chặn hoặc úp.`, `Choose ${deal.need} card${deal.need > 1 ? "s" : ""} to beat it or fold.`),
      count: t(`Cần đúng ${deal.need} lá, đang chọn ${cards.length}.`, `You need exactly ${deal.need}, ${cards.length} chosen.`),
      combo: lead ? t("Các lá này chưa thành bộ.", "These cards don't make a set.") : t("Các lá này không thành bộ, chỉ úp được.", "These cards don't make a set. You can only fold them."),
      weak: t("Chưa đủ mạnh để chặn, chỉ úp được.", "Not strong enough. You can only fold them."),
    };
    status.textContent = why ? say[why] : hinted ? t("Gợi ý: đánh các lá này.", "Hint: play these cards.") : lead ? (chung ? t("Lượt chót: chưng nếu tin là không ai đè được.", "Last trick: call chưng if you think nobody can beat it.") : t("Được, đánh thôi.", "Good to play.")) : t("Chặn được.", "This beats it.");
    if (hinted && why && foldable) status.textContent = t("Gợi ý: úp các lá này.", "Hint: fold these cards.");
    actions.append(button(t("Đánh", "Play"), () => submit({}), "primary", { disabled: !!why }));
    if (!lead) actions.append(button(t("Úp bài", "Fold"), () => submit({ down: true }), "", { disabled: !foldable }));
    if (chung) actions.append(button(t(`Chưng! (mức ${chungLevel(deal.hands[0])})`, `Chưng! (stake ${chungLevel(deal.hands[0])})`), () => { chosen = new Set(deal.hands[0]); submit({ chung: true }); }, "call"));
    actions.append(button(t("Gợi ý", "Hint"), suggest));
  }
  function draw() { drawSeats(); drawHand(); drawPrompt(); }

  function suggest() {
    const m = choose(viewOf(deal, 0), "hard");
    chosen = new Set(m.cards); hinted = true;
    drawHand(); drawPrompt();
  }
  function submit(how) { const cards = [...chosen]; chosen = new Set(); hinted = false; fresh = false; act(0, cards, how); }

  async function act(seat, cards, how) {
    const mine = run, done = deal.play(seat, cards, how);
    if (how.chung) sfx("ChungCall"); else sfx(how.down ? "CardFaceDown" : "CardPlace", 0.7);
    if (done) {
      showing = done; draw();
      sfx(done.winner === 0 ? "TrickWon" : "TrickLost", 0.4);
      await wait(calm.matches ? 1800 : 1500);
      if (mine !== run) return;
      seats.classList.add("clearing");
      await wait(calm.matches ? 0 : 220);
      if (mine !== run) return;
      seats.classList.remove("clearing"); showing = null;
    }
    advance();
  }
  async function advance() {
    draw();
    if (deal.over) return finish();
    const seat = deal.turn;
    if (seat === 0) {
      // Chỉ còn đúng số lá phải ra khi không dẫn: chọn sẵn giúp người chơi.
      if (deal.plays.length && deal.hands[0].length === deal.need) { chosen = new Set(deal.hands[0]); drawHand(); drawPrompt(); }
      return;
    }
    const mine = run;
    await wait(750);
    if (mine !== run) return;
    const m = choose(viewOf(deal, seat), level);
    act(seat, m.cards, m);
  }

  function start() {
    run++; showing = null; chosen = new Set(); hinted = false; fresh = true;
    deal = Deal.start(Math.random, session.leader < 0 ? Math.floor(Math.random() * 4) : session.leader);
    sfx("CardShuffle", 0.5);
    advance();
  }

  function finish() {
    const mine = run, { totals, ledger } = settle(deal), top = Math.max(...totals);
    session = { totals: session.totals.map((v, i) => v + totals[i]), deals: session.deals + 1, leader: totals.indexOf(top) };
    store.set("tamcuc.session", session);
    const c = deal.chung;
    sfx(c ? (c.beatenBy < 0 ? "ChungSuccess" : "ChungBeaten") : totals[0] >= 0 ? "DealWin" : "DealLose");
    const sign = (n) => (n > 0 ? "+" + n : n < 0 ? "−" + -n : "0"), sum = (why, s) => ledger.reduce((a, l) => (why.includes(l.why) ? a + (l.to === s ? l.points : l.from === s ? -l.points : 0) : a), 0);
    const head = totals[0] > 0 ? t(`Bạn lãi ${totals[0]} điểm`, `You gain ${totals[0]} points`) : totals[0] < 0 ? t(`Bạn mất ${-totals[0]} điểm`, `You lose ${-totals[0]} points`) : t("Bạn hoà vốn", "You break even");
    dialog(head, (close) => [
      c && h("p", { class: "big" }, c.beatenBy < 0 ? t(`${seatName(c.seat)} chưng thành công, mức ${c.level}.`, `${seatName(c.seat)} called chưng and made it, stake ${c.level}.`) : t(`${seatName(c.seat)} chưng nhưng bị ${seatName(c.beatenBy)} đè.`, `${seatName(c.seat)} called chưng and lost to ${seatName(c.beatenBy)}.`)),
      h("div", { class: "table-scroll" }, h("table", {}, h("thead", {}, h("tr", {}, ["", t("Lượt ăn", "Tricks"), t("Điểm lượt", "Trick points"), t("Móm", "Shutout"), "Chưng", t("Ván này", "This deal"), t("Cả chiếu", "Total")].map((x) => h("th", { scope: "col" }, x)))),
        h("tbody", {}, [0, 1, 2, 3].map((s) => h("tr", { class: totals[s] === top ? "top" : "" }, h("th", { scope: "row" }, seatName(s)), h("td", {}, deal.tricks[s]),
          h("td", {}, sign(sum(["tricks"], s))), h("td", {}, sign(sum(["mom"], s))), h("td", {}, sign(sum(["chung", "chung-lost"], s))), h("td", {}, h("strong", {}, sign(totals[s]))), h("td", {}, sign(session.totals[s]))))))),
      h("p", {}, t(`Ván ${session.deals}. ${seatName(session.leader)} được nhiều điểm nhất nên dẫn ván sau.`, `Deal ${session.deals}. ${seatName(session.leader)} scored highest and ${session.leader ? "leads" : "lead"} the next one.`)),
      h("div", { class: "actions" }, button(t("Chia ván mới", "Deal again"), () => close(), "primary")),
    ], "wide").then(() => { if (alive && mine === run) start(); });
  }

  function setup() {
    let next = level;
    dialog(t("Chiếu mới", "New table"), (close) => h("div", { class: "stack" },
      choice(t("Ba nhà kia chơi", "The other three play"), "level", [["easy", t("Dễ", "Easy")], ["medium", t("Vừa", "Medium")], ["hard", t("Khó", "Hard")]], level, (v) => { next = v; }),
      h("p", {}, t("Điểm cả chiếu tính lại từ 0.", "Session scores go back to 0.")),
      h("div", { class: "actions" }, button(t("Chia bài", "Deal"), () => close(true), "primary")))).then((ok) => {
      if (!alive) return;
      if (ok) { level = next; store.set("tamcuc.level", level); session = { totals: [0, 0, 0, 0], deals: 0, leader: -1 }; store.set("tamcuc.session", session); start(); }
    });
  }
  function chooseSkin() {
    skinPicker(t("Bộ bài", "Decks"), CARD_SKINS, skin.id, (s) => {
      const i = CARD_SKINS.indexOf(s);
      return h("i", { class: "cover", style: { "background-image": `url("${asset("cards/covers.webp")}")`, "background-position": `${((i % 7) / 6) * 100}% ${Math.floor(i / 7) * 50}%` } });
    }, applySkin);
  }
  function rules() {
    const row = (name, cards, text) => [h("dt", {}, name), h("dd", {}, h("span", { class: "mini" }, cards.map((c) => card(c))), text)];
    dialog(t("Luật Tam cúc", "How to play"), () => h("div", { class: "prose" },
      h("p", {}, t("Bốn nhà, mỗi nhà 8 lá. Người dẫn ra một bộ; ba nhà còn lại chặn bằng bộ cùng kiểu mạnh hơn, hoặc úp đúng số lá đó. Ai có bộ mạnh nhất thì ăn lượt và dẫn lượt sau.", "Four players hold 8 cards each. The leader plays a set. The others beat it with a stronger set of the same kind, or fold the same number of cards. The strongest set takes the trick and leads next.")),
      h("p", {}, t("Thứ bậc: Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt. Cùng bậc thì đỏ hơn đen. Hai lá giống hệt không chặn nhau.", "Ranking: General, Advisor, Elephant, Chariot, Cannon, Horse, Soldier. Red beats black at the same rank. Identical cards don't beat each other.")),
      h("dl", {},
        row(t("Đôi", "Pair"), [5, 6], t("Hai lá cùng quân, cùng màu.", "Two of the same piece and colour.")),
        row(t("Bộ ba", "Trio"), [0, 1, 3], t("Tướng, Sĩ, Tượng cùng màu.", "General, Advisor, Elephant in one colour.")),
        row(t("Bộ ba", "Trio"), [21, 23, 25], t("Xe, Pháo, Mã cùng màu. Thua mọi bộ Tướng, Sĩ, Tượng.", "Chariot, Cannon, Horse in one colour. Loses to any General trio.")),
        row(t("Tứ tử, ngũ tử", "Four, five"), [27, 28, 29, 30], t("Bốn hoặc năm Tốt cùng màu.", "Four or five Soldiers in one colour."))),
      h("h3", {}, "Chưng"),
      h("p", {}, t("Dẫn lượt chót bằng đôi Xe trở xuống hoặc Xe, Pháo, Mã thì được gọi chưng. Không ai đè được: cả ba nhà trả bạn theo mức chưng. Bị đè: bạn đền người đè gấp ba. Đôi càng yếu mức càng cao, đôi Tốt đen cao nhất là 8.", "Lead the last trick with a pair of Chariots or lower, or with Chariot, Cannon, Horse, and you may call chưng. If nobody beats it, all three pay you the stake. If someone does, you pay them triple. Weaker pairs carry higher stakes, up to 8 for black Soldiers.")),
      h("h3", {}, t("Tính điểm", "Scoring")),
      h("p", {}, t("Với từng nhà, ai ăn ít lượt hơn trả phần chênh lệch. Không ăn lượt nào là móm, trả thêm 2 điểm cho mỗi nhà có ăn.", "Between each two players, the one with fewer tricks pays the difference. Taking none costs 2 extra points to every player who took one."))), "wide");
  }

  applySkin(byId(CARD_SKINS, store.get("tamcuc.skin", "son_mai")));
  document.title = t("Tam cúc", "Tam cuc");
  playMusic("tamcuc");
  start();
  return () => { alive = false; run++; };
}
