using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.Core;

namespace DanGian.CoTuong
{
    /// <summary>
    /// Một ván cờ tướng: giữ thế cờ, kiểm tra nước đi, lịch sử, điều kiện kết thúc và phát sự kiện.
    /// Chạy trên server khi đấu online; client chỉ gửi nước đi dạng ICCS.
    /// </summary>
    public sealed class CoTuongGame : ICoTuongMatch
    {
        private sealed class HistoryEntry
        {
            public Move Move;
            public Piece Captured;
            public Side Mover;
            public bool GivesCheck;
            public ulong HashAfter;
            public int PliesWithoutCaptureBefore;
        }

        private readonly Position _position;
        private readonly List<HistoryEntry> _history = new List<HistoryEntry>();
        private readonly List<CoTuongEvent> _events = new List<CoTuongEvent>();
        private readonly ulong _startHash;
        private List<Move>? _legalCache;

        public CoTuongRules Rules { get; }
        public MatchMode Mode { get; }
        public GameStatus Status { get; private set; } = GameStatus.Ongoing;
        public EndReason EndReason { get; private set; } = EndReason.None;
        public int PliesWithoutCapture { get; private set; }

        public CoTuongGame(CoTuongRules? rules = null, MatchMode mode = MatchMode.Casual, string? startFen = null)
        {
            Rules = rules ?? CoTuongRules.Standard;
            Mode = mode;
            _position = Position.FromFen(startFen ?? Position.InitialFen);
            _startHash = _position.Hash;
            CheckNoMoves();
        }

        /// <summary>Bản sao thế cờ hiện tại (sửa bản sao không ảnh hưởng ván).</summary>
        public Position Position => _position.Clone();
        public Side SideToMove => _position.SideToMove;
        public int Ply => _history.Count;
        public bool IsInCheck => _position.IsInCheck(_position.SideToMove);
        public IReadOnlyList<CoTuongEvent> Events => _events;
        public IReadOnlyList<Move> MoveHistory => _history.Select(h => h.Move).ToArray();

        /// <summary>Hash các thế cờ từ lần ăn quân gần nhất đến hiện tại (gồm cả thế hiện tại); bot dùng để tránh lặp nước.</summary>
        public IReadOnlyList<ulong> RecentPositionHashes
        {
            get
            {
                var list = new List<ulong>();
                int windowStart = _history.Count - PliesWithoutCapture;
                if (windowStart == 0) list.Add(_startHash);
                for (int i = Math.Max(0, windowStart - 1); i < _history.Count; i++) list.Add(_history[i].HashAfter);
                return list;
            }
        }

        public IReadOnlyList<Move> LegalMoves =>
            Status != GameStatus.Ongoing ? (IReadOnlyList<Move>)Array.Empty<Move>() : (_legalCache ??= _position.GenerateLegalMoves());

        public IEnumerable<Move> LegalMovesFrom(int square) => LegalMoves.Where(m => m.From == square);

        public void MakeMove(string iccs) => MakeMove(Move.Parse(iccs));

        public SeenPiece See(int square) => SeenPiece.Of(_position[square]);

        /// <summary>Đi một nước và trả về kết quả (quân bị ăn, có chiếu không) cho màn chơi.</summary>
        public PlayedMove Play(Move move)
        {
            Side mover = _position.SideToMove;
            Piece moved = _position[move.From], captured = _position[move.To];
            MakeMove(move);
            return new PlayedMove(move, mover, moved, false, captured, false, _history[_history.Count - 1].GivesCheck);
        }

        public void MakeMove(Move move)
        {
            if (Status != GameStatus.Ongoing) throw new RuleViolationException("Ván đã kết thúc.");
            if (!LegalMoves.Contains(move)) throw new RuleViolationException("Nước đi không hợp lệ: " + move);

            Side mover = _position.SideToMove;
            Piece moved = _position[move.From];
            int before = PliesWithoutCapture;
            Piece captured = _position.MakeMove(move);
            _legalCache = null;
            bool givesCheck = _position.IsInCheck(_position.SideToMove);
            PliesWithoutCapture = captured.IsNone ? PliesWithoutCapture + 1 : 0;

            _history.Add(new HistoryEntry
            {
                Move = move, Captured = captured, Mover = mover, GivesCheck = givesCheck,
                HashAfter = _position.Hash, PliesWithoutCaptureBefore = before,
            });
            int ply = _history.Count;
            Emit(seq => new MoveMadeEvent(seq, ply, move, mover, moved, captured, givesCheck));

            if (CheckNoMoves()) return;
            if (CheckRepetition()) return;
            if (Rules.MaxPliesWithoutCapture > 0 && PliesWithoutCapture >= Rules.MaxPliesWithoutCapture)
                End(GameStatus.Draw, EndReason.MoveLimit);
        }

