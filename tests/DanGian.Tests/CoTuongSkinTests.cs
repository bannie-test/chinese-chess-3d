using System.Linq;
using DanGian.Cosmetics;
using Xunit;

namespace DanGian.Tests
{
    public class CoTuongSkinTests
    {
        private static CosmeticCatalog Catalog()
        {
            var c = new CosmeticCatalog();
            TamCucCardSkins.Register(c);
            CoTuongSkins.Register(c);
            return c;
        }

        [Fact]
        public void OnlyGoKhacAndDongHoAreFree()
        {
            var catalog = Catalog();
            var inv = new PlayerInventory(catalog);
            var owned = CoTuongSkins.All.Where(s => inv.Owns(s.Id)).Select(s => s.Key).ToArray();
            Assert.Equal(new[] { "go_khac", "dong_ho" }, owned);
            Assert.Equal(13, CoTuongSkins.All.Count);
            Assert.Equal(13, CoTuongSkins.All.Select(s => s.Key).Distinct().Count());
            Assert.All(CoTuongSkins.All.Where(s => !s.IsDefault && !s.IsFree), s => Assert.True(s.Price > 0));
            Assert.Equal(CoTuongSkins.DefaultId, catalog.DefaultFor(CosmeticCategory.PieceSet, GameScope.CoTuong)!.Id);
            Assert.All(CoTuongSkins.All, s => Assert.Equal(CosmeticVisibility.ViewerOnly, catalog.Get(s.Id).Visibility));
        }

        [Fact]
        public void PieceSkinsDoNotTouchTamCucLoadout()
        {
            var catalog = Catalog();
            var inv = new PlayerInventory(catalog, unlockAll: true);
            var loadout = new Loadout(catalog, inv);
            loadout.Equip(GameScope.CoTuong, "piece_set.la_ma");
            loadout.Equip(GameScope.TamCuc, "card_face.ukiyoe");
            Assert.Equal("piece_set.la_ma", loadout.GetEquipped(GameScope.CoTuong, CosmeticCategory.PieceSet)!.Id);
            Assert.Equal("card_face.ukiyoe", loadout.GetEquipped(GameScope.TamCuc, CosmeticCategory.CardFace)!.Id);
        }

        [Fact]
        public void BuyingAPieceSetCostsItsPrice()
        {
            var catalog = Catalog();
            var inv = new PlayerInventory(catalog);
            var wallet = new GoldWallet(CoTuongSkins.PriceWorld);
            var shop = new CosmeticShop(catalog, inv, wallet);
            Assert.Equal(PurchaseResult.AlreadyOwned, shop.Buy("piece_set.dong_ho"));
            Assert.Equal(PurchaseResult.Ok, shop.Buy("piece_set.nhat_ban"));
            Assert.Equal(0, wallet.Balance);
            Assert.True(inv.Owns("piece_set.nhat_ban"));
        }
    }
}
