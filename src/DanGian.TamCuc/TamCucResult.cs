using System.Collections.Generic;

namespace DanGian.TamCuc
{
    public sealed class SeatResult
    {
        public int Seat { get; }
        public int CapturedCards { get; }
        public int TricksWon { get; }

        /// <summary>Bị "móm / cháy": thắng ít hơn <see cref="RuleSet.MinTricksToAvoidMom"/> lượt.</summary>
        public bool IsMom { get; }

        /// <summary>Số lượt thắng so với mốc hoà vốn (âm = lỗ, 0 = hoà, dương = lãi).</summary>
        public int TricksVsBreakEven { get; }

        public SeatResult(int seat, int capturedCards, int tricksWon, bool isMom, int tricksVsBreakEven)
        {
            Seat = seat;
            CapturedCards = capturedCards;
            TricksWon = tricksWon;
            IsMom = isMom;
            TricksVsBreakEven = tricksVsBreakEven;
        }
    }

    /// <summary>Kết quả chưng ở lượt chót.</summary>
    public sealed class ChungOutcome
    {
        public int CallerSeat { get; }
        public Combo Combo { get; }

        /// <summary>true nếu người chưng thắng lượt chót (ăn thưởng).</summary>
        public bool Succeeded => BeatenBySeat < 0;

        /// <summary>Ghế đã đè trúng (người chưng phải đền); -1 nếu chưng thành công.</summary>
        public int BeatenBySeat { get; }

        public ChungOutcome(int callerSeat, Combo combo, int beatenBySeat)
        {
            CallerSeat = callerSeat;
            Combo = combo;
            BeatenBySeat = beatenBySeat;
        }
    }

    /// <summary>
    /// Kết quả thuần luật của một ván. Việc quy ra điểm (thưởng chưng, đền điểm, móm...) do lớp chế độ chơi
    /// quyết định, không nằm trong lõi luật (và không bao giờ là tiền thật).
    /// </summary>
    public sealed class TamCucResult
    {
        public IReadOnlyList<SeatResult> Seats { get; }

        /// <summary>Người thắng lượt chót.</summary>
        public int LastTrickWinner { get; }

        /// <summary>Thông tin chưng; null nếu không ai gọi chưng.</summary>
        public ChungOutcome? Chung { get; }

        public TamCucResult(IReadOnlyList<SeatResult> seats, int lastTrickWinner, ChungOutcome? chung)
        {
            Seats = seats;
            LastTrickWinner = lastTrickWinner;
            Chung = chung;
        }
    }
}
