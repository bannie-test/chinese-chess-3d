using System;
using System.Collections.Generic;
using System.Text;
using DanGian.Core;

namespace DanGian.CoTuong
{
    /// <summary>
    /// Thế cờ: bàn 9x10, bên đi, hash Zobrist. Sinh nước đi đúng luật cờ tướng, gồm cả luật
    /// "lộ mặt tướng" (hai Tướng không được nhìn thẳng nhau trên một cột trống).
    /// </summary>
    public sealed class Position
    {
        public const string InitialFen = "rnbakabnr/9/1c5c1/p1p1p1p1p/9/9/P1P1P1P1P/1C5C1/9/RNBAKABNR w - - 0 1";

        private static readonly ulong[,] ZobristPieces = new ulong[Square.Count, 15];
        private static readonly ulong ZobristBlackToMove;

        static Position()
        {
            var rng = new DeterministicRng(0xC0_70_06_2026UL);
            for (int s = 0; s < Square.Count; s++)
                for (int p = 0; p < 15; p++)
                    ZobristPieces[s, p] = rng.NextULong();
            ZobristBlackToMove = rng.NextULong();
        }

        private readonly sbyte[] _board = new sbyte[Square.Count];
        private readonly int[] _generalSq = new int[2];

        public Side SideToMove { get; private set; }
        public ulong Hash { get; private set; }

        private Position() { }

        public static Position Initial() => FromFen(InitialFen);

        public Piece this[int square] => new Piece(_board[square]);
        internal sbyte RawAt(int square) => _board[square];
        public Piece At(int file, int rank) => new Piece(_board[Square.Of(file, rank)]);
        public int GeneralSquare(Side side) => _generalSq[(int)side];

        public Position Clone()
        {
            var p = new Position { SideToMove = SideToMove, Hash = Hash };
            Array.Copy(_board, p._board, _board.Length);
            Array.Copy(_generalSq, p._generalSq, 2);
            return p;
        }

        // ---------------- FEN ----------------

        public static Position FromFen(string fen)
        {
            if (string.IsNullOrWhiteSpace(fen)) throw new FormatException("FEN rỗng.");
            var parts = fen.Trim().Split(' ');
            var rows = parts[0].Split('/');
            if (rows.Length != Square.Ranks) throw new FormatException("FEN phải có 10 hàng.");
            var pos = new Position();
            int[] generals = { 0, 0 };
            for (int i = 0; i < Square.Ranks; i++)
            {
                int rank = Square.Ranks - 1 - i;
                int file = 0;
                foreach (char ch in rows[i])
                {
                    if (char.IsDigit(ch)) { file += ch - '0'; continue; }
                    if (!Piece.TryFromFenChar(ch, out var piece)) throw new FormatException("Ký tự FEN lạ: " + ch);
                    if (file >= Square.Files) throw new FormatException("Hàng FEN quá dài.");
                    int sq = Square.Of(file, rank);
                    pos._board[sq] = piece.Code;
                    if (piece.Type == PieceType.General)
                    {
                        generals[(int)piece.Side]++;
                        pos._generalSq[(int)piece.Side] = sq;
                    }
                    file++;
                }
                if (file != Square.Files) throw new FormatException("Hàng FEN phải đủ 9 cột: " + rows[i]);
            }
            if (generals[0] != 1 || generals[1] != 1) throw new FormatException("Mỗi bên phải có đúng một Tướng.");
            foreach (Side s in new[] { Side.Red, Side.Black })
            {
                int g = pos._generalSq[(int)s];
                if (!Square.InPalace(s, Square.File(g), Square.Rank(g))) throw new FormatException("Tướng phải ở trong cung.");
            }
            pos.SideToMove = parts.Length > 1 && parts[1] == "b" ? Side.Black : Side.Red;
            pos.Hash = pos.ComputeHash();
            return pos;
        }

        public string ToFen()
        {
            var sb = new StringBuilder();
            for (int rank = Square.Ranks - 1; rank >= 0; rank--)
            {
                int empty = 0;
                for (int file = 0; file < Square.Files; file++)
                {
                    var p = At(file, rank);
                    if (p.IsNone) { empty++; continue; }
                    if (empty > 0) { sb.Append(empty); empty = 0; }
                    sb.Append(p.FenChar);
                }
                if (empty > 0) sb.Append(empty);
                if (rank > 0) sb.Append('/');
            }
            sb.Append(SideToMove == Side.Red ? " w" : " b");
            sb.Append(" - - 0 1");
            return sb.ToString();
        }

        private ulong ComputeHash()
        {
            ulong h = 0;
            for (int s = 0; s < Square.Count; s++)
                if (_board[s] != 0) h ^= ZobristPieces[s, _board[s] + 7];
            if (SideToMove == Side.Black) h ^= ZobristBlackToMove;
            return h;
        }

        // ---------------- Đi / hoàn nước ----------------

