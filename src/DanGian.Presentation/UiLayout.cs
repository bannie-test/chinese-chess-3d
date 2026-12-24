#nullable enable
using System;
using System.Collections.Generic;

namespace DanGian.Presentation
{
    /// <summary>Hình chữ nhật trong toạ độ giao diện (gốc trên trái, đơn vị điểm giao diện đã chia tỉ lệ).</summary>
    public readonly struct Box
    {
        public readonly float X, Y, W, H;
        public Box(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public float Right => X + W;
        public float Bottom => Y + H;
        public Box Inset(float dx, float dy) => new Box(X + dx, Y + dy, W - 2 * dx, H - 2 * dy);
        public bool Inside(Box o, float eps = 0.01f) =>
            X >= o.X - eps && Y >= o.Y - eps && Right <= o.Right + eps && Bottom <= o.Bottom + eps;
        public bool Overlaps(Box o) => X < o.Right - 0.01f && o.X < Right - 0.01f && Y < o.Bottom - 0.01f && o.Y < Bottom - 0.01f;
        public override string ToString() => $"({X:0.#},{Y:0.#} {W:0.#}x{H:0.#})";
    }

    /// <summary>
    /// Ba phông của giao diện (nằm ở Resources/DanGian/Fonts, giấy phép SIL OFL):
    /// Body = Taviraj Medium, Bold = Taviraj Bold (nút, tiêu đề mục): chữ có chân hình nêm như chữ in sách cũ;
    /// Display = Charmonman Bold (tên trò, tiêu đề, câu đối): nét bút lông như chữ ông đồ viết quốc ngữ.
    /// Auto: nút và chữ từ cỡ 22 dùng Bold, còn lại Body.
    /// </summary>
    public enum FontKind { Auto, Body, Bold, Display }

    /// <summary>Một phần tử có tên trong bố cục (để kiểm thử và vẽ ảnh xem trước).</summary>
    public readonly struct Part
    {
        public readonly string Name;
        public readonly Box Box;
        /// <summary>Bấm được (nút, thanh trượt) thì phải đủ lớn cho ngón tay.</summary>
        public readonly bool Touch;
        /// <summary>Nút có biểu tượng bên trái chữ (Trở lại, Đóng): chữ đo theo UiLayout.IconButton.</summary>
        public readonly bool Icon;
        public readonly string Text;
        public readonly float FontSize;
        public readonly FontKind Font;
        /// <summary>Khung chứa (thẻ trò chơi, thanh trên): được phép bao các phần tử tên "&lt;khung&gt;.xxx" nằm trọn trong nó.</summary>
        public readonly bool Container;
        /// <summary>Khung chứa có góc móc vuông (thẻ dùng ảnh frame): con phải cách mép FramePadX/Y, không đè góc.
        /// Không có góc (thanh giấy bo tròn): con chỉ cần cách mép 4 điểm.</summary>
        public readonly bool Framed;
        public Part(string name, Box box, bool touch = false, string text = "", float fontSize = 0, FontKind font = FontKind.Auto,
            bool container = false, bool framed = true, bool icon = false)
        {
            Name = name; Box = box; Touch = touch; Text = text; FontSize = fontSize; Container = container; Framed = container && framed; Icon = icon;
            Font = font != FontKind.Auto ? font : touch || fontSize >= 22 ? FontKind.Bold : FontKind.Body;
        }
    }

    /// <summary>
    /// Bố cục các màn ngoài bàn chơi và lớp sẵn sàng, tính bằng hàm thuần (không phụ thuộc Unity)
    /// để kiểm thử được: không tràn màn, không chồng nhau, nút đủ lớn, chữ vừa khung.
    /// Unity chỉ việc vẽ đúng các ô này (xem DanGian.Game.Gui / AppController / SkinPanel / MatchReady).
    /// </summary>
    public static partial class UiLayout
    {
        /// <summary>Giao diện được thiết kế cho khung tối thiểu 1100 x 720 điểm, rồi phóng/thu theo màn thật.</summary>
        public const float RefHeight = 720f, MinWidth = 1100f;

        /// <summary>
        /// Điện thoại (màn nằm ngang thấp hơn <see cref="PhoneMaxInches"/> inch) dùng khung nhỏ hơn, 1060 x 600 điểm,
        /// để mọi thứ to thêm 20%: ở khung 720, điện thoại 6,5 inch chỉ còn nút cao 4,5 mm và chữ thân 1,9 mm (24/12).
        /// Ở khung 600, nút 44 điểm cao khoảng 5,4 mm, chữ 18 điểm khoảng 2,3 mm.
        /// </summary>
        public const float PhoneRefHeight = 540f, PhoneMinWidth = 960f, PhoneMaxInches = 3.8f;

        /// <summary>Màn này có phải điện thoại không (dpi 0 = không biết, coi như máy tính / máy tính bảng).</summary>
        public static bool IsPhone(float screenW, float screenH, float dpi) =>
            dpi > 0 && Math.Min(screenW, screenH) / dpi < PhoneMaxInches;

        /// <summary>
        /// Góc móc vuông của khung (ảnh frame 128 px, viền 9 mảnh 32) chiếm khoảng 26 x 26 điểm tính từ góc ngoài.
        /// Đệm trong khung lớn hơn thế, để chữ và nút không bao giờ đè lên góc khung.
        /// </summary>
        public const float FrameCorner = 26f, FramePadX = 34f, FramePadY = 30f;

        /// <summary>Chiều cao tối thiểu của vùng bấm.</summary>
        public const float MinTouch = 44f;

        public const float ScrollBarW = 22f;

        /// <summary>
        /// Đệm trong của nút (FolkUi.SetButton dùng đúng các số này): trái+phải 32, trên+dưới 12.
        /// Phông Taviraj có dòng cao (1,71 cỡ chữ, vì chừa chỗ cho dấu tiếng Thái), nên đệm dọc phải mỏng
        /// để chữ cỡ 18 vẫn vừa nút cao 44.
        /// </summary>
        public const float ButtonPadX = 32f, ButtonPadY = 12f;

        /// <summary>
        /// Tỉ lệ từ điểm giao diện sang pixel: luôn vừa cả chiều cao 720 lẫn chiều rộng 1100
        /// (điện thoại: 600 và 1060, xem <see cref="IsPhone"/>).
        /// </summary>
        public static float Scale(float screenW, float screenH, float dpi = 0f)
        {
            if (screenW <= 0 || screenH <= 0) return 1f;
            return IsPhone(screenW, screenH, dpi)
                ? Math.Min(screenH / PhoneRefHeight, screenW / PhoneMinWidth)
                : Math.Min(screenH / RefHeight, screenW / MinWidth);
        }

        public static (float W, float H) Canvas(float screenW, float screenH, float dpi = 0f)
        {
            float s = Scale(screenW, screenH, dpi);
            return (screenW / s, screenH / s);
        }

        /// <summary>Băng tiêu đề (ảnh 720 x 150) căn giữa ở trên.</summary>
        public static Box Banner(float w, float maxWidth, float top = 6f)
        {
            float bw = Math.Min(maxWidth, w - 40f);
            return new Box(w / 2 - bw / 2, top, bw, bw * 150f / 720f);
        }

        // ------------------------------------------------------------------ Lưới skin

        public enum GridKind { Cards, Pieces }

        public readonly struct GridItem
        {
            public readonly string Group, Name;
            public GridItem(string group, string name) { Group = group; Name = name; }
        }

        public sealed class Tile
        {
            public int Index;
            /// <summary>Button cao 0 khi lưới chỉ để xem (Bộ sưu tập).</summary>
            public Box Image, Caption, Button;
            public Box Bounds => new Box(Image.X - 6, Image.Y - 6, Image.W + 12, Math.Max(Caption.Bottom, Button.Bottom) - Image.Y + 12);
        }

        public sealed class Grid
        {
            public readonly List<Tile> Tiles = new List<Tile>();
            public readonly List<(string Text, Box Box)> Headers = new List<(string, Box)>();
            /// <summary>Chiều cao nội dung (cuộn khi lớn hơn khung nhìn).</summary>
            public float ContentHeight;
            public int Columns;
            public float ContentWidth;
        }

        public const float TileGap = 14f, CaptionH = 36f, CaptionFont = 14f, TileButtonFont = 15f, MinTileW = 92f, TileButtonPadX = 10f, TileButtonH = 46f, HeaderH = 38f;

        /// <summary>Tỉ lệ cao/rộng của ảnh trong ô: mặt sau lá bài 100 x 197, ảnh bộ cờ 200 x 220.</summary>
        public static float ImageAspect(GridKind kind) => kind == GridKind.Cards ? 197f / 100f : 220f / 200f;

        /// <summary>
        /// Xếp lưới skin trong một khung nhìn rộng <paramref name="viewW"/> (toạ độ tính từ góc nội dung cuộn).
        /// Mỗi nhóm có một dòng tiêu đề; mỗi ô có ảnh, tên (tối đa hai dòng, cỡ CaptionFont) và một nút Chọn
        /// (<paramref name="buttons"/> = false: chỉ xem, không có nút, như ở Bộ sưu tập; chọn skin ở màn sẵn sàng đầu ván).
        /// </summary>
        public static Grid SkinGrid(float viewW, GridKind kind, IReadOnlyList<GridItem> items, float viewH = float.MaxValue, bool buttons = true)
        {
            float buttonH = buttons ? TileButtonH + 4 : 0;
            var g = new Grid();
            const float margin = 8f; // chừa chỗ cho khung tô của ô đang chọn
            float usable = viewW - ScrollBarW - 2 * margin;
            float target = kind == GridKind.Cards ? 128f : 150f;
            int cols = Math.Max(1, (int)((usable + TileGap) / (target + TileGap)));
            float tileW = Math.Min(target * 1.15f, (usable - (cols - 1) * TileGap) / cols);
            // Hàng đầu (tiêu đề nhóm + một hàng ô, kể cả nút) phải hiện trọn trong khung nhìn, khỏi phải cuộn mới thấy nút.
            float fixedH = HeaderH + 4 + 6 + 4 + CaptionH + buttonH + 6 + 4;
            float maxImg = viewH - fixedH;
            if (tileW * ImageAspect(kind) > maxImg) tileW = Math.Max(MinTileW, maxImg / ImageAspect(kind));
            if (cols * tileW + (cols - 1) * TileGap < usable - tileW - TileGap)
                cols = Math.Max(1, (int)((usable + TileGap) / (tileW + TileGap)));
            float rowW = cols * tileW + (cols - 1) * TileGap;
            float x0 = margin + (usable - rowW) / 2;
            float imgH = tileW * ImageAspect(kind);
            float tileH = 6 + imgH + 4 + CaptionH + buttonH + 6;
            g.Columns = cols;
            g.ContentWidth = viewW - ScrollBarW;

            float y = 0;
            string? group = null;
            int col = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Group != group)
                {
                    if (col != 0) { y += tileH + TileGap; col = 0; }
                    group = items[i].Group;
                    g.Headers.Add((group, new Box(x0, y, rowW, HeaderH)));
                    y += HeaderH + 4;
                }
                float x = x0 + col * (tileW + TileGap);
                var img = new Box(x, y + 6, tileW, imgH);
                var cap = new Box(x - TileGap / 2 + 1, img.Bottom + 4, tileW + TileGap - 2, CaptionH);
                var btn = buttons ? new Box(x, cap.Bottom + 4, tileW, TileButtonH) : new Box(x, cap.Bottom, tileW, 0);
                g.Tiles.Add(new Tile { Index = i, Image = img, Caption = cap, Button = btn });
                if (++col == cols) { col = 0; y += tileH + TileGap; }
            }
            if (col != 0) y += tileH;
            g.ContentHeight = y + 4;
            return g;
        }

