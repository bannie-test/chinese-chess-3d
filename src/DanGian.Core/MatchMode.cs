namespace DanGian.Core
{
    /// <summary>
    /// Chế độ trận. Quy tắc công bằng: chỉ <see cref="Solo"/> (chơi đơn / roguelike với bot)
    /// được phép gắn modifier thay đổi luật. Mọi trận có người thật đều chạy luật gốc.
    /// </summary>
    public enum MatchMode
    {
        /// <summary>Chơi đơn với bot, cho phép lá Bùa / modifier.</summary>
        Solo = 0,
        /// <summary>Đấu thường giữa người chơi: luật gốc (có thể chọn biến thể luật làng), không modifier.</summary>
        Casual = 1,
        /// <summary>Đấu hạng: luật gốc, không modifier.</summary>
        Ranked = 2,
    }

    public static class MatchModeExtensions
    {
        public static bool AllowsRuleModifiers(this MatchMode mode) => mode == MatchMode.Solo;
    }
}
