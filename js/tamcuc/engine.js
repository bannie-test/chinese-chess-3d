// Luật Tam cúc bốn người, 32 lá. Lá bài là số 0..31; TYPE và IS_RED cho biết mặt lá.
// Thứ tự loại trùng thứ tự cột trong ảnh bài: Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt.
const COUNTS = [1, 2, 2, 2, 2, 2, 5];
export const TYPE = [], IS_RED = [];
for (const red of [true, false]) COUNTS.forEach((n, t) => { for (let i = 0; i < n; i++) { TYPE.push(t); IS_RED.push(red); } });
export const DECK = TYPE.map((_, i) => i);

/** Sức của một lá: Tốt đen 0 ... Tướng đỏ 13. */
export const strength = (card) => (6 - TYPE[card]) * 2 + (IS_RED[card] ? 1 : 0);
export const sortHand = (cards) => [...cards].sort((a, b) => strength(b) - strength(a) || a - b);

/** Nhận diện bộ: lẻ, đôi, Tướng–Sĩ–Tượng / Xe–Pháo–Mã, tứ tử, ngũ tử. Không thành bộ thì null. */
export function comboOf(cards) {
  const n = cards.length;
  if (!n || n > 5) return null;
  const red = IS_RED[cards[0]];
  if (cards.some((c) => IS_RED[c] !== red)) return null;
  const types = cards.map((c) => TYPE[c]).sort((a, b) => a - b), same = types[0] === types[n - 1];
  if (n === 1) return { kind: "single", rank: strength(cards[0]) };
  if (n === 2) return same ? { kind: "pair", rank: strength(cards[0]) } : null;
  if (n === 3) {
    const key = types.join("");
    if (key === "012") return { kind: "trio", rank: 2 + (red ? 1 : 0) };
    if (key === "345") return { kind: "trio", rank: red ? 1 : 0 };
    return null;
  }
  return same && types[0] === 6 ? { kind: n === 4 ? "four" : "five", rank: red ? 1 : 0 } : null;
}

/** Mức chưng: đôi càng yếu mức càng cao; 0 nghĩa là bộ không được chưng. */
export function chungLevel(cards) {
  const combo = comboOf(cards);
  if (!combo) return 0;
  if (combo.kind === "pair" && combo.rank <= 7) return 8 - combo.rank;
  if (combo.kind === "trio" && combo.rank <= 1) return combo.rank ? 4 : 5;
  return 0;
}

/** Mọi bộ khác nhau có thể ra từ tay bài (mỗi mặt bộ chỉ kể một lần). */
export function combosIn(hand) {
  const by = new Map();
  for (const c of hand) { const k = strength(c); by.set(k, [...(by.get(k) || []), c]); }
  const out = [];
  for (const [, cards] of by) {
    out.push([cards[0]]);
    if (cards.length >= 2) out.push(cards.slice(0, 2));
    if (cards.length >= 4) out.push(cards.slice(0, 4));
    if (cards.length >= 5) out.push(cards.slice(0, 5));
  }
  for (const red of [1, 0]) {
    for (const trio of [[0, 1, 2], [3, 4, 5]]) {
      const got = trio.map((t) => by.get((6 - t) * 2 + red));
      if (got.every(Boolean)) out.push(got.map((g) => g[0]));
    }
  }
  return out;
}

export const beats = (combo, best) => !!combo && combo.kind === best.kind && combo.rank > best.rank;

export function shuffle(list, rng) {
  const a = [...list];
  for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(rng() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; }
  return a;
}

export class Deal {
  constructor({ hands, leader = 0, tricks = [0, 0, 0, 0], plays = [], best = -1 }) {
    this.hands = hands; this.leader = leader; this.tricks = tricks;
    this.plays = plays; // các lượt ra trong vòng hiện tại: { seat, cards, down, combo }
    this.best = best; // chỉ số trong plays của người đang ăn
    this.chung = null; // { seat, level, beatenBy }
    this.history = []; // các vòng đã xong
  }
  static start(rng = Math.random, leader = 0) {
    const deck = shuffle(DECK, rng);
    return new Deal({ hands: [0, 1, 2, 3].map((i) => sortHand(deck.slice(i * 8, i * 8 + 8))), leader });
  }