        // ------------------------------------------------------------------ Chung

        /// <summary>Nút nhiều dòng (chặng Hành trình, lá bùa thưởng): cỡ chữ và đệm trên/dưới.</summary>
        public const float MultiButtonFont = 15f, MultiButtonPadY = 6f;

        /// <summary>Chiều cao nút nhiều dòng đủ cho <paramref name="lines"/> dòng (phông Bold).</summary>
        public static float MultiButtonH(int lines) => Math.Max(MinTouch, lines * LineHeight(MultiButtonFont, FontKind.Bold) + 2 * MultiButtonPadY + 2);

        /// <summary>Lề tối thiểu từ mép nút có biểu tượng tới mũi tên / chữ (viền khắc của ảnh nút chiếm khoảng 12).</summary>
        public const float IconButtonPad = 12f, IconGap = 6f;

        /// <summary>
        /// Nút có biểu tượng (mũi tên Trở lại, dấu ×): biểu tượng vuông cạnh min(cao - 16, 32), chữ một dòng bên phải,
        /// cả cụm căn giữa. Unity vẽ đúng hai ô này (không để IMGUI tự đặt ảnh: IMGUI đặt ảnh theo cỡ gốc 64 điểm,
        /// chiếm chỗ chữ làm "Về menu" gãy hai dòng và mất dấu, lỗi #43). Ảnh xem trước cũng dùng hàm này.
        /// </summary>
        public static (Box Icon, Box Text) IconButton(Box r, string label, float fontSize = 18)
        {
            float s = (float)Math.Round(Math.Min(r.H - 16, 32));
            if (string.IsNullOrEmpty(label))
                return (new Box(r.X + (r.W - s) / 2, r.Y + (r.H - s) / 2, s, s), new Box(r.X + r.W / 2, r.Y, 0, r.H));
            float tw = TextWidth(label, fontSize, FontKind.Bold);
            float x0 = r.X + (r.W - (s + IconGap + tw)) / 2;
            var icon = new Box(x0, r.Y + (r.H - s) / 2, s, s);
            return (icon, new Box(icon.Right + IconGap, r.Y, tw, r.H));
        }

        /// <summary>
        /// Bảng nổi giữa màn: cỡ mong muốn <paramref name="pw"/> x <paramref name="ph"/>, thu lại cho vừa khung với lề 12
        /// (bảng cao 620 không vừa khung điện thoại 540; nội dung trong bảng cuộn được).
        /// </summary>
        public static Box Popup(float w, float h, float pw, float ph)
        {
            pw = Math.Min(pw, w - 24); ph = Math.Min(ph, h - 24);
            return new Box(w / 2 - pw / 2, h / 2 - ph / 2, pw, ph);
        }

        /// <summary>Nút "Trở lại" / "Về menu" ở góc trên trái của mọi màn phụ.</summary>
        public static Box BackButton() => new Box(16, 14, 172, 50); // đủ mũi tên + "Về menu" + viền khắc (lỗi #43)

