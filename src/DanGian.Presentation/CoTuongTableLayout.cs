#nullable enable
using System;
using System.Collections.Generic;

namespace DanGian.Presentation
{
    /// <summary>
    /// Bản phát hành chơi trên mặt phẳng 2D. Mã 3D (bàn cờ khối, chiếu Tam cúc có người ngồi quanh) vẫn giữ
    /// trong dự án để làm tiếp sau, nhưng sản phẩm không bật lên: đọc cờ này thay vì xoá mã.
    /// </summary>
    public static class Product
    {
        /// <summary>false: chỉ chơi 2D, ẩn mọi lựa chọn góc nhìn 3D. (static readonly để trình biên dịch không báo mã chết.)</summary>
        public static readonly bool Use3D = false;
    }

    public static partial class UiLayout
    {
        // ------------------------------------------------------------------ Bàn cờ tướng 2D

        /// <summary>Ảnh bàn cờ của mọi bộ quân: 1000 x 1100, giao điểm cột f hàng r ở (100 + 100f, 1000 - 100r).</summary>
        public const float BoardArtW = 1000f, BoardArtH = 1100f;

        /// <summary>Bề rộng tối thiểu mỗi cột hai bên bàn cờ (thẻ người chơi, nút).</summary>
        public const float CoTuongSideMin = 236f;

        public const float PlayerCardFont = 20f, ClockFont = 30f, MoveClockFont = 16f, CapturedIcon = 26f;

        /// <summary>Thẻ một người chơi: tên, đồng hồ cả ván, giờ của nước đang đi, các quân đã ăn được.</summary>
        public sealed class PlayerCard
        {
            /// <summary>Dot: chấm màu bên (son = Đỏ, mực = Đen) trước tên.</summary>
            public Box Card, Dot, Name, Clock, MoveClock, Captured;
            public IEnumerable<Part> Parts(string prefix, string name)
            {
                yield return new Part(prefix, Card, false, "", 0, FontKind.Auto, container: true, framed: false);
                yield return new Part(prefix + ".dot", Dot);
                yield return new Part(prefix + ".name", Name, false, name, PlayerCardFont, FontKind.Bold);
                yield return new Part(prefix + ".clock", Clock, false, "10:00", ClockFont, FontKind.Bold);
                yield return new Part(prefix + ".move", MoveClock, false, "nước 0:60", MoveClockFont, FontKind.Body);
                yield return new Part(prefix + ".captured", Captured);
            }
        }

        public sealed class CoTuongTablePage
        {
            public Box Board, Status, Hint, Menu;
            public PlayerCard Opponent = new PlayerCard(), Me = new PlayerCard();
            /// <summary>Bảng menu ván (đi lại, cầu hoà, xin thua, ván mới, về menu) hiện đè giữa bàn.</summary>
            public Box Sheet, SheetTitle, SheetClose;
            public Box[] SheetButtons = Array.Empty<Box>();
            /// <summary>Bảng kết quả cuối ván.</summary>
            public Box Result, ResultTitle, ResultReason, ResultAgain, ResultLeave;

            public IEnumerable<Part> Parts(string mode)
            {
                yield return new Part("board", Board);
                foreach (var p in Opponent.Parts("opp", CoTuongOpponentName)) yield return p;
                foreach (var p in Me.Parts("me", "Bạn")) yield return p;
                yield return new Part("status", Status, false, CoTuongLongestTurn + "\n" + mode, 18, FontKind.Bold);
                yield return new Part("hint", Hint, true, "Đang nghĩ...", 18);
                yield return new Part("menu", Menu, true, "Tuỳ chọn", 18);
            }

            public IEnumerable<Part> SheetParts()
            {
                yield return new Part("panel", Sheet);
                yield return new Part("sheet.title", SheetTitle, false, "Tuỳ chọn ván", 24, FontKind.Display);
                yield return new Part("sheet.close", SheetClose, true, icon: true);
                for (int i = 0; i < SheetButtons.Length; i++) yield return new Part("sheet." + i, SheetButtons[i], true, CoTuongMenuItems[i], 18);
            }

