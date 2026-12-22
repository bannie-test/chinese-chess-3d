using System.Collections.Generic;
using DanGian.Core;

namespace DanGian.TamCuc
{
    /// <summary>
    /// Sự kiện ván Tam cúc. Server lưu bản đầy đủ; client chỉ nhận bản đã qua <see cref="RedactFor"/>
    /// để không lộ lá úp của người khác.
    /// </summary>
    public abstract class TamCucEvent : IGameEvent
    {
        public int Sequence { get; }

        protected TamCucEvent(int sequence) { Sequence = sequence; }

        /// <summary>Bản sự kiện mà ghế <paramref name="viewerSeat"/> được phép thấy (-1 = khán giả).</summary>
        public virtual TamCucEvent RedactFor(int viewerSeat) => this;
    }

    public sealed class GameStartedEvent : TamCucEvent
    {
        public int FirstLeader { get; }
        public MatchMode Mode { get; }
        public string RuleSetName { get; }

        public GameStartedEvent(int sequence, int firstLeader, MatchMode mode, string ruleSetName) : base(sequence)
        {
            FirstLeader = firstLeader;
            Mode = mode;
            RuleSetName = ruleSetName;
        }
    }

    public sealed class ChungDeclaredEvent : TamCucEvent
    {
        public int Seat { get; }
        public ChungDeclaredEvent(int sequence, int seat) : base(sequence) { Seat = seat; }
    }

    public sealed class CardsPlayedEvent : TamCucEvent
    {
        public int Seat { get; }
        public int TrickIndex { get; }
        public bool FaceDown { get; }
        public int CardCount { get; }

        /// <summary>Các lá đã ra; null nếu bị che (lá úp của người khác).</summary>
        public IReadOnlyList<Card>? Cards { get; }

        /// <summary>Bộ bài khi ra ngửa; null khi úp.</summary>
        public Combo? Combo { get; }

        /// <summary>true nếu lượt ra này đang là bộ mạnh nhất trên chiếu.</summary>
        public bool IsNowWinning { get; }

        public CardsPlayedEvent(int sequence, int seat, int trickIndex, bool faceDown, int cardCount,
            IReadOnlyList<Card>? cards, Combo? combo, bool isNowWinning) : base(sequence)
        {
            Seat = seat;
            TrickIndex = trickIndex;
            FaceDown = faceDown;
            CardCount = cardCount;
            Cards = cards;
            Combo = combo;
            IsNowWinning = isNowWinning;
        }

        public override TamCucEvent RedactFor(int viewerSeat)
        {
            if (!FaceDown || viewerSeat == Seat || Cards == null) return this;
            return new CardsPlayedEvent(Sequence, Seat, TrickIndex, FaceDown, CardCount, null, null, IsNowWinning);
        }
    }

    public sealed class TrickWonEvent : TamCucEvent
    {
        public int WinnerSeat { get; }
        public int TrickIndex { get; }
        public Combo WinningCombo { get; }
        public int CapturedCount { get; }
        public bool IsLastTrick { get; }

        public TrickWonEvent(int sequence, int winnerSeat, int trickIndex, Combo winningCombo, int capturedCount, bool isLastTrick)
            : base(sequence)
        {
            WinnerSeat = winnerSeat;
            TrickIndex = trickIndex;
            WinningCombo = winningCombo;
            CapturedCount = capturedCount;
            IsLastTrick = isLastTrick;
        }
    }

    public sealed class GameEndedEvent : TamCucEvent
    {
        public TamCucResult Result { get; }
        public GameEndedEvent(int sequence, TamCucResult result) : base(sequence) { Result = result; }
    }
}