        /// <summary>Cuốn thư tiêu đề của màn phụ, chừa chỗ nút Trở lại bên trái.</summary>
        private static Box PageBanner(float w, float maxWidth)
        {
            var b = Banner(w, Math.Min(maxWidth, w - 2 * (BackButton().Right + 12)));
            return b;
        }

        // ------------------------------------------------------------------ Bộ sưu tập

        /// <summary>
        /// Bộ sưu tập: chỉ để xem mọi bộ bài / bộ quân (người chơi, 24/12: "ở bộ sưu tập, chỉ xem chứ không chọn skin").
        /// Chọn bộ dùng cho ván ở màn sẵn sàng đầu ván.
        /// </summary>
        public sealed class CollectionPage
        {
            public Box Back, Banner, Panel, TabCards, TabPieces, View;
            public IEnumerable<Part> Parts()
            {
                yield return new Part("back", Back, true, "Trở lại", 18, icon: true);
                yield return new Part("banner", Banner, false, "Bộ sưu tập", 36, FontKind.Display);
                yield return new Part("panel", Panel);
                yield return new Part("tab.cards", TabCards, true, "Bài Tam cúc", 18);
                yield return new Part("tab.pieces", TabPieces, true, "Cờ tướng", 18);
                yield return new Part("view", View);
            }
        }

        public static CollectionPage Collection(float w, float h)
        {
            var p = new CollectionPage { Back = BackButton(), Banner = PageBanner(w, 420f) };
            p.Panel = new Box(24, Math.Max(p.Banner.Bottom, p.Back.Bottom) + 4, w - 48, 0);
            p.Panel = new Box(p.Panel.X, p.Panel.Y, p.Panel.W, h - p.Panel.Y - 12);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            float tabW = Math.Min(260f, (inner.W - 12) / 2);
            p.TabCards = new Box(inner.X + inner.W / 2 - tabW - 6, inner.Y, tabW, 48);
            p.TabPieces = new Box(inner.X + inner.W / 2 + 6, inner.Y, tabW, 48);
            p.View = new Box(inner.X, p.TabCards.Bottom + 10, inner.W, inner.Bottom - (p.TabCards.Bottom + 10));
            return p;
        }

        // ------------------------------------------------------------------ Màn sẵn sàng

        public sealed class ReadyPage
        {
            public Box Panel, Leave, Title, Timer, Bar, View, Ready;
            public Box[] Bots = Array.Empty<Box>();
            public IEnumerable<Part> Parts()
            {
                yield return new Part("panel", Panel);
                yield return new Part("leave", Leave, true, "Rời bàn", 18, icon: true);
                yield return new Part("title", Title, false, "Sẵn sàng ván cờ · chọn bộ quân", 22, FontKind.Bold);
                yield return new Part("timer", Timer, false, "Còn 60 giây", 22, FontKind.Bold);
                yield return new Part("bar", Bar);
                yield return new Part("view", View);
                for (int i = 0; i < Bots.Length; i++) yield return new Part("bot" + i, Bots[i], false, "Bot Đông: đang chọn...", 16);
                yield return new Part("ready", Ready, true, "Sẵn sàng", 20);
            }
        }

        public static ReadyPage Ready(float w, float h, int bots)
        {
            var p = new ReadyPage { Panel = new Box(20, 14, w - 40, h - 28) };
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            p.Leave = new Box(inner.X, inner.Y, 140, 48);
            p.Timer = new Box(inner.Right - 170, inner.Y + 3, 170, 42);
            p.Title = new Box(p.Leave.Right + 16, inner.Y + 3, p.Timer.X - 10 - (p.Leave.Right + 16), 42);
            p.Bar = new Box(inner.X, p.Leave.Bottom + 8, inner.W, 10);
            if (h < CompactHeight)
            {
                // Khung thấp (điện thoại): tình trạng bot và nút Sẵn sàng thành cột bên phải, lưới cao hết khung.
                const float colW = 220f;
                float vy = p.Bar.Bottom + 10;
                p.Ready = new Box(inner.Right - colW, inner.Bottom - 54, colW, 54);
                p.Bots = new Box[bots];
                for (int i = 0; i < bots; i++) p.Bots[i] = new Box(p.Ready.X, vy + i * 36, colW, 30);
                p.View = new Box(inner.X, vy, inner.W - colW - 16, inner.Bottom - vy);
                return p;
            }
            p.Ready = new Box(inner.Right - 220, inner.Bottom - 54, 220, 54);
            float bw = Math.Min(230f, (p.Ready.X - 16 - inner.X) / Math.Max(1, bots));
            p.Bots = new Box[bots];
            for (int i = 0; i < bots; i++) p.Bots[i] = new Box(inner.X + i * bw, p.Ready.Y + 12, bw - 8, 30);
            p.View = new Box(inner.X, p.Bar.Bottom + 10, inner.W, p.Ready.Y - 10 - (p.Bar.Bottom + 10));
            return p;
        }

        // ------------------------------------------------------------------ Menu (chia theo bộ môn)

        /// <summary>Hai bộ môn. Tam cúc gộp ván lẻ và Hành trình vào một trò, chọn chế độ ở màn của trò.</summary>
        public enum Game { CoTuong, TamCuc }

        public sealed class GameCard
        {
            public Box Card, Art, Name, Tagline, Play;
            public IEnumerable<Part> Parts(string prefix, string name, string tagline)
            {
                yield return new Part(prefix, Card, true, "", 0, FontKind.Auto, container: true);
                yield return new Part(prefix + ".art", Art);
                yield return new Part(prefix + ".name", Name, false, name, GameNameFont, FontKind.Display);
                yield return new Part(prefix + ".tagline", Tagline, false, tagline, 17);
                yield return new Part(prefix + ".play", Play, true, "Vào chơi", 20);
            }
        }

        public sealed class MenuPage
        {
            public Box Title, Divider, Subtitle, Drum, Collection, Settings, Intro;
            /// <summary>Cỡ chữ tên game: 60, khung thấp (điện thoại) 48.</summary>
            public float TitleFont = MenuTitleFont;
            /// <summary>Khung thấp: bỏ đường chỉ và dòng phụ để thẻ trò đủ cao.</summary>
            public bool Compact;
            public GameCard CoTuong = new GameCard(), TamCuc = new GameCard();
            public IEnumerable<Part> Parts()
            {
                yield return new Part("title", Title, false, "Dân Gian", TitleFont, FontKind.Display);
                if (!Compact)
                {
                    yield return new Part("divider", Divider);
                    yield return new Part("subtitle", Subtitle, false, MenuSubtitle, 17);
                }
                foreach (var x in CoTuong.Parts("cotuong", GameName(Game.CoTuong), GameTagline(Game.CoTuong))) yield return x;
                foreach (var x in TamCuc.Parts("tamcuc", GameName(Game.TamCuc), GameTagline(Game.TamCuc))) yield return x;
                yield return new Part("collection", Collection, true, "Bộ sưu tập", 18);
                yield return new Part("settings", Settings, true, "Cài đặt", 18);
                yield return new Part("intro", Intro, true, "Giới thiệu", 18);
            }
        }

        public const float MenuTitleFont = 60f, GameNameFont = 36f;

        /// <summary>Khung thấp (điện thoại, khung 540): các màn dùng bản gọn.</summary>
        public const float CompactHeight = 640f;
        public const string MenuSubtitle = "Trò chơi dân gian Việt Nam";

