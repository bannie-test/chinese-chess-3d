namespace DanGian.TamCuc.Bots
{
    /// <summary>
    /// Bot dùng hàm này để đánh giá một kết cục từ góc nhìn một ghế. Khi có bảng điểm chính thức,
    /// chỉnh các trọng số ở đây cho khớp để bot chơi đúng theo cách tính điểm.
    /// </summary>
    public sealed class TamCucBotUtility
    {
        /// <summary>Phạt thêm khi bị móm.</summary>
        public double MomPenalty { get; init; } = 3;

        /// <summary>Thưởng khi chưng thành công / phạt khi bị đè; người đè được nhận khoản này.</summary>
        public double ChungBonus { get; init; } = 4;

        public static TamCucBotUtility Default { get; } = new TamCucBotUtility();

        public double Evaluate(int seat, System.Collections.Generic.IReadOnlyList<int> tricks, int chungCaller, int lastWinner, RuleSet rules)
        {
            double u = tricks[seat] - rules.BreakEvenTricks;
            if (tricks[seat] < rules.MinTricksToAvoidMom) u -= MomPenalty;
            if (chungCaller >= 0)
            {
                bool ok = lastWinner == chungCaller;
                if (seat == chungCaller) u += ok ? ChungBonus : -ChungBonus;
                else if (!ok && seat == lastWinner) u += ChungBonus;
            }
            return u;
        }

        public double Evaluate(int seat, TamCucResult result, RuleSet rules)
        {
            var tricks = new int[4];
            foreach (var s in result.Seats) tricks[s.Seat] = s.TricksWon;
            return Evaluate(seat, tricks, result.Chung?.CallerSeat ?? -1, result.LastTrickWinner, rules);
        }
    }
}
