namespace DanGian.CoTuong
{
    /// <summary>Tuỳ chọn luật kết thúc ván cờ tướng.</summary>
    public sealed class CoTuongRules
    {
        /// <summary>Số nửa nước liên tiếp không ăn quân thì xử hoà (120 = 60 nước mỗi bên). 0 = tắt.</summary>
        public int MaxPliesWithoutCapture { get; init; } = 120;

        /// <summary>Thế cờ lặp lại bao nhiêu lần thì xét lặp nước.</summary>
        public int RepetitionCount { get; init; } = 3;

        /// <summary>
        /// Khi lặp nước: nếu một bên chiếu liên tục trong cả chu kỳ còn bên kia thì không, bên chiếu dai bị xử thua.
        /// Ngược lại xử hoà. (Luật "đuổi dai" chưa được cài; xem docs.)
        /// </summary>
        public bool PerpetualCheckLoses { get; init; } = true;

        public static CoTuongRules Standard { get; } = new CoTuongRules();
    }
}
