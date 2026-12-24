using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.Core;

namespace DanGian.CoTuong
{
    /// <summary>Một ô bàn cờ như người chơi thấy: trống, quân lật (biết loại) hoặc quân úp (chỉ biết bên).</summary>
    public readonly struct SeenPiece
    {
        public readonly Side Side;
        /// <summary>Loại quân; <see cref="PieceType.None"/> nếu ô trống hoặc quân đang úp.</summary>
        public readonly PieceType Type;
        public readonly bool Hidden;

        public SeenPiece(Side side, PieceType type, bool hidden) { Side = side; Type = hidden ? PieceType.None : type; Hidden = hidden; }
        public static SeenPiece Empty => default;
        public bool IsNone => Type == PieceType.None && !Hidden;
        public static SeenPiece Of(Piece p) => p.IsNone ? Empty : new SeenPiece(p.Side, p.Type, false);
    }

    /// <summary>Kết quả một nước đi, cho âm thanh và hoạt cảnh (cả cờ thường lẫn cờ úp).</summary>
    public readonly struct PlayedMove
    {
        public readonly Move Move;
        public readonly Side Mover;
        /// <summary>Quân vừa đi (đã lật nếu trước đó úp).</summary>
        public readonly Piece Moved;
        /// <summary>Cờ úp: quân vừa đi trước đó đang úp và giờ mới lật mặt.</summary>
        public readonly bool Revealed;
        /// <summary>Quân bị ăn (luôn lộ mặt khi bị ăn, kể cả quân úp).</summary>
        public readonly Piece Captured;
        public readonly bool CapturedWasHidden;
        public readonly bool GivesCheck;

        public PlayedMove(Move move, Side mover, Piece moved, bool revealed, Piece captured, bool capturedWasHidden, bool givesCheck)
        {
            Move = move; Mover = mover; Moved = moved; Revealed = revealed; Captured = captured; CapturedWasHidden = capturedWasHidden; GivesCheck = givesCheck;
        }

        public bool IsCapture => !Captured.IsNone;
    }

    /// <summary>Phần chung của một ván cờ mà màn chơi cần, cho cả Cờ tướng thường (<see cref="CoTuongGame"/>) và Cờ úp (<see cref="CoUpGame"/>).</summary>
    public interface ICoTuongMatch
    {
        Side SideToMove { get; }
        GameStatus Status { get; }
        EndReason EndReason { get; }
        bool IsInCheck { get; }
        int Ply { get; }
        SeenPiece See(int square);
        IReadOnlyList<Move> LegalMoves { get; }
        PlayedMove Play(Move move);
        /// <summary>Hoàn một nửa nước (chỉ khi chơi đơn với máy).</summary>
        void Undo();
        void Resign(Side side);
        void Timeout(Side side);
        void AgreeDraw();
    }

    /// <summary>
    /// Bàn Cờ úp. Mỗi ô giữ quân thật, cờ "đang úp" và loại quân của ô xuất phát (vị trí trong thế cờ ban đầu).
    /// Luật (theo lối chơi Cờ úp phổ biến ở Việt Nam):
    /// - Hai Tướng ngửa ở cung; 15 quân còn lại mỗi bên úp, xáo ngẫu nhiên trên đúng 15 ô xuất phát của bên đó.
    /// - Quân úp đi theo loại quân của ô nó đang đứng (ô Xe đi như Xe, ô Tốt đi như Tốt...). Đi xong thì lật mặt;
    ///   từ đó đi theo loại thật.
    /// - Quân lật là Sĩ được đi chéo một ô khắp bàn, Tượng đi chéo hai ô khắp bàn (vẫn bị cản mắt), đều được qua sông.
    ///   Tốt: đi tới theo hướng bên mình, qua sông thì được đi ngang. Tướng vẫn ở trong cung, vẫn không được lộ mặt tướng.
    /// - Quân úp bị ăn thì lộ mặt. Ai cũng không biết quân úp của mình là gì cho tới khi lật.
    /// </summary>
    public sealed class CoUpBoard
    {
        private readonly sbyte[] _board = new sbyte[Square.Count];
        private readonly bool[] _hidden = new bool[Square.Count];
        private readonly int[] _generalSq = new int[2];

        /// <summary>Loại quân của từng ô trong thế cờ ban đầu (ô không có quân ban đầu: None).</summary>
        public static readonly PieceType[] SlotType = BuildSlots();

        public Side SideToMove { get; private set; }

        private CoUpBoard() { }

