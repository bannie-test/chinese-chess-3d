using DanGian.Core;

namespace DanGian.CoTuong
{
    public abstract class CoTuongEvent : IGameEvent
    {
        public int Sequence { get; }
        protected CoTuongEvent(int sequence) { Sequence = sequence; }
    }

    /// <summary>Một nước đi. Lớp hiển thị dùng sự kiện này để chạy animation đi quân / ăn quân / chiếu tướng theo skin.</summary>
    public sealed class MoveMadeEvent : CoTuongEvent
    {
        public int Ply { get; }
        public Move Move { get; }
        public Side Mover { get; }
        public Piece MovedPiece { get; }
        public Piece Captured { get; }
        public bool GivesCheck { get; }

        public MoveMadeEvent(int sequence, int ply, Move move, Side mover, Piece movedPiece, Piece captured, bool givesCheck)
            : base(sequence)
        {
            Ply = ply;
            Move = move;
            Mover = mover;
            MovedPiece = movedPiece;
            Captured = captured;
            GivesCheck = givesCheck;
        }

        public bool IsCapture => !Captured.IsNone;
    }

    public sealed class MoveUndoneEvent : CoTuongEvent
    {
        public Move Move { get; }
        public MoveUndoneEvent(int sequence, Move move) : base(sequence) { Move = move; }
    }

    public sealed class CoTuongGameEndedEvent : CoTuongEvent
    {
        public GameStatus Status { get; }
        public EndReason Reason { get; }

        public CoTuongGameEndedEvent(int sequence, GameStatus status, EndReason reason) : base(sequence)
        {
            Status = status;
            Reason = reason;
        }
    }

    public enum GameStatus
    {
        Ongoing,
        RedWins,
        BlackWins,
        Draw,
    }

    public enum EndReason
    {
        None,
        /// <summary>Chiếu bí.</summary>
        Checkmate,
        /// <summary>Hết nước đi (bị vây) — trong cờ tướng bên hết nước bị xử thua.</summary>
        NoLegalMoves,
        /// <summary>Chiếu dai.</summary>
        PerpetualCheck,
        /// <summary>Lặp nước, xử hoà.</summary>
        Repetition,
        /// <summary>Quá số nước không ăn quân.</summary>
        MoveLimit,
        Resignation,
        Timeout,
        /// <summary>Hai bên đồng ý hoà.</summary>
        Agreement,
    }
}
