using System.Collections.Generic;

namespace DanGian.TamCuc
{
    /// <summary>Một lượt ra bài trên chiếu, như người xem thấy.</summary>
    public sealed class VisiblePlay
    {
        public int Seat { get; }
        public bool FaceDown { get; }
        public int CardCount { get; }

        /// <summary>null nếu là lá úp của người khác.</summary>
        public IReadOnlyList<Card>? Cards { get; }

        public Combo? Combo { get; }

        public VisiblePlay(int seat, bool faceDown, int cardCount, IReadOnlyList<Card>? cards, Combo? combo)
        {
            Seat = seat;
            FaceDown = faceDown;
            CardCount = cardCount;
            Cards = cards;
            Combo = combo;
        }
    }

    /// <summary>
    /// Toàn bộ thông tin một ghế được phép biết. Server chỉ gửi object này cho client (và bot chỉ
    /// được đọc object này), nhờ đó không thể soi bài người khác bằng cách hack client.
    /// </summary>
    public sealed class PlayerView
    {
        public int Seat { get; init; }
        public GamePhase Phase { get; init; }
        public IReadOnlyList<Card> Hand { get; init; } = new Card[0];
        public IReadOnlyList<int> HandCounts { get; init; } = new int[0];
        public IReadOnlyList<int> CapturedCounts { get; init; } = new int[0];
        public IReadOnlyList<int> TricksWon { get; init; } = new int[0];
        /// <summary>Ghế đang gọi chưng ở lượt chót, -1 nếu không có.</summary>
        public int ChungCaller { get; init; } = -1;
        public int TrickIndex { get; init; }
        public int Leader { get; init; }
        public int ToAct { get; init; }
        public IReadOnlyList<VisiblePlay> CurrentTrick { get; init; } = new VisiblePlay[0];

        /// <summary>Ghế đang giữ bộ mạnh nhất trong lượt hiện tại, -1 nếu chưa ai ra.</summary>
        public int WinningSeat { get; init; } = -1;

        public TamCucResult? Result { get; init; }
    }

    public enum GamePhase
    {
        Playing,
        Finished,
    }
}