        public static string GameName(Game g) => g == Game.CoTuong ? "Cờ tướng" : "Tam cúc";
        public static string GameTagline(Game g) => g == Game.CoTuong
            ? "Đỏ Đen giao tranh hai bờ sông."
            : "Bài dọc bốn người, chơi ngày Tết.";

        /// <summary>
        /// Menu: tên game, đường chỉ hoa thị, dòng phụ; mặt trống đồng to đứng yên ở giữa làm nền; hai thẻ bộ môn
        /// hai bên trống (để lộ ngôi sao giữa mặt trống); hàng nút phụ ở dưới.
        /// Khung thấp (điện thoại): tên game nhỏ hơn, bỏ đường chỉ và dòng phụ.
        /// </summary>
        public static MenuPage Menu(float w, float h)
        {
            var p = new MenuPage { Compact = h < CompactHeight };
            if (p.Compact) p.TitleFont = 48f;
            float th = LineHeight(p.TitleFont, FontKind.Display);
            p.Title = new Box(w / 2 - 320, 4, 640, th);
            p.Divider = new Box(w / 2 - 210, p.Title.Bottom, 420, p.Compact ? 0 : 24);
            p.Subtitle = new Box(w / 2 - 320, p.Divider.Bottom, 640, p.Compact ? 0 : LineHeight(17));
            const float bw = 190, bh = 50, gap = 16;
            float by = h - 10 - bh;
            float bx = w / 2 - (3 * bw + 2 * gap) / 2;
            p.Collection = new Box(bx, by, bw, bh);
            p.Settings = new Box(bx + bw + gap, by, bw, bh);
            p.Intro = new Box(bx + 2 * (bw + gap), by, bw, bh);

            float top = p.Subtitle.Bottom + (p.Compact ? 4 : 12), bottom = by - (p.Compact ? 10 : 16);
            float ch = Math.Min(450f, bottom - top);
            float cy = top + (bottom - top - ch) / 2;
            float off = Math.Min(w * 0.25f, 400f);
            float cw = Math.Min(350f, 2 * off - 150f); // chừa khoảng giữa hai thẻ cho ngôi sao mặt trống
            Card(p.CoTuong, new Box(w / 2 - off - cw / 2, cy, cw, ch));
            Card(p.TamCuc, new Box(w / 2 + off - cw / 2, cy, cw, ch));
            float ds = Math.Min(h * 0.92f, w * 0.6f);
            p.Drum = new Box(w / 2 - ds / 2, (top + bottom) / 2 - ds / 2, ds, ds);
            return p;
        }

        private static void Card(GameCard c, Box card)
        {
            c.Card = card;
            var text = card.Inset(FramePadX, FramePadY);
            c.Play = new Box(text.X + text.W / 2 - 100, text.Bottom - 50, 200, 50);
            float tagH = 2 * LineHeight(17); // đủ hai dòng cho dòng giới thiệu dài nhất ở thẻ hẹp nhất
            c.Tagline = new Box(text.X, c.Play.Y - 12 - tagH, text.W, tagH);
            float nameH = LineHeight(GameNameFont, FontKind.Display);
            c.Name = new Box(text.X, c.Tagline.Y - nameH, text.W, nameH);
            c.Art = new Box(text.X, text.Y, text.W, c.Name.Y - 6 - text.Y);
        }

        // ------------------------------------------------------------------ Màn của một trò

        public sealed class Mode
        {
            public readonly string Key, Name, Note;
            public Mode(string key, string name, string note) { Key = key; Name = name; Note = note; }
        }

        /// <summary>Các chế độ của mỗi trò. Tam cúc: ván lẻ và Hành trình (trước đây là hai mục riêng trên menu).</summary>
        public static IReadOnlyList<Mode> Modes(Game g) => g == Game.CoTuong
            ? new[]
            {
                new Mode("vs_bot", "Cờ tướng", "Cờ thường với máy. Bạn cầm quân Đỏ, đi trước."),
                new Mode("coup", "Cờ úp", "Quân úp đi theo chỗ đứng, đi rồi mới lật mặt."),
            }
            : new[]
            {
                new Mode("single", "Ván lẻ", "Một ván bốn người: bạn và ba bot."),
                new Mode("run", "Hành trình", "Đi qua nhiều chặng, nhặt lá bùa, gặp lệ làng của từng nơi."),
            };

        public static string GameText(Game g) => g == Game.CoTuong
            ? "Hai quân Đỏ và Đen giao tranh trên bàn cờ chín đường dọc, mười đường ngang, giữa là sông. Chiếu bí Tướng bên kia là thắng."
            : "Bốn người, ba mươi hai lá bài dọc. Ra đôi, ba, chưng bộ để ăn lượt; hết bài mà chưa ăn lượt nào là móm.";

        public sealed class GamePage
        {
            public Game Game;
            public Box Back, Banner, Panel, Art, Text, Skins;
            public Box[] ModeButtons = Array.Empty<Box>(), ModeNotes = Array.Empty<Box>();
            public IEnumerable<Part> Parts()
            {
                var modes = Modes(Game);
                yield return new Part("back", Back, true, "Về menu", 18, icon: true);
                yield return new Part("banner", Banner, false, GameName(Game), 40, FontKind.Display);
                yield return new Part("panel", Panel);
                yield return new Part("art", Art);
                yield return new Part("text", Text, false, GameText(Game), 18);
                for (int i = 0; i < ModeButtons.Length; i++)
                {
                    yield return new Part("mode" + i, ModeButtons[i], true, modes[i].Name, 22);
                    yield return new Part("mode" + i + ".note", ModeNotes[i], false, modes[i].Note, 16);
                }
                yield return new Part("skins", Skins, true, SkinsButton(Game), 18);
            }
        }

        /// <summary>Nút ở màn của trò mở Bộ sưu tập (chỉ xem; đổi bộ ở màn sẵn sàng đầu ván).</summary>
        public static string SkinsButton(Game g) => g == Game.CoTuong ? "Xem bộ quân" : "Xem bộ bài";

        public static GamePage GameScreen(float w, float h, Game game)
        {
            var p = new GamePage { Game = game, Back = BackButton(), Banner = PageBanner(w, 500f) };
            var modes = Modes(game);
            float pw = Math.Min(980f, w - 60f);
            float top = Math.Max(p.Banner.Bottom, p.Back.Bottom) + 4;
            const float artW = 280f, colGap = 34f;
            float colW = pw - 2 * FramePadX - artW - colGap;
            float textH = EstimateLines(GameText(game), 18, colW) * LineHeight(18) + 4;
            const float btnW = 230f, btnH = 58f, rowGap = 16f;
            float noteW = colW - btnW - 16;
            float rowH = btnH;
            foreach (var m in modes) rowH = Math.Max(rowH, EstimateLines(m.Note, 16, noteW) * LineHeight(16) + 4);
            float content = textH + 18 + modes.Count * (rowH + rowGap) + 12 + 50;
            float ph = Math.Min(h - top - 14, 2 * FramePadY + Math.Max(320f, content));
            p.Panel = new Box(w / 2 - pw / 2, top, pw, ph);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            p.Art = new Box(inner.X, inner.Y, artW, inner.H);
            float rx = inner.X + artW + colGap;
            p.Text = new Box(rx, inner.Y, colW, textH);
            float y = p.Text.Bottom + 18;
            p.ModeButtons = new Box[modes.Count];
            p.ModeNotes = new Box[modes.Count];
            for (int i = 0; i < modes.Count; i++)
            {
                p.ModeButtons[i] = new Box(rx, y + (rowH - btnH) / 2, btnW, btnH);
                p.ModeNotes[i] = new Box(rx + btnW + 16, y, noteW, rowH);
                y += rowH + rowGap;
            }
            p.Skins = new Box(rx, inner.Bottom - 50, 200, 50);
            return p;
        }

