import test from "node:test";
import assert from "node:assert/strict";
import { Position, Game, notation, encode, RED, BLACK } from "../js/chess/engine.js";
import { search } from "../js/chess/ai.js";

const sq = (r, c) => r * 9 + c;
const mv = (r1, c1, r2, c2) => encode(sq(r1, c1), sq(r2, c2));

test("perft khớp số đã biết", () => {
  const p = Position.initial();
  assert.deepEqual([1, 2, 3].map((d) => p.perft(d)), [44, 1920, 79666]);
});

test("đi rồi hồi nước trả lại đúng thế và khoá", () => {
  const g = new Game(), fen = g.pos.fen(), key = g.pos.key();
  g.play(mv(7, 7, 0, 7)); g.play(mv(0, 8, 0, 7));
  g.undo(); g.undo();
  assert.equal(g.pos.fen(), fen);
  assert.equal(g.pos.key(), key);
  assert.equal(Position.fromFen(fen).key(), key);
});

test("ký hiệu nước đi", () => {
  const p = Position.initial();
  assert.equal(notation(p, mv(7, 7, 7, 4)), "P2-5");
  assert.equal(notation(p, mv(9, 7, 7, 6)), "M2.3");
  assert.equal(notation(p, mv(9, 8, 8, 8)), "X1.1");
  assert.equal(notation(p, mv(0, 1, 2, 2)), "M2.3");
  const two = Position.fromFen("4k4/9/9/4R4/9/9/4R4/9/9/3K5 w");
  assert.equal(notation(two, mv(3, 4, 3, 0)), "Xt-9");
  assert.equal(notation(two, mv(6, 4, 7, 4)), "Xs/1");
});

test("không được để hai tướng nhìn nhau", () => {
  const p = Position.fromFen("4k4/9/9/9/4R4/9/9/9/9/4K4 w");
  assert.ok(!p.legal().includes(mv(4, 4, 4, 0)));
  assert.ok(p.legal().includes(mv(4, 4, 3, 4)));
});

test("chiếu bí và hết nước đi đều thua", () => {
  const mate = new Game("4k4/R8/9/9/9/9/9/9/9/3K4R w");
  mate.play(mv(9, 8, 0, 8));
  assert.deepEqual(mate.result, { winner: RED, reason: "checkmate" });
  const stuck = new Game("3k5/9/4P4/9/9/9/9/9/9/4K4 w");
  stuck.play(mv(2, 4, 1, 4));
  assert.deepEqual(stuck.result, { winner: RED, reason: "stalemate" });
});

test("chiếu dai thì thua, lặp thường thì hoà", () => {
  const p = new Game("3k5/9/9/R8/9/9/9/9/9/4K1p2 w");
  const loop = [mv(3, 0, 0, 0), mv(0, 3, 1, 3), mv(0, 0, 1, 0), mv(1, 3, 0, 3)];
  p.play(loop[0]); p.play(loop[1]);
  for (let i = 0; !p.result && i < 20; i++) p.play([loop[2], loop[3], mv(1, 0, 0, 0), loop[1]][i % 4]);
  assert.deepEqual(p.result, { winner: BLACK, reason: "perpetual" });
  const d = new Game();
  for (let i = 0; !d.result && i < 20; i++) d.play([mv(9, 0, 8, 0), mv(0, 0, 1, 0), mv(8, 0, 9, 0), mv(1, 0, 0, 0)][i % 4]);
  assert.deepEqual(d.result, { winner: 0, reason: "repetition" });
});

test("máy tìm ra nước chiếu bí và nước ăn không", () => {
  assert.equal(search("4k4/R8/9/9/9/9/9/9/9/3K4R w", [], "medium").move, mv(9, 8, 0, 8));
  assert.equal(search("4k4/9/9/r8/9/9/9/9/R8/3K5 w", [], "hard", () => 0.5).move, mv(8, 0, 3, 0));
});

test("máy tự đấu tới hết ván hoặc 60 nước mà không phạm luật", () => {
  const g = new Game();
  for (let i = 0; i < 60 && !g.result; i++) g.play(search(g.pos.fen(), g.keys, "easy").move);
  assert.ok(g.log.length > 10);
});
