using System;
using System.Linq;
using DanGian.Cosmetics;
using Xunit;

namespace DanGian.Tests
{
    public class EconomyTests
    {
        private static CosmeticCatalog SkinCatalog()
        {
            var c = new CosmeticCatalog();
            TamCucCardSkins.Register(c);
            // Mọi skin hiện miễn phí; giữ một món trả phí để thử luồng mua bằng vàng (dùng cho vật phẩm sau này).
            c.Register(new CosmeticItem { Id = "card_back.test_paid", Category = CosmeticCategory.CardBack, Scope = GameScope.TamCuc, DisplayName = "Thử", PriceGold = Price });
            return c;
        }

        private const int Price = 600;

        [Fact]
        public void EveryCardSkinIsFreeFromTheStart()
        {
            var catalog = SkinCatalog();
            var inv = new PlayerInventory(catalog);
            Assert.Equal(21, TamCucCardSkins.All.Count);
            Assert.All(TamCucCardSkins.All, s => Assert.True(inv.Owns(s.Id)));
            Assert.All(TamCucCardSkins.All, s => Assert.Equal(0, s.Price));
            Assert.False(inv.Owns("card_back.test_paid"));
            Assert.Equal(TamCucCardSkins.DefaultId, catalog.DefaultFor(CosmeticCategory.CardFace, GameScope.TamCuc)!.Id);
            Assert.All(TamCucCardSkins.All, s => Assert.Equal(CosmeticVisibility.ViewerOnly, catalog.Get(s.Id).Visibility));
        }

        [Fact]
        public void DemoUnlocksEverythingWithoutRecordingPurchases()
        {
            var catalog = SkinCatalog();
            var inv = new PlayerInventory(catalog, unlockAll: true);
            Assert.All(TamCucCardSkins.All, s => Assert.True(inv.Owns(s.Id)));
            Assert.Empty(inv.Owned);
            var wallet = new GoldWallet(5000);
            var shop = new CosmeticShop(catalog, inv, wallet);
            Assert.Equal(PurchaseResult.AlreadyOwned, shop.Buy("card_back.test_paid"));
            Assert.Equal(5000, wallet.Balance);
            new Loadout(catalog, inv).Equip(GameScope.TamCuc, "card_face.ba_tu");
        }

        [Fact]
        public void BuyingSpendsGoldAndGrantsOnce()
        {
            var catalog = SkinCatalog();
            var inv = new PlayerInventory(catalog);
            var wallet = new GoldWallet();
            var shop = new CosmeticShop(catalog, inv, wallet);
            var loadout = new Loadout(catalog, inv);

            Assert.Throws<InvalidOperationException>(() => loadout.Equip(GameScope.TamCuc, "card_back.test_paid"));
            Assert.Equal(PurchaseResult.NotEnoughGold, shop.Buy("card_back.test_paid"));
            Assert.Equal(PurchaseResult.AlreadyOwned, shop.Buy("card_face.thuy_mac"));

            wallet.Credit(GoldSource.Grant, Price + 50);
            Assert.Equal(PurchaseResult.Ok, shop.Buy("card_back.test_paid"));
            Assert.Equal(50, wallet.Balance);
            Assert.Equal(PurchaseResult.AlreadyOwned, shop.Buy("card_back.test_paid"));
            Assert.Equal(50, wallet.Balance);
            Assert.Equal(GrantSource.Purchase, inv.Owned["card_back.test_paid"]);
            loadout.Equip(GameScope.TamCuc, "card_back.test_paid");
            Assert.Equal("card_back.test_paid", loadout.GetEquipped(GameScope.TamCuc, CosmeticCategory.CardBack)!.Id);
            Assert.Equal(-Price, wallet.Ledger.Last().Amount);
        }

        [Fact]
        public void WalletRejectsBadAmounts()
        {
            var w = new GoldWallet(10);
            Assert.False(w.TrySpend(11, "x"));
            Assert.Equal(10, w.Balance);
            Assert.Throws<ArgumentOutOfRangeException>(() => w.Credit(GoldSource.Grant, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => w.TrySpend(-5, "x"));
            Assert.Throws<ArgumentException>(() => w.Credit(GoldSource.Spend, 5));
        }

        [Fact]
        public void TopUpCreditsEachReceiptOnce()
        {
            var w = new GoldWallet();
            var p = new TopUpProcessor();
            Assert.True(p.Apply(w, "gold.pack_medium", "r1"));
            Assert.False(p.Apply(w, "gold.pack_medium", "r1"));
            Assert.Equal(1400, w.Balance);
            var restored = new TopUpProcessor();
            restored.Restore(p.Receipts);
            Assert.False(restored.Apply(w, "gold.pack_small", "r1"));
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => p.Apply(w, "gold.nope", "r2"));
        }

        [Fact]
        public void RewardedAdsHaveCooldownAndDailyCap()
        {
            var w = new GoldWallet();
            var ads = new RewardedAdTracker { GoldPerAd = 30, MaxPerDay = 3, Cooldown = TimeSpan.FromSeconds(30) };
            var t = new DateTime(2026, 12, 23, 8, 0, 0, DateTimeKind.Utc);
            Assert.Equal(30, ads.Claim(w, t));
            Assert.Equal(0, ads.Claim(w, t.AddSeconds(10)));
            Assert.Equal(30, ads.Claim(w, t.AddSeconds(31)));
            Assert.Equal(30, ads.Claim(w, t.AddMinutes(2)));
            Assert.Equal(0, ads.RemainingToday(t.AddMinutes(5)));
            Assert.Equal(0, ads.Claim(w, t.AddMinutes(5)));
            Assert.Equal(90, w.Balance);

            var copy = new RewardedAdTracker { GoldPerAd = 30, MaxPerDay = 3, Cooldown = TimeSpan.FromSeconds(30) };
            copy.Import(ads.Export());
            Assert.False(copy.CanWatch(t.AddMinutes(6)));
            Assert.True(copy.CanWatch(t.AddDays(1)));
            Assert.Equal(30, copy.Claim(w, t.AddDays(1)));
            Assert.Equal(2, copy.RemainingToday(t.AddDays(1)));
            copy.Import("rác|1");
            Assert.Equal(1, copy.WatchedToday);
        }

        [Fact]
        public void InventoryRoundTripsAndIgnoresUnknownIds()
        {
            var catalog = SkinCatalog();
            var inv = new PlayerInventory(catalog);
            inv.Grant("card_face.minhwa", GrantSource.Purchase);
            inv.Grant("card_face.phang", GrantSource.Gift);
            var copy = new PlayerInventory(catalog);
            copy.Import(inv.Export() + ";card_face.khong_co:Purchase;hỏng");
            Assert.True(copy.Owns("card_face.minhwa"));
            Assert.Equal(GrantSource.Gift, copy.Owned["card_face.phang"]);
            Assert.Equal(2, copy.Owned.Count);
        }

        [Fact]
        public void PolicyRejectsPricedDefaults()
        {
            var c = new CosmeticCatalog();
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem
            {
                Id = "card_face.x", Category = CosmeticCategory.CardFace, Scope = GameScope.TamCuc, DisplayName = "X", IsFree = true, PriceGold = 10,
            }));
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem
            {
                Id = "card_face.y", Category = CosmeticCategory.CardFace, Scope = GameScope.TamCuc, DisplayName = "Y", PriceGold = -1,
            }));
        }
    }
}
