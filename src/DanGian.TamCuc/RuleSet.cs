namespace DanGian.TamCuc
{
    /// <summary>
    /// Bộ luật Tam cúc cấu hình được. Mặc định theo luật đã xác nhận (xem docs/tam-cuc-rules.md);
    /// các biến thể làng khác chỉ cần đổi tuỳ chọn, không sửa code.
    /// </summary>
    public sealed class RuleSet
    {
        public const int PlayerCount = 4;
        public const int CardsPerPlayer = 8;

        /// <summary>Tên hiển thị của biến thể luật.</summary>
        public string Name { get; init; } = "Chuẩn";

        /// <summary>Cho phép đôi Tướng ông (đỏ) + Tướng bà (đen). Luật chuẩn: không.</summary>
        public bool AllowGeneralPair { get; init; } = false;

        /// <summary>
        /// true: Tướng–Sĩ–Tượng chặn được Xe–Pháo–Mã (cùng là "bộ ba"). Luật chuẩn: có.
        /// false: hai loại bộ ba là hai kiểu riêng.
        /// </summary>
        public bool TrioUpperBeatsLower { get; init; } = true;

        /// <summary>Cho phép đánh 3 Tốt cùng màu. Luật chuẩn: không.</summary>
        public bool AllowSoldiers3 { get; init; } = false;

        /// <summary>Cho phép Tứ tử (4 Tốt cùng màu). Luật chuẩn: có.</summary>
        public bool AllowSoldiers4 { get; init; } = true;

        /// <summary>Cho phép Ngũ tử (5 Tốt cùng màu). Luật chuẩn: có.</summary>
        public bool AllowSoldiers5 { get; init; } = true;

        /// <summary>Bắt buộc chặn nếu có bộ chặn được. Luật chuẩn: không (được úp để giấu bài).</summary>
        public bool MustBeatIfPossible { get; init; } = false;

        /// <summary>Số lượt tối thiểu phải thắng để không bị "móm / cháy". Luật chuẩn: 1.</summary>
        public int MinTricksToAvoidMom { get; init; } = 1;

        /// <summary>
        /// Số lượt thắng để hoà vốn (ăn lại đủ số lá được chia). Bàn 4 người: 2
        /// (bàn 3 người là 3, bàn 2 người là 8, khi hỗ trợ các bàn đó).
        /// </summary>
        public int BreakEvenTricks { get; init; } = 2;

        /// <summary>Cho phép gọi "chưng" khi dẫn lượt chót.</summary>
        public bool EnableChung { get; init; } = true;

        /// <summary>
        /// Đôi mạnh nhất được dùng để chưng, tính theo sức mạnh đôi (bậc * 2 + màu).
        /// Mặc định 9 = đôi Xe đỏ; đôi Tốt đen (2) là đôi yếu nhất, chưng thắng được thưởng cao nhất.
        /// </summary>
        public int ChungMaxPairStrength { get; init; } = (int)CardRank.Chariot * 2 + (int)CardColor.Red;

        /// <summary>Cho phép "chưng ba" bằng Xe–Pháo–Mã.</summary>
        public bool ChungAllowTrioLower { get; init; } = true;

        public static RuleSet Standard { get; } = new RuleSet();
    }
}
