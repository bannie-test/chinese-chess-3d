namespace DanGian.CoTuong
{
    /// <summary>
    /// Máy có nhận lời cầu hoà không. Nhận khi thế cờ cân bằng sau khai cuộc, hoặc khi máy đang kém.
    /// Không nhận khi máy đang hơn rõ (người chơi không dùng cầu hoà để thoát ván thua).
    /// </summary>
    public static class DrawOffer
    {
        /// <summary>Số nửa nước tối thiểu trước khi máy chịu hoà một thế cân bằng.</summary>
        public const int MinPlies = 30;
        /// <summary>Máy hơn không quá ngần này (centipawn) thì coi là cân bằng.</summary>
        public const int EvenMargin = 80;
        /// <summary>Máy kém từ ngần này trở lên thì nhận hoà ngay.</summary>
        public const int BehindMargin = 200;

        /// <param name="botAdvantage">Chênh lệch theo góc nhìn của máy (dương = máy hơn).</param>
        public static bool BotAccepts(int botAdvantage, int ply) =>
            botAdvantage <= -BehindMargin || (ply >= MinPlies && botAdvantage <= EvenMargin);
    }
}
