using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using DanGian.Core;

namespace DanGian.CoTuong.Bots
{
    public sealed class CoTuongBotOptions
    {
        /// <summary>Độ sâu tìm kiếm tối đa (nửa nước).</summary>
        public int MaxDepth { get; init; } = 4;

        /// <summary>Giới hạn thời gian nghĩ (ms); 0 = không giới hạn, chỉ dừng theo độ sâu.</summary>
        public int TimeLimitMs { get; init; }

        /// <summary>Chọn ngẫu nhiên trong các nước kém nước tốt nhất không quá ngần này (centipawn): hạ sức bot cho tự nhiên.</summary>
        public int RootNoiseCp { get; init; }

        /// <summary>Độ sâu tối đa của tìm kiếm ăn quân (quiescence).</summary>
        public int QuiescenceDepth { get; init; } = 8;

        /// <summary>Kích thước bảng chuyển vị: 2^bits mục (16 ≈ 1,5 MB).</summary>
        public int TranspositionTableBits { get; init; } = 16;
    }

    public sealed class SearchResult
    {
        public Move BestMove { get; }
        /// <summary>Điểm theo bên đi (centipawn); gần ±<see cref="CoTuongBot.MateScore"/> là có chiếu bí.</summary>
        public int Score { get; }
        public int Depth { get; }
        public long Nodes { get; }

        public SearchResult(Move bestMove, int score, int depth, long nodes)
        {
            BestMove = bestMove;
            Score = score;
            Depth = depth;
            Nodes = nodes;
        }
    }

    /// <summary>
    /// Bot cờ tướng: alpha-beta (negamax) + iterative deepening + quiescence + bảng chuyển vị +
    /// sắp xếp nước (nước TT, MVV-LVA, killer, history). Lặp lại thế cờ bằng một nước chiếu bị coi là thua
    /// (luật chiếu dai), lặp lại không chiếu là hoà. Thuần C#, chạy được trên luồng nền trong Unity.
    /// </summary>
    public sealed class CoTuongBot
    {
        public const int MateScore = 30000;
        private const int Infinity = 32000;
        private const int PerpetualCheckScore = 20000;
        private const byte FlagExact = 0, FlagLower = 1, FlagUpper = 2;

        private struct TtEntry
        {
            public ulong Key;
            public short Score;
            public sbyte Depth;
            public byte Flag;
            public short Move; // from * 90 + to, -1 = không có
        }

        private readonly CoTuongBotOptions _options;
        private readonly DeterministicRng _rng;
        private readonly TtEntry[] _tt;
        private readonly ulong _ttMask;
        private readonly Move[,] _killers = new Move[128, 2];
        private readonly int[] _history = new int[Square.Count * Square.Count];
        private readonly Dictionary<ulong, int> _repetition = new Dictionary<ulong, int>();
        private Position _pos = null!;
        private Stopwatch _clock = new Stopwatch();
        private CancellationToken _ct;
        private long _nodes;
        private bool _stopped;
        private bool _timeLimited;
        private bool _firstDepthDone;

        public CoTuongBotOptions Options => _options;

        public CoTuongBot(CoTuongBotOptions? options = null, ulong seed = 1)
        {
            _options = options ?? new CoTuongBotOptions();
            _rng = new DeterministicRng(seed);
            int bits = Math.Max(10, Math.Min(24, _options.TranspositionTableBits));
            _tt = new TtEntry[1 << bits];
            _ttMask = (ulong)(_tt.Length - 1);
        }

        public Move ChooseMove(CoTuongGame game, CancellationToken ct = default) => Think(game, ct).BestMove;

        public SearchResult Think(CoTuongGame game, CancellationToken ct = default)
        {
            if (game.Status != GameStatus.Ongoing) throw new RuleViolationException("Ván đã kết thúc.");
            return Think(game.Position, game.RecentPositionHashes, ct);
        }

