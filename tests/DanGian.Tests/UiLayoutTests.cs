using System.Collections.Generic;
using System.Linq;
using DanGian.Cosmetics;
using DanGian.Presentation;
using Xunit;

namespace DanGian.Tests
{
    /// <summary>
    /// Kiểm tra bố cục giao diện trên nhiều kích thước màn: không tràn, không chồng, nút đủ lớn, chữ vừa khung.
    /// Kích thước gồm cửa sổ Game nhỏ trong Unity Editor (1105 x 532, ảnh chụp lỗi của người dùng),
    /// màn 16:9, điện thoại 19.5:9 và 20:9, máy tính bảng 4:3.
    /// </summary>
    public class UiLayoutTests
    {
        public static IEnumerable<object[]> Screens() => new[]
        {
            new object[] { 1105, 532 }, new object[] { 1280, 720 }, new object[] { 1920, 1080 },
            new object[] { 2400, 1080 }, new object[] { 2778, 1284 }, new object[] { 3200, 1440 },
            new object[] { 2048, 1536 }, new object[] { 1024, 768 }, new object[] { 1334, 750 },
            new object[] { 800, 450 },
        };

        private static void CheckPage(string page, float w, float h, IEnumerable<Part> parts, Box panel, params string[] outsidePanel)
        {
            var canvas = new Box(0, 0, w, h);
            var inner = panel.Inset(UiLayout.FramePadX - 0.5f, UiLayout.FramePadY - 0.5f);
            var list = parts.ToList();
            foreach (var p in list)
            {
                Assert.True(p.Box.W > 0 && p.Box.H > 0, $"{page} {w}x{h}: {p.Name} rỗng {p.Box}");
                Assert.True(p.Box.Inside(canvas), $"{page} {w}x{h}: {p.Name} tràn màn {p.Box}");
                bool frame = p.Name == "panel" || p.Name == "banner";
                if (!frame && !outsidePanel.Contains(p.Name))
                    Assert.True(p.Box.Inside(inner), $"{page} {w}x{h}: {p.Name} {p.Box} lấn ra viền khung {inner}");
                if (p.Touch)
                {
                    Assert.True(p.Box.H >= UiLayout.MinTouch, $"{page}: {p.Name} thấp quá ({p.Box.H})");
                    Assert.True(p.Box.W >= 88, $"{page}: {p.Name} hẹp quá ({p.Box.W})");
                }
                if (p.Text.Length > 0)
                {
                    float padX = p.Touch ? 32 : 0, padY = p.Touch ? 22 : 0;
                    bool bold = p.Touch || p.FontSize >= 22;
                    int lines = UiLayout.EstimateLines(p.Text, p.FontSize, p.Box.W - padX, bold);
                    float need = lines * UiLayout.LineHeight(p.FontSize);
                    Assert.True(need <= p.Box.H - padY + 0.5f,
                        $"{page} {w}x{h}: chữ \"{p.Text}\" cần {lines} dòng ({need}) nhưng {p.Name} chỉ cao {p.Box.H - padY}");
                }
            }
            // Không phần tử nào (trừ băng tiêu đề) được đè lên bốn ô hoa thị ở góc khung.
            float c = UiLayout.FrameCorner;
            var corners = new[]
            {
                new Box(panel.X, panel.Y, c, c), new Box(panel.Right - c, panel.Y, c, c),
                new Box(panel.X, panel.Bottom - c, c, c), new Box(panel.Right - c, panel.Bottom - c, c, c),
            };
            foreach (var p in list.Where(p => p.Name != "panel" && p.Name != "banner"))
                foreach (var k in corners)
                    Assert.False(p.Box.Overlaps(k), $"{page} {w}x{h}: {p.Name} {p.Box} đè lên hoa thị góc khung {k}");
            var content = list.Where(p => p.Name != "panel").ToList();
            for (int i = 0; i < content.Count; i++)
                for (int j = i + 1; j < content.Count; j++)
                    Assert.False(content[i].Box.Overlaps(content[j].Box),
                        $"{page} {w}x{h}: {content[i].Name} {content[i].Box} chồng lên {content[j].Name} {content[j].Box}");
        }

        [Theory, MemberData(nameof(Screens))]
        public void CanvasAlwaysFitsReferenceSize(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            Assert.True(h >= UiLayout.RefHeight - 0.01f && w >= UiLayout.MinWidth - 0.01f, $"{sw}x{sh} -> {w}x{h}");
            Assert.True(System.Math.Abs(h - UiLayout.RefHeight) < 0.01f || System.Math.Abs(w - UiLayout.MinWidth) < 0.01f);
        }

        [Theory, MemberData(nameof(Screens))]
        public void CollectionPageFits(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            var p = UiLayout.Collection(w, h);
            CheckPage("Bộ sưu tập", w, h, p.Parts(), p.Panel);
            Assert.True(p.View.H >= 300, $"khung lưới thấp quá: {p.View}");
        }

