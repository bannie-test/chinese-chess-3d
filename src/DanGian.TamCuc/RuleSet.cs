namespace DanGian.TamCuc
{
    /// <summary>
    /// Bộ luật Tam cúc cấu hình được. Mỗi vùng / làng chơi một kiểu, nên mọi điểm còn tranh cãi
    /// đều là một tuỳ chọn ở đây thay vì viết cứng trong code.
    /// Các giá trị mặc định là giả định ban đầu, CẦN XÁC NHẬN lại với người chơi thật (xem docs/tam-cuc-rules.md).
    /// </summary>
    public sealed class RuleSet
    {
        public const int PlayerCount = 4;
        public const int CardsPerPlayer = 8;

        /// <summary>Tên hiển thị của biến thể luật.</summary>
        public string Name { get; init; } = "Chuẩn";

        /// <summary>Cho phép đôi Tướng ông (đỏ) + Tướng bà (đen); là đôi mạnh nhất.</summary>
        public bool AllowGeneralPair { get; init; } = true;

        /// <summary>
        /// true: Tướng–Sĩ–Tượng chặn được Xe–Pháo–Mã (cùng là "bộ ba").
        /// false: hai loại bộ ba là hai kiểu riêng, chỉ chặn được bộ cùng loại.
        /// </summary>
        public bool TrioUpperBeatsLower { get; init; } = true;

        /// <summary>Cho phép đánh 3 Tốt cùng màu.</summary>
        public bool AllowSoldiers3 { get; init; } = true;

        /// <summary>Cho phép Tứ tử (4 Tốt cùng màu).</summary>
        public bool AllowSoldiers4 { get; init; } = true;

        /// <summary>Cho phép Ngũ tử (5 Tốt cùng màu).</summary>
        public bool AllowSoldiers5 { get; init; } = true;

        /// <summary>Bắt buộc chặn nếu có bộ chặn được (không được úp bài để giấu).</summary>
        public bool MustBeatIfPossible { get; init; } = false;

        /// <summary>Số lá tối thiểu phải ăn được để không bị "treo".</summary>
        public int MinCapturedCardsToSurvive { get; init; } = 3;

        /// <summary>Cho phép "chưng" (tuyên bố sẽ thắng lượt cuối) trước khi ra lá đầu tiên.</summary>
        public bool EnableChung { get; init; } = true;

        public static RuleSet Standard { get; } = new RuleSet();
    }
}
