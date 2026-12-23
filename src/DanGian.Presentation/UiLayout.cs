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
    /// Body = Be Vietnam Pro Regular, Bold = Be Vietnam Pro SemiBold (nút, tiêu đề mục), Display = Bevan (tên trò, băng tiêu đề).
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
        public readonly string Text;
        public readonly float FontSize;
        public readonly FontKind Font;
        /// <summary>Khung chứa (thẻ trò chơi): được phép bao các phần tử nằm trọn trong nó, có hoa thị ở bốn góc.</summary>
        public readonly bool Container;
        public Part(string name, Box box, bool touch = false, string text = "", float fontSize = 0, FontKind font = FontKind.Auto, bool container = false)
        {
            Name = name; Box = box; Touch = touch; Text = text; FontSize = fontSize; Container = container;
            Font = font != FontKind.Auto ? font : touch || fontSize >= 22 ? FontKind.Bold : FontKind.Body;
        }
    }

    /// <summary>
    /// Bố cục các màn ngoài bàn chơi và lớp sẵn sàng, tính bằng hàm thuần (không phụ thuộc Unity)
    /// để kiểm thử được: không tràn màn, không chồng nhau, nút đủ lớn, chữ vừa khung.
    /// Unity chỉ việc vẽ đúng các ô này (xem DanGian.Game.Gui / AppController / SkinPanel / MatchReady).
    /// </summary>
    public static class UiLayout
    {
        /// <summary>Giao diện được thiết kế cho khung tối thiểu 1100 x 720 điểm, rồi phóng/thu theo màn thật.</summary>
        public const float RefHeight = 720f, MinWidth = 1100f;

        /// <summary>
        /// Ô hoa thị ở bốn góc khung viền (ảnh frame 192 px, viền 9 mảnh 48) chiếm 48 x 48 điểm tính từ góc ngoài.
        /// Đệm trong khung lớn hơn thế, để chữ và nút không bao giờ đè lên hoa thị (lỗi thấy trong ảnh xem trước).
        /// </summary>
        public const float FrameCorner = 48f, FramePadX = 54f, FramePadY = 50f;

        /// <summary>Chiều cao tối thiểu của vùng bấm.</summary>
        public const float MinTouch = 44f;

        public const float ScrollBarW = 22f;

        /// <summary>Tỉ lệ từ điểm giao diện sang pixel: luôn vừa cả chiều cao 720 lẫn chiều rộng 1100.</summary>
        public static float Scale(float screenW, float screenH)
        {
            if (screenW <= 0 || screenH <= 0) return 1f;
            return Math.Min(screenH / RefHeight, screenW / MinWidth);
        }

        public static (float W, float H) Canvas(float screenW, float screenH)
        {
            float s = Scale(screenW, screenH);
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
            public Box Image, Caption, Button;
            public Box Bounds => new Box(Image.X - 6, Image.Y - 6, Image.W + 12, Button.Bottom - Image.Y + 12);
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
        /// Mỗi nhóm có một dòng tiêu đề; mỗi ô có ảnh, tên (tối đa hai dòng, cỡ CaptionFont) và một nút.
        /// </summary>
        public static Grid SkinGrid(float viewW, GridKind kind, IReadOnlyList<GridItem> items, float viewH = float.MaxValue)
        {
            var g = new Grid();
            const float margin = 8f; // chừa chỗ cho khung tô của ô đang chọn
            float usable = viewW - ScrollBarW - 2 * margin;
            float target = kind == GridKind.Cards ? 128f : 150f;
            int cols = Math.Max(1, (int)((usable + TileGap) / (target + TileGap)));
            float tileW = Math.Min(target * 1.15f, (usable - (cols - 1) * TileGap) / cols);
            // Hàng đầu (tiêu đề nhóm + một hàng ô, kể cả nút) phải hiện trọn trong khung nhìn, khỏi phải cuộn mới thấy nút.
            float fixedH = HeaderH + 4 + 6 + 4 + CaptionH + 4 + TileButtonH + 6 + 4;
            float maxImg = viewH - fixedH;
            if (tileW * ImageAspect(kind) > maxImg) tileW = Math.Max(MinTileW, maxImg / ImageAspect(kind));
            if (cols * tileW + (cols - 1) * TileGap < usable - tileW - TileGap)
                cols = Math.Max(1, (int)((usable + TileGap) / (tileW + TileGap)));
            float rowW = cols * tileW + (cols - 1) * TileGap;
            float x0 = margin + (usable - rowW) / 2;
            float imgH = tileW * ImageAspect(kind);
            float tileH = 6 + imgH + 4 + CaptionH + 4 + TileButtonH + 6;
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
                var btn = new Box(x, cap.Bottom + 4, tileW, TileButtonH);
                g.Tiles.Add(new Tile { Index = i, Image = img, Caption = cap, Button = btn });
                if (++col == cols) { col = 0; y += tileH + TileGap; }
            }
            if (col != 0) y += tileH;
            g.ContentHeight = y + 4;
            return g;
        }

        // ------------------------------------------------------------------ Bộ sưu tập

        public sealed class CollectionPage
        {
            public Box Banner, Panel, Note, TabCards, TabPieces, View, Close;
            public IEnumerable<Part> Parts()
            {
                yield return new Part("banner", Banner);
                yield return new Part("panel", Panel);
                yield return new Part("note", Note, false, CollectionNote, 14);
                yield return new Part("tab.cards", TabCards, true, "Bài Tam cúc", 18);
                yield return new Part("tab.pieces", TabPieces, true, "Cờ tướng", 18);
                yield return new Part("view", View);
                yield return new Part("close", Close, true, "Đóng", 18);
            }
        }

        public const string CollectionNote = "Mọi skin đều miễn phí. Skin chọn ở đây dùng cho các ván sau; đầu mỗi ván bạn vẫn đổi được trong lúc chờ sẵn sàng.";

        public static CollectionPage Collection(float w, float h)
        {
            var p = new CollectionPage { Banner = Banner(w, 460f) };
            p.Panel = new Box(24, p.Banner.Bottom - 8, w - 48, h - (p.Banner.Bottom - 8) - 12);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            float tabW = (inner.W - 12) / 2;
            p.TabCards = new Box(inner.X, inner.Y, tabW, 48);
            p.TabPieces = new Box(inner.X + tabW + 12, inner.Y, tabW, 48);
            // Hàng chân: ghi chú bên trái, nút Đóng bên phải (để khung lưới được cao nhất có thể).
            p.Close = new Box(inner.Right - 240, inner.Bottom - 50, 240, 50);
            p.Note = new Box(inner.X, p.Close.Y + 4, p.Close.X - 20 - inner.X, 42);
            p.View = new Box(inner.X, p.TabCards.Bottom + 10, inner.W, p.Close.Y - 10 - (p.TabCards.Bottom + 10));
            return p;
        }

        // ------------------------------------------------------------------ Màn sẵn sàng

        public sealed class ReadyPage
        {
            public Box Panel, Title, Timer, Bar, Note, View, Ready;
            public Box[] Bots = Array.Empty<Box>();
            public IEnumerable<Part> Parts()
            {
                yield return new Part("panel", Panel);
                yield return new Part("title", Title, false, "Sẵn sàng ván cờ · chọn bộ quân", 24);
                yield return new Part("timer", Timer, false, "Còn 60 giây", 24);
                yield return new Part("bar", Bar);
                yield return new Part("note", Note, false, ReadyNote, 14);
                yield return new Part("view", View);
                for (int i = 0; i < Bots.Length; i++) yield return new Part("bot" + i, Bots[i], false, "Bot Đông: đang chọn...", 15);
                yield return new Part("ready", Ready, true, "SẴN SÀNG", 20);
            }
        }

        public const string ReadyNote = "Chọn skin cho ván này. Bấm Sẵn sàng (hoặc hết giờ) là khoá skin đến hết ván.";

        public static ReadyPage Ready(float w, float h, int bots)
        {
            var p = new ReadyPage { Panel = new Box(20, 14, w - 40, h - 28) };
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            p.Timer = new Box(inner.Right - 180, inner.Y, 180, 34);
            p.Title = new Box(inner.X, inner.Y, inner.W - 190, 34);
            p.Bar = new Box(inner.X, p.Title.Bottom + 6, inner.W, 12);
            p.Note = new Box(inner.X, p.Bar.Bottom + 6, inner.W, 22);
            p.Ready = new Box(inner.Right - 240, inner.Bottom - 56, 240, 56);
            float bw = Math.Min(230f, (p.Ready.X - 16 - inner.X) / Math.Max(1, bots));
            p.Bots = new Box[bots];
            for (int i = 0; i < bots; i++) p.Bots[i] = new Box(inner.X + i * bw, p.Ready.Y + 14, bw - 8, 28);
            p.View = new Box(inner.X, p.Note.Bottom + 8, inner.W, p.Ready.Y - 10 - (p.Note.Bottom + 8));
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
                yield return new Part(prefix + ".tagline", Tagline, false, tagline, 16);
                yield return new Part(prefix + ".play", Play, true, "VÀO CHƠI", 20);
            }
        }

        public sealed class MenuPage
        {
            public Box Title, Subtitle, Drum, Collection, Settings, Intro, Footer;
            public GameCard CoTuong = new GameCard(), TamCuc = new GameCard();
            public IEnumerable<Part> Parts()
            {
                yield return new Part("title", Title, false, "DÂN GIAN", MenuTitleFont, FontKind.Display);
                yield return new Part("subtitle", Subtitle, false, MenuSubtitle, 17, FontKind.Bold);
                foreach (var x in CoTuong.Parts("cotuong", GameName(Game.CoTuong), GameTagline(Game.CoTuong))) yield return x;
                foreach (var x in TamCuc.Parts("tamcuc", GameName(Game.TamCuc), GameTagline(Game.TamCuc))) yield return x;
                yield return new Part("collection", Collection, true, "Bộ sưu tập skin", 18);
                yield return new Part("settings", Settings, true, "Cài đặt", 18);
                yield return new Part("intro", Intro, true, "Giới thiệu", 18);
                yield return new Part("footer", Footer, false, "Sức bot: Cao thủ  ·  đổi trong Cài đặt", 15);
            }
        }

        public const float MenuTitleFont = 60f, GameNameFont = 36f;
        public const string MenuSubtitle = "TRÒ CHƠI DÂN GIAN VIỆT NAM";

        public static string GameName(Game g) => g == Game.CoTuong ? "Cờ tướng" : "Tam cúc";
        public static string GameTagline(Game g) => g == Game.CoTuong
            ? "Đỏ Đen giao tranh qua sông, trên sa bàn hay bàn cờ."
            : "Bài dọc bốn người. Ván lẻ hoặc Hành trình nhiều chặng.";

        /// <summary>
        /// Menu: tên game lớn ở trên, mặt trống đồng làm nền ở giữa, hai thẻ bộ môn hai bên trống (để lộ ngôi sao giữa
        /// mặt trống), hàng nút phụ và dòng chân ở dưới.
        /// </summary>
        public static MenuPage Menu(float w, float h)
        {
            var p = new MenuPage();
            p.Title = new Box(w / 2 - 320, 6, 640, LineHeight(MenuTitleFont, FontKind.Display));
            p.Subtitle = new Box(w / 2 - 320, p.Title.Bottom, 640, 28);
            p.Footer = new Box(w / 2 - 320, h - 34, 640, 24);
            const float bw = 210, bh = 52, gap = 16;
            float by = p.Footer.Y - 8 - bh;
            float bx = w / 2 - (3 * bw + 2 * gap) / 2;
            p.Collection = new Box(bx, by, bw, bh);
            p.Settings = new Box(bx + bw + gap, by, bw, bh);
            p.Intro = new Box(bx + 2 * (bw + gap), by, bw, bh);

            float top = p.Subtitle.Bottom + 14, bottom = by - 18;
            float ch = Math.Min(470f, bottom - top);
            float cy = top + (bottom - top - ch) / 2;
            const float cw = 370f;
            float off = Math.Min(w * 0.25f, 410f);
            Card(p.CoTuong, new Box(w / 2 - off - cw / 2, cy, cw, ch));
            Card(p.TamCuc, new Box(w / 2 + off - cw / 2, cy, cw, ch));
            float ds = Math.Min(h * 0.98f, w * 0.62f);
            p.Drum = new Box(w / 2 - ds / 2, (top + bottom) / 2 - ds / 2, ds, ds);
            return p;
        }

        private static void Card(GameCard c, Box card)
        {
            c.Card = card;
            var inner = card.Inset(FramePadX - 18, FramePadY - 14); // ảnh minh hoạ được lấn vào giữa hai hoa thị
            var text = card.Inset(FramePadX, FramePadY);
            c.Play = new Box(text.X + text.W / 2 - 110, text.Bottom - 52, 220, 52);
            float tagH = 2 * LineHeight(16);
            c.Tagline = new Box(text.X, c.Play.Y - 10 - tagH, text.W, tagH);
            float nameH = LineHeight(GameNameFont, FontKind.Display);
            c.Name = new Box(text.X, c.Tagline.Y - 2 - nameH, text.W, nameH);
            c.Art = new Box(text.X, inner.Y, text.W, c.Name.Y - 8 - inner.Y);
        }

        // ------------------------------------------------------------------ Màn của một trò

        public sealed class Mode
        {
            public readonly string Key, Name, Note;
            public Mode(string key, string name, string note) { Key = key; Name = name; Note = note; }
        }

        /// <summary>Các chế độ của mỗi trò. Tam cúc: ván lẻ và Hành trình (trước đây là hai mục riêng trên menu).</summary>
        public static IReadOnlyList<Mode> Modes(Game g) => g == Game.CoTuong
            ? new[] { new Mode("vs_bot", "Chơi với máy", "Bạn cầm quân Đỏ, đi trước. Sức bot đổi trong Cài đặt.") }
            : new[]
            {
                new Mode("single", "Ván lẻ", "Một ván bốn người: bạn và ba bot."),
                new Mode("run", "Hành trình", "Đi qua nhiều chặng, nhặt lá bùa, gặp lệ làng của từng nơi."),
            };

        public static string GameText(Game g) => g == Game.CoTuong
            ? "Hai quân Đỏ và Đen giao tranh qua dòng sông. Chơi trên sa bàn chiến trường hoặc trên bàn cờ phẳng theo bộ quân bạn chọn."
            : "Bốn người, ba mươi hai lá bài dọc. Ra đôi, ba, chưng bộ để ăn lượt; hết bài mà chưa ăn lượt nào là móm.";

        public sealed class GamePage
        {
            public Game Game;
            public Box Banner, Panel, Art, Text, Footer, Skins, Back;
            public Box[] ModeButtons = Array.Empty<Box>(), ModeNotes = Array.Empty<Box>();
            public IEnumerable<Part> Parts()
            {
                var modes = Modes(Game);
                yield return new Part("banner", Banner, false, GameName(Game), 40, FontKind.Display);
                yield return new Part("panel", Panel);
                yield return new Part("art", Art);
                yield return new Part("text", Text, false, GameText(Game), 17);
                for (int i = 0; i < ModeButtons.Length; i++)
                {
                    yield return new Part("mode" + i, ModeButtons[i], true, modes[i].Name, 22);
                    yield return new Part("mode" + i + ".note", ModeNotes[i], false, modes[i].Note, 15);
                }
                yield return new Part("footer", Footer, false, "Sức bot: Cao thủ · đổi trong Cài đặt", 14);
                yield return new Part("skins", Skins, true, Game == Game.CoTuong ? "Bộ quân" : "Bộ bài", 18);
                yield return new Part("back", Back, true, "Về menu", 18);
            }
        }

        public static GamePage GameScreen(float w, float h, Game game)
        {
            var p = new GamePage { Game = game, Banner = Banner(w, 520f) };
            var modes = Modes(game);
            float pw = Math.Min(1000f, w - 60f);
            float top = p.Banner.Bottom - 6;
            const float artW = 290f, colGap = 34f;
            float colW = pw - 2 * FramePadX - artW - colGap;
            float textH = EstimateLines(GameText(game), 17, colW) * LineHeight(17) + 4;
            const float btnW = 250f, btnH = 60f, rowGap = 16f;
            float noteW = colW - btnW - 16;
            float rowH = btnH;
            foreach (var m in modes) rowH = Math.Max(rowH, EstimateLines(m.Note, 15, noteW) * LineHeight(15) + 4);
            float content = textH + 18 + modes.Count * (rowH + rowGap) + 12 + 52;
            float ph = Math.Min(h - top - 14, 2 * FramePadY + Math.Max(330f, content));
            p.Panel = new Box(w / 2 - pw / 2, top, pw, ph);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            p.Footer = new Box(inner.X, inner.Bottom - 22, artW, 22);
            p.Art = new Box(inner.X, inner.Y, artW, p.Footer.Y - 8 - inner.Y);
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
            p.Skins = new Box(rx, inner.Bottom - 52, 200, 52);
            p.Back = new Box(rx + 216, inner.Bottom - 52, 180, 52);
            return p;
        }

        // ------------------------------------------------------------------ Cài đặt

        public sealed class SettingsPage
        {
            public Box Banner, Panel, BotHeader, BotBar, SoundHeader, SfxLabel, Sfx, MusicLabel, Music,
                BoardHeader, TamCucView, CoTuongView, Done;
            public Box[] BotLevels = Array.Empty<Box>();
            public IEnumerable<Part> Parts()
            {
                yield return new Part("banner", Banner);
                yield return new Part("panel", Panel);
                yield return new Part("bot.header", BotHeader, false, "Sức bot", 22);
                for (int i = 0; i < BotLevels.Length; i++) yield return new Part("bot" + i, BotLevels[i], true, "Cao thủ", 18);
                yield return new Part("sound.header", SoundHeader, false, "Âm thanh", 22);
                yield return new Part("sfx.label", SfxLabel, false, "Hiệu ứng", 18);
                yield return new Part("sfx", Sfx, true);
                yield return new Part("music.label", MusicLabel, false, "Nhạc nền", 18);
                yield return new Part("music", Music, true);
                yield return new Part("board.header", BoardHeader, false, "Bàn chơi", 22);
                yield return new Part("tamcuc.view", TamCucView, true, "Tam cúc: nhìn 2D từ trên", 18);
                yield return new Part("cotuong.view", CoTuongView, true, "Cờ tướng: sa bàn chiến trường", 18);
                yield return new Part("done", Done, true, "Xong", 18);
            }
        }

        public static SettingsPage Settings(float w, float h, int levels)
        {
            var p = new SettingsPage { Banner = Banner(w, 520f) };
            const float pw = 640f;
            float top = p.Banner.Bottom - 6;
            const float contentH = 30 + 4 + 48 + 12 + 30 + 4 + MinTouch + 6 + MinTouch + 12 + 30 + 4 + 46 + 8 + 46 + 14 + 50;
            p.Panel = new Box(w / 2 - pw / 2, top, pw, Math.Min(contentH + 2 * FramePadY, h - top - 14));
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            float y = inner.Y;
            Box Row(float height, float gap) { var b = new Box(inner.X, y, inner.W, height); y += height + gap; return b; }
            p.BotHeader = Row(30, 4);
            p.BotBar = Row(48, 12);
            p.BotLevels = new Box[levels];
            float lw = (p.BotBar.W - (levels - 1) * 8) / levels;
            for (int i = 0; i < levels; i++) p.BotLevels[i] = new Box(p.BotBar.X + i * (lw + 8), p.BotBar.Y, lw, p.BotBar.H);
            p.SoundHeader = Row(30, 4);
            var sfx = Row(MinTouch, 6);
            var music = Row(MinTouch, 12);
            p.SfxLabel = new Box(sfx.X, sfx.Y, 120, sfx.H);
            p.Sfx = new Box(sfx.X + 130, sfx.Y, sfx.W - 130, sfx.H);
            p.MusicLabel = new Box(music.X, music.Y, 120, music.H);
            p.Music = new Box(music.X + 130, music.Y, music.W - 130, music.H);
            p.BoardHeader = Row(30, 4);
            p.TamCucView = Row(46, 8);
            p.CoTuongView = Row(46, 8);
            p.Done = new Box(inner.X + inner.W / 2 - 120, inner.Bottom - 50, 240, 50);
            return p;
        }

        // ------------------------------------------------------------------ Giới thiệu

        public sealed class IntroPage
        {
            public Box Banner, Subtitle, Panel, LeftDrum, LeftTitle, LeftText, RightDrum, RightTitle, RightText, Note, Play;
            public IEnumerable<Part> Parts()
            {
                yield return new Part("banner", Banner);
                yield return new Part("subtitle", Subtitle, false, IntroSubtitle, 22);
                yield return new Part("panel", Panel);
                yield return new Part("left.drum", LeftDrum);
                yield return new Part("left.title", LeftTitle, false, "Cờ tướng", 28, FontKind.Display);
                yield return new Part("left.text", LeftText, false, IntroCoTuong, 17);
                yield return new Part("right.drum", RightDrum);
                yield return new Part("right.title", RightTitle, false, "Tam cúc", 28, FontKind.Display);
                yield return new Part("right.text", RightText, false, IntroTamCuc, 17);
                yield return new Part("note", Note, false, IntroNote, 14);
                yield return new Part("play", Play, true, "VÀO CHƠI", 22);
            }
        }

        public const string IntroSubtitle = "Cờ tướng và Tam cúc trên sân đình";
        public const string IntroCoTuong =
            "Hai quân Đỏ và Đen giao tranh qua dòng sông. Chơi trên sa bàn chiến trường (bến Bạch Đằng, đồng lúa, bàn cờ tiên) " +
            "hoặc trên bàn cờ phẳng theo bộ quân bạn chọn: gỗ khắc, Đông Hồ, sơn mài và mười bộ khắp thế giới.";
        public const string IntroTamCuc =
            "Bốn người, ba mươi hai lá bài dọc. Ra đôi, ba, chưng bộ để ăn lượt; hết bài mà chưa ăn lượt nào là móm. " +
            "Hành trình đưa bạn qua nhiều chặng với lá bùa và lệ làng riêng của từng nơi.";
        public const string IntroNote =
            "Mọi skin đều miễn phí. Đầu mỗi ván có tối đa một phút để chọn skin; cả bàn sẵn sàng là vào ván ngay, skin khoá đến hết ván. " +
            "Skin chỉ đổi cách bạn nhìn, không đổi luật hay sức mạnh.";

        public static IntroPage Intro(float w, float h)
        {
            var p = new IntroPage { Banner = Banner(w, 620f) };
            p.Subtitle = new Box(0, p.Banner.Bottom + 2, w, 30);
            float pw = Math.Min(1000f, w - 60f);
            float top = p.Subtitle.Bottom + 2;
            float innerW = pw - 2 * FramePadX, cw = (innerW - 30) / 2;
            // Cao vừa nội dung (ước lượng số dòng chữ, có dư), không quá chỗ còn lại trên nút Vào chơi.
            float bodyH = Math.Max(EstimateLines(IntroCoTuong, 17, cw), EstimateLines(IntroTamCuc, 17, cw)) * LineHeight(17) + 6;
            float noteH = EstimateLines(IntroNote, 14, innerW) * LineHeight(14) + 4;
            float want = 84 + bodyH + 12 + noteH + 2 * FramePadY;
            float maxH = h - 78 - 14 - top;
            float ph = Math.Min(want, maxH);
            p.Panel = new Box(w / 2 - pw / 2, top, pw, ph);
            p.Play = new Box(w / 2 - 170, p.Panel.Bottom + 12, 340, 62);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            p.Note = new Box(inner.X, inner.Bottom - noteH, inner.W, noteH);
            float textTop = inner.Y + 84;
            float textH = p.Note.Y - 12 - textTop;
            p.LeftDrum = new Box(inner.X, inner.Y, 76, 76);
            p.LeftTitle = new Box(inner.X + 88, inner.Y + 14, cw - 88, 48);
            p.LeftText = new Box(inner.X, textTop, cw, textH);
            float rx = inner.X + cw + 30;
            p.RightDrum = new Box(rx, inner.Y, 76, 76);
            p.RightTitle = new Box(rx + 88, inner.Y + 14, cw - 88, 48);
            p.RightText = new Box(rx, textTop, cw, textH);
            return p;
        }

        // ------------------------------------------------------------------ Ước lượng chữ

        // Độ rộng (theo cỡ chữ) của ký tự ASCII 32..126 trong ba phông thật, lấy từ bảng hmtx của file TTF.
        // Chữ có dấu tính bằng chữ gốc (dấu tiếng Việt nằm trên/dưới, không làm chữ rộng ra), riêng Đ/đ, Ơ/ơ, Ư/ư cộng thêm.
        private static readonly float[] WBody = { 0.230f, 0.280f, 0.318f, 0.807f, 0.645f, 0.849f, 0.740f, 0.179f, 0.439f, 0.439f, 0.497f, 0.608f, 0.303f, 0.608f, 0.286f, 0.503f, 0.676f, 0.385f, 0.651f, 0.660f, 0.710f, 0.660f, 0.680f, 0.594f, 0.634f, 0.680f, 0.286f, 0.303f, 0.556f, 0.726f, 0.556f, 0.573f, 1.005f, 0.736f, 0.674f, 0.775f, 0.728f, 0.620f, 0.633f, 0.783f, 0.709f, 0.258f, 0.465f, 0.679f, 0.624f, 0.853f, 0.732f, 0.826f, 0.644f, 0.822f, 0.668f, 0.635f, 0.650f, 0.725f, 0.706f, 1.005f, 0.720f, 0.665f, 0.660f, 0.459f, 0.485f, 0.459f, 0.559f, 0.702f, 0.202f, 0.642f, 0.652f, 0.613f, 0.652f, 0.599f, 0.386f, 0.643f, 0.583f, 0.264f, 0.274f, 0.555f, 0.255f, 0.893f, 0.573f, 0.642f, 0.652f, 0.652f, 0.392f, 0.508f, 0.428f, 0.566f, 0.576f, 0.870f, 0.559f, 0.583f, 0.502f, 0.426f, 0.408f, 0.426f, 0.468f };
        private static readonly float[] WBold = { 0.230f, 0.320f, 0.367f, 0.833f, 0.648f, 0.863f, 0.755f, 0.208f, 0.449f, 0.449f, 0.508f, 0.637f, 0.332f, 0.607f, 0.319f, 0.528f, 0.692f, 0.415f, 0.660f, 0.674f, 0.716f, 0.674f, 0.693f, 0.596f, 0.656f, 0.693f, 0.319f, 0.332f, 0.568f, 0.744f, 0.568f, 0.605f, 1.014f, 0.758f, 0.698f, 0.778f, 0.743f, 0.634f, 0.640f, 0.788f, 0.725f, 0.280f, 0.482f, 0.703f, 0.637f, 0.877f, 0.743f, 0.828f, 0.667f, 0.825f, 0.697f, 0.656f, 0.674f, 0.733f, 0.732f, 1.039f, 0.753f, 0.701f, 0.664f, 0.489f, 0.515f, 0.489f, 0.594f, 0.724f, 0.260f, 0.652f, 0.662f, 0.624f, 0.662f, 0.611f, 0.401f, 0.654f, 0.600f, 0.285f, 0.292f, 0.584f, 0.277f, 0.895f, 0.590f, 0.652f, 0.662f, 0.662f, 0.416f, 0.527f, 0.434f, 0.581f, 0.588f, 0.879f, 0.591f, 0.592f, 0.514f, 0.462f, 0.426f, 0.462f, 0.483f };
        private static readonly float[] WDisplay = { 0.206f, 0.399f, 0.554f, 0.661f, 0.674f, 0.901f, 0.848f, 0.288f, 0.505f, 0.505f, 0.517f, 0.586f, 0.304f, 0.402f, 0.304f, 0.425f, 0.676f, 0.475f, 0.617f, 0.627f, 0.657f, 0.627f, 0.663f, 0.610f, 0.676f, 0.663f, 0.304f, 0.304f, 0.586f, 0.586f, 0.586f, 0.619f, 1.139f, 0.865f, 0.816f, 0.807f, 0.858f, 0.782f, 0.730f, 0.856f, 0.920f, 0.473f, 0.646f, 0.855f, 0.725f, 1.151f, 0.917f, 0.853f, 0.793f, 0.872f, 0.855f, 0.762f, 0.835f, 0.869f, 0.865f, 1.314f, 0.905f, 0.844f, 0.767f, 0.464f, 0.425f, 0.464f, 0.586f, 0.622f, 0.000f, 0.683f, 0.722f, 0.584f, 0.729f, 0.604f, 0.470f, 0.667f, 0.756f, 0.433f, 0.389f, 0.723f, 0.417f, 1.102f, 0.772f, 0.646f, 0.729f, 0.708f, 0.533f, 0.573f, 0.462f, 0.752f, 0.690f, 1.033f, 0.623f, 0.690f, 0.608f, 0.508f, 0.443f, 0.508f, 0.586f };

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

        /// <summary>
        /// Chiều cao một dòng = (ascent - descent + lineGap) trong bảng hhea của phông: Be Vietnam Pro 1,265; Bevan 1,607.
        /// (Bản trước dùng 1,2 theo Arial: với phông mới, chữ hai dòng và chữ Bevan sẽ bị xén.)
        /// </summary>
        public static float LineHeight(float fontSize, FontKind font = FontKind.Body) =>
            (float)Math.Ceiling(fontSize * (font == FontKind.Display ? 1.61f : 1.27f));
    }
}
