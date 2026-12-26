// Bot Tam cúc. Bot chỉ nhận viewOf(ghế), không bao giờ thấy bài úp hay bài trên tay người khác.
import { DECK, Deal, beats, combosIn, comboOf, settle, shuffle, strength } from "./engine.js";

export const LEVELS = { easy: { sims: 0, slip: 0 }, medium: { sims: 12, slip: 0.12 }, hard: { sims: 160, slip: 0 } };

/** Giá trị nên giữ của từng lá: sức lá, cộng thêm nếu đang nằm trong một bộ. */
function keepValue(hand) {
  const value = new Map(hand.map((c) => [c, strength(c)]));
  for (const combo of combosIn(hand)) {
    if (combo.length < 2) continue;
    const bonus = combo.length === 2 ? 2.5 : 3.5;
    for (const c of hand) if (combo.some((x) => strength(x) === strength(c))) value.set(c, Math.max(value.get(c), strength(c) + bonus));
  }
  return value;
}
const dump = (hand, n, value = keepValue(hand)) => [...hand].sort((a, b) => value.get(a) - value.get(b)).slice(0, n);

/** Đánh theo kinh nghiệm: dùng cho bot dễ và cho các ván thử của hai mức trên. */
function instinct(hand, plays, best, rng) {
  if (!plays.length) {
    const combos = combosIn(hand);
    const rate = (cards) => {
      const { kind, rank } = comboOf(cards);
      const force = kind === "single" ? rank / 13 : kind === "pair" ? 0.35 + rank / 20 : kind === "trio" ? 0.7 + rank * 0.1 : 0.95;
      return force + cards.length * 0.02 + rng() * 0.15;
    };
    let pick = combos[0], top = -1;
    for (const c of combos) { const r = rate(c); if (r > top) { top = r; pick = c; } }
    return { cards: pick, down: false };
  }
  const need = plays[0].cards.length, target = plays[best].combo;
  const winning = combosIn(hand).filter((c) => c.length === need && beats(comboOf(c), target));
  if (winning.length) {
    winning.sort((a, b) => comboOf(a).rank - comboOf(b).rank);
    const last = plays.length === 3;
    if (last || need > 1) return { cards: winning[0], down: false };
    // Còn người đánh sau: chỉ chặn lẻ bằng lá đủ chắc.
    const strong = winning[winning.length - 1];
    if (strength(strong[0]) >= 9 || rng() < 0.35) return { cards: strong, down: false };
  }
  return { cards: dump(hand, need), down: true };
}

function rollout(deal, rng) {
  while (!deal.over) {
    const seat = deal.turn, hand = deal.hands[seat];
    const move = instinct(hand, deal.plays, deal.best, rng);
    if (deal.canChung(seat)) deal.play(seat, hand, { chung: rng() < 0.6 });
    else deal.play(seat, move.cards, { down: move.down });
  }
  return settle(deal).totals;
}

/** Dựng một ván có thể có: chia ngẫu nhiên những lá chưa thấy cho các ghế khác. */
function imagine(view, rng) {
  const known = new Set([...view.hand, ...view.seen]);
  const pool = shuffle(DECK.filter((c) => !known.has(c)), rng);
  const hands = view.sizes.map((n, s) => (s === view.seat ? [...view.hand] : pool.splice(0, n)));
  const plays = view.plays.map((p) => ({ ...p, cards: p.cards[0] === -1 ? pool.splice(0, p.cards.length) : p.cards }));
  const deal = new Deal({ hands, leader: view.leader, tricks: [...view.tricks], plays, best: view.best });
  deal.chung = view.chung && { ...view.chung };
  return deal;
}

function candidates(view) {
  const { hand, plays, best } = view, out = [];
  if (!plays.length) {
    for (const cards of combosIn(hand)) out.push({ cards, down: false, chung: false });
    if (imagine(view, () => 0.5).canChung(view.seat, hand)) out.push({ cards: hand, down: false, chung: true });
    return out;
  }
  const need = plays[0].cards.length;
  for (const cards of combosIn(hand)) if (cards.length === need && beats(comboOf(cards), plays[best].combo)) out.push({ cards, down: false });
  const add = (cards) => {
    const key = cards.map(strength).sort().join();
    if (!out.some((o) => o.down && o.cards.map(strength).sort().join() === key)) out.push({ cards, down: true });
  };
  add(dump(hand, need));
  add(dump(hand, need, new Map(hand.map((c) => [c, strength(c)]))));
  if (need === 1) for (const c of dump(hand, 4)) add([c]);
  return out;
}

export function choose(view, level = "medium", rng = Math.random) {
  const { sims, slip } = LEVELS[level], options = candidates(view);
  if (options.length === 1) return options[0];
  if (rng() < slip) return options[Math.floor(rng() * options.length)];
  const runs = sims || (options.some((o) => o.chung) ? 60 : 0);
  if (runs) {
    const totals = options.map(() => 0);
    for (let i = 0; i < runs; i++) {
      const world = imagine(view, rng);
      options.forEach((o, k) => {
        const deal = new Deal({ hands: world.hands.map((h) => [...h]), leader: world.leader, tricks: [...world.tricks], plays: [...world.plays], best: world.best });
        deal.chung = world.chung && { ...world.chung };
        deal.play(view.seat, o.cards, o);
        totals[k] += rollout(deal, rng)[view.seat];
      });
    }
    return options[totals.indexOf(Math.max(...totals))];
  }
  return instinct(view.hand, view.plays, view.best, rng);
}
