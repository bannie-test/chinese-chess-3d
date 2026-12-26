import test from "node:test";
import assert from "node:assert/strict";
import { DECK, TYPE, IS_RED, Deal, beats, chungLevel, comboOf, combosIn, settle, strength, viewOf } from "../js/tamcuc/engine.js";
import { choose } from "../js/tamcuc/ai.js";

const rngOf = (s) => () => { s = (s + 0x6d2b79f5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t ^= t + Math.imul(t ^ (t >>> 7), 61 | t); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
// "T": Tướng, S: Sĩ, V: Tượng, X: Xe, P: Pháo, M: Mã, t: Tốt; hậu tố + là đỏ, - là đen.
const cards = (text) => {
  const used = new Set();
  return text.split(" ").map((w) => {
    const c = DECK.find((d) => !used.has(d) && TYPE[d] === "TSVXPMt".indexOf(w[0]) && IS_RED[d] === (w[1] === "+"));
    used.add(c); return c;
  });
};
const combo = (t) => comboOf(cards(t));

test("bộ bài có 32 lá đúng cơ cấu", () => {
  assert.equal(DECK.length, 32);
  for (const red of [true, false]) assert.deepEqual([0, 1, 2, 3, 4, 5, 6].map((t) => DECK.filter((c) => TYPE[c] === t && IS_RED[c] === red).length), [1, 2, 2, 2, 2, 2, 5]);
});

test("nhận diện và so bộ", () => {
  assert.equal(combo("X+ X-"), null);
  assert.equal(combo("T+ S+ V-"), null);
  assert.equal(combo("t+ t+ t+"), null);
  assert.equal(combo("t- t- t- t-").kind, "four");
  assert.equal(combo("t- t- t- t- t-").kind, "five");
  assert.ok(beats(combo("X+ X+"), combo("X- X-")));
  assert.ok(beats(combo("T- S- V-"), combo("X+ P+ M+")));
  assert.ok(!beats(combo("S+"), comboOf([cards("S+ S+")[1]])), "hai lá cùng mặt không chặn nhau");
  assert.equal(combosIn(cards("X+ P+ M+ M+ t-")).length, 6);
});

test("mức chưng", () => {
  assert.deepEqual(["X+ X+", "X- X-", "P+ P+", "P- P-", "M+ M+", "M- M-", "t+ t+", "t- t-", "X+ P+ M+", "X- P- M-", "V- V-", "T+ S+ V+", "t+"].map((t) => chungLevel(cards(t))), [1, 2, 3, 4, 5, 6, 7, 8, 4, 5, 0, 0, 0]);
});

test("ra bài sai bị chặn", () => {
  const d = Deal.start(rngOf(1), 0);
  assert.equal(d.problem(1, [d.hands[1][0]]), "turn");
  assert.equal(d.problem(0, [d.hands[0][0]], { down: true }), "lead-down");
  d.play(0, [d.hands[0][0]]);
  assert.equal(d.problem(1, d.hands[1].slice(0, 2), { down: true }), "count");
});

test("ví dụ chấm điểm: 8 lượt và chưng đôi Tốt đen", () => {
  const { totals } = settle({ tricks: [7, 0, 0, 0], chung: { seat: 0, level: 8, beatenBy: -1 } });
  assert.deepEqual(totals, [51, -17, -17, -17]);
  const lost = settle({ tricks: [1, 5, 1, 1], chung: { seat: 0, level: 8, beatenBy: 1 } });
  assert.equal(lost.totals.reduce((a, b) => a + b), 0);
  assert.ok(lost.ledger.some((l) => l.why === "chung-lost" && l.points === 24 && l.to === 1));
});

test("góc nhìn che bài úp của người khác", () => {
  const d = Deal.start(rngOf(5), 0);
  d.play(0, [d.hands[0][0]]);
  const hidden = d.hands[1][7];
  d.play(1, [hidden], { down: true });
  assert.ok(!viewOf(d, 2).seen.includes(hidden));
  assert.deepEqual(viewOf(d, 2).plays[1].cards, [-1]);
  assert.ok(viewOf(d, 1).seen.includes(hidden));
});

const playOut = (seed, levels) => {
  const rng = rngOf(seed), d = Deal.start(rng, seed % 4);
  while (!d.over) { const s = d.turn, m = choose(viewOf(d, s), levels[s], rng); d.play(s, m.cards, m); }
  return d;
};

test("300 ván mô phỏng chơi hết bài, điểm tổng bằng 0", () => {
  let chung = 0;
  for (let i = 0; i < 300; i++) {
    const d = playOut(i, ["easy", i % 10 ? "easy" : "medium", "easy", "easy"]);
    assert.equal(d.history.flatMap((h) => h.plays.flatMap((p) => p.cards)).length, 32);
    assert.equal(settle(d).totals.reduce((a, b) => a + b), 0);
    if (d.chung) chung++;
  }
  assert.ok(chung > 0, "có ván gọi chưng");
});

test("bot khó thắng bot dễ", () => {
  let sum = 0;
  for (let i = 0; i < 40; i++) sum += settle(playOut(1000 + i, ["hard", "easy", "easy", "easy"])).totals[0];
  assert.ok(sum > 0, `tổng điểm bot khó: ${sum}`);
});