        /// <summary>Đi một nước (không kiểm tra hợp lệ). Trả về quân bị ăn để hoàn nước.</summary>
        public Piece MakeMove(Move m)
        {
            sbyte moving = _board[m.From];
            sbyte captured = _board[m.To];
            Hash ^= ZobristPieces[m.From, moving + 7];
            if (captured != 0) Hash ^= ZobristPieces[m.To, captured + 7];
            Hash ^= ZobristPieces[m.To, moving + 7];
            Hash ^= ZobristBlackToMove;
            _board[m.To] = moving;
            _board[m.From] = 0;
            var mp = new Piece(moving);
            if (mp.Type == PieceType.General) _generalSq[(int)mp.Side] = m.To;
            SideToMove = SideToMove.Opponent();
            return new Piece(captured);
        }

        public void UnmakeMove(Move m, Piece captured)
        {
            sbyte moving = _board[m.To];
            SideToMove = SideToMove.Opponent();
            Hash ^= ZobristBlackToMove;
            Hash ^= ZobristPieces[m.To, moving + 7];
            if (captured.Code != 0) Hash ^= ZobristPieces[m.To, captured.Code + 7];
            Hash ^= ZobristPieces[m.From, moving + 7];
            _board[m.From] = moving;
            _board[m.To] = captured.Code;
            var mp = new Piece(moving);
            if (mp.Type == PieceType.General) _generalSq[(int)mp.Side] = m.From;
        }

        // ---------------- Sinh nước ----------------

        private static readonly int[] OrthoDf = { 1, -1, 0, 0 };
        private static readonly int[] OrthoDr = { 0, 0, 1, -1 };
        private static readonly int[] DiagDf = { 1, 1, -1, -1 };
        private static readonly int[] DiagDr = { 1, -1, 1, -1 };
        private static readonly int[] HorseDf = { 1, -1, 1, -1, 2, 2, -2, -2 };
        private static readonly int[] HorseDr = { 2, 2, -2, -2, 1, -1, 1, -1 };

        /// <summary>Các nước hợp lệ hoàn toàn (không để Tướng mình bị chiếu / lộ mặt).</summary>
        public List<Move> GenerateLegalMoves()
        {
            var pseudo = new List<Move>(64);
            GeneratePseudoLegal(pseudo);
            var legal = new List<Move>(pseudo.Count);
            Side me = SideToMove;
            foreach (var m in pseudo)
            {
                var cap = MakeMove(m);
                if (!IsGeneralAttacked(me)) legal.Add(m);
                UnmakeMove(m, cap);
            }
            return legal;
        }

        public bool IsLegal(Move m)
        {
            foreach (var x in GenerateLegalMoves()) if (x == m) return true;
            return false;
        }

        public bool IsInCheck(Side side) => IsGeneralAttacked(side);

        public void GeneratePseudoLegal(List<Move> moves)
        {
            Side me = SideToMove;
            for (int sq = 0; sq < Square.Count; sq++)
            {
                sbyte code = _board[sq];
                if (code == 0) continue;
                var p = new Piece(code);
                if (p.Side != me) continue;
                int f = Square.File(sq), r = Square.Rank(sq);
                switch (p.Type)
                {
                    case PieceType.General:
                        for (int d = 0; d < 4; d++)
                        {
                            int nf = f + OrthoDf[d], nr = r + OrthoDr[d];
                            if (Square.InPalace(me, nf, nr)) TryAdd(moves, sq, nf, nr, me);
                        }
                        break;
                    case PieceType.Advisor:
                        for (int d = 0; d < 4; d++)
                        {
                            int nf = f + DiagDf[d], nr = r + DiagDr[d];
                            if (Square.InPalace(me, nf, nr)) TryAdd(moves, sq, nf, nr, me);
                        }
                        break;
                    case PieceType.Elephant:
                        for (int d = 0; d < 4; d++)
                        {
                            int nf = f + 2 * DiagDf[d], nr = r + 2 * DiagDr[d];
                            if (!Square.OnBoard(nf, nr) || !Square.OnOwnHalf(me, nr)) continue;
                            if (_board[Square.Of(f + DiagDf[d], r + DiagDr[d])] != 0) continue; // cản mắt tượng
                            TryAdd(moves, sq, nf, nr, me);
                        }
                        break;
                    case PieceType.Horse:
                        for (int d = 0; d < 8; d++)
                        {
                            int df = HorseDf[d], dr = HorseDr[d];
                            int nf = f + df, nr = r + dr;
                            if (!Square.OnBoard(nf, nr)) continue;
                            int legF = Math.Abs(df) == 2 ? f + Math.Sign(df) : f;
                            int legR = Math.Abs(dr) == 2 ? r + Math.Sign(dr) : r;
                            if (_board[Square.Of(legF, legR)] != 0) continue; // cản chân mã
                            TryAdd(moves, sq, nf, nr, me);
                        }
                        break;
                    case PieceType.Chariot:
                        for (int d = 0; d < 4; d++)
                        {
                            int nf = f + OrthoDf[d], nr = r + OrthoDr[d];
                            while (Square.OnBoard(nf, nr))
                            {
                                sbyte t = _board[Square.Of(nf, nr)];
                                if (t == 0) moves.Add(new Move(sq, Square.Of(nf, nr)));
                                else
                                {
                                    if (new Piece(t).Side != me) moves.Add(new Move(sq, Square.Of(nf, nr)));
                                    break;
                                }
                                nf += OrthoDf[d]; nr += OrthoDr[d];
                            }
                        }
                        break;
                    case PieceType.Cannon:
                        for (int d = 0; d < 4; d++)
                        {
                            int nf = f + OrthoDf[d], nr = r + OrthoDr[d];
                            bool screen = false;
                            while (Square.OnBoard(nf, nr))
                            {
                                sbyte t = _board[Square.Of(nf, nr)];
                                if (!screen)
                                {
                                    if (t == 0) moves.Add(new Move(sq, Square.Of(nf, nr)));
                                    else screen = true;
                                }
                                else if (t != 0)
                                {
                                    if (new Piece(t).Side != me) moves.Add(new Move(sq, Square.Of(nf, nr)));
                                    break;
                                }
                                nf += OrthoDf[d]; nr += OrthoDr[d];
                            }
                        }
                        break;
                    case PieceType.Soldier:
                        {
                            int fwd = me == Side.Red ? 1 : -1;
                            TryAdd(moves, sq, f, r + fwd, me);
                            if (!Square.OnOwnHalf(me, r))
                            {
                                TryAdd(moves, sq, f - 1, r, me);
                                TryAdd(moves, sq, f + 1, r, me);
                            }
                        }
                        break;
                }
            }
        }

