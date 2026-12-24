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
            // dpi 0: Editor, máy tính, máy tính bảng (khung 1100 x 720).
            new object[] { 1105, 532, 0 }, new object[] { 1280, 720, 0 }, new object[] { 1920, 1080, 0 },
            new object[] { 2400, 1080, 0 }, new object[] { 2778, 1284, 0 }, new object[] { 3200, 1440, 0 },
            new object[] { 2048, 1536, 0 }, new object[] { 1024, 768, 0 }, new object[] { 1334, 750, 0 },
            new object[] { 800, 450, 0 }, new object[] { 2048, 1536, 264 }, new object[] { 2388, 1668, 264 },
            // Điện thoại thật (dpi > 0, cạnh ngắn dưới 3,8 inch): khung 1060 x 600, chữ và nút to hơn.
            new object[] { 2400, 1080, 400 }, new object[] { 2778, 1284, 458 }, new object[] { 1334, 750, 326 },
            new object[] { 1600, 720, 269 }, new object[] { 2340, 1080, 409 }, new object[] { 3120, 1440, 500 },
            new object[] { 1920, 1080, 401 }, new object[] { 2556, 1179, 460 },
        };

        private static bool IsDecor(Part p) => p.Name.StartsWith("decor.");

        /// <summary>
        /// Nút có biểu tượng: mũi tên và chữ (một dòng, đo theo phông thật) nằm trọn trong nút, chừa viền khắc,
        /// và chữ cao vừa nút. Unity vẽ đúng hai ô của UiLayout.IconButton (lỗi #43: "Về menu" gãy hai dòng, mất dấu).
        /// </summary>
        private static void CheckIconButton(string what, Box r, string text, float size)
        {
            var (icon, label) = UiLayout.IconButton(r, text, size);
            var inner = r.Inset(text.Length == 0 ? 8 : UiLayout.IconButtonPad, 6); // nút chỉ có biểu tượng: viền 8
            Assert.True(icon.Inside(inner), $"{what}: biểu tượng {icon} lấn viền nút {r}");
            Assert.True(icon.W >= 24, $"{what}: biểu tượng nhỏ quá {icon.W}");
            if (text.Length == 0) return;
            Assert.True(label.X >= icon.Right && label.Right <= inner.Right + 0.01f, $"{what}: chữ \"{text}\" {label} tràn nút {r}");
            Assert.True(UiLayout.LineHeight(size, FontKind.Bold) <= r.H - 8, $"{what}: nút thấp quá cho một dòng chữ cỡ {size}");
        }

        [Theory, MemberData(nameof(Screens))]
        public void PopupsFitTheScreen(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var canvas = new Box(0, 0, w, h);
            // Mọi cỡ bảng nổi TamCucController dùng (bản đồ, báo ván, thưởng bùa, kết thúc, bảng điểm).
            foreach (var (pw, ph) in new[] { (640f, 620f), (520f, 480f), (620f, 520f), (480f, 300f), (520f, 460f) })
            {
                var b = UiLayout.Popup(w, h, pw, ph);
                Assert.True(b.Inside(canvas.Inset(11.9f, 11.9f)), $"{sw}x{sh}@{dpi}: bảng {pw}x{ph} tràn màn {b}");
                Assert.True(b.H >= System.Math.Min(ph, 480f) && b.W >= System.Math.Min(pw, 480f), $"bảng {pw}x{ph} thu nhỏ quá {b}");
            }
        }

        [Fact]
        public void MultiLineButtonsFitTheirLines()
        {
            // Nút chặng Hành trình ghi hai dòng; bản cũ cao 52 với chữ 18 (cần 62) nên dòng dưới bị cắt mất dấu.
            for (int lines = 1; lines <= 3; lines++)
                Assert.True(UiLayout.MultiButtonH(lines) - 2 * UiLayout.MultiButtonPadY >= lines * UiLayout.LineHeight(UiLayout.MultiButtonFont, FontKind.Bold));
            Assert.True(UiLayout.MultiButtonH(1) >= UiLayout.MinTouch);
        }

        [Fact]
        public void EveryBackButtonUsageFits()
        {
            // Mọi chỗ Unity gọi FolkUi.Back / Close, kể cả nút vẽ bằng GUILayout (không qua Parts).
            CheckIconButton("Tam cúc: menu trong ván", new Box(0, 0, 172, 48), "Về menu", 18);
            CheckIconButton("Tam cúc: nút đóng", new Box(0, 0, 48, 48), "", 18);
            foreach (var t in new[] { "Về menu", "Trở lại", "Rời bàn" })
                CheckIconButton("nút Trở lại chuẩn", UiLayout.BackButton(), t, 18);
        }

        private static void CheckPage(string page, float w, float h, IEnumerable<Part> parts, Box? panel, params string[] outsidePanel)
        {
            var canvas = new Box(0, 0, w, h);
            var list = parts.ToList();
            var containers = list.Where(p => p.Container).ToList();
            foreach (var p in list)
            {
                Assert.True(p.Box.W > 0 && p.Box.H > 0, $"{page} {w}x{h}: {p.Name} rỗng {p.Box}");
                Assert.True(p.Box.Inside(canvas), $"{page} {w}x{h}: {p.Name} tràn màn {p.Box}");
                bool frame = p.Name == "panel" || p.Name == "banner" || p.Name == "seal";
                if (panel is Box pb && !frame && !outsidePanel.Contains(p.Name) && !IsDecor(p))
                    Assert.True(p.Box.Inside(pb.Inset(UiLayout.FramePadX - 0.5f, UiLayout.FramePadY - 0.5f)),
                        $"{page} {w}x{h}: {p.Name} {p.Box} lấn ra viền khung {pb}");
                foreach (var c in containers.Where(c => p.Name.StartsWith(c.Name + ".")))
                    Assert.True(p.Box.Inside(c.Framed ? c.Box.Inset(UiLayout.FramePadX - 0.5f, UiLayout.FramePadY - 0.5f) : c.Box.Inset(3.5f, 3.5f)),
                        $"{page} {w}x{h}: {p.Name} {p.Box} lấn ra viền khung chứa {c.Box}");
                if (p.Touch)
                {
                    Assert.True(p.Box.H >= UiLayout.MinTouch, $"{page}: {p.Name} thấp quá ({p.Box.H})");
                    // Nút có chữ rộng ít nhất 88; nút chỉ có biểu tượng (đóng ×) thì vuông, đủ cỡ ngón tay.
                    Assert.True(p.Box.W >= (p.Text.Length > 0 ? 88 : UiLayout.MinTouch), $"{page}: {p.Name} hẹp quá ({p.Box.W})");
                }
                if (p.Icon) CheckIconButton($"{page} {w}x{h}: {p.Name}", p.Box, p.Text, p.Text.Length > 0 ? p.FontSize : 18);
                if (p.Text.Length > 0 && !p.Icon)
                {
                    // Chữ phải có cỡ: cỡ 0 thì không đo được bề rộng, phần tử tràn chữ vẫn lọt test (lỗi #37).
                    Assert.True(p.FontSize > 0, $"{page}: {p.Name} có chữ nhưng không ghi cỡ chữ");
                    float padX = p.Touch ? UiLayout.ButtonPadX : 0, padY = p.Touch ? UiLayout.ButtonPadY : 0;
                    int lines = UiLayout.EstimateLines(p.Text, p.FontSize, p.Box.W - padX, p.Font);
                    float need = lines * UiLayout.LineHeight(p.FontSize, p.Font);
                    Assert.True(need <= p.Box.H - padY + 0.5f,
                        $"{page} {w}x{h}: chữ \"{p.Text}\" cần {lines} dòng ({need}) nhưng {p.Name} chỉ cao {p.Box.H - padY}");
                    if (p.Touch || p.Font == FontKind.Display)
                        Assert.True(lines == 1, $"{page} {w}x{h}: chữ \"{p.Text}\" trên {p.Name} phải nằm một dòng");
                }
            }
            // Không phần tử nào được đè lên bốn ô hoa thị ở góc khung (khung chính và mỗi thẻ).
            float k = UiLayout.FrameCorner;
            var framed = new List<Box>();
            if (panel is Box pp) framed.Add(pp);
            framed.AddRange(containers.Where(c => c.Framed).Select(c => c.Box));
            foreach (var f in framed)
            {
                var corners = new[]
                {
                    new Box(f.X, f.Y, k, k), new Box(f.Right - k, f.Y, k, k),
                    new Box(f.X, f.Bottom - k, k, k), new Box(f.Right - k, f.Bottom - k, k, k),
                };
                foreach (var p in list.Where(p => p.Name != "panel" && p.Name != "banner" && !p.Container && !IsDecor(p)))
                    foreach (var corner in corners)
                        Assert.False(p.Box.Overlaps(corner), $"{page} {w}x{h}: {p.Name} {p.Box} đè lên hoa thị góc khung {corner}");
            }
            var content = list.Where(p => p.Name != "panel").ToList();
            for (int i = 0; i < content.Count; i++)
                for (int j = i + 1; j < content.Count; j++)
                {
                    var a = content[i]; var b = content[j];
                    if (a.Container && b.Box.Inside(a.Box) || b.Container && a.Box.Inside(b.Box)) continue;
                    if (IsDecor(a) && IsDecor(b)) continue; // tranh trang trí được chồng lên nhau (cành đào vắt qua câu đối)
                    // tiêu đề nằm trong ô banner (ô banner rộng hơn chữ): chỉ con dấu được nằm trong đó
                    if (a.Name == "banner" && b.Name == "seal" || b.Name == "banner" && a.Name == "seal") continue;
                    Assert.False(a.Box.Overlaps(b.Box), $"{page} {w}x{h}: {a.Name} {a.Box} chồng lên {b.Name} {b.Box}");
                }
        }

        [Theory, MemberData(nameof(Screens))]
        public void DecorStaysBesideThePanel_AndSealSitsInTheTitle(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var s = UiLayout.Settings(w, h, 4);
            var i = UiLayout.Intro(w, h);
            foreach (var (name, parts, panel, banner, seal) in new[] { ("Cài đặt", s.Parts(), s.Panel, s.Banner, s.Seal), ("Giới thiệu", i.Parts(), i.Panel, i.Banner, i.Seal) })
            {
                foreach (var d in parts.Where(IsDecor))
                {
                    Assert.False(d.Box.Overlaps(panel), $"{name} {w}x{h}: {d.Name} {d.Box} đè lên khung {panel}");
                    Assert.True(d.Box.W >= 60 && d.Box.H >= 60, $"{name} {w}x{h}: {d.Name} nhỏ quá {d.Box}");
                }
                Assert.True(seal.Inside(banner), $"{name}: con dấu {seal} ra ngoài ô tiêu đề {banner}");
                Assert.True(seal.X >= banner.X + banner.W / 2 + UiLayout.TextWidth(name, 40, FontKind.Display) / 2, $"{name}: con dấu đè lên chữ tiêu đề");
            }
        }

        [Theory, MemberData(nameof(Screens))]
        public void CanvasAlwaysFitsReferenceSize(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            bool phone = UiLayout.IsPhone(sw, sh, dpi);
            float rh = phone ? UiLayout.PhoneRefHeight : UiLayout.RefHeight, rw = phone ? UiLayout.PhoneMinWidth : UiLayout.MinWidth;
            Assert.Equal(dpi > 0 && sh < 1500 && sw < 3500 && dpi > 300 || (sw, sh, dpi) == (1600, 720, 269), phone);
            Assert.True(h >= rh - 0.01f && w >= rw - 0.01f, $"{sw}x{sh} -> {w}x{h}");
            Assert.True(System.Math.Abs(h - rh) < 0.01f || System.Math.Abs(w - rw) < 0.01f);
            if (phone)
            {
                // Trên điện thoại, vùng bấm tối thiểu cao ít nhất 4,5 mm và chữ thân (18 điểm) ít nhất 1,9 mm
                // (khung 720 cũ: 3,6 mm và 1,5 mm trên iPhone 8).
                float mmPerPoint = UiLayout.Scale(sw, sh, dpi) / dpi * 25.4f;
                Assert.True(UiLayout.MinTouch * mmPerPoint >= 4.5f, $"{sw}x{sh}@{dpi}: nút {UiLayout.MinTouch * mmPerPoint:0.0} mm");
                Assert.True(18 * mmPerPoint >= 1.9f, $"{sw}x{sh}@{dpi}: chữ {18 * mmPerPoint:0.0} mm");
            }
        }

        [Theory, MemberData(nameof(Screens))]
        public void CollectionPageFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.Collection(w, h);
            CheckPage("Bộ sưu tập", w, h, p.Parts(), p.Panel, "back");
            Assert.True(p.View.H >= 300, $"khung lưới thấp quá: {p.View}");
        }

        [Theory, MemberData(nameof(Screens))]
        public void ReadyPageFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            foreach (int bots in new[] { 1, 3 })
            {
                var p = UiLayout.Ready(w, h, bots);
                CheckPage("Sẵn sàng", w, h, p.Parts(), p.Panel);
                Assert.True(p.View.H >= (h < UiLayout.CompactHeight ? 360 : 380), $"khung lưới thấp quá: {p.View}");
            }
        }

        [Theory, MemberData(nameof(Screens))]
        public void MenuPageFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.Menu(w, h);
            CheckPage("Menu", w, h, p.Parts(), null);
            // Khung thấp (điện thoại) chấp nhận ảnh thẻ thấp hơn một chút để giữ chữ và nút to.
            foreach (var c in new[] { p.CoTuong, p.TamCuc })
                Assert.True(c.Art.H >= (h < UiLayout.CompactHeight ? 100 : 120), $"{sw}x{sh}: ảnh minh hoạ thẻ thấp quá {c.Art}");
            // Hai thẻ chừa khoảng giữa cho ngôi sao trên mặt trống đồng.
            Assert.True(p.TamCuc.Card.X - p.CoTuong.Card.Right >= 150, $"{sw}x{sh}: hai thẻ sát nhau quá");
            Assert.True(p.Drum.W >= System.Math.Min(560, 0.9f * h), $"{sw}x{sh}: trống đồng nhỏ quá {p.Drum}");
        }

        [Theory, MemberData(nameof(Screens))]
        public void GamePagesFit(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
            {
                var p = UiLayout.GameScreen(w, h, g);
                CheckPage("Màn " + g, w, h, p.Parts(), p.Panel, "back");
                Assert.Equal(UiLayout.Modes(g).Count, p.ModeButtons.Length);
                Assert.True(p.Art.H >= 200, $"{sw}x{sh}: ảnh minh hoạ thấp quá {p.Art}");
            }
        }

        [Theory, MemberData(nameof(Screens))]
        public void SettingsPageFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.Settings(w, h, 4);
            CheckPage("Cài đặt", w, h, p.Parts(), p.Panel, "back");
        }

        [Theory, MemberData(nameof(Screens))]
        public void IntroPageFitsAndTextBlocksDoNotOverlap(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.Intro(w, h);
            CheckPage("Giới thiệu", w, h, p.Parts(), p.Panel, "back", "epigraph1", "epigraph2", "epigraph.by");
            Assert.True(p.View.H >= 300 && p.View.W >= 500, $"{sw}x{sh}: khung chữ nhỏ quá {p.View}");
            foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
            {
                var (blocks, height) = UiLayout.IntroContent(g, p.View.W);
                Assert.Contains(blocks, b => b.Header && b.Text == "Lịch sử");
                Assert.Contains(blocks, b => b.Header && b.Text == "Cách chơi");
                for (int i = 0; i < blocks.Count; i++)
                {
                    var b = blocks[i];
                    Assert.True(b.Box.Right <= p.View.W - UiLayout.ScrollBarW + 0.01f, $"{b.Text} tràn sang thanh cuộn");
                    float size = b.Header ? UiLayout.IntroHeaderFont : UiLayout.IntroBodyFont;
                    var font = b.Header ? FontKind.Display : FontKind.Body;
                    Assert.True(UiLayout.EstimateLines(b.Text, size, b.Box.W, font) * UiLayout.LineHeight(size, font) <= b.Box.H + 0.5f, b.Text);
                    for (int j = i + 1; j < blocks.Count; j++) Assert.False(b.Box.Overlaps(blocks[j].Box), $"{b.Text} chồng {blocks[j].Text}");
                }
                Assert.True(height >= blocks[blocks.Count - 1].Box.Bottom);
            }
        }

        [Fact]
        public void TamCucIsOneGameWithTwoModes()
        {
            var modes = UiLayout.Modes(UiLayout.Game.TamCuc).Select(m => m.Key).ToArray();
            Assert.Equal(new[] { "single", "run" }, modes);
            // Cờ tướng: cờ thường và cờ úp (theo lối các bàn cờ online Việt Nam).
            Assert.Equal(new[] { "vs_bot", "coup" }, UiLayout.Modes(UiLayout.Game.CoTuong).Select(m => m.Key).ToArray());
        }

        [Fact]
        public void TextWidthTracksRealFontMetrics()
        {
            // Taviraj Medium "Bộ sưu tập" = 502; Charmonman Bold "Dân Gian" = 424 (đo bằng Pillow, cỡ 100).
            // Ước lượng không được nhỏ hơn số đo thật, và không dư quá 12%.
            Assert.InRange(UiLayout.TextWidth("Bộ sưu tập", 100, FontKind.Body), 502, 502 * 1.12f);
            Assert.InRange(UiLayout.TextWidth("Dân Gian", 100, FontKind.Display), 424, 424 * 1.12f);
            Assert.True(UiLayout.TextWidth("Đường", 100, FontKind.Bold) > UiLayout.TextWidth("Duong", 100, FontKind.Bold));
        }

        [Fact]
        public void IntroHasNoSkinTalk()
        {
            // Người chơi: coi skin miễn phí là mặc định, không nhắc ở đâu cả.
            foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
                foreach (var (_, paras) in UiLayout.IntroSections(g))
                    foreach (var para in paras) Assert.DoesNotContain("skin", para, System.StringComparison.OrdinalIgnoreCase);
        }

        [Theory, MemberData(nameof(Screens))]
        public void CoTuongHudFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.CoTuongHud(w, h);
            CheckPage("Cờ tướng trong ván", w, h, p.Parts(), p.Panel);
            Assert.True(p.Panel.Right <= w * 0.3f, $"{sw}x{sh}: bảng che bàn cờ {p.Panel}");
        }

        [Theory, MemberData(nameof(Screens))]
        public void CoTuongTable2DFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.CoTuongTable(w, h);
            CheckPage("Bàn cờ 2D", w, h, p.Parts("Cờ úp · 10 phút"), null);
            CheckPage("Bảng tuỳ chọn ván", w, h, p.SheetParts(), p.Sheet);
            CheckPage("Bảng kết quả ván", w, h, p.ResultParts(), p.Result);
            // Bàn cờ giữ đúng tỉ lệ ảnh và to hết mức: cao ít nhất 85% màn, trừ màn gần vuông (4:3)
            // khi bề ngang đã hết chỗ (hai cột bên giữ bề rộng tối thiểu).
            Assert.Equal(UiLayout.BoardArtW / UiLayout.BoardArtH, p.Board.W / p.Board.H, 3);
            float widthLimited = (w - 2 * (UiLayout.CoTuongSideMin + 24)) * UiLayout.BoardArtH / UiLayout.BoardArtW;
            Assert.True(p.Board.H >= System.Math.Min(h * 0.85f, widthLimited) - 0.5f, $"{sw}x{sh}: bàn cờ nhỏ {p.Board}");
            // Mười sáu quân đã ăn vừa dải hai hàng.
            foreach (var card in new[] { p.Opponent, p.Me })
                for (int i = 0; i < 16; i++) Assert.True(UiLayout.CapturedSlot(card.Captured, i).Inside(card.Captured), $"quân đã ăn {i} tràn");
        }

        [Theory]
        [InlineData(1100, 720, 0)]
        [InlineData(1600, 720, 0)]
        [InlineData(2048, 1536, 0)]
        [InlineData(2400, 1080, 400)]
        public void BoardSquareAtRoundTripsEveryPoint(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var board = UiLayout.CoTuongTable(w, h).Board;
            float cell = board.W / 10f;
            for (int r = 0; r < 10; r++)
                for (int f = 0; f < 9; f++)
                {
                    var (x, y) = UiLayout.BoardPoint(board, f, r);
                    Assert.Equal(r * 9 + f, UiLayout.BoardSquareAt(board, x, y));
                    // Chạm lệch 40% ô vẫn trúng ô đó (ngón tay không chạm đúng tâm).
                    Assert.Equal(r * 9 + f, UiLayout.BoardSquareAt(board, x + cell * 0.4f, y - cell * 0.4f));
                }
            Assert.Equal(-1, UiLayout.BoardSquareAt(board, board.X + 2, board.Y + 2)); // lề bàn, không phải giao điểm
            // Hàng 0 (bên Đỏ, người chơi) ở dưới.
            Assert.True(UiLayout.BoardPoint(board, 0, 0).Y > UiLayout.BoardPoint(board, 0, 9).Y);
        }

        [Theory, MemberData(nameof(Screens))]
        public void TamCucHudFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var p = UiLayout.TamCucHud(w, h);
            foreach (bool run in new[] { false, true })
                CheckPage("Tam cúc trong ván", w, h, p.Parts(run), null);
            Assert.True(p.Sheet.Bottom <= h && p.Sheet.Y >= p.Bar.Bottom);
        }

        [Theory, MemberData(nameof(Screens))]
        public void TamCucTable2DFits(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            var hud = UiLayout.TamCucHud(w, h);
            var t = UiLayout.TamCucTable(w, h);
            foreach (bool run in new[] { false, true })
            {
                // Thanh trên của bàn cũ, bỏ lời nhắn (bàn 2D đặt lời nhắn ở cột trái).
                var parts = hud.Parts(run).Where(p => p.Name != "message").Concat(t.Parts(run));
                CheckPage("Chiếu Tam cúc 2D", w, h, parts, null);
            }
            // Lá bài là phần chính: tay bài cao ít nhất 30% màn, lá giữa chiếu (mỗi người một lá) cao ít nhất 180.
            Assert.True(t.HandCardH >= h * 0.3f - 0.5f, $"{sw}x{sh}: lá trên tay thấp {t.HandCardH}");
            for (int i = 0; i < 8; i++)
            {
                Assert.True(UiLayout.TamCucHandSlot(t, i, 8, true).Inside(t.HandTouch), $"lá {i} nhô ra ngoài vùng chạm");
                Assert.True(UiLayout.TamCucHandSlot(t, i, 8).Inside(new Box(0, 0, w, h)));
            }
            for (int s = 1; s < 4; s++)
                for (int i = 0; i < 8; i++) Assert.True(UiLayout.TamCucBackSlot(t, s, i, 8).Inside(t.Seats[s].Backs), $"ghế {s} lưng bài {i} tràn");
            for (int s = 0; s < 4; s++)
                for (int i = 0; i < 32; i++) Assert.True(UiLayout.TamCucPileSlot(t, s, i).Inside(t.Seats[s].Pile), $"ghế {s} chồng bài {i} tràn");
            for (int i = 0; i < 5; i++) Assert.True(UiLayout.TamCucBuaSlot(t, i).Inside(t.Bua), $"bùa {i} tràn");
            // Giao diện vẽ đè lên lá: không vùng lá nào được nằm dưới thẻ tên hay bảng nút.
            var cardAreas = new List<Box> { t.HandTouch, t.Trick, t.Bua };
            for (int s = 0; s < 4; s++) { cardAreas.Add(t.Seats[s].Pile); if (s != 0) cardAreas.Add(t.Seats[s].Backs); }
            var panels = new List<Box> { t.Actions, t.Chung, t.Message, hud.Bar };
            for (int s = 0; s < 4; s++) panels.Add(t.Seats[s].Plate);
            foreach (var c in cardAreas)
                foreach (var pn in panels) Assert.False(c.Overlaps(pn), $"{sw}x{sh}: vùng lá {c} nằm dưới {pn}");
            Assert.True(t.Deck.Inside(t.Trick));
            // Mọi cỡ lượt (1 tới 5 lá mỗi người): nhóm của mỗi ghế nằm trong vùng giữa, đúng hướng ngồi, không chồng nhau.
            for (int n = 1; n <= 5; n++)
            {
                var cards = new List<Box>();
                var groups = new Box[4];
                for (int s = 0; s < 4; s++)
                    for (int i = 0; i < n; i++)
                    {
                        var card = UiLayout.TamCucTrickSlot(t, n, s, i);
                        Assert.True(card.Inside(t.Trick), $"{sw}x{sh}: lượt {n} lá, ghế {s} lá {i} tràn {card}");
                        Assert.DoesNotContain(cards, c => c.Overlaps(card));
                        cards.Add(card);
                        if (i == 0) groups[s] = card;
                    }
                Assert.True(groups[3].X < groups[2].X && groups[2].X < groups[1].X, "trái / giữa / phải sai hướng");
                Assert.True(groups[2].Y < groups[3].Y && groups[3].Y < groups[0].Y, "trên / giữa / dưới sai hướng");
                Assert.True(groups[1].Y == groups[3].Y, "hai nhóm bên phải nằm ngang nhau");
            }
            // Mỗi người một lá: lá giữa chiếu cao ít nhất 120 (bốn nhóm theo hướng ngồi chiếm hai hàng);
            // khung điện thoại 540: ít nhất 88 điểm (điểm ở đó to hơn: khoảng 11 mm trên máy 6,5 inch).
            float trickH = UiLayout.TamCucTrickCardW(t, 1) / UiLayout.CardRatio;
            Assert.True(trickH >= (h < UiLayout.CompactHeight ? 88f : 120f), $"{sw}x{sh}: lá giữa chiếu nhỏ {trickH}");
            // Lá bùa đủ to để xem tranh: cao ít nhất 120.
            Assert.True(t.BuaH >= 120f, $"{sw}x{sh}: lá bùa thấp {t.BuaH}");
            // Ghế đúng hướng: Bà cụ bên trái, Cô Ba giữa trên, Ông đồ bên phải, mình dưới.
            Assert.True(t.Seats[3].Plate.Right < t.Trick.X && t.Seats[1].Plate.X > t.Trick.Right);
            Assert.True(t.Seats[2].Backs.Bottom <= t.Trick.Y && t.Seats[0].Plate.Y > t.Trick.Bottom);
        }

        [Theory, MemberData(nameof(Screens))]
        public void FirstRowOfSkinsIsFullyVisibleWithoutScrolling(int sw, int sh, int dpi)
        {
            var (w, h) = UiLayout.Canvas(sw, sh, dpi);
            // Bộ sưu tập chỉ xem (không có nút), màn sẵn sàng có nút Chọn.
            var views = new[] { (UiLayout.Collection(w, h).View, false), (UiLayout.Ready(w, h, 3).View, true) };
            foreach (var (view, buttons) in views)
                foreach (var kind in new[] { UiLayout.GridKind.Cards, UiLayout.GridKind.Pieces })
                {
                    var g = UiLayout.SkinGrid(view.W, kind, Items(kind), view.H, buttons);
                    Assert.All(g.Tiles, t => Assert.Equal(buttons, t.Button.H > 0));
                    // Chữ dài nhất trên nút ô ("Đang dùng") phải nằm một dòng (lỗi #41: ô hẹp ở khung điện thoại gãy hai dòng).
                    if (buttons)
                    {
                        float need = UiLayout.TextWidth("Đang dùng", UiLayout.TileButtonFont, FontKind.Bold) + 2 * UiLayout.TileButtonPadX + 4;
                        Assert.True(g.Tiles[0].Button.W >= need, $"{sw}x{sh}@{dpi} {kind}: nút ô rộng {g.Tiles[0].Button.W} < {need}");
                    }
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
                Assert.Equal(1, UiLayout.EstimateLines("Đang dùng", UiLayout.TileButtonFont, t.Button.W - 2 * UiLayout.TileButtonPadX, FontKind.Bold));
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
