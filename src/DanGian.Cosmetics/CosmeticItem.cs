using System.Text.RegularExpressions;

namespace DanGian.Cosmetics
{
    /// <summary>Loại vật phẩm trang trí.</summary>
    public enum CosmeticCategory
    {
        // --- Hiển thị phía người xem (ViewerOnly): mỗi người tự chọn cách mình nhìn bàn chơi ---
        /// <summary>Bộ quân cờ tướng (ví dụ "Nhà Trần", "Tây Sơn").</summary>
        PieceSet,
        /// <summary>Bàn cờ tướng.</summary>
        Board,
        /// <summary>Mặt trước lá bài Tam cúc.</summary>
        CardFace,
        /// <summary>Mặt sau lá bài Tam cúc.</summary>
        CardBack,
        /// <summary>Chiếu / mâm / bối cảnh bàn chơi.</summary>
        Table,

        // --- Animation công khai (Public): người khác cũng thấy, bị giới hạn thời lượng ---
        MoveAnimation,
        CaptureAnimation,
        CheckAnimation,
        ComboAnimation,
        TrickWonAnimation,
        VictoryAnimation,

        // --- Danh tính công khai ---
        Badge,
        AvatarFrame,
        Title,
        Emote,
    }

    public enum CosmeticVisibility
    {
        /// <summary>Chỉ hiện trên máy của chính người sở hữu; đối thủ luôn thấy theo lựa chọn của họ.</summary>
        ViewerOnly,
        /// <summary>Đối thủ và khán giả cũng thấy.</summary>
        Public,
    }

    public enum GameScope
    {
        Any,
        CoTuong,
        TamCuc,
    }

    public enum Rarity
    {
        Common,
        Rare,
        Epic,
        Legendary,
    }

    /// <summary>
    /// Định nghĩa một vật phẩm trang trí. CỐ Ý không có trường chỉ số / hiệu ứng luật nào:
    /// vật phẩm chỉ mang dữ liệu hiển thị, nên không thể ảnh hưởng tới kết quả ván.
    /// </summary>
    public sealed class CosmeticItem
    {
        private static readonly Regex IdPattern = new Regex("^[a-z0-9_]+(\\.[a-z0-9_]+)+$");

        /// <summary>Mã ổn định, dạng "piece_set.tran_dynasty".</summary>
        public string Id { get; init; } = "";
        public CosmeticCategory Category { get; init; }
        public GameScope Scope { get; init; } = GameScope.Any;
        public Rarity Rarity { get; init; } = Rarity.Common;
        public string DisplayName { get; init; } = "";

        /// <summary>Đường dẫn tài nguyên (Addressables key) do client nạp; lõi không đọc.</summary>
        public string AssetKey { get; init; } = "";

        /// <summary>Thời lượng animation (ms); 0 với vật phẩm không phải animation.</summary>
        public int AnimationDurationMs { get; init; }

        /// <summary>Vật phẩm mặc định của loại này, ai cũng có.</summary>
        public bool IsDefault { get; init; }

        /// <summary>Tặng miễn phí cho mọi người (không phải mặc định nhưng không cần mua).</summary>
        public bool IsFree { get; init; }

        /// <summary>Giá bằng vàng; 0 = không bán bằng vàng (mặc định, miễn phí, hoặc chỉ có qua sự kiện).</summary>
        public int PriceGold { get; init; }

        /// <summary>Mô tả ngắn hiển thị trong cửa hàng.</summary>
        public string Description { get; init; } = "";

        public CosmeticVisibility Visibility => VisibilityOf(Category);

        public static bool IsValidId(string id) => !string.IsNullOrEmpty(id) && IdPattern.IsMatch(id);

        public static bool IsAnimation(CosmeticCategory c) =>
            c == CosmeticCategory.MoveAnimation || c == CosmeticCategory.CaptureAnimation ||
            c == CosmeticCategory.CheckAnimation || c == CosmeticCategory.ComboAnimation ||
            c == CosmeticCategory.TrickWonAnimation || c == CosmeticCategory.VictoryAnimation;

        public static CosmeticVisibility VisibilityOf(CosmeticCategory c)
        {
            switch (c)
            {
                case CosmeticCategory.PieceSet:
                case CosmeticCategory.Board:
                case CosmeticCategory.CardFace:
                case CosmeticCategory.CardBack:
                case CosmeticCategory.Table:
                    return CosmeticVisibility.ViewerOnly;
                default:
                    return CosmeticVisibility.Public;
            }
        }
    }
}
