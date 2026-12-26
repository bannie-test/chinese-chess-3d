// Luật cờ tướng. Bàn là mảng 90 ô, chỉ số = hàng * 9 + cột; hàng 0 là phía Đen, hàng 9 là phía Đỏ.
// Quân: dương là Đỏ, âm là Đen. Mã quân trùng thứ tự cột trong ảnh pieces.webp (trừ 1).
export const K = 1, A = 2, E = 3, H = 4, R = 5, C = 6, P = 7;
export const RED = 1, BLACK = -1;
const START = "rheakaehr/9/1c5c1/p1p1p1p1p/9/9/P1P1P1P1P/1C5C1/9/RHEAKAEHR";
const LETTERS = ".kaehrcp";

export const rowOf = (s) => (s / 9) | 0;
export const colOf = (s) => s % 9;
export const encode = (from, to) => from * 90 + to;
export const fromOf = (m) => (m / 90) | 0;
export const toOf = (m) => m % 90;

// ---- Bảng nước đi tính sẵn cho từng ô.
const on = (r, c) => r >= 0 && r < 10 && c >= 0 && c < 9;
const inPalace = (r, c, side) => c >= 3 && c <= 5 && (side === RED ? r >= 7 : r <= 2);
const ORTHO = [[-1, 0], [1, 0], [0, -1], [0, 1]];
const DIAG = [[-1, -1], [-1, 1], [1, -1], [1, 1]];
const rays = [], horse = [], horseAttackers = [];
const king = { 1: [], [-1]: [] }, advisor = { 1: [], [-1]: [] }, elephant = { 1: [], [-1]: [] }, pawn = { 1: [], [-1]: [] };
for (let s = 0; s < 90; s++) {
  const r = rowOf(s), c = colOf(s);
  rays[s] = ORTHO.map(([dr, dc]) => {
    const line = [];
    for (let i = 1; on(r + dr * i, c + dc * i); i++) line.push((r + dr * i) * 9 + c + dc * i);
    return line;
  });
  horse[s] = []; // [đích, chân bị cản]
  horseAttackers[s] = []; // [ô có Mã, chân bị cản của Mã đó]
  for (const [dr, dc] of ORTHO) {
    for (const side of [-1, 1]) {
      const tr = r + dr * 2 + (dr ? 0 : side), tc = c + dc * 2 + (dc ? 0 : side);
      if (on(tr, tc)) horse[s].push([tr * 9 + tc, (r + dr) * 9 + c + dc]);
    }
  }
  for (const side of [RED, BLACK]) {
    king[side][s] = ORTHO.filter(([dr, dc]) => inPalace(r + dr, c + dc, side)).map(([dr, dc]) => (r + dr) * 9 + c + dc);
    advisor[side][s] = DIAG.filter(([dr, dc]) => inPalace(r + dr, c + dc, side)).map(([dr, dc]) => (r + dr) * 9 + c + dc);
    elephant[side][s] = DIAG
      .filter(([dr, dc]) => on(r + dr * 2, c + dc * 2) && (side === RED ? r + dr * 2 >= 5 : r + dr * 2 <= 4))
      .map(([dr, dc]) => [(r + dr * 2) * 9 + c + dc * 2, (r + dr) * 9 + c + dc]);
    const crossed = side === RED ? r <= 4 : r >= 5;
    pawn[side][s] = [[-side, 0], ...(crossed ? [[0, -1], [0, 1]] : [])]
      .filter(([dr, dc]) => on(r + dr, c + dc)).map(([dr, dc]) => (r + dr) * 9 + c + dc);
  }
}
for (let s = 0; s < 90; s++) for (const [to, leg] of horse[s]) horseAttackers[to].push([s, leg]);

// ---- Khoá Zobrist (hai số 32 bit, ghép thành một số an toàn trong double).
let seed = 0x2f6e2b1;
const rnd = () => { seed ^= seed << 13; seed ^= seed >>> 17; seed ^= seed << 5; return seed | 0; };
const Z1 = Array.from({ length: 15 }, () => Int32Array.from({ length: 90 }, rnd));
const Z2 = Array.from({ length: 15 }, () => Int32Array.from({ length: 90 }, rnd));
const SIDE1 = rnd(), SIDE2 = rnd();

