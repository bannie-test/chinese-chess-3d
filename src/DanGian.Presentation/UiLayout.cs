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

    /// <summary>Một phần tử có tên trong bố cục (để kiểm thử và vẽ ảnh xem trước).</summary>
    public readonly struct Part
    {
        public readonly string Name;
        public readonly Box Box;
        /// <summary>Bấm được (nút, thanh trượt) thì phải đủ lớn cho ngón tay.</summary>
        public readonly bool Touch;
        public readonly string Text;
        public readonly float FontSize;
        public Part(string name, Box box, bool touch = false, string text = "", float fontSize = 0)
        {
            Name = name; Box = box; Touch = touch; Text = text; FontSize = fontSize;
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

        // ------------------------------------------------------------------ Menu

        public sealed class MenuPage
        {
            public Box Banner, Panel, CoTuong, TamCuc, Run, Collection, Settings, Intro, Footer;
            public IEnumerable<Part> Parts()
            {
                yield return new Part("banner", Banner);
                yield return new Part("panel", Panel);
                yield return new Part("cotuong", CoTuong, true, "Cờ tướng", 18);
                yield return new Part("tamcuc", TamCuc, true, "Tam cúc · ván lẻ", 18);
                yield return new Part("run", Run, true, "Tam cúc · Hành trình", 18);
                yield return new Part("collection", Collection, true, "Bộ sưu tập skin", 18);
                yield return new Part("settings", Settings, true, "Cài đặt", 18);
                yield return new Part("intro", Intro, true, "Giới thiệu", 18);
                yield return new Part("footer", Footer, false, "Bot: Cao thủ  ·  đổi trong Cài đặt", 15);
            }
        }

        public static MenuPage Menu(float w, float h)
        {
            var p = new MenuPage { Banner = Banner(w, 620f) };
            const float pw = 500f;
            float top = p.Banner.Bottom - 6;
            // Cao vừa đủ nội dung: 3 nút chính 58 + hàng đôi 50 + Giới thiệu 48 + dòng chân 24 và khoảng cách.
            const float contentH = 58 * 3 + 8 * 2 + 14 + 50 + 8 + 48 + 10 + 24;
            float ph = Math.Min(contentH + 2 * FramePadY, h - top - 16);
            p.Panel = new Box(w / 2 - pw / 2, top, pw, ph);
            var inner = p.Panel.Inset(FramePadX, FramePadY);
            float y = inner.Y;
            Box Row(float height, float gap) { var b = new Box(inner.X, y, inner.W, height); y += height + gap; return b; }
            p.CoTuong = Row(58, 8);
            p.TamCuc = Row(58, 8);
            p.Run = Row(58, 14);
            float half = (inner.W - 10) / 2;
            p.Collection = new Box(inner.X, y, half, 50);
            p.Settings = new Box(inner.X + half + 10, y, half, 50);
            y += 58;
            p.Intro = Row(48, 10);
            p.Footer = new Box(inner.X, inner.Bottom - 24, inner.W, 24);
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
                yield return new Part("left.title", LeftTitle, false, "Cờ tướng", 30);
                yield return new Part("left.text", LeftText, false, IntroCoTuong, 17);
                yield return new Part("right.drum", RightDrum);
                yield return new Part("right.title", RightTitle, false, "Tam cúc", 30);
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

        /// <summary>
        /// Ước lượng số dòng khi chữ tự xuống dòng trong khung rộng <paramref name="width"/>.
        /// Bề rộng ký tự lấy trung bình của phông Arial/LiberationSans (0,52 cỡ chữ; đậm 0,58), hơi dư để an toàn.
        /// </summary>
        public static int EstimateLines(string text, float fontSize, float width, bool bold = false)
        {
            float cw = fontSize * (bold ? 0.6f : 0.54f);
            int lines = 1;
            float x = 0;
            foreach (var word in text.Split(' '))
            {
                float ww = word.Length * cw;
                float space = x > 0 ? cw * 0.5f : 0;
                if (x > 0 && x + space + ww > width) { lines++; x = ww; }
                else x += space + ww;
            }
            return lines;
        }

        public static float LineHeight(float fontSize) => (float)Math.Ceiling(fontSize * 1.2f);
    }
}