        /// <param name="history">Hash các thế cờ đã xuất hiện (để tránh lặp nước); nên gồm cả thế hiện tại.</param>
        public SearchResult Think(Position position, IEnumerable<ulong>? history = null, CancellationToken ct = default)
        {
            _pos = position.Clone();
            _ct = ct;
            _nodes = 0;
            _stopped = false;
            _timeLimited = _options.TimeLimitMs > 0;
            _firstDepthDone = false;
            _clock = Stopwatch.StartNew();
            Array.Clear(_killers, 0, _killers.Length);
            Array.Clear(_history, 0, _history.Length);
            _repetition.Clear();
            if (history != null) foreach (var h in history) Push(h);
            Push(_pos.Hash);

            var rootMoves = _pos.GenerateLegalMoves();
            if (rootMoves.Count == 0) throw new RuleViolationException("Không còn nước đi.");
            if (rootMoves.Count == 1) return new SearchResult(rootMoves[0], 0, 0, 0);

            var scores = new int[rootMoves.Count];
            Move best = rootMoves[0];
            int bestScore = -Infinity, completedDepth = 0;
            int[] completedScores = new int[rootMoves.Count];

            for (int depth = 1; depth <= Math.Max(1, _options.MaxDepth); depth++)
            {
                OrderRoot(rootMoves, best);
                int alpha = -Infinity;
                Move iterBest = rootMoves[0];
                int iterScore = -Infinity;
                bool fullWindow = _options.RootNoiseCp > 0;
                for (int i = 0; i < rootMoves.Count; i++)
                {
                    int score = SearchChild(rootMoves[i], depth, fullWindow ? -Infinity : alpha, Infinity, 0);
                    if (_stopped && depth > 1) break;
                    scores[i] = score;
                    if (score > iterScore) { iterScore = score; iterBest = rootMoves[i]; }
                    if (score > alpha) alpha = score;
                }
                if (_stopped && depth > 1) break;
                _firstDepthDone = true;
                best = iterBest;
                bestScore = iterScore;
                completedDepth = depth;
                Array.Copy(scores, completedScores, scores.Length);
                if (Math.Abs(bestScore) >= MateScore - 200) break; // đã thấy chiếu bí
                if (_timeLimited && _clock.ElapsedMilliseconds * 3 > _options.TimeLimitMs) break; // không đủ giờ cho độ sâu kế tiếp
            }

            if (_options.RootNoiseCp > 0 && Math.Abs(bestScore) < MateScore - 200)
            {
                var near = new List<Move>();
                for (int i = 0; i < rootMoves.Count; i++)
                    if (completedScores[i] >= bestScore - _options.RootNoiseCp) near.Add(rootMoves[i]);
                best = near[_rng.NextInt(near.Count)];
            }
            return new SearchResult(best, bestScore, completedDepth, _nodes);
        }

        private int SearchChild(Move m, int depth, int alpha, int beta, int ply)
        {
            var captured = _pos.MakeMove(m);
            ulong hash = _pos.Hash;
            int score;
            if (_repetition.ContainsKey(hash))
            {
                // Lặp thế cờ: nếu nước này là nước chiếu thì bị xử chiếu dai (thua), ngược lại coi như hoà.
                score = _pos.IsInCheck(_pos.SideToMove) ? -PerpetualCheckScore : 0;
            }
            else
            {
                Push(hash);
                score = -Negamax(depth - 1, -beta, -alpha, ply + 1);
                Pop(hash);
            }
            _pos.UnmakeMove(m, captured);
            return score;
        }

        private int Negamax(int depth, int alpha, int beta, int ply)
        {
            if ((++_nodes & 2047) == 0) CheckStop();
            if (_stopped) return 0;

            bool inCheck = _pos.IsInCheck(_pos.SideToMove);
            if (inCheck && ply < 60) depth++; // gia hạn khi bị chiếu
            if (depth <= 0) return Quiesce(alpha, beta, ply, 0);

            ulong key = _pos.Hash;
            ref TtEntry entry = ref _tt[key & _ttMask];
            Move ttMove = default;
            bool hasTtMove = false;
            if (entry.Key == key)
            {
                if (entry.Move >= 0) { ttMove = new Move(entry.Move / 90, entry.Move % 90); hasTtMove = true; }
                if (entry.Depth >= depth)
                {
                    int s = FromTt(entry.Score, ply);
                    if (entry.Flag == FlagExact) return s;
                    if (entry.Flag == FlagLower && s >= beta) return s;
                    if (entry.Flag == FlagUpper && s <= alpha) return s;
                }
            }

            var moves = _pos.GenerateLegalMoves();
            if (moves.Count == 0) return -MateScore + ply; // chiếu bí hoặc hết nước: đều thua
            OrderMoves(moves, hasTtMove, ttMove, ply);

            int originalAlpha = alpha;
            int best = -Infinity;
            Move bestMove = moves[0];
            foreach (var m in moves)
            {
                bool quiet = _pos[m.To].IsNone;
                int score = SearchChild(m, depth, alpha, beta, ply);
                if (_stopped) return 0;
                if (score > best) { best = score; bestMove = m; }
                if (score > alpha) alpha = score;
                if (alpha >= beta)
                {
                    if (quiet && ply < 128)
                    {
                        if (_killers[ply, 0] != m) { _killers[ply, 1] = _killers[ply, 0]; _killers[ply, 0] = m; }
                        _history[m.From * Square.Count + m.To] += depth * depth;
                    }
                    break;
                }
            }

            entry.Key = key;
            entry.Depth = (sbyte)Math.Min(depth, 127);
            entry.Score = (short)ToTt(best, ply);
            entry.Flag = best <= originalAlpha ? FlagUpper : best >= beta ? FlagLower : FlagExact;
            entry.Move = (short)(bestMove.From * 90 + bestMove.To);
            return best;
        }

