namespace DanGian.TamCuc.Scoring
{
    /// <summary>
    /// Bảng điểm Tam cúc. Điểm luôn có tổng bằng 0 (người lỗ trả cho người lãi, như chơi thật).
    /// Điểm chỉ là điểm trong game, không bao giờ quy đổi ra tiền.
    /// </summary>
    public sealed class TamCucScoreTable
    {
        /// <summary>
        /// Điểm cho mỗi lượt chênh lệch giữa hai người: ai thắng ít lượt hơn trả cho người thắng nhiều hơn.
        /// Khi cả ván đánh lẻ (8 lượt), tổng mỗi người bằng 4 × (số lượt thắng − mốc hoà vốn 2) × giá trị này.
        /// </summary>
        public int PointsPerTrickDifference { get; init; } = 1;

        /// <summary>Người bị móm trả khoản này cho mỗi người không bị móm.</summary>
        public int MomPenalty { get; init; } = 2;

        /// <summary>Hệ số nhân cho mức chưng.</summary>
        public int ChungUnit { get; init; } = 1;

        /// <summary>
        /// Bị đè thì người chưng đền cho người đè: mức chưng × hệ số này.
        /// Mặc định 3: đúng bằng số người chưng lẽ ra nhận được từ 3 nhà nếu thắng.
        /// </summary>
        public int ChungBeatenMultiplier { get; init; } = 3;

        /// <summary>Mức chưng ba Xe–Pháo–Mã đỏ.</summary>
        public int ChungTrioLowerRedValue { get; init; } = 4;

        /// <summary>Mức chưng ba Xe–Pháo–Mã đen (bộ yếu hơn nên thưởng cao hơn).</summary>
        public int ChungTrioLowerBlackValue { get; init; } = 5;

        public static TamCucScoreTable Standard { get; } = new TamCucScoreTable();

        /// <summary>
        /// Mức chưng của một bộ: đôi càng yếu càng cao. Với luật chuẩn: đôi Xe đỏ = 1, Xe đen = 2, …, Tốt đỏ = 7, Tốt đen = 8.
        /// Trả 0 nếu bộ không được chưng.
        /// </summary>
        public int ChungValue(ComboType type, int strength, RuleSet rules)
        {
            if (type == ComboType.Pair && strength <= rules.ChungMaxPairStrength)
                return 1 + rules.ChungMaxPairStrength - strength;
            if (type == ComboType.TrioLower && rules.ChungAllowTrioLower)
                return strength == (int)CardColor.Red ? ChungTrioLowerRedValue : ChungTrioLowerBlackValue;
            return 0;
        }
    }
}