        [Theory, MemberData(nameof(Screens))]
        public void ReadyPageFits(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            foreach (int bots in new[] { 1, 3 })
            {
                var p = UiLayout.Ready(w, h, bots);
                CheckPage("Sẵn sàng", w, h, p.Parts(), p.Panel);
                Assert.True(p.View.H >= 380, $"khung lưới thấp quá: {p.View}");
            }
        }

        [Theory, MemberData(nameof(Screens))]
        public void MenuPageFits(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            var p = UiLayout.Menu(w, h);
            CheckPage("Menu", w, h, p.Parts(), p.Panel);
        }

        [Theory, MemberData(nameof(Screens))]
        public void SettingsPageFits(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            var p = UiLayout.Settings(w, h, 4);
            CheckPage("Cài đặt", w, h, p.Parts(), p.Panel);
        }

        [Theory, MemberData(nameof(Screens))]
        public void IntroPageFits(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            var p = UiLayout.Intro(w, h);
            CheckPage("Giới thiệu", w, h, p.Parts(), p.Panel, "subtitle", "play");
        }

        [Theory, MemberData(nameof(Screens))]
        public void FirstRowOfSkinsIsFullyVisibleWithoutScrolling(int sw, int sh)
        {
            var (w, h) = UiLayout.Canvas(sw, sh);
            var views = new[] { UiLayout.Collection(w, h).View, UiLayout.Ready(w, h, 3).View };
            foreach (var view in views)
                foreach (var kind in new[] { UiLayout.GridKind.Cards, UiLayout.GridKind.Pieces })
                {
                    var g = UiLayout.SkinGrid(view.W, kind, Items(kind), view.H);
                    var first = g.Tiles[0];
                    Assert.True(first.Bounds.Bottom <= view.H, $"{sw}x{sh} {kind}: hàng đầu cao {first.Bounds.Bottom} > khung {view.H}");
                    Assert.True(first.Image.W >= UiLayout.MinTileW - 0.01f);
                }
        }

        public static IEnumerable<object[]> Grids()
        {
            var (w, h) = UiLayout.Canvas(1105, 532);
            var (w2, _) = UiLayout.Canvas(2400, 1080);
            var (w3, _) = UiLayout.Canvas(2048, 1536);
            foreach (var width in new[] { w, w2, w3 })
            {
                var c = UiLayout.Collection(width, h).View;
                var r = UiLayout.Ready(width, h, 3).View;
                yield return new object[] { c.W, c.H, UiLayout.GridKind.Cards };
                yield return new object[] { c.W, c.H, UiLayout.GridKind.Pieces };
                yield return new object[] { r.W, r.H, UiLayout.GridKind.Cards };
                yield return new object[] { r.W, r.H, UiLayout.GridKind.Pieces };
            }
        }

        private static List<UiLayout.GridItem> Items(UiLayout.GridKind kind) => kind == UiLayout.GridKind.Cards
            ? TamCucCardSkins.All.Select(s => new UiLayout.GridItem(s.Group, s.Name)).ToList()
            : CoTuongSkins.All.Select(s => new UiLayout.GridItem(s.Group, s.Name)).ToList();

        [Theory, MemberData(nameof(Grids))]
        public void SkinGridHasNoOverlapAndNamesFit(float viewW, float viewH, UiLayout.GridKind kind)
        {
            var items = Items(kind);
            var g = UiLayout.SkinGrid(viewW, kind, items, viewH);
            Assert.Equal(items.Count, g.Tiles.Count);
            Assert.True(g.Columns >= 4, $"chỉ {g.Columns} cột trong {viewW}");
            var area = new Box(0, 0, viewW - UiLayout.ScrollBarW, g.ContentHeight);
            foreach (var t in g.Tiles)
            {
                Assert.True(t.Bounds.Inside(new Box(-0.5f, -0.5f, area.W + 1, area.H + 1)), $"ô {t.Index} {t.Bounds} ra ngoài {area}");
                Assert.True(t.Button.H >= UiLayout.MinTouch);
                string name = items[t.Index].Name;
                Assert.True(UiLayout.EstimateLines(name, UiLayout.CaptionFont, t.Caption.W) * UiLayout.LineHeight(UiLayout.CaptionFont) <= t.Caption.H, name);
                Assert.Equal(1, UiLayout.EstimateLines("Đang dùng", UiLayout.TileButtonFont, t.Button.W - 2 * UiLayout.TileButtonPadX, true));
            }
            for (int i = 0; i < g.Tiles.Count; i++)
            {
                for (int j = i + 1; j < g.Tiles.Count; j++)
                    Assert.False(g.Tiles[i].Bounds.Overlaps(g.Tiles[j].Bounds), $"ô {i} chồng ô {j}");
                foreach (var hd in g.Headers)
                    Assert.False(g.Tiles[i].Bounds.Overlaps(hd.Box), $"ô {i} chồng tiêu đề {hd.Text}");
            }
            Assert.Equal(items.Select(i => i.Group).Distinct().Count(), g.Headers.Count);
        }
    }
}
