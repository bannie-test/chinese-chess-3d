using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using DanGian.Core;

namespace DanGian.CoTuong.Bots
{
    /// <summary>
    /// Bot Cờ úp: alpha-beta (negamax) đào sâu dần + tìm tiếp nước ăn quân, chỉ trên thông tin công khai.
    /// Bot không biết quân úp nào là gì (kể cả của mình): quân úp tính bằng giá trị trung bình của những quân
    /// bên đó chưa lật (<see cref="CoUpGame.HiddenPool"/>). Trong lúc tính, quân úp vừa đi được coi là vẫn chưa biết
    /// (đi tiếp theo loại của ô cũ, giá trị trung bình) cho tới hết nhánh.
    /// </summary>
    public sealed class CoUpBot
    {
        private const int Mate = 30000, Inf = 32000;
        // Sĩ, Tượng ở cờ úp được đi khắp bàn nên đáng giá hơn cờ thường.
        private static readonly int[] Value = { 0, 0, 250, 250, 400, 900, 450, 100 };

        private readonly int _depth, _noise, _timeMs;
        private readonly DeterministicRng _rng;

        public CoUpBot(BotLevel level, ulong seed)
        {
            _rng = new DeterministicRng(seed);
            switch (level)
            {
                case BotLevel.Easy: _depth = 1; _noise = 220; _timeMs = 300; break;
                case BotLevel.Medium: _depth = 2; _noise = 60; _timeMs = 600; break;
                case BotLevel.Hard: _depth = 3; _noise = 10; _timeMs = 1200; break;
                default: _depth = 4; _noise = 0; _timeMs = 2000; break;
            }
        }

        /// <summary>Đầu vào cho bot: bàn công khai và giá trị trung bình của quân úp mỗi bên.</summary>
        public static (CoUpBoard Board, int HiddenRed, int HiddenBlack) InputFrom(CoUpGame game) =>
            (game.PublicBoard, Average(game.HiddenPool(Side.Red)), Average(game.HiddenPool(Side.Black)));

        /// <summary>Chênh lệch quân (centipawn) theo góc nhìn của <paramref name="view"/>, quân úp tính trung bình.</summary>
        public static int Material(CoUpGame game, Side view)
        {
            var (b, hr, hb) = InputFrom(game);
            int red = 0;
            for (int sq = 0; sq < Square.Count; sq++)
            {
                var p = b.Actual(sq);
                if (p.IsNone) continue;
                int v = b.IsHidden(sq) ? (p.Side == Side.Red ? hr : hb) : Value[(int)p.Type];
                red += p.Side == Side.Red ? v : -v;
            }
            return view == Side.Red ? red : -red;
        }

        public static int Average(IReadOnlyList<PieceType> pool) =>
            pool.Count == 0 ? 0 : (int)Math.Round(pool.Average(t => (double)Value[(int)t]));

        public Move Choose(CoUpBoard publicBoard, int hiddenRed, int hiddenBlack, CancellationToken ct = default)
        {
            var s = new Search(publicBoard.Clone(), hiddenRed, hiddenBlack, ct, _timeMs);
            var root = s.Board.GenerateLegalMoves();
            if (root.Count == 0) throw new InvalidOperationException("Không còn nước đi.");
            var scored = root.Select(m => (m, score: -Inf)).ToList();
            for (int d = 1; d <= _depth; d++)
            {
                var next = new List<(Move m, int score)>();
                bool aborted = false;
                int alpha = -Inf;
                foreach (var (m, _) in scored)
                {
                    int sc = s.ScoreMove(m, d - 1, alpha);
                    if (s.Aborted) { aborted = true; break; }
                    next.Add((m, sc));
                    // Cửa sổ rộng theo nhiễu: vẫn đo được các nước kém nước tốt nhất không quá _noise.
                    alpha = Math.Max(alpha, sc - _noise - 1);
                }
                if (aborted && next.Count == 0) break;
                if (aborted)
                {
                    // Giữ thứ tự cũ cho các nước chưa kịp tính ở độ sâu này.
                    var done = new HashSet<Move>(next.Select(x => x.m));
                    next.AddRange(scored.Where(x => !done.Contains(x.m)));
                    scored = next;
                    break;
                }
                scored = next.OrderByDescending(x => x.score).ToList();
            }
            int best = scored.Max(x => x.score);
            var pick = scored.Where(x => x.score >= best - _noise).ToList();
            return pick[_noise > 0 ? _rng.NextInt(pick.Count) : 0].m;
        }