export class Position {
  constructor() { this.board = new Int8Array(90); this.side = RED; this.kings = { 1: -1, [-1]: -1 }; this.h1 = 0; this.h2 = 0; }

  static fromFen(fen) {
    const p = new Position();
    const [rows, side] = fen.split(" ");
    rows.split("/").forEach((row, r) => {
      let c = 0;
      for (const ch of row) {
        if (ch >= "1" && ch <= "9") { c += +ch; continue; }
        const low = ch.toLowerCase();
        const t = LETTERS.indexOf(low === "n" ? "h" : low === "b" ? "e" : low);
        p.put(r * 9 + c++, ch === low ? -t : t);
      }
    });
    if (side === "b") p.pass();
    return p;
  }
  static initial() { return Position.fromFen(START); }

  fen() {
    let out = "";
    for (let r = 0; r < 10; r++) {
      let gap = 0;
      for (let c = 0; c < 9; c++) {
        const v = this.board[r * 9 + c];
        if (!v) { gap++; continue; }
        if (gap) { out += gap; gap = 0; }
        out += v > 0 ? LETTERS[v].toUpperCase() : LETTERS[-v];
      }
      if (gap) out += gap;
      if (r < 9) out += "/";
    }
    return out + (this.side === RED ? " w" : " b");
  }

  hash(v, s) { this.h1 ^= Z1[v + 7][s]; this.h2 ^= Z2[v + 7][s]; }
  put(s, v) { this.board[s] = v; this.hash(v, s); if (v === K || v === -K) this.kings[v] = s; }
  pass() { this.side = -this.side; this.h1 ^= SIDE1; this.h2 ^= SIDE2; }
  key() { return (this.h1 >>> 0) * 2097152 + (this.h2 >>> 11); }

  /** Đi một nước, trả về quân bị ăn (0 nếu không) để đưa lại vào undo. */
  make(m) {
    const from = fromOf(m), to = toOf(m), v = this.board[from], cap = this.board[to];
    if (cap) this.hash(cap, to);
    this.hash(v, from); this.hash(v, to);
    this.board[from] = 0; this.board[to] = v;
    if (v === K || v === -K) this.kings[v] = to;
    this.pass();
    return cap;
  }
  undo(m, cap) {
    const from = fromOf(m), to = toOf(m), v = this.board[to];
    this.pass();
    this.hash(v, from); this.hash(v, to);
    if (cap) this.hash(cap, to);
    this.board[from] = v; this.board[to] = cap;
    if (v === K || v === -K) this.kings[v] = from;
  }

  /** Tướng của bên `side` có đang bị ăn không (tính cả lộ mặt tướng). */
  inCheck(side) {
    const b = this.board, k = this.kings[side], foe = -side;
    for (const line of rays[k]) {
      let screen = false;
      for (let i = 0; i < line.length; i++) {
        const v = b[line[i]];
        if (!v) continue;
        if (!screen) {
          if (v === foe * R || v === foe * K) return true;
          screen = true;
        } else { if (v === foe * C) return true; break; }
      }
    }
    for (const [s, leg] of horseAttackers[k]) if (b[s] === foe * H && !b[leg]) return true;
    const c = colOf(k);
    // Tốt địch tiến theo hướng -foe, nên đứng ở hàng k + foe * 9 (trước mặt) hoặc hai bên.
    const front = k + foe * 9;
    if (front >= 0 && front < 90 && b[front] === foe * P) return true;
    return (c > 0 && b[k - 1] === foe * P) || (c < 8 && b[k + 1] === foe * P);
  }

  /** Nước giả hợp lệ (chưa xét tướng bị chiếu). */
  pseudo(capturesOnly = false) {
    const b = this.board, side = this.side, out = [];
    const add = (from, to) => { const v = b[to]; if (v * side <= 0 && (!capturesOnly || v)) out.push(from * 90 + to); };
    for (let s = 0; s < 90; s++) {
      const v = b[s] * side;
      if (v <= 0) continue;
      if (v === R || v === C) {
        for (const line of rays[s]) {
          let i = 0;
          for (; i < line.length && !b[line[i]]; i++) if (!capturesOnly) out.push(s * 90 + line[i]);
          if (v === C) for (i++; i < line.length && !b[line[i]]; i++);
          if (i < line.length) add(s, line[i]);
        }
      } else if (v === H) { for (const [to, leg] of horse[s]) if (!b[leg]) add(s, to); }
      else if (v === P) { for (const to of pawn[side][s]) add(s, to); }
      else if (v === E) { for (const [to, eye] of elephant[side][s]) if (!b[eye]) add(s, to); }
      else if (v === A) { for (const to of advisor[side][s]) add(s, to); }
      else for (const to of king[side][s]) add(s, to);
    }
    return out;
  }