            public IEnumerable<Part> ResultParts()
            {
                yield return new Part("panel", Result);
                yield return new Part("result.title", ResultTitle, false, "Bạn thắng!", 40, FontKind.Display);
                yield return new Part("result.reason", ResultReason, false, CoTuongLongestReason, 18);
                yield return new Part("result.again", ResultAgain, true, "Ván mới", 20);
                yield return new Part("result.leave", ResultLeave, true, "Về menu", 20);
            }
        }

        /// <summary>Tên đối thủ dài nhất (mức bot dài nhất). Bên Đen / Đỏ thể hiện bằng màu chấm cạnh tên.</summary>
        public const string CoTuongOpponentName = "Máy · Cao thủ";
        public const string CoTuongLongestTurn = "Máy đang nghĩ...";
        public const string CoTuongLongestReason = "Máy hết giờ. Bạn thắng vì đối phương hết thời gian.";

        /// <summary>Các mục trong bảng Tuỳ chọn ván (để xa nút bấm thường, tránh bấm nhầm, như các bàn cờ online).</summary>
        public static readonly string[] CoTuongMenuItems = { "Đi lại", "Cầu hoà", "Xin thua", "Ván mới", "Về menu" };

        /// <summary>
        /// Bàn cờ 2D ở giữa, cao gần hết màn; hai cột hai bên: bên trái thẻ đối thủ (trên) và thẻ mình (dưới),
        /// bên phải trạng thái lượt và hai nút Gợi ý, Tuỳ chọn. Đi lại, cầu hoà, xin thua nằm trong bảng Tuỳ chọn.
        /// </summary>
        public static CoTuongTablePage CoTuongTable(float w, float h)
        {
            var p = new CoTuongTablePage();
            const float m = 12f;
            float bh = Math.Min(h - 2 * m, (w - 2 * (CoTuongSideMin + 2 * m)) * BoardArtH / BoardArtW);
            float bw = bh * BoardArtW / BoardArtH;
            p.Board = new Box(w / 2 - bw / 2, h / 2 - bh / 2, bw, bh);

            float colW = Math.Min(330f, p.Board.X - 2 * m);
            float leftX = p.Board.X - m - colW, rightX = p.Board.Right + m;
            float cardH = PlayerCardHeight();
            p.Opponent = Card(new Box(leftX, m, colW, cardH));
            p.Me = Card(new Box(leftX, h - m - cardH, colW, cardH));

            float stH = 2 * LineHeight(18, FontKind.Bold) + 2 * 12;
            p.Status = new Box(rightX, m, colW, stH);
            p.Menu = new Box(rightX, h - m - 52, colW, 52);
            p.Hint = new Box(rightX, p.Menu.Y - 12 - 52, colW, 52);

            // Bảng Tuỳ chọn: đè giữa bàn cờ.
            float sw = Math.Min(380f, w - 40f);
            float titleH = Math.Max(48f, LineHeight(24, FontKind.Display));
            float sh = 2 * FramePadY + titleH + 10 + CoTuongMenuItems.Length * 50 + (CoTuongMenuItems.Length - 1) * 10;
            p.Sheet = new Box(w / 2 - sw / 2, h / 2 - sh / 2, sw, sh);
            var inner = p.Sheet.Inset(FramePadX, FramePadY);
            p.SheetClose = new Box(inner.Right - 48, inner.Y, 48, 48);
            p.SheetTitle = new Box(inner.X, inner.Y, inner.W - 56, titleH);
            p.SheetButtons = new Box[CoTuongMenuItems.Length];
            float y = p.SheetTitle.Bottom + 10;
            for (int i = 0; i < p.SheetButtons.Length; i++) { p.SheetButtons[i] = new Box(inner.X, y, inner.W, 50); y += 60; }

            // Bảng kết quả.
            float rw = Math.Min(520f, w - 40f);
            float rTitle = LineHeight(40, FontKind.Display), rReason = 2 * LineHeight(18);
            float rh = 2 * FramePadY + rTitle + 6 + rReason + 18 + 52;
            p.Result = new Box(w / 2 - rw / 2, h / 2 - rh / 2, rw, rh);
            var ri = p.Result.Inset(FramePadX, FramePadY);
            p.ResultTitle = new Box(ri.X, ri.Y, ri.W, rTitle);
            p.ResultReason = new Box(ri.X, p.ResultTitle.Bottom + 6, ri.W, rReason);
            float bwid = (ri.W - 16) / 2;
            p.ResultAgain = new Box(ri.X, ri.Bottom - 52, bwid, 52);
            p.ResultLeave = new Box(ri.X + bwid + 16, ri.Bottom - 52, bwid, 52);
            return p;
        }