        private sealed class Search
        {
            public readonly CoUpBoard Board;
            private readonly bool[] _unknown = new bool[Square.Count];
            private readonly int _hiddenRed, _hiddenBlack;
            private readonly CancellationToken _ct;
            private readonly Stopwatch _clock = Stopwatch.StartNew();
            private readonly int _timeMs;
            private long _nodes;
            public bool Aborted;

            public Search(CoUpBoard board, int hiddenRed, int hiddenBlack, CancellationToken ct, int timeMs)
            {
                Board = board;
                for (int sq = 0; sq < Square.Count; sq++) _unknown[sq] = board.IsHidden(sq);
                _hiddenRed = hiddenRed;
                _hiddenBlack = hiddenBlack;
                _ct = ct;
                _timeMs = timeMs;
            }

            public int ScoreMove(Move m, int depth, int alpha)
            {
                var (u, wasUnknown, capUnknown) = Make(m);
                int sc = -Negamax(depth, -Inf, -alpha, 1);
                Unmake(m, u, wasUnknown, capUnknown);
                return sc;
            }

            private (CoUpBoard.Undo, bool, bool) Make(Move m)
            {
                bool wasUnknown = _unknown[m.From], capUnknown = _unknown[m.To];
                var u = Board.MakeMove(m);
                _unknown[m.To] = wasUnknown;
                _unknown[m.From] = false;
                return (u, wasUnknown, capUnknown);
            }

            private void Unmake(Move m, CoUpBoard.Undo u, bool wasUnknown, bool capUnknown)
            {
                Board.UnmakeMove(m, u);
                _unknown[m.From] = wasUnknown;
                _unknown[m.To] = capUnknown;
            }

            private int PieceValue(int sq)
            {
                var p = Board.Actual(sq);
                if (_unknown[sq]) return p.Side == Side.Red ? _hiddenRed : _hiddenBlack;
                int v = Value[(int)p.Type];
                if (p.Type == PieceType.Soldier && !Square.OnOwnHalf(p.Side, Square.Rank(sq))) v += 90;
                return v;
            }

            private int Evaluate()
            {
                int red = 0;
                for (int sq = 0; sq < Square.Count; sq++)
                {
                    var p = Board.Actual(sq);
                    if (p.IsNone) continue;
                    int v = PieceValue(sq);
                    red += p.Side == Side.Red ? v : -v;
                }
                return Board.SideToMove == Side.Red ? red : -red;
            }

            private bool TimeUp()
            {
                if ((++_nodes & 255) != 0) return Aborted;
                if (_ct.IsCancellationRequested || (_timeMs > 0 && _clock.ElapsedMilliseconds > _timeMs)) Aborted = true;
                return Aborted;
            }

            private List<Move> Ordered(List<Move> moves)
            {
                return moves.OrderByDescending(m => Board.Actual(m.To).IsNone ? 0 : PieceValue(m.To) * 10 - PieceValue(m.From) / 10).ToList();
            }

            private int Negamax(int depth, int alpha, int beta, int ply)
            {
                if (TimeUp()) return 0;
                var moves = Board.GenerateLegalMoves();
                if (moves.Count == 0) return -Mate + ply;
                if (depth <= 0) return Quiesce(alpha, beta, ply, 4);
                foreach (var m in Ordered(moves))
                {
                    var (u, a, b) = Make(m);
                    int sc = -Negamax(depth - 1, -beta, -alpha, ply + 1);
                    Unmake(m, u, a, b);
                    if (Aborted) return 0;
                    if (sc >= beta) return sc;
                    if (sc > alpha) alpha = sc;
                }
                return alpha;
            }

            private int Quiesce(int alpha, int beta, int ply, int left)
            {
                int stand = Evaluate();
                if (stand >= beta || left == 0) return stand;
                if (stand > alpha) alpha = stand;
                var caps = Board.GenerateLegalMoves().Where(m => !Board.Actual(m.To).IsNone).ToList();
                foreach (var m in Ordered(caps))
                {
                    var (u, a, b) = Make(m);
                    int sc = -Quiesce(-beta, -alpha, ply + 1, left - 1);
                    Unmake(m, u, a, b);
                    if (TimeUp()) return 0;
                    if (sc >= beta) return sc;
                    if (sc > alpha) alpha = sc;
                }
                return alpha;
            }
        }
    }
}