        private static PieceType[] BuildSlots()
        {
            var init = Position.Initial();
            var slots = new PieceType[Square.Count];
            for (int sq = 0; sq < Square.Count; sq++) slots[sq] = init[sq].Type;
            return slots;
        }

        /// <summary>Thế cờ đầu ván: xáo 15 quân (trừ Tướng) của mỗi bên trên 15 ô xuất phát của bên đó.</summary>
        public static CoUpBoard Deal(ulong seed)
        {
            var rng = new DeterministicRng(seed);
            var init = Position.Initial();
            var b = new CoUpBoard { SideToMove = Side.Red };
            foreach (var side in new[] { Side.Red, Side.Black })
            {
                var squares = new List<int>();
                var pieces = new List<sbyte>();
                for (int sq = 0; sq < Square.Count; sq++)
                {
                    var p = init[sq];
                    if (p.IsNone || p.Side != side) continue;
                    if (p.Type == PieceType.General) { b._board[sq] = p.Code; b._generalSq[(int)side] = sq; continue; }
                    squares.Add(sq);
                    pieces.Add(p.Code);
                }
                rng.Shuffle(pieces);
                for (int i = 0; i < squares.Count; i++) { b._board[squares[i]] = pieces[i]; b._hidden[squares[i]] = true; }
            }
            return b;
        }

        /// <summary>
        /// Dựng bàn từ chuỗi để kiểm thử: FEN cờ tướng, quân úp viết bằng ký tự của loại thật kèm dấu '?' phía sau
        /// (ví dụ "R?" là Xe đỏ đang úp). Quân úp phải nằm trên ô xuất phát của bên mình.
        /// </summary>
        public static CoUpBoard FromFen(string fen)
        {
            var parts = fen.Trim().Split(' ');
            var rows = parts[0].Split('/');
            if (rows.Length != Square.Ranks) throw new FormatException("FEN phải có 10 hàng.");
            var b = new CoUpBoard();
            int[] generals = { 0, 0 };
            for (int i = 0; i < Square.Ranks; i++)
            {
                int rank = Square.Ranks - 1 - i, file = 0;
                string row = rows[i];
                for (int k = 0; k < row.Length; k++)
                {
                    char ch = row[k];
                    if (char.IsDigit(ch)) { file += ch - '0'; continue; }
                    if (!Piece.TryFromFenChar(ch, out var piece)) throw new FormatException("Ký tự FEN lạ: " + ch);
                    int sq = Square.Of(file, rank);
                    b._board[sq] = piece.Code;
                    if (k + 1 < row.Length && row[k + 1] == '?')
                    {
                        k++;
                        var start = Position.Initial()[sq];
                        if (start.IsNone || start.Side != piece.Side || start.Type == PieceType.General)
                            throw new FormatException("Quân úp phải nằm trên ô xuất phát của bên mình: " + Square.ToIccs(sq));
                        b._hidden[sq] = true;
                    }
                    if (piece.Type == PieceType.General) { generals[(int)piece.Side]++; b._generalSq[(int)piece.Side] = sq; }
                    file++;
                }
                if (file != Square.Files) throw new FormatException("Hàng FEN phải đủ 9 cột: " + row);
            }
            if (generals[0] != 1 || generals[1] != 1) throw new FormatException("Mỗi bên phải có đúng một Tướng.");
            b.SideToMove = parts.Length > 1 && parts[1] == "b" ? Side.Black : Side.Red;
            return b;
        }

        public CoUpBoard Clone()
        {
            var c = new CoUpBoard { SideToMove = SideToMove };
            Array.Copy(_board, c._board, _board.Length);
            Array.Copy(_hidden, c._hidden, _hidden.Length);
            Array.Copy(_generalSq, c._generalSq, 2);
            return c;
        }

        /// <summary>Quân thật ở ô (kể cả quân đang úp): chỉ ván đấu được biết, không đưa cho người chơi hay bot.</summary>
        public Piece Actual(int sq) => new Piece(_board[sq]);
        public bool IsHidden(int sq) => _hidden[sq];
        public SeenPiece See(int sq) => _board[sq] == 0 ? SeenPiece.Empty : new SeenPiece(new Piece(_board[sq]).Side, new Piece(_board[sq]).Type, _hidden[sq]);
        public int GeneralSquare(Side side) => _generalSq[(int)side];

        /// <summary>Loại quân dùng để đi: quân úp đi theo ô, quân lật đi theo loại thật.</summary>
        public PieceType MoveType(int sq) => _hidden[sq] ? SlotType[sq] : new Piece(_board[sq]).Type;