        private readonly List<Move> _qBuffer = new List<Move>(64);

        private int Quiesce(int alpha, int beta, int ply, int qDepth)
        {
            if ((++_nodes & 2047) == 0) CheckStop();
            if (_stopped) return 0;

            int stand = Evaluator.Evaluate(_pos);
            if (stand >= beta) return stand;
            if (stand > alpha) alpha = stand;
            if (qDepth >= _options.QuiescenceDepth) return stand;

            var captures = new List<Move>(16);
            _qBuffer.Clear();
            _pos.GeneratePseudoLegal(_qBuffer);
            foreach (var m in _qBuffer) if (!_pos[m.To].IsNone) captures.Add(m);
            captures.Sort((a, b) => Mvvlva(b).CompareTo(Mvvlva(a)));

            Side mover = _pos.SideToMove;
            foreach (var m in captures)
            {
                var captured = _pos.MakeMove(m);
                if (_pos.IsGeneralAttacked(mover)) { _pos.UnmakeMove(m, captured); continue; }
                int score = -Quiesce(-beta, -alpha, ply + 1, qDepth + 1);
                _pos.UnmakeMove(m, captured);
                if (_stopped) return 0;
                if (score >= beta) return score;
                if (score > alpha) alpha = score;
            }
            return alpha;
        }

        private int Mvvlva(Move m) =>
            Evaluator.PieceValue[(int)_pos[m.To].Type] * 16 - Evaluator.PieceValue[(int)_pos[m.From].Type] / 16;

        private void OrderMoves(List<Move> moves, bool hasTtMove, Move ttMove, int ply)
        {
            var keys = new int[moves.Count];
            for (int i = 0; i < moves.Count; i++)
            {
                var m = moves[i];
                int k;
                if (hasTtMove && m == ttMove) k = 10_000_000;
                else if (!_pos[m.To].IsNone) k = 5_000_000 + Mvvlva(m);
                else if (ply < 128 && m == _killers[ply, 0]) k = 4_000_000;
                else if (ply < 128 && m == _killers[ply, 1]) k = 3_900_000;
                else k = Math.Min(_history[m.From * Square.Count + m.To], 3_000_000);
                keys[i] = k;
            }
            var arr = moves.ToArray();
            Array.Sort(keys, arr);
            moves.Clear();
            for (int i = arr.Length - 1; i >= 0; i--) moves.Add(arr[i]);
        }

        private void OrderRoot(List<Move> moves, Move first)
        {
            int idx = moves.IndexOf(first);
            if (idx > 0) { moves.RemoveAt(idx); moves.Insert(0, first); }
        }

        private void CheckStop()
        {
            if (_ct.IsCancellationRequested || (_timeLimited && _firstDepthDone && _clock.ElapsedMilliseconds >= _options.TimeLimitMs))
                _stopped = true;
        }

        private void Push(ulong h) => _repetition[h] = _repetition.TryGetValue(h, out var n) ? n + 1 : 1;

        private void Pop(ulong h)
        {
            if (_repetition[h] <= 1) _repetition.Remove(h);
            else _repetition[h]--;
        }

        private static int ToTt(int score, int ply) =>
            score > MateScore - 1000 ? score + ply : score < -MateScore + 1000 ? score - ply : score;

        private static int FromTt(int score, int ply) =>
            score > MateScore - 1000 ? score - ply : score < -MateScore + 1000 ? score + ply : score;
    }

    /// <summary>Tạo bot theo mức độ và gợi ý nước đi.</summary>
    public static class CoTuongBots
    {
        public static CoTuongBotOptions OptionsFor(BotLevel level)
        {
            switch (level)
            {
                case BotLevel.Easy: return new CoTuongBotOptions { MaxDepth = 1, QuiescenceDepth = 1, RootNoiseCp = 150 };
                case BotLevel.Medium: return new CoTuongBotOptions { MaxDepth = 3, QuiescenceDepth = 6, RootNoiseCp = 25 };
                case BotLevel.Hard: return new CoTuongBotOptions { MaxDepth = 6, TimeLimitMs = 1500 };
                default: return new CoTuongBotOptions { MaxDepth = 12, TimeLimitMs = 4000, TranspositionTableBits = 18 };
            }
        }

        public static CoTuongBot Create(BotLevel level, ulong seed = 1) => new CoTuongBot(OptionsFor(level), seed);

        /// <summary>Gợi ý nước đi. Chỉ có ở chế độ chơi đơn: trận có người thật không được trợ giúp.</summary>
        public static Move Hint(CoTuongGame game, ulong seed = 1)
        {
            if (!game.Mode.AllowsRuleModifiers()) throw new RuleViolationException("Chỉ có gợi ý khi chơi đơn.");
            return Create(BotLevel.Hard, seed).ChooseMove(game);
        }
    }
}
