using System.Globalization;
using System.Text;
using DanGian.CoTuong;
using DanGian.Cosmetics;
using DanGian.Presentation;
using DanGian.TamCuc;

namespace DanGian.Web
{
    /// <summary>Kiểu chữ của nhãn, theo FolkUi của Unity.</summary>
    public enum Align { UpperLeft, UpperCenter, MiddleLeft, MiddleCenter, MiddleRight }

    /// <summary>Kiểu nút: chàm (chính), giấy (phụ), giấy mờ (không chọn), vàng hoè (Đánh), son (Chưng).</summary>
    public enum BtnKind { Primary, Secondary, Toggle, Gold, Call }

    /// <summary>Bảng màu Đông Hồ (FolkUi.cs) và cách đổi ô của UiLayout ra CSS.</summary>
    public static class Ui
    {
        public const string Paper = "#EFE4CB", Panel = "#F6EEDB", Than = "#1F1A17", Cham = "#2F4566", Son = "#B8432F",
            SonDark = "#8E2F22", Hoe = "#E2B13C", Luc = "#3E7A4E", Muted = "#6E6052", Dong = "#966634", DongDark = "#6E4622";

        public static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        public static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>Vị trí tuyệt đối của một ô bố cục (điểm giao diện; cả sân khấu được phóng theo màn).</summary>
        public static string Pos(Box b) => $"left:{F(b.X)}px;top:{F(b.Y)}px;width:{F(b.W)}px;height:{F(b.H)}px;";

        public static string Pos(float x, float y, float w, float h) => Pos(new Box(x, y, w, h));

        public static string FontFamily(FontKind k) => k switch
        {
            FontKind.Bold => "font-family:Taviraj;font-weight:700;",
            FontKind.Display => "font-family:Charmonman;font-weight:700;",
            _ => "font-family:Taviraj;font-weight:500;",
        };

        public static string AlignCss(Align a) => a switch
        {
            Align.UpperLeft => "justify-content:flex-start;align-items:flex-start;text-align:left;",
            Align.UpperCenter => "justify-content:center;align-items:flex-start;text-align:center;",
            Align.MiddleLeft => "justify-content:flex-start;align-items:center;text-align:left;",
            Align.MiddleRight => "justify-content:flex-end;align-items:center;text-align:right;",
            _ => "justify-content:center;align-items:center;text-align:center;",
        };

        public static string BtnClass(BtnKind k) => k switch
        {
            BtnKind.Secondary => "btn sec",
            BtnKind.Toggle => "btn tog",
            BtnKind.Gold => "btn gold",
            BtnKind.Call => "btn call",
            _ => "btn",
        };

        // ------------------------------------------------------------ Ảnh skin

        /// <summary>Mặt quân trong tấm ghép 7 x 2 (hàng trên Đỏ; cột theo PieceType: Tướng, Sĩ, Tượng, Mã, Xe, Pháo, Tốt).</summary>
        public static string PieceFace(string skinKey, PieceType type, Side side)
        {
            int col = Math.Clamp((int)type - 1, 0, 6), row = side == Side.Red ? 0 : 1;
            return $"background-image:url(art/cotuong/{skinKey}/pieces.png);background-size:700% 200%;" +
                   $"background-position:{F(col * 100f / 6f)}% {row * 100}%;";
        }

        public static string BoardUrl(string skinKey) => $"art/cotuong/{skinKey}/board.webp";
        public static string ThumbUrl(string skinKey) => $"art/cotuong/{skinKey}/thumb.png";

        /// <summary>Mặt lá Tam cúc trong tấm ghép 8 x 2 (hàng trên đỏ + lưng ở cột cuối; cột: Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt).</summary>
        public static string CardFace(string skinKey, CardRank rank, CardColor color)
        {
            int col = Math.Clamp(7 - (int)rank, 0, 6), row = color == CardColor.Red ? 0 : 1;
            return CardCell(skinKey, col, row);
        }

        public static string CardBack(string skinKey) => CardCell(skinKey, 7, 0);

        private static string CardCell(string skinKey, int col, int row) =>
            $"background-image:url(art/tamcuc/{skinKey}.webp);background-size:800% 200%;background-position:{F(col * 100f / 7f)}% {row * 100}%;";

        /// <summary>Ảnh bìa bộ bài thứ <paramref name="index"/> (tấm 7 x 3 theo thứ tự TamCucCardSkins.All).</summary>
        public static string Cover(int index) =>
            $"background-image:url(art/tamcuc/covers.webp);background-size:700% 300%;background-position:{F(index % 7 * 100f / 6f)}% {index / 7 * 50}%;";

        public static string BuaUrl(string buaId) => $"art/bua/bua_{buaId}.png";
        public static string FaceUrl(FolkMood mood) => $"art/folk/face_{(int)mood}.png";
        public static string Img(string name) => $"art/ui/{name}.png";

        public static string Join(params string[] parts)
        {
            var sb = new StringBuilder();
            foreach (var p in parts) sb.Append(p);
            return sb.ToString();
        }
    }
}

namespace DanGian.Web
{
    public static class LayoutExtras
    {
        public static bool Contains(this DanGian.Presentation.Box b, float x, float y) => x >= b.X && x <= b.Right && y >= b.Y && y <= b.Bottom;

        /// <summary>Chiều cao gần đúng của đoạn chữ gãy dòng trong bề rộng <paramref name="width"/> (đo theo bảng độ rộng chữ của UiLayout).</summary>
        public static float WrappedHeight(string text, float size, DanGian.Presentation.FontKind font, float width)
        {
            int lines = 0;
            foreach (var para in text.Split('\n'))
            {
                float x = 0, space = DanGian.Presentation.UiLayout.TextWidth(" ", size, font);
                int n = 1;
                foreach (var word in para.Split(' '))
                {
                    float ww = DanGian.Presentation.UiLayout.TextWidth(word, size, font);
                    if (x > 0 && x + space + ww > width) { n++; x = ww; }
                    else x += (x > 0 ? space : 0) + ww;
                }
                lines += n;
            }
            return lines * DanGian.Presentation.UiLayout.LineHeight(size, font);
        }
    }
}