  legal() {
    const side = this.side;
    return this.pseudo().filter((m) => {
      const cap = this.make(m), ok = !this.inCheck(side);
      this.undo(m, cap);
      return ok;
    });
  }

  perft(d) {
    const moves = this.legal();
    if (d === 1) return moves.length;
    let n = 0;
    for (const m of moves) { const cap = this.make(m); n += this.perft(d - 1); this.undo(m, cap); }
    return n;
  }
}

// ---- Ký hiệu nước đi kiểu Việt Nam: P2-5 (bình), M8.7 (tấn), X1/1 (thoái).
const NOTE = ["", "Tg", "S", "T", "M", "X", "P", "B"];
export function notation(pos, m) {
  const from = fromOf(m), to = toOf(m), v = pos.board[from], side = Math.sign(v), t = Math.abs(v);
  const file = (s) => side === RED ? 9 - colOf(s) : colOf(s) + 1;
  let name = NOTE[t] + file(from);
  if (t >= H) {
    const same = [];
    for (let r = 0; r < 10; r++) if (pos.board[r * 9 + colOf(from)] === v) same.push(r * 9 + colOf(from));
    if (side === BLACK) same.reverse(); // quân đứng trước xếp đầu
    if (same.length > 1) {
      const i = same.indexOf(from);
      name = NOTE[t] + (i === 0 ? "t" : i === same.length - 1 ? "s" : "g") + (t === P ? file(from) : "");
    }
  }
  const forward = (rowOf(from) - rowOf(to)) * side;
  if (!forward) return `${name}-${file(to)}`;
  const straight = t === K || t >= R;
  return name + (forward > 0 ? "." : "/") + (straight ? Math.abs(forward) : file(to));
}

/** Một ván cờ: lịch sử, hồi nước, và các cách kết thúc ván. */
export class Game {
  constructor(fen) { this.pos = fen ? Position.fromFen(fen) : Position.initial(); this.start = this.pos.fen(); this.log = []; this.result = null; this.keys = [this.pos.key()]; }
  get side() { return this.pos.side; }
  legal() { return this.result ? [] : this.pos.legal(); }

  play(m) {
    if (!this.legal().includes(m)) throw new Error("illegal move");
    const note = notation(this.pos, m), side = this.pos.side, piece = this.pos.board[fromOf(m)];
    const captured = this.pos.make(m), check = this.pos.inCheck(this.pos.side);
    const entry = { move: m, note, side, piece, captured, check };
    this.log.push(entry); this.keys.push(this.pos.key());
    this.result = this.judge();
    return entry;
  }
  undo() {
    const e = this.log.pop();
    if (!e) return null;
    this.keys.pop(); this.pos.undo(e.move, e.captured); this.result = null;
    return e;
  }
  resign(side) { this.result = { winner: -side, reason: "resign" }; }

  judge() {
    const side = this.pos.side;
    if (!this.pos.legal().length) return { winner: -side, reason: this.pos.inCheck(side) ? "checkmate" : "stalemate" };
    const key = this.pos.key(), seen = [];
    this.keys.forEach((k, i) => { if (k === key) seen.push(i); });
    if (seen.length >= 3) {
      // Lặp ba lần: bên nào chiếu ở mọi nước trong vòng lặp thì thua (chiếu dai), còn lại là hoà.
      const loop = this.log.slice(seen[seen.length - 3]);
      const nonstop = (s) => loop.filter((e) => e.side === s).every((e) => e.check);
      const red = nonstop(RED), black = nonstop(BLACK);
      if (red !== black) return { winner: red ? BLACK : RED, reason: "perpetual" };
      return { winner: 0, reason: "repetition" };
    }
    let quiet = 0;
    for (let i = this.log.length - 1; i >= 0 && !this.log[i].captured; i--) quiet++;
    if (quiet >= 120) return { winner: 0, reason: "sixty" };
    if (!this.pos.board.some((v) => Math.abs(v) >= H)) return { winner: 0, reason: "material" };
    return null;
  }
}
