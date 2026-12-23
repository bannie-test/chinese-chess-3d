using System.Collections.Generic;
using System.Linq;

namespace DanGian.Cosmetics
{
    /// <summary>Một bộ skin cờ tướng: 14 mặt quân + bàn cờ cùng phong cách.</summary>
    public sealed class PieceSkinInfo
    {
        public PieceSkinInfo(string key, string name, string description, string group, Rarity rarity, int price, bool isDefault = false, bool isFree = false)
        {
            Key = key;
            Name = name;
            Description = description;
            Group = group;
            Rarity = rarity;
            Price = price;
            IsDefault = isDefault;
            IsFree = isFree;
        }

        /// <summary>Tên thư mục ảnh (Resources/DanGian/CoTuong/Skins/&lt;Key&gt;/).</summary>
        public string Key { get; }
        public string Id => CoTuongSkins.IdPrefix + Key;
        public string Name { get; }
        public string Description { get; }
        public string Group { get; }
        public Rarity Rarity { get; }
        public int Price { get; }
        public bool IsDefault { get; }
        public bool IsFree { get; }
    }

    /// <summary>
    /// 13 bộ skin cờ tướng (quân + bàn). Gỗ khắc là mặc định, Đông Hồ miễn phí; các bộ khác mua bằng vàng.
    /// Skin là ViewerOnly: chỉ đổi cách mình nhìn bàn cờ, đối thủ không thấy và luật không đọc.
    /// </summary>
    public static class CoTuongSkins
    {
        public const string IdPrefix = "piece_set.";
        public const string GroupVietNam = "Việt Nam";
        public const string GroupAsia = "Châu Á";
        public const string GroupWorld = "Thế giới";

        public const int PriceVietNam = 600;
        public const int PriceWorld = 900;

        public static IReadOnlyList<PieceSkinInfo> All { get; } = new[]
        {
            new PieceSkinInfo("go_khac", "Gỗ khắc", "Quân gỗ tiện dày, chữ Hán sơn đỏ và đen, bàn gỗ vân viền hoa văn.", GroupVietNam, Rarity.Common, 0, isDefault: true),
            new PieceSkinInfo("dong_ho", "Đông Hồ", "Khắc gỗ in màu khoáng trên giấy điệp, tướng sĩ vẽ theo lối tranh làng.", GroupVietNam, Rarity.Rare, 0, isFree: true),
            new PieceSkinInfo("son_mai", "Sơn mài", "Nền son then bóng, khảm vỏ trứng và dát vàng.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new PieceSkinInfo("trung_quoc", "Trung Quốc", "Quân và bàn theo lối cung đình, đỏ son và vàng.", GroupAsia, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("nhat_ban", "Nhật Bản", "Nét mực tối giản, nền giấy washi.", GroupAsia, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("an_do", "Ấn Độ", "Hoa văn dày đặc, sắc nghệ và chàm.", GroupAsia, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("indonesia", "Indonesia", "Hoạ tiết batik và rối bóng wayang.", GroupAsia, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("ai_cap", "Ai Cập", "Phù điêu đá vôi, lam ngọc và vàng.", GroupWorld, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("hy_lap", "Hy Lạp", "Gốm hình đen trên nền đất nung, viền chữ chi.", GroupWorld, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("la_ma", "La Mã", "Tranh khảm đá, quân như đồng xu cổ.", GroupWorld, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("phap", "Pháp", "Cung đình kiểu Pháp: hoa huệ, xanh hoàng gia và vàng.", GroupWorld, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("thuy_dien", "Thụy Điển", "Hoạ tiết dân gian Bắc Âu trên gỗ sơn.", GroupWorld, Rarity.Epic, PriceWorld),
            new PieceSkinInfo("mexico", "Mexico", "Màu rực của gốm Talavera và giấy cắt papel picado.", GroupWorld, Rarity.Epic, PriceWorld),
        };

        public static string DefaultId => All.First(s => s.IsDefault).Id;

        public static PieceSkinInfo? Find(string id) => All.FirstOrDefault(s => s.Id == id);

        /// <summary>Đưa cả 13 bộ vào catalog.</summary>
        public static void Register(CosmeticCatalog catalog)
        {
            foreach (var s in All)
                catalog.Register(new CosmeticItem
                {
                    Id = s.Id,
                    Category = CosmeticCategory.PieceSet,
                    Scope = GameScope.CoTuong,
                    Rarity = s.Rarity,
                    DisplayName = s.Name,
                    Description = s.Description,
                    AssetKey = "DanGian/CoTuong/Skins/" + s.Key,
                    IsDefault = s.IsDefault,
                    IsFree = s.IsFree,
                    PriceGold = s.Price,
                });
        }
    }
}