        /// <summary>
        /// Con dấu son "Dân Gian" đặt ngay sau chữ tiêu đề (thư pháp) trong ô tiêu đề, như dấu triện cạnh chữ ông đồ.
        /// Nằm trọn trong ô tiêu đề để không đụng nút Trở lại.
        /// </summary>
        public static Box TitleSeal(Box banner, string title, float fontSize)
        {
            float s = (float)Math.Round(fontSize * 0.95f);
            float tw = TextWidth(title, fontSize, FontKind.Display);
            float x = Math.Min(banner.X + banner.W / 2 + tw / 2 + 6, banner.Right - s);
            return new Box(x, banner.Y + banner.H / 2 - s * 0.75f, s, s);
        }

        /// <summary>Tỉ lệ rộng/cao của ảnh trang trí (khớp tools/build_dongho_art.py).</summary>
        public const float BranchAspect = 480f / 300f, CoupletAspect = 150f / 800f, PlantAspect = 340f / 880f;

        // ------------------------------------------------------------------ Cài đặt

        public const string SettingsBotHeader = "Sức chơi của bot";
        /// <summary>
        /// Mục cuối của Cài đặt. Bản 3D để chọn góc nhìn bàn Tam cúc; bản phát hành 2D (<see cref="Product.Use3D"/>)
        /// dùng chỗ đó cho đồng hồ ván cờ tướng.
        /// </summary>
        public static string SettingsViewHeader => Product.Use3D ? "Góc nhìn bàn Tam cúc" : "Đồng hồ ván cờ tướng";
        public static string[] SettingsViewNames => Product.Use3D
            ? new[] { "3D · ngồi quanh chiếu", "2D · nhìn từ trên" }
            : new[] { "10 phút · 1 phút/nước", "Không tính giờ" };

        /// <summary>
        /// Màn Cài đặt kiểu tranh Đông Hồ (bản duyệt docs/mockups/tet-dong-ho/caidat.png): tờ giấy cài đặt ở giữa,
        /// đôi câu đối đỏ treo hai bên ("Thiên tăng tuế nguyệt..." bên phải là vế trên), cành đào vắt góc trái,
        /// cành mai góc phải, phủ lên đầu câu đối. Các phần "decor.*" chỉ để nhìn, được phép chồng lên nhau
        /// nhưng không được đè lên tờ giấy, nút hay tiêu đề.
        /// </summary>
        public sealed class SettingsPage
        {
            public Box Back, Banner, Seal, Panel, BotHeader, BotBar, SfxLabel, Sfx, MusicLabel, Music, BoardHeader;
            public Box DecorCoupletLeft, DecorCoupletRight, DecorDao, DecorMai;
            public Box[] BotLevels = Array.Empty<Box>();
            public Box[] Views = Array.Empty<Box>();
            public IEnumerable<Part> Parts()
            {
                yield return new Part("back", Back, true, "Trở lại", 18, icon: true);
                yield return new Part("banner", Banner, false, "Cài đặt", 40, FontKind.Display);
                yield return new Part("seal", Seal);
                yield return new Part("panel", Panel);
                yield return new Part("bot.header", BotHeader, false, SettingsBotHeader, 22, FontKind.Bold);
                for (int i = 0; i < BotLevels.Length; i++) yield return new Part("bot" + i, BotLevels[i], true, "Cao thủ", 18);
                yield return new Part("music.label", MusicLabel, false, "Nhạc nền", 20, FontKind.Bold);
                yield return new Part("music", Music, true);
                yield return new Part("sfx.label", SfxLabel, false, "Tiếng hiệu ứng", 20, FontKind.Bold);
                yield return new Part("sfx", Sfx, true);
                yield return new Part("board.header", BoardHeader, false, SettingsViewHeader, 22, FontKind.Bold);
                for (int i = 0; i < Views.Length; i++) yield return new Part("view" + i, Views[i], true, SettingsViewNames[i], 18);
                yield return new Part("decor.couplet.left", DecorCoupletLeft);
                yield return new Part("decor.couplet.right", DecorCoupletRight);
                yield return new Part("decor.dao", DecorDao);
                yield return new Part("decor.mai", DecorMai);
            }
        }

        public static SettingsPage Settings(float w, float h, int levels)
        {
            var p = new SettingsPage { Back = BackButton(), Banner = PageBanner(w, 460f) };
            p.Seal = TitleSeal(p.Banner, "Cài đặt", 40);
            const float pw = 620f, divider = 24f;
            float top = Math.Max(p.Banner.Bottom, p.Back.Bottom) + 4;
            float hh = LineHeight(22, FontKind.Bold);
            float contentH = hh + 6 + 50 + divider + MinTouch + 10 + MinTouch + divider + hh + 6 + 52;
            p.Panel = new Box(w / 2 - pw / 2, top, pw, Math.Min(contentH + 2 * FramePadY + 8, h - top - 14));
            var inner = p.Panel.Inset(FramePadX + 8, FramePadY + 4);
            float y = inner.Y;
            Box Row(float height, float gap) { var b = new Box(inner.X, y, inner.W, height); y += height + gap; return b; }
            p.BotHeader = Row(hh, 6);
            p.BotBar = Row(50, divider);
            p.BotLevels = new Box[levels];
            float lw = (p.BotBar.W - (levels - 1) * 12) / levels;
            for (int i = 0; i < levels; i++) p.BotLevels[i] = new Box(p.BotBar.X + i * (lw + 12), p.BotBar.Y, lw, p.BotBar.H);
            const float labelW = 190f;
            var music = Row(MinTouch, 10);
            var sfx = Row(MinTouch, divider);
            p.MusicLabel = new Box(music.X, music.Y, labelW, music.H);
            p.Music = new Box(music.X + labelW + 10, music.Y, music.W - labelW - 10, music.H);
            p.SfxLabel = new Box(sfx.X, sfx.Y, labelW, sfx.H);
            p.Sfx = new Box(sfx.X + labelW + 10, sfx.Y, sfx.W - labelW - 10, sfx.H);
            p.BoardHeader = Row(hh, 6);
            var views = Row(52, 0);
            p.Views = new Box[SettingsViewNames.Length];
            float vw = (views.W - 14) / 2;
            for (int i = 0; i < p.Views.Length; i++) p.Views[i] = new Box(views.X + i * (vw + 14), views.Y, vw, views.H);

            // Trang trí hai bên tờ giấy.
            float side = p.Panel.X;
            float ch = Math.Min(420f, h - p.Panel.Y - 70);
            float cw = ch * CoupletAspect;
            float cy = p.Panel.Y + 44;
            p.DecorCoupletLeft = new Box(side / 2 - cw / 2, cy, cw, ch);
            p.DecorCoupletRight = new Box(w - side / 2 - cw / 2, cy, cw, ch);
            float bw = Math.Min(side - 22, 300f), bh = bw / BranchAspect;
            float by = Math.Max(p.Back.Bottom + 6, cy - bh * 0.5f);
            p.DecorDao = new Box(8, by, bw, bh);
            p.DecorMai = new Box(w - 8 - bw, by, bw, bh);
            return p;
        }

