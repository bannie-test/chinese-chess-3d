using System.Collections.Generic;

namespace DanGian.TamCuc
{
    public sealed class SeatResult
    {
        public int Seat { get; }
        public int CapturedCards { get; }
        public int TricksWon { get; }

        /// <summary>false nghĩa là bị "treo" (ăn chưa đủ số lá tối thiểu).</summary>
        public bool Survived { get; }

        public bool DeclaredChung { get; }

        /// <summary>Có chưng và đúng là thắng lượt cuối.</summary>
        public bool ChungSucceeded { get; }

        public SeatResult(int seat, int capturedCards, int tricksWon, bool survived, bool declaredChung, bool chungSucceeded)
        {
            Seat = seat;
            CapturedCards = capturedCards;
            TricksWon = tricksWon;
            Survived = survived;
            DeclaredChung = declaredChung;
            ChungSucceeded = chungSucceeded;
        }
    }

    /// <summary>
    /// Kết quả thuần luật của một ván. Việc quy ra điểm hạng / phần thưởng do lớp chế độ chơi quyết định,
    /// không nằm trong lõi luật (và không bao giờ là tiền thật).
    /// </summary>
    public sealed class TamCucResult
    {
        public IReadOnlyList<SeatResult> Seats { get; }

        /// <summary>Người thắng lượt cuối.</summary>
        public int LastTrickWinner { get; }

        public TamCucResult(IReadOnlyList<SeatResult> seats, int lastTrickWinner)
        {
            Seats = seats;
            LastTrickWinner = lastTrickWinner;
        }
    }
}