        private void TryAdd(List<Move> moves, int from, int nf, int nr, Side me)
        {
            if (!Square.OnBoard(nf, nr)) return;
            int to = Square.Of(nf, nr);
            sbyte t = _board[to];
            if (t != 0 && new Piece(t).Side == me) return;
            moves.Add(new Move(from, to));
        }

        // ---------------- Kiểm tra chiếu ----------------

        /// <summary>Tướng của <paramref name="side"/> có đang bị chiếu (hoặc lộ mặt tướng) không.</summary>
        public bool IsGeneralAttacked(Side side)
        {
            int g = _generalSq[(int)side];
            int gf = Square.File(g), gr = Square.Rank(g);
            Side enemy = side.Opponent();

            // Xe, Pháo, và Tướng đối mặt theo hàng/cột.
            for (int d = 0; d < 4; d++)
            {
                int nf = gf + OrthoDf[d], nr = gr + OrthoDr[d];
                bool screen = false;
                while (Square.OnBoard(nf, nr))
                {
                    sbyte t = _board[Square.Of(nf, nr)];
                    if (t != 0)
                    {
                        var p = new Piece(t);
                        if (!screen)
                        {
                            if (p.Side == enemy && (p.Type == PieceType.Chariot ||
                                (p.Type == PieceType.General && OrthoDf[d] == 0))) return true;
                            screen = true;
                        }
                        else
                        {
                            if (p.Side == enemy && p.Type == PieceType.Cannon) return true;
                            break;
                        }
                    }
                    nf += OrthoDf[d]; nr += OrthoDr[d];
                }
            }

            // Mã: mã đứng ở h nhảy tới g, chân mã nằm cạnh h theo hướng dài.
            for (int d = 0; d < 8; d++)
            {
                int hf = gf + HorseDf[d], hr = gr + HorseDr[d];
                if (!Square.OnBoard(hf, hr)) continue;
                var p = new Piece(_board[Square.Of(hf, hr)]);
                if (p.IsNone || p.Side != enemy || p.Type != PieceType.Horse) continue;
                int legF = Math.Abs(HorseDf[d]) == 2 ? hf - Math.Sign(HorseDf[d]) : hf;
                int legR = Math.Abs(HorseDr[d]) == 2 ? hr - Math.Sign(HorseDr[d]) : hr;
                if (_board[Square.Of(legF, legR)] == 0) return true;
            }

            // Tốt.
            int enemyFwd = enemy == Side.Red ? 1 : -1;
            if (IsEnemySoldier(gf, gr - enemyFwd, enemy)) return true;
            if (IsEnemySoldier(gf - 1, gr, enemy) && !Square.OnOwnHalf(enemy, gr)) return true;
            if (IsEnemySoldier(gf + 1, gr, enemy) && !Square.OnOwnHalf(enemy, gr)) return true;

            // Sĩ và Tượng không qua được cung / sông của đối phương nên không thể chiếu.
            return false;
        }

        private bool IsEnemySoldier(int f, int r, Side enemy)
        {
            if (!Square.OnBoard(f, r)) return false;
            var p = new Piece(_board[Square.Of(f, r)]);
            return !p.IsNone && p.Side == enemy && p.Type == PieceType.Soldier;
        }

        /// <summary>Đếm số thế cờ ở độ sâu cho trước (kiểm thử bộ sinh nước).</summary>
        public long Perft(int depth)
        {
            if (depth == 0) return 1;
            var moves = GenerateLegalMoves();
            if (depth == 1) return moves.Count;
            long total = 0;
            foreach (var m in moves)
            {
                var cap = MakeMove(m);
                total += Perft(depth - 1);
                UnmakeMove(m, cap);
            }
            return total;
        }
    }
}