        // ------------------------------------------------------------------ Giới thiệu: lịch sử và cách chơi

        /// <summary>Câu Kiều đề ở màn Giới thiệu (Nguyễn Du, Truyện Kiều, câu 39–40), viết thư pháp.</summary>
        public static readonly string[] IntroEpigraph = { "Ngày xuân con én đưa thoi,", "Thiều quang chín chục đã ngoài sáu mươi." };
        public const string IntroEpigraphBy = "Nguyễn Du, Truyện Kiều";
        public const float IntroEpigraphFont = 22f;

        /// <summary>
        /// Màn Giới thiệu (bản duyệt docs/mockups/tet-dong-ho/gioithieu.png): tiêu đề thư pháp có dấu son, câu Kiều,
        /// cuộn giấy nội dung ở giữa; bình gốm men lam cắm đào bên trái, chậu mai bên phải.
        /// </summary>
        public sealed class IntroPage
        {
            public Box Back, Banner, Seal, Epigraph1, Epigraph2, EpigraphBy, Panel, TabCoTuong, TabTamCuc, Art, View, DecorDao, DecorMai;
            /// <summary>Khung thấp (điện thoại): bỏ câu Kiều và hai chậu hoa để khung chữ đủ cao, đủ rộng.</summary>
            public bool Compact;
            public IEnumerable<Part> Parts()
            {
                yield return new Part("back", Back, true, "Về menu", 18, icon: true);
                yield return new Part("banner", Banner, false, "Giới thiệu", 40, FontKind.Display);
                yield return new Part("seal", Seal);
                if (!Compact)
                {
                    yield return new Part("epigraph1", Epigraph1, false, IntroEpigraph[0], IntroEpigraphFont, FontKind.Display);
                    yield return new Part("epigraph2", Epigraph2, false, IntroEpigraph[1], IntroEpigraphFont, FontKind.Display);
                    yield return new Part("epigraph.by", EpigraphBy, false, IntroEpigraphBy, 15);
                }
                yield return new Part("panel", Panel);
                yield return new Part("tab.cotuong", TabCoTuong, true, "Cờ tướng", 18);
                yield return new Part("tab.tamcuc", TabTamCuc, true, "Tam cúc", 18);
                yield return new Part("art", Art);
                yield return new Part("view", View);
                if (Compact) yield break;
                yield return new Part("decor.dao", DecorDao);
                yield return new Part("decor.mai", DecorMai);
            }
        }

        public static IntroPage Intro(float w, float h)
        {
            var p = new IntroPage { Back = BackButton(), Banner = PageBanner(w, 460f), Compact = h < CompactHeight };
            p.Seal = TitleSeal(p.Banner, "Giới thiệu", 40);
            float el = LineHeight(IntroEpigraphFont, FontKind.Display);
            float ew = Math.Min(620f, w - 2 * (p.Back.Right + 12));
            float y = p.Banner.Bottom;
            p.Epigraph1 = new Box(w / 2 - ew / 2, y, ew, el);
            p.Epigraph2 = new Box(w / 2 - ew / 2, p.Epigraph1.Bottom, ew, el);
            p.EpigraphBy = new Box(w / 2 - ew / 2, p.Epigraph2.Bottom, ew, LineHeight(15));
            float pw = Math.Min(1000f, w - 2 * (p.Compact ? 20f : 170f));
            float top = p.Compact ? Math.Max(p.Banner.Bottom, p.Back.Bottom) + 4 : p.EpigraphBy.Bottom + 6;
            p.Panel = new Box(w / 2 - pw / 2, top, pw, h - top - 12);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            p.TabCoTuong = new Box(inner.X + inner.W / 2 - 186, inner.Y, 180, 48);
            p.TabTamCuc = new Box(inner.X + inner.W / 2 + 6, inner.Y, 180, 48);
            const float artW = 150f;
            float vy = p.TabCoTuong.Bottom + 14;
            p.Art = new Box(inner.X, vy, artW, Math.Min(240f, inner.Bottom - vy));
            p.View = new Box(inner.X + artW + 20, vy, inner.W - artW - 20, inner.Bottom - vy);
            float side = p.Panel.X;
            float pwid = Math.Min(side - 20, 190f), ph = Math.Min(pwid / PlantAspect, h - p.Back.Bottom - 30);
            pwid = ph * PlantAspect;
            p.DecorDao = new Box(side / 2 - pwid / 2, h - 10 - ph, pwid, ph);
            p.DecorMai = new Box(w - side / 2 - pwid / 2, h - 10 - ph, pwid, ph);
            return p;
        }

        /// <summary>Một khối chữ trong phần Giới thiệu: tiêu đề mục hoặc đoạn văn, toạ độ tính từ đầu khung cuộn.</summary>
        public readonly struct TextBlock
        {
            public readonly bool Header;
            public readonly string Text;
            public readonly Box Box;
            public TextBlock(bool header, string text, Box box) { Header = header; Text = text; Box = box; }
        }

        public const float IntroHeaderFont = 24f, IntroBodyFont = 18f;

        /// <summary>Nội dung Giới thiệu của một trò: mục Lịch sử và mục Cách chơi (mỗi ý một đoạn).</summary>
        public static (string Header, string[] Paragraphs)[] IntroSections(Game g) => g == Game.CoTuong
            ? new[]
            {
                ("Lịch sử", new[]
                {
                    "Cờ tướng có gốc từ Trung Hoa, vào Việt Nam từ nhiều thế kỷ trước và trở thành trò chơi quen thuộc ở cả thành thị lẫn làng quê.",
                    "Ngày hội xuân, nhiều làng còn bày cờ người: bàn cờ kẻ giữa sân đình, mỗi quân là một người thật cầm biển tên, hai ông cờ ngồi hai đầu chỉ nước đi.",
                }),
                ("Cách chơi", new[]
                {
                    "Bàn cờ có chín đường dọc, mười đường ngang, giữa là sông. Mỗi bên mười sáu quân: Tướng, hai Sĩ, hai Tượng, hai Xe, hai Pháo, hai Mã, năm Tốt. Bên Đỏ đi trước.",
                    "Tướng đi từng bước ngang dọc, Sĩ đi chéo một bước; cả hai không ra khỏi cung. Hai Tướng không được đối mặt trên cùng một đường dọc trống.",
                    "Tượng đi chéo hai ô, không qua sông, bị chặn nếu có quân ở ô giữa. Mã đi một bước thẳng rồi một bước chéo, bị cản nếu có quân sát chân.",
                    "Xe đi thẳng xa bao nhiêu cũng được. Pháo đi như Xe, nhưng khi ăn phải nhảy qua đúng một quân làm ngòi.",
                    "Tốt đi thẳng một bước, sang bên kia sông thì được đi ngang. Quân nào đi vào ô của quân đối phương là ăn quân đó.",
                    "Chiếu bí là thắng: Tướng bên kia bị chiếu mà không còn nước nào gỡ được.",
                }),
            }
            : new[]
            {
                ("Lịch sử", new[]
                {
                    "Tam cúc là trò bài lá dân gian của người Việt, phổ biến ở miền Bắc, thường chơi trong những ngày Tết, bốn người ngồi quanh chiếu.",
                    "Bộ bài ba mươi hai lá, dài và hẹp, mượn tên quân cờ tướng, chia hai màu đỏ và đen; mỗi lá in hình người, ngựa, voi, xe, pháo theo lối tranh dân gian.",
                }),
                ("Cách chơi", new[]
                {
                    "Bốn người, mỗi người tám lá. Bậc từ cao xuống thấp: Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt; cùng bậc thì lá đỏ hơn lá đen.",
                    "Người dẫn ra một bộ: một lá, một đôi (hai lá giống hệt nhau), Tướng – Sĩ – Tượng hoặc Xe – Pháo – Mã cùng màu, bốn hoặc năm Tốt cùng màu.",
                    "Người sau ra đúng số lá ấy: có bộ cùng kiểu mà mạnh hơn thì chặn, không thì úp bài xuống. Có bài chặn được vẫn được úp để giấu bài.",
                    "Ai giữ bộ mạnh nhất thì ăn lượt và dẫn lượt sau. Hết bài mà chưa ăn được lượt nào là bị móm.",
                    "Đến lượt chót, người dẫn được hô Chưng bằng một đôi từ đôi Xe đỏ trở xuống, hoặc bộ Xe – Pháo – Mã. Thắng thì ăn thưởng, bị đè thì phải đền.",
                    "Chế độ Hành trình: đi qua nhiều chặng, mỗi chặng cần đủ điểm sau vài ván; qua chặng được chọn lá bùa, có nơi có lệ làng riêng.",
                }),
            };

