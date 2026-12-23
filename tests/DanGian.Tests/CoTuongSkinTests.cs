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
        public void EveryPieceSkinIsFreeFromTheStart()
        {
            var catalog = Catalog();
            var inv = new PlayerInventory(catalog);
            Assert.All(CoTuongSkins.All, s => Assert.True(inv.Owns(s.Id)));
            Assert.All(CoTuongSkins.All, s => Assert.Equal(0, s.Price));
            Assert.Equal(13, CoTuongSkins.All.Count);
            Assert.Equal(13, CoTuongSkins.All.Select(s => s.Key).Distinct().Count());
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

    }
}