        /// <summary>Bản bàn chỉ có thông tin công khai: quân úp được thay bằng loại của ô (dùng cho bot, không nhìn trộm).</summary>
        public CoUpBoard PublicCopy()
        {
            var c = Clone();
            for (int sq = 0; sq < Square.Count; sq++)
                if (c._hidden[sq]) c._board[sq] = new Piece(new Piece(c._board[sq]).Side, SlotType[sq]).Code;
            return c;
        }

        // ---------------- Đi / hoàn nước ----------------

        public readonly struct Undo
        {
            internal readonly sbyte Captured;
            internal readonly bool CapturedHidden, MoverHidden;
            internal Undo(sbyte captured, bool capturedHidden, bool moverHidden) { Captured = captured; CapturedHidden = capturedHidden; MoverHidden = moverHidden; }
            public Piece CapturedPiece => new Piece(Captured);
            public bool WasCapturedHidden => CapturedHidden;
            public bool WasMoverHidden => MoverHidden;
        }

        public Undo MakeMove(Move m)
        {
            var u = new Undo(_board[m.To], _hidden[m.To], _hidden[m.From]);
            _board[m.To] = _board[m.From];
            _hidden[m.To] = false; // đi xong là lật
            _board[m.From] = 0;
            _hidden[m.From] = false;
            var mp = new Piece(_board[m.To]);
            if (mp.Type == PieceType.General) _generalSq[(int)mp.Side] = m.To;
            SideToMove = SideToMove.Opponent();
            return u;
        }

        public void UnmakeMove(Move m, Undo u)
        {
            SideToMove = SideToMove.Opponent();
            _board[m.From] = _board[m.To];
            _hidden[m.From] = u.MoverHidden;
            _board[m.To] = u.Captured;
            _hidden[m.To] = u.CapturedHidden;
            var mp = new Piece(_board[m.From]);
            if (mp.Type == PieceType.General) _generalSq[(int)mp.Side] = m.From;
        }

        // ---------------- Sinh nước ----------------

        private static readonly int[] OrthoDf = { 1, -1, 0, 0 };
        private static readonly int[] OrthoDr = { 0, 0, 1, -1 };
        private static readonly int[] DiagDf = { 1, 1, -1, -1 };
        private static readonly int[] DiagDr = { 1, -1, 1, -1 };
        private static readonly int[] HorseDf = { 1, -1, 1, -1, 2, 2, -2, -2 };
        private static readonly int[] HorseDr = { 2, 2, -2, -2, 1, -1, 1, -1 };

        public List<Move> GenerateLegalMoves()
        {
            var pseudo = new List<Move>(64);
            for (int sq = 0; sq < Square.Count; sq++)
                if (_board[sq] != 0 && new Piece(_board[sq]).Side == SideToMove) Targets(sq, pseudo);
            var legal = new List<Move>(pseudo.Count);
            Side me = SideToMove;
            foreach (var m in pseudo)
            {
                var u = MakeMove(m);
                if (!IsInCheck(me)) legal.Add(m);
                UnmakeMove(m, u);
            }
            return legal;
        }

