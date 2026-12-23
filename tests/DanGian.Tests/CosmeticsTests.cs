using System;
using System.Linq;
using DanGian.Cosmetics;
using Xunit;

namespace DanGian.Tests
{
    public class CosmeticsTests
    {
        private static CosmeticCatalog Catalog()
        {
            var c = new CosmeticCatalog();
            c.Register(new CosmeticItem { Id = "piece_set.default", Category = CosmeticCategory.PieceSet, Scope = GameScope.CoTuong, DisplayName = "Gỗ mộc", IsDefault = true });
            c.Register(new CosmeticItem { Id = "piece_set.tran_dynasty", Category = CosmeticCategory.PieceSet, Scope = GameScope.CoTuong, DisplayName = "Nhà Trần", Rarity = Rarity.Epic });
            c.Register(new CosmeticItem { Id = "card_back.dong_ho", Category = CosmeticCategory.CardBack, Scope = GameScope.TamCuc, DisplayName = "Đông Hồ" });
            c.Register(new CosmeticItem { Id = "capture.sat_that", Category = CosmeticCategory.CaptureAnimation, DisplayName = "Sát Thát", AnimationDurationMs = 1200 });
            c.Register(new CosmeticItem { Id = "badge.hoi_lang_2027", Category = CosmeticCategory.Badge, DisplayName = "Hội làng 2027" });
            return c;
        }

        [Fact]
        public void Policy_RejectsTooLongAnimations_AndBadDefinitions()
        {
            var c = new CosmeticCatalog();
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem { Id = "capture.long", Category = CosmeticCategory.CaptureAnimation, DisplayName = "Dài", AnimationDurationMs = 9000 }));
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem { Id = "capture.zero", Category = CosmeticCategory.CaptureAnimation, DisplayName = "0" }));
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem { Id = "Bad Id", Category = CosmeticCategory.Badge, DisplayName = "x" }));
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem { Id = "badge.noname", Category = CosmeticCategory.Badge }));
            Assert.Throws<ArgumentException>(() => c.Register(new CosmeticItem { Id = "card_back.wrong", Category = CosmeticCategory.CardBack, Scope = GameScope.CoTuong, DisplayName = "x" }));
            c.Register(new CosmeticItem { Id = "victory.le_hoi", Category = CosmeticCategory.VictoryAnimation, DisplayName = "Lễ hội", AnimationDurationMs = 4000 });
        }

        [Fact]
        public void Equip_RequiresOwnership_AndMatchingGame()
        {
            var cat = Catalog();
            var inv = new PlayerInventory(cat);
            var lo = new Loadout(cat, inv);

            Assert.Equal("piece_set.default", lo.GetEquipped(GameScope.CoTuong, CosmeticCategory.PieceSet)!.Id);
            Assert.Throws<InvalidOperationException>(() => lo.Equip(GameScope.CoTuong, "piece_set.tran_dynasty"));

            Assert.True(inv.Grant("piece_set.tran_dynasty", GrantSource.Purchase));
            Assert.False(inv.Grant("piece_set.tran_dynasty", GrantSource.Gift));
            lo.Equip(GameScope.CoTuong, "piece_set.tran_dynasty");
            Assert.Equal("piece_set.tran_dynasty", lo.GetEquipped(GameScope.CoTuong, CosmeticCategory.PieceSet)!.Id);
            Assert.Throws<InvalidOperationException>(() => lo.Equip(GameScope.TamCuc, "piece_set.tran_dynasty"));

            inv.Grant("capture.sat_that", GrantSource.Reward);
            lo.Equip(GameScope.CoTuong, "capture.sat_that");
            Assert.Equal("capture.sat_that", lo.ResolveAnimation(GameScope.CoTuong, PresentationTrigger.PieceCaptured)!.Id);
            Assert.Null(lo.ResolveAnimation(GameScope.TamCuc, PresentationTrigger.PieceCaptured));
        }

        [Fact]
        public void PublicSnapshot_ExcludesViewerOnlySkins()
        {
            var cat = Catalog();
            var inv = new PlayerInventory(cat);
            inv.Grant("piece_set.tran_dynasty", GrantSource.Purchase);
            inv.Grant("badge.hoi_lang_2027", GrantSource.Event);
            var lo = new Loadout(cat, inv);
            lo.Equip(GameScope.CoTuong, "piece_set.tran_dynasty");
            lo.Equip(GameScope.CoTuong, "badge.hoi_lang_2027");

            var snap = lo.PublicSnapshot(GameScope.CoTuong);
            Assert.False(snap.ContainsKey(CosmeticCategory.PieceSet));
            Assert.Equal("badge.hoi_lang_2027", snap[CosmeticCategory.Badge]);
        }

        [Fact]
        public void EmoteThrottle_LimitsSpam()
        {
            var t = new EmoteThrottle(maxPerWindow: 3, windowMs: 10_000);
            Assert.True(t.TrySend(0));
            Assert.True(t.TrySend(100));
            Assert.True(t.TrySend(200));
            Assert.False(t.TrySend(300));
            Assert.True(t.TrySend(10_001));
        }
    }

    /// <summary>
    /// Test kiến trúc: khoá chặt nguyên tắc "đồ trang trí không ảnh hưởng ván đấu".
    /// Nếu ai đó vô tình nối luật với cosmetics, CI sẽ đỏ.
    /// </summary>
    public class FairnessArchitectureTests
    {
        private static readonly Type[] RuleAssemblyMarkers =
        {
            typeof(DanGian.Core.MatchMode),
            typeof(DanGian.TamCuc.TamCucGame),
            typeof(DanGian.CoTuong.CoTuongGame),
        };

        [Fact]
        public void RuleAssemblies_DoNotReferenceCosmetics()
        {
            foreach (var marker in RuleAssemblyMarkers)
            {
                var refs = marker.Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
                Assert.DoesNotContain("DanGian.Cosmetics", refs);
            }
        }

        [Fact]
        public void Cosmetics_DoesNotReferenceRules()
        {
            var refs = typeof(CosmeticItem).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
            Assert.DoesNotContain(refs, r => r.StartsWith("DanGian.") );
        }

        [Fact]
        public void CosmeticItem_HasOnlyPresentationFields()
        {
            // Thêm trường mới vào CosmeticItem phải được duyệt có chủ đích: không có chỉ số gameplay.
            var allowed = new[] { "Id", "Category", "Scope", "Rarity", "DisplayName", "AssetKey", "AnimationDurationMs", "IsDefault", "Visibility",
                // Dữ liệu cửa hàng (duyệt 2026-12): giá vàng, cờ miễn phí, mô tả. Không ảnh hưởng ván.
                "IsFree", "PriceGold", "Description" };
            var actual = typeof(CosmeticItem).GetProperties().Select(p => p.Name).OrderBy(n => n).ToArray();
            Assert.Equal(allowed.OrderBy(n => n).ToArray(), actual);
        }
    }
}