        /// <summary>Xếp nội dung Giới thiệu trong khung cuộn rộng <paramref name="viewW"/>. Trả về các khối và tổng chiều cao.</summary>
        public static (List<TextBlock> Blocks, float Height) IntroContent(Game g, float viewW)
        {
            var list = new List<TextBlock>();
            float w = viewW - ScrollBarW - 4, y = 0;
            foreach (var (header, paragraphs) in IntroSections(g))
            {
                if (y > 0) y += 10;
                float hh = LineHeight(IntroHeaderFont, FontKind.Display);
                list.Add(new TextBlock(true, header, new Box(0, y, w, hh)));
                y += hh + 4;
                foreach (var para in paragraphs)
                {
                    float ph = EstimateLines(para, IntroBodyFont, w) * LineHeight(IntroBodyFont);
                    list.Add(new TextBlock(false, para, new Box(0, y, w, ph)));
                    y += ph + 8;
                }
            }
            return (list, y);
        }

        // ------------------------------------------------------------------ Trong ván: Cờ tướng

        public sealed class CoTuongHudPage
        {
            public Box Panel, Title, Status, NewGame, Hint, View, Back;
            public IEnumerable<Part> Parts()
            {
                yield return new Part("panel", Panel);
                yield return new Part("title", Title, false, "Cờ tướng", 30, FontKind.Display);
                yield return new Part("status", Status, false, CoTuongLongestStatus, 18, FontKind.Bold);
                yield return new Part("new", NewGame, true, "Ván mới", 18);
                yield return new Part("hint", Hint, true, "Đang nghĩ...", 18);
                yield return new Part("view", View, true, "Góc nhìn 3D", 18);
                yield return new Part("back", Back, true, "Về menu", 18, icon: true);
            }
        }

        /// <summary>Dòng trạng thái dài nhất có thể hiện (để test khung đủ chỗ, hai dòng).</summary>
        public const string CoTuongLongestStatus = "Lượt bạn (Đỏ) — CHIẾU TƯỚNG!";

        /// <summary>Bảng bên trái bàn cờ: tên trò, trạng thái, các nút. Không còn Hồi nước và chọn bản đồ.</summary>
        public static CoTuongHudPage CoTuongHud(float w, float h)
        {
            var p = new CoTuongHudPage();
            float pw = Math.Min(290f, w * 0.3f - 12f); // khung điện thoại hẹp (960) vẫn không che bàn cờ
            float st = 2 * LineHeight(18, FontKind.Bold);
            float content = LineHeight(30, FontKind.Display) + 2 + st + 12 + 4 * 52 + 3 * 10;
            p.Panel = new Box(12, 12, pw, Math.Min(h - 24, content + 2 * FramePadY));
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            float y = inner.Y;
            Box Row(float height, float gap) { var b = new Box(inner.X, y, inner.W, height); y += height + gap; return b; }
            p.Title = Row(LineHeight(30, FontKind.Display), 2);
            p.Status = Row(st, 12);
            p.NewGame = Row(52, 10);
            p.Hint = Row(52, 10);
            p.View = Row(52, 10);
            p.Back = Row(52, 0);
            return p;
        }

        // ------------------------------------------------------------------ Trong ván: Tam cúc

        public sealed class TamCucHudPage
        {
            public Box Bar, Menu, Status, Score, Message, Sheet;
            public IEnumerable<Part> Parts(bool run)
            {
                yield return new Part("bar", Bar, false, "", 0, FontKind.Auto, container: true, framed: false);
                yield return new Part("bar.menu", Menu, true, "Menu", 18);
                yield return new Part("bar.status", Status, false, run ? TamCucLongestRunStatus : "Lượt bạn: ra 3 lá (chặn hoặc úp)", run ? 16 : 19, FontKind.Bold);
                yield return new Part("bar.score", Score, false, TamCucScoreSample, 16);
                yield return new Part("message", Message, false, TamCucLongestMessage, 17);
            }
        }

        public const string TamCucLongestRunStatus = "Phủ quan · 120/150 điểm · ván 3/3 · mạng 3\nLượt bạn: ra 3 lá (chặn hoặc úp)";
        public const string TamCucScoreSample = "Lượt ăn   Bạn 0   Ông đồ 1   Cô Ba 1   Bà cụ 0";
        public const string TamCucLongestMessage = "Lệ làng: Lá Tốt đỏ được tính như Tốt đen khi so bài trong cả chặng này.";
        public const float TamCucBarH = 64f;

        /// <summary>
        /// Thanh trên của bàn Tam cúc (nút Menu, trạng thái lượt, số lượt ăn), lời nhắn ngắn dưới thanh, và bảng menu ẩn.
        /// Thanh và lời nhắn dùng tấm giấy bo góc (FolkUi.Plate), không có góc móc của khung lớn (trước đây góc khung đè lên chữ).
        /// </summary>
        public static TamCucHudPage TamCucHud(float w, float h)
        {
            var p = new TamCucHudPage { Bar = new Box(8, 6, w - 16, TamCucBarH) };
            p.Menu = new Box(p.Bar.X + 10, p.Bar.Y + 8, 110, 48);
            float scoreW = TextWidth(TamCucScoreSample, 16, FontKind.Body) + 8;
            p.Score = new Box(p.Bar.Right - 14 - scoreW, p.Bar.Y + 8, scoreW, 48);
            p.Status = new Box(p.Menu.Right + 16, p.Bar.Y + 4, p.Score.X - 16 - (p.Menu.Right + 16), p.Bar.H - 8);
            float mw = Math.Min(720f, w - 40f);
            p.Message = new Box(w / 2 - mw / 2, p.Bar.Bottom + 10, mw, 2 * LineHeight(17) + 16);
            p.Sheet = new Box(8, p.Bar.Bottom + 10, 380, Math.Min(560f, h - p.Bar.Bottom - 20));
            return p;
        }

        // ------------------------------------------------------------------ Ô thoại của người chơi máy

