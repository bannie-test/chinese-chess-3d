using System.Collections.Generic;

namespace DanGian.Cosmetics
{
    /// <summary>
    /// Luật công bằng cho vật phẩm trang trí, kiểm tra khi nạp catalog (trên server và trong CI).
    /// </summary>
    public sealed class CosmeticPolicy
    {
        /// <summary>
        /// Animation công khai không được dài hơn mức này, để không làm đối thủ chờ hay rối mắt.
        /// Animation chạy song song, không bao giờ trừ vào đồng hồ của ai.
        /// </summary>
        public int MaxAnimationMs { get; init; } = 2000;

        /// <summary>Animation chiến thắng được phép dài hơn vì ván đã kết thúc.</summary>
        public int MaxVictoryAnimationMs { get; init; } = 5000;

        public static CosmeticPolicy Default { get; } = new CosmeticPolicy();

        public IReadOnlyList<string> Validate(CosmeticItem item)
        {
            var errors = new List<string>();
            if (!CosmeticItem.IsValidId(item.Id)) errors.Add("Id không hợp lệ: '" + item.Id + "'.");
            if (string.IsNullOrWhiteSpace(item.DisplayName)) errors.Add(item.Id + ": thiếu tên hiển thị.");

            if (CosmeticItem.IsAnimation(item.Category))
            {
                int max = item.Category == CosmeticCategory.VictoryAnimation ? MaxVictoryAnimationMs : MaxAnimationMs;
                if (item.AnimationDurationMs <= 0 || item.AnimationDurationMs > max)
                    errors.Add(item.Id + ": thời lượng animation phải trong (0, " + max + "] ms.");
            }
            else if (item.AnimationDurationMs != 0)
            {
                errors.Add(item.Id + ": vật phẩm không phải animation thì không có thời lượng.");
            }

            if (item.PriceGold < 0) errors.Add(item.Id + ": giá không được âm.");
            if ((item.IsDefault || item.IsFree) && item.PriceGold != 0)
                errors.Add(item.Id + ": vật phẩm mặc định / miễn phí không có giá.");

            if (item.Scope == GameScope.CoTuong && (item.Category == CosmeticCategory.CardFace ||
                item.Category == CosmeticCategory.CardBack || item.Category == CosmeticCategory.ComboAnimation ||
                item.Category == CosmeticCategory.TrickWonAnimation))
                errors.Add(item.Id + ": loại này chỉ dành cho Tam cúc.");
            if (item.Scope == GameScope.TamCuc && (item.Category == CosmeticCategory.PieceSet ||
                item.Category == CosmeticCategory.Board || item.Category == CosmeticCategory.CheckAnimation))
                errors.Add(item.Id + ": loại này chỉ dành cho cờ tướng.");
            return errors;
        }
    }
}
