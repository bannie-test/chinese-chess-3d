using System.Collections.Generic;
using System.Linq;

namespace DanGian.Cosmetics
{
    /// <summary>Một bộ skin bài Tam cúc: mặt 14 lá + mặt lưng, vẽ theo một dòng tranh.</summary>
    public sealed class CardSkinInfo
    {
        public CardSkinInfo(string key, string name, string description, string group, Rarity rarity, int price, bool isDefault = false, bool isFree = false)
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

        /// <summary>Tên file ảnh (Resources/DanGian/TamCuc/Skins/&lt;Key&gt;.jpg).</summary>
        public string Key { get; }
        public string Id => TamCucCardSkins.IdPrefix + Key;
        public string Name { get; }
        public string Description { get; }
        public string Group { get; }
        public Rarity Rarity { get; }
        public int Price { get; }
        public bool IsDefault { get; }
        public bool IsFree { get; }
    }

    /// <summary>
    /// 21 bộ skin bài Tam cúc. Chỉ bộ Gốc (mặc định) và Thủy mặc là miễn phí; các bộ khác mua bằng vàng.
    /// Skin là ViewerOnly: chỉ đổi cách mình nhìn bài, đối thủ không thấy và luật không đọc.
    /// </summary>
    public static class TamCucCardSkins
    {
        public const string IdPrefix = "card_face.";
        public const string GroupVietNam = "Gốc và các dòng tranh Việt Nam";
        public const string GroupAsia = "Các dòng tranh châu Á";
        public const string GroupWest = "Phương Tây và hiện đại";

        public const int PriceVietNam = 600;
        public const int PriceAsiaWest = 900;
        public const int PriceModern = 300;

        /// <summary>Theo thứ tự trên trang tổng quan (cũng là thứ tự ô trong ảnh bìa covers).</summary>
        public static IReadOnlyList<CardSkinInfo> All { get; } = new[]
        {
            new CardSkinInfo("goc", "Gốc", "Nét và màu theo đúng bản in, dựng lại bằng vector.", GroupVietNam, Rarity.Common, 0, isDefault: true),
            new CardSkinInfo("son_mai", "Sơn mài", "Nhân vật tô màu tươi trên nền khảm vỏ trứng, khung son và lam sẫm.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("dong_ho", "Đông Hồ", "Khắc gỗ in màu khoáng trên giấy điệp.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("hang_trong", "Hàng Trống", "In nét đen, tô tay, màu vờn từ đậm sang nhạt.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("kim_hoang", "Kim Hoàng", "Tranh đỏ: in trên giấy hồng điều hoặc giấy vàng, điểm trắng thạch cao.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("lang_sinh", "Làng Sình", "Ván nét mộc trên giấy dó Huế, màu quét tay loang khỏi nét.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("tranh_lua", "Tranh lụa", "Nét mảnh, màu loãng nhuộm vào thớ lụa, khoảng nền thoáng.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("tranh_kinh", "Tranh kính", "Vẽ sau mặt kính theo lối Huế và Nam Bộ: màu bóng, viền kim nhũ.", GroupVietNam, Rarity.Rare, PriceVietNam),
            new CardSkinInfo("thuy_mac", "Thủy mặc", "Mực loang nhiều sắc độ trên giấy xuyến, một điểm màu làm nhãn.", GroupAsia, Rarity.Rare, 0, isFree: true),
            new CardSkinInfo("ukiyoe", "Phù thế hội", "Lối khắc gỗ ukiyo-e: trời chuyển sắc bokashi, lam Phổ, nét chàm.", GroupAsia, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("minhwa", "Minhwa", "Tranh dân gian Hàn Quốc: ngũ sắc tươi, mặt trời, mặt trăng và núi.", GroupAsia, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("madhubani", "Madhubani", "Lối vẽ vùng Mithila, Ấn Độ: nét đôi, hoa văn lấp kín mọi khoảng.", GroupAsia, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("ba_tu", "Tiểu họa Ba Tư", "Nền dát vàng, viền lưu ly và đỏ son uốn dây leo như trang sách chép tay.", GroupAsia, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("kinh_mau", "Kính màu Gothic", "Cửa sổ vòm nhọn, mảnh kính rực sáng ghép bằng nẹp chì đen.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("an_tuong", "Ấn tượng", "Vệt cọ ngắn, ánh sáng ngoài trời, bóng đổ tím lam thay cho màu đen.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("diem_hoa", "Điểm họa", "Hình dựng từ hàng vạn chấm màu nguyên, mắt tự hòa sắc.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("art_nouveau", "Art Nouveau", "Đường cong roi mềm, hoa loa kèn, vầng hào quang và viền đậm quanh hình.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("lap_the", "Lập thể", "Hình tách thành nhiều mặt phẳng, gam nâu đất và xám, lệch góc nhìn.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("de_stijl", "De Stijl", "Chỉ ngang và dọc: đỏ, lam, vàng, đen, trắng trong lưới kẻ đậm.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("pop_art", "Pop Art", "Chấm in Ben-Day, nét truyện tranh dày, màu công nghiệp chói rực.", GroupWest, Rarity.Epic, PriceAsiaWest),
            new CardSkinInfo("phang", "Phẳng hiện đại", "Minh hoạ vẽ mới, dễ đọc ở cỡ nhỏ trên điện thoại.", GroupWest, Rarity.Common, PriceModern),
        };

        public static string DefaultId => All.First(s => s.IsDefault).Id;

        public static CardSkinInfo? Find(string id) => All.FirstOrDefault(s => s.Id == id);

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
            return -1;
        }

        /// <summary>Đưa cả 21 bộ vào catalog.</summary>
        public static void Register(CosmeticCatalog catalog)
        {
            foreach (var s in All)
                catalog.Register(new CosmeticItem
                {
                    Id = s.Id,
                    Category = CosmeticCategory.CardFace,
                    Scope = GameScope.TamCuc,
                    Rarity = s.Rarity,
                    DisplayName = s.Name,
                    Description = s.Description,
                    AssetKey = "DanGian/TamCuc/Skins/" + s.Key,
                    IsDefault = s.IsDefault,
                    IsFree = s.IsFree,
                    PriceGold = s.Price,
                });
        }
    }
}