  get over() { return !this.plays.length && this.hands.every((h) => !h.length); }
  get turn() { return this.over ? -1 : (this.leader + this.plays.length) % 4; }
  get need() { return this.plays.length ? this.plays[0].cards.length : 0; }
  canChung(seat, cards = this.hands[seat]) {
    return this.turn === seat && !this.plays.length && cards.length === this.hands[seat].length && chungLevel(cards) > 0;
  }

  /** Vì sao không ra được các lá này; null nếu được. */
  problem(seat, cards, { down = false } = {}) {
    if (this.turn !== seat) return "turn";
    if (!cards.length || new Set(cards).size !== cards.length || cards.some((c) => !this.hands[seat].includes(c))) return "cards";
    if (!this.plays.length) return down ? "lead-down" : comboOf(cards) ? null : "combo";
    if (cards.length !== this.need) return "count";
    if (down) return null;
    const combo = comboOf(cards);
    if (!combo) return "combo";
    return beats(combo, this.plays[this.best].combo) ? null : "weak";
  }

  /** Ra bài. Trả về vòng vừa xong { plays, winner } nếu người này đánh cuối vòng, ngược lại null. */
  play(seat, cards, { down = false, chung = false } = {}) {
    const why = this.problem(seat, cards, { down });
    if (why) throw new Error("illegal play: " + why);
    if (chung) {
      if (!this.canChung(seat, cards)) throw new Error("illegal chung");
      this.chung = { seat, level: chungLevel(cards), beatenBy: -1 };
    }
    this.hands[seat] = this.hands[seat].filter((c) => !cards.includes(c));
    this.plays.push({ seat, cards: sortHand(cards), down, combo: down ? null : comboOf(cards) });
    if (!down) this.best = this.plays.length - 1;
    if (this.plays.length < 4) return null;
    const winner = this.plays[this.best].seat, done = { plays: this.plays, winner };
    this.tricks[winner]++;
    this.history.push(done);
    if (this.chung && winner !== this.chung.seat) this.chung.beatenBy = winner;
    this.leader = winner; this.plays = []; this.best = -1;
    return done;
  }
}

export const MOM = 2, CHUNG_LOSS = 3;
/** Bảng điểm cuối ván, tổng luôn bằng 0. ledger: { from, to, points, why }. */
export function settle(deal) {
  const ledger = [], t = deal.tricks;
  const pay = (from, to, points, why) => { if (points > 0) ledger.push({ from, to, points, why }); };
  for (let a = 0; a < 4; a++) for (let b = 0; b < 4; b++) {
    if (a === b) continue;
    pay(a, b, t[b] - t[a], "tricks");
    if (t[a] === 0 && t[b] > 0) pay(a, b, MOM, "mom");
  }
  if (deal.chung) {
    const { seat, level, beatenBy } = deal.chung;
    if (beatenBy >= 0) pay(seat, beatenBy, level * CHUNG_LOSS, "chung-lost");
    else for (let s = 0; s < 4; s++) if (s !== seat) pay(s, seat, level, "chung");
  }
  const totals = [0, 0, 0, 0];
  for (const { from, to, points } of ledger) { totals[from] -= points; totals[to] += points; }
  return { totals, ledger };
}

/** Những gì một ghế được phép biết: bài mình, bài đã ngửa, bài mình đã úp. */
export function viewOf(deal, seat) {
  const seen = [];
  for (const plays of [...deal.history.map((h) => h.plays), deal.plays]) {
    for (const p of plays) if (!p.down || p.seat === seat) seen.push(...p.cards);
  }
  return {
    seat, seen, hand: [...deal.hands[seat]], sizes: deal.hands.map((h) => h.length), tricks: [...deal.tricks],
    leader: deal.leader, best: deal.best, chung: deal.chung && { ...deal.chung },
    plays: deal.plays.map((p) => (p.down && p.seat !== seat ? { ...p, cards: p.cards.map(() => -1) } : p)),
  };
}