        /// <summary>Hồi nước. Chỉ cho phép khi chơi đơn với bot, không bao giờ ở trận có người thật.</summary>
        public void Undo()
        {
            if (!Mode.AllowsRuleModifiers()) throw new RuleViolationException("Chỉ được hồi nước khi chơi đơn.");
            if (_history.Count == 0) throw new RuleViolationException("Chưa có nước nào để hồi.");
            var last = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            _position.UnmakeMove(last.Move, last.Captured);
            PliesWithoutCapture = last.PliesWithoutCaptureBefore;
            Status = GameStatus.Ongoing;
            EndReason = EndReason.None;
            _legalCache = null;
            Emit(seq => new MoveUndoneEvent(seq, last.Move));
        }

        /// <summary>Điểm trận cho xếp hạng: 1 thắng, 0.5 hoà, 0 thua.</summary>
        public double ScoreFor(Side side)
        {
            switch (Status)
            {
                case GameStatus.RedWins: return side == Side.Red ? 1 : 0;
                case GameStatus.BlackWins: return side == Side.Black ? 1 : 0;
                case GameStatus.Draw: return 0.5;
                default: throw new RuleViolationException("Ván chưa kết thúc.");
            }
        }

        public void Resign(Side side) => EndManually(side == Side.Red ? GameStatus.BlackWins : GameStatus.RedWins, EndReason.Resignation);

        /// <summary>Hết giờ: đồng hồ do server quản lý, gọi hàm này khi một bên hết thời gian.</summary>
        public void Timeout(Side side) => EndManually(side == Side.Red ? GameStatus.BlackWins : GameStatus.RedWins, EndReason.Timeout);

        public void AgreeDraw() => EndManually(GameStatus.Draw, EndReason.Agreement);

        private void EndManually(GameStatus status, EndReason reason)
        {
            if (Status != GameStatus.Ongoing) throw new RuleViolationException("Ván đã kết thúc.");
            End(status, reason);
        }

        private bool CheckNoMoves()
        {
            if (_position.GenerateLegalMoves().Count > 0) return false;
            var loser = _position.SideToMove;
            End(loser == Side.Red ? GameStatus.BlackWins : GameStatus.RedWins,
                _position.IsInCheck(loser) ? EndReason.Checkmate : EndReason.NoLegalMoves);
            return true;
        }

        private bool CheckRepetition()
        {
            if (Rules.RepetitionCount <= 1) return false;
            ulong current = _position.Hash;
            // Chỉ xét từ lần ăn quân gần nhất trở đi: trước đó không thể lặp lại thế cờ.
            int windowStart = _history.Count - PliesWithoutCapture;
            int occurrences = 1;
            int firstIndex = -1;
            for (int i = _history.Count - 2; i >= windowStart - 1 && i >= -1; i--)
            {
                ulong h = i >= 0 ? _history[i].HashAfter : _startHash;
                if (h == current)
                {
                    occurrences++;
                    firstIndex = i;
                }
            }
            if (occurrences < Rules.RepetitionCount) return false;

            if (Rules.PerpetualCheckLoses)
            {
                // Các nước trong chu kỳ: từ sau lần xuất hiện sớm nhất đến hiện tại.
                var cycle = _history.Skip(firstIndex + 1).ToList();
                bool redAllCheck = cycle.Where(e => e.Mover == Side.Red).All(e => e.GivesCheck);
                bool blackAllCheck = cycle.Where(e => e.Mover == Side.Black).All(e => e.GivesCheck);
                if (redAllCheck && !blackAllCheck) { End(GameStatus.BlackWins, EndReason.PerpetualCheck); return true; }
                if (blackAllCheck && !redAllCheck) { End(GameStatus.RedWins, EndReason.PerpetualCheck); return true; }
            }
            End(GameStatus.Draw, EndReason.Repetition);
            return true;
        }

        private void End(GameStatus status, EndReason reason)
        {
            Status = status;
            EndReason = reason;
            _legalCache = null;
            Emit(seq => new CoTuongGameEndedEvent(seq, status, reason));
        }

        private void Emit(Func<int, CoTuongEvent> factory) => _events.Add(factory(_events.Count));
    }
}
