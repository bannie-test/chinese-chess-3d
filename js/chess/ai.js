// Máy chơi cờ tướng: alpha-beta đào sâu dần, bảng chuyển vị, tìm tĩnh khi ăn quân.
import { Position, K, A, E, H, R, C, P, RED, rowOf, colOf, fromOf, toOf } from "./engine.js";

const MATE = 30000;
const VALUE = [0, 0, 120, 120, 280, 600, 290, 40];
// Điểm vị trí nhìn từ phía Đỏ (hàng 0 là đất địch).
const PST = Array.from({ length: 8 }, () => new Int16Array(90));
for (let s = 0; s < 90; s++) {
  const r = rowOf(s), c = colOf(s), mid = 4 - Math.abs(c - 4), adv = 9 - r;
  PST[K][s] = r === 9 ? (c === 4 ? 8 : 0) : -12 * (9 - r);
  PST[A][s] = r === 8 && c === 4 ? 6 : 0;
  PST[E][s] = r === 7 && c === 4 ? 8 : c === 0 || c === 8 ? -8 : 0;
  PST[H][s] = mid * 5 + (adv >= 3 && adv <= 7 ? 16 : adv === 0 ? -14 : adv === 9 ? -6 : 4) + (s === 76 ? -16 : 0);
  PST[R][s] = mid * 2 + (adv >= 5 ? 14 : adv > 0 ? 6 : 0) + (c === 3 || c === 5 ? 4 : 0);
  PST[C][s] = mid * 3 + (r === 7 && c === 4 ? 12 : 0) + (adv >= 8 ? 6 : 0);
  PST[P][s] = r > 4 ? (r === 5 ? 6 : 0) + (c === 4 ? 4 : 0) : r === 0 ? 10 : 34 + mid * 7 + (4 - r) * 6;
}
const flip = (s) => 89 - s;
const worth = (v, s) => VALUE[Math.abs(v)] + PST[Math.abs(v)][v > 0 ? s : flip(s)];

export const LEVELS = {
  easy: { depth: 2, ms: 400, noise: 70 },
  medium: { depth: 4, ms: 900, noise: 12 },
  hard: { depth: 20, ms: 2500, noise: 0 },
};

class Timeout extends Error {}

export function evaluate(pos) {
  let score = 0;
  const b = pos.board;
  for (let s = 0; s < 90; s++) if (b[s]) score += b[s] > 0 ? worth(b[s], s) : -worth(b[s], s);
  return score * pos.side;
}

/** @param {string} fen @param {number[]} keys khoá các thế đã qua (để tránh lặp) */
export function search(fen, keys = [], level = "medium", rng = Math.random) {
  const { depth: maxDepth, ms, noise } = LEVELS[level];
  const pos = Position.fromFen(fen), stop = Date.now() + ms;
  const table = new Map(), history = new Int32Array(8100), killers = [];
  const path = new Map();
  for (const k of keys) path.set(k, (path.get(k) || 0) + 1);
  let nodes = 0;

  const order = (moves, best, ply) => {
    const b = pos.board, kill = killers[ply];
    const rank = new Map();
    for (const m of moves) {
      const cap = b[toOf(m)];
      rank.set(m, m === best ? 1e9 : cap ? 1e7 + VALUE[Math.abs(cap)] * 16 + (Math.abs(cap) === K ? 1e6 : 0) - VALUE[Math.abs(b[fromOf(m)])]
        : m === kill ? 9e6 : Math.min(history[m], 8e6));
    }
    return moves.sort((x, y) => rank.get(y) - rank.get(x));
  };

  const quiet = (alpha, beta, left) => {
    if ((++nodes & 1023) === 0 && Date.now() > stop) throw new Timeout();
    const stand = evaluate(pos);
    if (stand >= beta || left === 0) return stand;
    if (stand > alpha) alpha = stand;
    let best = stand;
    const side = pos.side;
    for (const m of order(pos.pseudo(true), 0, 99)) {
      const cap = pos.make(m);
      if (pos.inCheck(side)) { pos.undo(m, cap); continue; }
      let v;
      try { v = -quiet(-beta, -alpha, left - 1); } finally { pos.undo(m, cap); }
      if (v > best) best = v;
      if (v > alpha) alpha = v;
      if (alpha >= beta) break;
    }
    return best;
  };

  const walk = (depth, alpha, beta, ply) => {
    if ((++nodes & 1023) === 0 && Date.now() > stop) throw new Timeout();
    const key = pos.key(), side = pos.side, check = pos.inCheck(side);
    if (path.get(key)) return -15; // đi lại thế cũ: coi gần như hoà
    if (check && ply < 24) depth++;
    if (depth <= 0) return quiet(alpha, beta, 8);
    const hit = table.get(key);
    if (hit && hit.depth >= depth && Math.abs(hit.v) < MATE - 200) {
      if (hit.flag === 0 || (hit.flag === 1 && hit.v >= beta) || (hit.flag === 2 && hit.v <= alpha)) return hit.v;
    }
    const alpha0 = alpha;
    let best = -MATE + ply, bestMove = 0, first = true;
    path.set(key, 1);
    try {
      for (const m of order(pos.pseudo(), hit ? hit.move : 0, ply)) {
        const cap = pos.make(m);
        let v;
        try {
          if (pos.inCheck(side)) continue;
          if (first) v = -walk(depth - 1, -beta, -alpha, ply + 1);
          else {
            v = -walk(depth - 1, -alpha - 1, -alpha, ply + 1);
            if (v > alpha && v < beta) v = -walk(depth - 1, -beta, -alpha, ply + 1);
          }
        } finally { pos.undo(m, cap); }
        first = false;
        if (v > best) { best = v; bestMove = m; }
        if (v > alpha) alpha = v;
        if (alpha >= beta) {
          if (!pos.board[toOf(m)]) { killers[ply] = m; history[m] += depth * depth; }
          break;
        }
      }
    } finally { path.delete(key); }
    if (table.size > 400000) table.clear();
    table.set(key, { depth, v: best, move: bestMove, flag: best >= beta ? 1 : best <= alpha0 ? 2 : 0 });
    return best;
  };

  let roots = pos.legal();
  if (!roots.length) return null;
  // Không tự bước vào thế đã gặp hai lần (lặp lần ba) nếu còn nước khác.
  const fresh = roots.filter((m) => { const cap = pos.make(m), n = path.get(pos.key()) || 0; pos.undo(m, cap); return n < 2; });
  if (fresh.length) roots = fresh;
  const jitter = new Map(roots.map((m) => [m, noise ? (rng() - 0.5) * 2 * noise : 0]));
  roots = order(roots, 0, 0);
  let best = roots[0], score = 0, reached = 0;
  try {
    for (let d = 1; d <= maxDepth; d++) {
      let alpha = -MATE * 2, pick = roots[0];
      for (const m of roots) {
        const cap = pos.make(m);
        let v;
        try { v = -walk(d - 1, -MATE * 2, -(alpha - jitter.get(m)), 1) + jitter.get(m); } finally { pos.undo(m, cap); }
        if (v > alpha) { alpha = v; pick = m; }
      }
      best = pick; score = alpha; reached = d;
      roots = [best, ...roots.filter((m) => m !== best)];
      if (Math.abs(score) > MATE - 200) break;
    }
  } catch (e) { if (!(e instanceof Timeout)) throw e; }
  return { move: best, score, depth: reached, nodes };
}