        /// <summary>Các ô quân ở <paramref name="from"/> đi tới được (chưa xét Tướng mình bị chiếu).</summary>
        private void Targets(int from, List<Move> moves)
        {
            var p = new Piece(_board[from]);
            Side me = p.Side;
            bool hidden = _hidden[from];
            int f = Square.File(from), r = Square.Rank(from);
            switch (MoveType(from))
            {
                case PieceType.General:
                    for (int d = 0; d < 4; d++)
                    {
                        int nf = f + OrthoDf[d], nr = r + OrthoDr[d];
                        if (Square.InPalace(me, nf, nr)) TryAdd(moves, from, nf, nr, me);
                    }
                    break;
                case PieceType.Advisor:
                    for (int d = 0; d < 4; d++)
                    {
                        int nf = f + DiagDf[d], nr = r + DiagDr[d];
                        if (!hidden || Square.InPalace(me, nf, nr)) TryAdd(moves, from, nf, nr, me);
                    }
                    break;
                case PieceType.Elephant:
                    for (int d = 0; d < 4; d++)
                    {
                        int nf = f + 2 * DiagDf[d], nr = r + 2 * DiagDr[d];
                        if (!Square.OnBoard(nf, nr) || (hidden && !Square.OnOwnHalf(me, nr))) continue;
                        if (_board[Square.Of(f + DiagDf[d], r + DiagDr[d])] != 0) continue;
                        TryAdd(moves, from, nf, nr, me);
                    }
                    break;
                case PieceType.Horse:
                    for (int d = 0; d < 8; d++)
                    {
                        int nf = f + HorseDf[d], nr = r + HorseDr[d];
                        if (!Square.OnBoard(nf, nr)) continue;
                        int legF = Math.Abs(HorseDf[d]) == 2 ? f + Math.Sign(HorseDf[d]) : f;
                        int legR = Math.Abs(HorseDr[d]) == 2 ? r + Math.Sign(HorseDr[d]) : r;
                        if (_board[Square.Of(legF, legR)] != 0) continue;
                        TryAdd(moves, from, nf, nr, me);
                    }
                    break;
                case PieceType.Chariot:
                case PieceType.Cannon:
                    bool cannon = MoveType(from) == PieceType.Cannon;
                    for (int d = 0; d < 4; d++)
                    {
                        int nf = f + OrthoDf[d], nr = r + OrthoDr[d];
                        bool screen = false;
                        while (Square.OnBoard(nf, nr))
                        {
                            sbyte t = _board[Square.Of(nf, nr)];
                            if (!screen)
                            {
                                if (t == 0) moves.Add(new Move(from, Square.Of(nf, nr)));
                                else if (!cannon) { if (new Piece(t).Side != me) moves.Add(new Move(from, Square.Of(nf, nr))); break; }
                                else screen = true;
                            }
                            else if (t != 0)
                            {
                                if (new Piece(t).Side != me) moves.Add(new Move(from, Square.Of(nf, nr)));
                                break;
                            }
                            nf += OrthoDf[d]; nr += OrthoDr[d];
                        }
                    }
                    break;
                case PieceType.Soldier:
                    {
                        int fwd = me == Side.Red ? 1 : -1;
                        TryAdd(moves, from, f, r + fwd, me);
                        if (!Square.OnOwnHalf(me, r))
                        {
                            TryAdd(moves, from, f - 1, r, me);
                            TryAdd(moves, from, f + 1, r, me);
                        }
                    }
                    break;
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

        /// <summary>Tướng của <paramref name="side"/> bị chiếu (hoặc lộ mặt tướng).</summary>
        public bool IsInCheck(Side side)
        {
            int g = _generalSq[(int)side];
            Side enemy = side.Opponent();
            int eg = _generalSq[(int)enemy];
            // Lộ mặt tướng.
            if (Square.File(g) == Square.File(eg))
            {
                int step = eg > g ? Square.Files : -Square.Files;
                bool clear = true;
                for (int s = g + step; s != eg; s += step) if (_board[s] != 0) { clear = false; break; }
                if (clear) return true;
            }
            var tmp = new List<Move>(24);
            for (int sq = 0; sq < Square.Count; sq++)
            {
                if (_board[sq] == 0 || new Piece(_board[sq]).Side != enemy || sq == eg) continue;
                if (!CouldReach(sq, g)) continue;
                tmp.Clear();
                Targets(sq, tmp);
                foreach (var m in tmp) if (m.To == g) return true;
            }
            return false;
        }

        /// <summary>Lọc nhanh: quân có thể với tới ô đích không (theo khoảng cách), trước khi sinh nước thật.</summary>
        private bool CouldReach(int from, int to)
        {
            int df = Math.Abs(Square.File(from) - Square.File(to)), dr = Math.Abs(Square.Rank(from) - Square.Rank(to));
            switch (MoveType(from))
            {
                case PieceType.Chariot: case PieceType.Cannon: return df == 0 || dr == 0;
                case PieceType.Horse: return df + dr == 3 && df > 0 && dr > 0;
                case PieceType.Advisor: return df == 1 && dr == 1;
                case PieceType.Elephant: return df == 2 && dr == 2;
                case PieceType.Soldier: return df + dr == 1;
                default: return false;
            }
        }
    }

    /// <summary>Một ván Cờ úp: thế cờ thật (giữ kín quân úp), lịch sử để đi lại, kết thúc ván.</summary>
    public sealed class CoUpGame : ICoTuongMatch
    {
        private readonly CoUpBoard _board;
        private readonly List<(Move Move, CoUpBoard.Undo Undo, int QuietBefore)> _history = new List<(Move, CoUpBoard.Undo, int)>();
        private List<Move>? _legal;

        /// <summary>Số nửa nước liên tiếp không ăn quân thì hoà (cờ úp không xét lặp thế cờ).</summary>
        public const int MaxQuietPlies = 120;

        public MatchMode Mode { get; }
        public GameStatus Status { get; private set; } = GameStatus.Ongoing;
        public EndReason EndReason { get; private set; } = EndReason.None;
        public int PliesWithoutCapture { get; private set; }

        public CoUpGame(ulong seed, MatchMode mode = MatchMode.Solo) : this(CoUpBoard.Deal(seed), mode) { }

        public CoUpGame(CoUpBoard start, MatchMode mode = MatchMode.Solo)
        {
            _board = start.Clone();
            Mode = mode;
            CheckNoMoves();
        }

        public Side SideToMove => _board.SideToMove;
        public bool IsInCheck => _board.IsInCheck(_board.SideToMove);
        public int Ply => _history.Count;
        public SeenPiece See(int square) => _board.See(square);
        public IReadOnlyList<Move> MoveHistory => _history.Select(h => h.Move).ToArray();

        /// <summary>Thông tin công khai cho bot (quân úp thay bằng loại của ô).</summary>
        public CoUpBoard PublicBoard => _board.PublicCopy();

        /// <summary>Quân của một bên chưa lật (còn úp trên bàn): bot dùng để ước giá trị quân úp.</summary>
        public IReadOnlyList<PieceType> HiddenPool(Side side)
        {
            // 15 quân ban đầu trừ quân đã lật còn trên bàn và quân đã bị ăn (bị ăn thì lộ mặt).
            var pool = new List<PieceType>();
            var init = Position.Initial();
            for (int sq = 0; sq < Square.Count; sq++)
                if (!init[sq].IsNone && init[sq].Side == side && init[sq].Type != PieceType.General) pool.Add(init[sq].Type);
            for (int sq = 0; sq < Square.Count; sq++)
            {
                var s = _board.See(sq);
                if (!s.IsNone && !s.Hidden && s.Side == side && s.Type != PieceType.General) pool.Remove(s.Type);
            }
            foreach (var h in _history)
            {
                var c = h.Undo.CapturedPiece;
                if (!c.IsNone && c.Side == side) pool.Remove(c.Type);
            }
            return pool;
        }

        public IReadOnlyList<Move> LegalMoves =>
            Status != GameStatus.Ongoing ? (IReadOnlyList<Move>)Array.Empty<Move>() : (_legal ??= _board.GenerateLegalMoves());

        public PlayedMove Play(Move move)
        {
            if (Status != GameStatus.Ongoing) throw new RuleViolationException("Ván đã kết thúc.");
            if (!LegalMoves.Contains(move)) throw new RuleViolationException("Nước đi không hợp lệ: " + move);
            Side mover = _board.SideToMove;
            int quiet = PliesWithoutCapture;
            var u = _board.MakeMove(move);
            _legal = null;
            _history.Add((move, u, quiet));
            PliesWithoutCapture = u.CapturedPiece.IsNone ? PliesWithoutCapture + 1 : 0;
            bool check = _board.IsInCheck(_board.SideToMove);
            var result = new PlayedMove(move, mover, _board.Actual(move.To), u.WasMoverHidden, u.CapturedPiece, u.WasCapturedHidden, check);
            if (!CheckNoMoves() && PliesWithoutCapture >= MaxQuietPlies) End(GameStatus.Draw, EndReason.MoveLimit);
            return result;
        }

        public void Undo()
        {
            if (!Mode.AllowsRuleModifiers()) throw new RuleViolationException("Chỉ được đi lại khi chơi đơn.");
            if (_history.Count == 0) throw new RuleViolationException("Chưa có nước nào để đi lại.");
            var last = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            _board.UnmakeMove(last.Move, last.Undo);
            PliesWithoutCapture = last.QuietBefore;
            Status = GameStatus.Ongoing;
            EndReason = EndReason.None;
            _legal = null;
        }

        public void Resign(Side side) => EndManually(side == Side.Red ? GameStatus.BlackWins : GameStatus.RedWins, EndReason.Resignation);
        public void Timeout(Side side) => EndManually(side == Side.Red ? GameStatus.BlackWins : GameStatus.RedWins, EndReason.Timeout);
        public void AgreeDraw() => EndManually(GameStatus.Draw, EndReason.Agreement);

        private void EndManually(GameStatus status, EndReason reason)
        {
            if (Status != GameStatus.Ongoing) throw new RuleViolationException("Ván đã kết thúc.");
            End(status, reason);
        }

        private bool CheckNoMoves()
        {
            if (_board.GenerateLegalMoves().Count > 0) return false;
            var loser = _board.SideToMove;
            End(loser == Side.Red ? GameStatus.BlackWins : GameStatus.RedWins,
                _board.IsInCheck(loser) ? EndReason.Checkmate : EndReason.NoLegalMoves);
            return true;
        }

        private void End(GameStatus status, EndReason reason)
        {
            Status = status;
            EndReason = reason;
            _legal = null;
        }
    }
}