        private static float PlayerCardHeight() =>
            2 * 14 + LineHeight(PlayerCardFont, FontKind.Bold) + LineHeight(ClockFont, FontKind.Bold) + 4 + 2 * (CapturedIcon + 4);

        private static PlayerCard Card(Box card)
        {
            var c = new PlayerCard { Card = card };
            var i = card.Inset(14, 14);
            float nameH = LineHeight(PlayerCardFont, FontKind.Bold);
            c.Dot = new Box(i.X, i.Y + nameH / 2 - 9, 18, 18);
            c.Name = new Box(i.X + 26, i.Y, i.W - 26, nameH);
            float clockH = LineHeight(ClockFont, FontKind.Bold);
            float clockW = TextWidth("10:00", ClockFont, FontKind.Bold) + 8;
            c.Clock = new Box(i.X, c.Name.Bottom, clockW, clockH);
            c.MoveClock = new Box(c.Clock.Right + 10, c.Name.Bottom, i.Right - c.Clock.Right - 10, clockH);
            c.Captured = new Box(i.X, c.Clock.Bottom + 4, i.W, 2 * (CapturedIcon + 4));
            return c;
        }

        /// <summary>Ô vẽ quân đã ăn thứ <paramref name="index"/> (tối đa 16, hai hàng tám quân) trong dải quân đã ăn.</summary>
        public static Box CapturedSlot(Box strip, int index)
        {
            float size = Math.Min(CapturedIcon, strip.W / 8f - 2f);
            int row = index / 8, col = index % 8;
            return new Box(strip.X + col * (size + 2f), strip.Y + row * (size + 4f), size, size);
        }

        /// <summary>Tâm giao điểm cột <paramref name="file"/>, hàng <paramref name="rank"/> trên bàn 2D (hàng 0 ở dưới: bên Đỏ).</summary>
        public static (float X, float Y) BoardPoint(Box board, int file, int rank) =>
            (board.X + (100f + 100f * file) / BoardArtW * board.W, board.Y + (1000f - 100f * rank) / BoardArtH * board.H);

        /// <summary>Đường kính quân trên bàn 2D: gần kín một ô, chừa khe nhỏ cho hai quân cạnh nhau.</summary>
        public static float PieceSize(Box board) => board.W / 10f * 0.94f;

        /// <summary>Ô (0..89) dưới điểm chạm, hoặc -1 nếu chạm xa mọi giao điểm (quá nửa ô).</summary>
        public static int BoardSquareAt(Box board, float x, float y)
        {
            float cell = board.W / 10f;
            int file = (int)Math.Round((x - board.X) / cell - 1f);
            int rank = (int)Math.Round((1000f - (y - board.Y) / board.H * BoardArtH) / 100f);
            if (file < 0 || file > 8 || rank < 0 || rank > 9) return -1;
            var (cx, cy) = BoardPoint(board, file, rank);
            if (Math.Abs(x - cx) > cell * 0.5f || Math.Abs(y - cy) > cell * 0.5f) return -1;
            return rank * 9 + file;
        }
    }
}