        /// <summary>Ô thoại đã đặt: khung, chân đuôi (trên mép khung) và mũi đuôi (gần đầu người nói).</summary>
        public readonly struct SpeechBubble
        {
            public readonly Box Box;
            public readonly float BaseX, BaseY, TipX, TipY;
            public SpeechBubble(Box box, float baseX, float baseY, float tipX, float tipY)
            {
                Box = box; BaseX = baseX; BaseY = baseY; TipX = tipX; TipY = tipY;
            }
            public float TailLength => (float)Math.Sqrt((TipX - BaseX) * (TipX - BaseX) + (TipY - BaseY) * (TipY - BaseY));
        }

        /// <summary>Câu thường: Taviraj Bold 17 trên giấy; lời hô (Chưng!, Ù!): Charmonman 28 trên giấy đỏ.</summary>
        public const float BubbleFont = 17f, BubbleCallFont = 28f, BubblePadX = 20f, BubblePadY = 6f, BubbleGap = 26f, BubbleMargin = 8f;

        public static (float W, float H) BubbleSize(string text, bool call)
        {
            var font = call ? FontKind.Display : FontKind.Bold;
            float size = call ? BubbleCallFont : BubbleFont;
            return (Math.Max(call ? 96f : 72f, TextWidth(text, size, font) + 2 * BubblePadX), LineHeight(size, font) + 2 * BubblePadY);
        }

        /// <summary>
        /// Đặt ô thoại cạnh đầu người nói (toạ độ giao diện của đỉnh đầu): thử phía trên, chếch trên phải/trái,
        /// rồi ngang phải/trái; lấy chỗ đầu tiên nằm trong màn và không đè lên <paramref name="avoid"/>
        /// (thanh trên, bảng hành động, bài trên tay, ô thoại khác). Không chỗ nào sạch thì lấy chỗ ít đè nhất.
        /// Đuôi nối từ mép khung tới sát đầu người nói.
        /// </summary>
        public static SpeechBubble PlaceBubble(float w, float h, float headX, float headY, string text, bool call, IReadOnlyList<Box> avoid)
        {
            var (bw, bh) = BubbleSize(text, call);
            float g = BubbleGap;
            var tries = new[]
            {
                new Box(headX - bw / 2, headY - g - bh, bw, bh),          // trên đầu
                new Box(headX + 18, headY - g - bh + 8, bw, bh),          // chếch trên phải
                new Box(headX - 18 - bw, headY - g - bh + 8, bw, bh),     // chếch trên trái
                new Box(headX + g + 16, headY - bh / 2, bw, bh),          // ngang phải
                new Box(headX - g - 16 - bw, headY - bh / 2, bw, bh),     // ngang trái
            };
            Box best = default;
            float bestCost = float.MaxValue;
            foreach (var t in tries)
            {
                var b = Clamp(t, w, h);
                float cost = 0;
                foreach (var a in avoid) cost += OverlapArea(b, a);
                float shift = Math.Abs(b.X - t.X) + Math.Abs(b.Y - t.Y);
                cost += shift * 0.5f;
                if (cost < bestCost - 0.01f) { bestCost = cost; best = b; }
                if (cost <= 0.01f) break;
            }
            // Chân đuôi: điểm trên mép khung gần đầu nhất, lùi vào trong góc bo; mũi đuôi dừng cách đầu 8 điểm.
            float bx = Math.Max(best.X + 18, Math.Min(best.Right - 18, headX));
            float by = Math.Max(best.Y + 14, Math.Min(best.Bottom - 14, headY));
            if (headY >= best.Bottom) by = best.Bottom - 3;
            else if (headY <= best.Y) by = best.Y + 3;
            else bx = headX > best.Right ? best.Right - 3 : best.X + 3;
            float dx = headX - bx, dy = headY - by, len = (float)Math.Sqrt(dx * dx + dy * dy);
            float stop = Math.Min(8f, Math.Max(0, len - 12));
            float tipX = len > 0 ? headX - dx / len * stop : headX, tipY = len > 0 ? headY - dy / len * stop : headY;
            return new SpeechBubble(best, bx, by, tipX, tipY);
        }

        private static Box Clamp(Box b, float w, float h)
        {
            float m = BubbleMargin;
            float x = Math.Max(m, Math.Min(w - m - b.W, b.X)), y = Math.Max(m, Math.Min(h - m - b.H, b.Y));
            return new Box(x, y, b.W, b.H);
        }

        private static float OverlapArea(Box a, Box b)
        {
            float ow = Math.Min(a.Right, b.Right) - Math.Max(a.X, b.X), oh = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y);
            return ow > 0 && oh > 0 ? ow * oh : 0;
        }

        // ------------------------------------------------------------------ Ước lượng chữ

        // Bảng bề rộng ký tự (WBody, WBold, WDisplay) và hệ số chiều cao dòng nằm ở FontMetrics.cs,
        // sinh từ file phông thật bằng tools/font_metrics.py. Chữ có dấu tính bằng chữ gốc, Đ và móc ơ/ư cộng thêm.

        /// <summary>Dư 6% cho phần làm tròn bề rộng ký tự khi Unity dựng chữ ở cỡ pixel nhỏ.</summary>
        private const float WidthMargin = 1.06f;

        public static float TextWidth(string text, float fontSize, FontKind font)
        {
            var table = font == FontKind.Display ? WDisplay : font == FontKind.Bold ? WBold : WBody;
            float sum = 0;
            foreach (char ch in text)
            {
                char b = ch;
                float extra = 0;
                if (ch == 'đ') b = 'd';
                else if (ch == 'Đ') { b = 'D'; extra = 0.06f; }
                else if (ch == '·') b = '.';
                else if (ch > 126)
                {
                    var d = ch.ToString().Normalize(System.Text.NormalizationForm.FormD);
                    b = d.Length > 0 && d[0] <= 126 ? d[0] : 'M';
                    if (d.IndexOf('\u031B') >= 0) extra = 0.03f; // móc của ơ, ư
                }
                sum += (b >= 32 && b <= 126 ? table[b - 32] : table['M' - 32]) + extra;
            }
            return sum * fontSize * WidthMargin;
        }

        /// <summary>Ước lượng số dòng khi chữ tự xuống dòng trong khung rộng <paramref name="width"/>, theo bề rộng phông thật.</summary>
        public static int EstimateLines(string text, float fontSize, float width, FontKind font = FontKind.Body)
        {
            if (text.IndexOf('\n') >= 0)
            {
                int sum = 0;
                foreach (var part in text.Split('\n')) sum += EstimateLines(part, fontSize, width, font);
                return sum;
            }
            if (font == FontKind.Auto) font = FontKind.Body;
            float space = TextWidth(" ", fontSize, font);
            int lines = 1;
            float x = 0;
            foreach (var word in text.Split(' '))
            {
                float ww = TextWidth(word, fontSize, font);
                if (x > 0 && x + space + ww > width) { lines++; x = ww; }
                else x += (x > 0 ? space : 0) + ww;
            }
            return lines;
        }

        /// <summary>Chiều cao một dòng = (ascent - descent + lineGap) trong bảng hhea của phông, như Unity tính.</summary>
        public static float LineHeight(float fontSize, FontKind font = FontKind.Body) =>
            (float)Math.Ceiling(fontSize * (font == FontKind.Display ? LineDisplay : font == FontKind.Bold ? LineBold : LineBody));
    }
}
