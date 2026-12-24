#nullable enable
using System;
using System.Collections.Generic;

namespace DanGian.Presentation
{
    /// <summary>Ảnh lá bùa (tools/build_dongho_art.py): Resources/DanGian/TamCuc/Bua/bua_&lt;id bỏ tiền tố "bua."&gt;.</summary>
    public static class BuaArt
    {
        public static string ResourcePath(string buaId) =>
            "DanGian/TamCuc/Bua/bua_" + (buaId.StartsWith("bua.", StringComparison.Ordinal) ? buaId.Substring(4) : buaId);
    }

    public static partial class UiLayout
    {
        // ------------------------------------------------------------------ Chiếu Tam cúc 2D

        /// <summary>Lá Tam cúc dọc dài: rộng / dài (ảnh skin 176 x 690, lá 3D 0,48 x 1,9).</summary>
        public const float CardRatio = 0.48f / 1.9f;

        public const float SeatNameFont = 18f, SeatCountFont = 15f, ActionHintFont = 14f;

        /// <summary>Người dẫn lượt ra n lá thì ba người sau cũng ra đúng n lá, nên một lượt luôn có 4 nhóm bằng nhau.</summary>
        public const int TrickPlays = 4;

        /// <summary>Bề rộng tối thiểu hai cột bên chiếu (lời nhắn, ghế mình, nút).</summary>
        public const float TamCucSideMin = 240f;

        public const string TamCucActionHint = "vuốt ← để úp · vuốt → để đánh";

        /// <summary>
        /// Một ghế: thẻ tên (mặt, tên, số lượt ăn), dưới thẻ là hàng lưng bài, bên cạnh là chồng bài đã ăn.
        /// Lá bài (kể cả chồng bài ăn) không bao giờ nằm dưới thẻ, vì giao diện vẽ đè lên lá (có test).
        /// </summary>
        public sealed class TamCucSeat
        {
            /// <summary>Face: nét mặt (chỉ ghế máy). Pile: chồng bài đã ăn, lá nằm ngang.</summary>
            public Box Plate, Face, Name, Count, Backs, Pile;
        }

        public sealed class TamCucTablePage
        {
            /// <summary>Tay bài của mình (chưa tính phần nhô lên khi chọn) và vùng chạm (gồm cả phần nhô).</summary>
            public Box Hand, HandTouch;
            public float HandCardW, HandCardH, HandStep, HandLift;
            /// <summary>Ghế 0 là mình (không có hàng lưng bài, không có mặt), 1 phải, 2 trên, 3 trái.</summary>
            public TamCucSeat[] Seats = new TamCucSeat[4];
            public float BackW, BackH;
            /// <summary>Giữa chiếu: lá của lượt đang đánh, mỗi người một chỗ theo hướng ngồi (xem <see cref="TamCucTrickSlot"/>).</summary>
            public Box Trick;
            public float TrickMaxW;
            /// <summary>Lời nhắn (ai ăn lượt, lệ làng, mô tả lá bùa vừa chạm) ở cột trái.</summary>
            public Box Message;
            /// <summary>Bảng hành động ở cột phải dưới cùng, nút Chưng (biểu tượng + chữ) ngay trên.</summary>
            public Box Actions, Play, Hide, Clear, Hint, Chung, ChungIcon, ChungText;
            /// <summary>Hàng lá bùa (Hành trình) ở cột trái, trên thẻ tên của mình.</summary>
            public Box Bua;
            public float BuaW, BuaH;
            /// <summary>Cỗ bài úp lúc chia.</summary>
            public Box Deck;

            public IEnumerable<Part> Parts(bool run)
            {
                yield return new Part("hand", HandTouch);
                for (int s = 0; s < 4; s++)
                {
                    var st = Seats[s];
                    string n = "seat" + s;
                    yield return new Part(n, st.Plate, false, "", 0, FontKind.Auto, container: true, framed: false);
                    if (s != 0) yield return new Part(n + ".face", st.Face);
                    yield return new Part(n + ".name", st.Name, false, s == 0 ? "Bạn" : TamCucLongestSeat, SeatNameFont, FontKind.Bold);
                    yield return new Part(n + ".count", st.Count, false, "ăn 4", SeatCountFont);
                    if (s != 0) yield return new Part(n + "-backs", st.Backs);
                    yield return new Part(n + "-pile", st.Pile);
                }
                yield return new Part("trick", Trick);
                yield return new Part("message", Message, false, TamCucLongestMessage, 17);
                yield return new Part("actions", Actions, false, "", 0, FontKind.Auto, container: true, framed: false);
                yield return new Part("actions.play", Play, true, "Đánh →", 18);
                yield return new Part("actions.hide", Hide, true, "← Úp", 18);
                yield return new Part("actions.clear", Clear, true, "Bỏ chọn", 18);
                yield return new Part("actions.hint", Hint, false, TamCucActionHint, ActionHintFont);
                yield return new Part("chung", Chung, true, "", 0, FontKind.Auto, container: true, framed: false);
                yield return new Part("chung.icon", ChungIcon);
                yield return new Part("chung.text", ChungText, false, "Chưng!", ChungFont, FontKind.Bold);
                if (run) yield return new Part("bua", Bua);
            }
        }

        public const string TamCucLongestSeat = "Ông đồ";

        /// <summary>Lưng bài của người máy chồng lên nhau như bài cầm trên tay: mỗi lá lộ ra chừng này bề rộng.</summary>
        public const float BackOverlap = 0.6f;

        public const float ChungFont = 26f;

        /// <summary>
        /// Chiếu Tam cúc 2D, dưới thanh trên của <see cref="TamCucHud"/>. Người ngồi đúng hướng của mình: Bà cụ ở cột trái,
        /// Ông đồ ở cột phải, Cô Ba ở giữa phía trên, mình ở dưới. Lá mỗi người ra nằm giữa chiếu về phía người đó, nên nhìn
        /// chỗ là biết lá của ai. Tay bài của mình cao khoảng một phần ba màn.
        /// </summary>
        public static TamCucTablePage TamCucTable(float w, float h)
        {
            const float pad = 14f, gap = 10f;
            var p = new TamCucTablePage();
            float top = TamCucBarH + 6 + gap;
            // Khung thấp (điện thoại, 540): tay bài 30% chiều cao, lưng bài đối thủ thấp hơn, để lá giữa chiếu còn đủ to.
            bool compact = h < CompactHeight;

            // Tay bài: 8 lá xếp hàng, cách nhau 8 điểm.
            // Hai cột bên giữ tối thiểu TamCucSideMin; màn gần vuông thì lá thôi to thêm.
            float maxHandW = w - 2 * (pad + gap + TamCucSideMin) - 8;
            float handH = compact ? h * 0.3f : Math.Min(Math.Max(h * 0.32f, 220f), 330f);
            p.HandCardH = Math.Min(handH, (maxHandW - 56f) / 8f / CardRatio);
            p.HandCardW = p.HandCardH * CardRatio;
            p.HandStep = p.HandCardW + 8f;
            p.HandLift = p.HandCardH * 0.12f;
            float handW = 7 * p.HandStep + p.HandCardW;
            p.Hand = new Box(w / 2 - handW / 2, h - pad - p.HandCardH, handW, p.HandCardH);
            p.HandTouch = new Box(p.Hand.X - 4, p.Hand.Y - p.HandLift - 4, handW + 8, p.HandCardH + p.HandLift + 4);

            float side = Math.Min(300f, p.HandTouch.X - pad - gap);
            float lx = pad, rx = w - pad - side;
            float tx = lx + side + gap, tw = rx - gap - tx;

            p.BackH = compact ? 48f : 64f;
            p.BackW = p.BackH * CardRatio;
            const float plateH = 48f;
            float backsW = 7 * (p.BackW * BackOverlap) + p.BackW;
            float pileL = p.BackH * 0.9f, pileH = pileL * CardRatio + 12;

            // Bà cụ (3) đầu cột trái, Ông đồ (1) đầu cột phải: thẻ tên, dưới là lưng bài, cạnh lưng bài là chồng bài ăn.
            foreach (var (s, x) in new[] { (3, lx), (1, rx) })
            {
                var st = new TamCucSeat { Plate = new Box(x, top, Math.Min(side, 270f), plateH) };
                st.Backs = new Box(st.Plate.X + 4, st.Plate.Bottom + 6, backsW, p.BackH);
                st.Pile = new Box(st.Backs.Right + 16, st.Backs.Y + p.BackH / 2 - pileH / 2, pileL, pileH);
                p.Seats[s] = st;
            }
            // Cô Ba (2) giữa phía trên: thẻ tên, lưng bài và chồng bài ăn nằm một hàng cho thấp.
            {
                float plateW = 210f, blockW = plateW + 10 + backsW + 14 + pileL;
                float x0 = tx + tw / 2 - blockW / 2;
                var st = new TamCucSeat { Plate = new Box(x0, top + (p.BackH - plateH) / 2, plateW, plateH) };
                st.Backs = new Box(st.Plate.Right + 10, top, backsW, p.BackH);
                st.Pile = new Box(st.Backs.Right + 14, top + p.BackH / 2 - pileH / 2, pileL, pileH);
                p.Seats[2] = st;
            }
            for (int s = 1; s < 4; s++)
            {
                var st = p.Seats[s];
                var plate = st.Plate;
                st.Face = new Box(plate.X + 6, plate.Y + 4, plateH - 8, plateH - 8);
                st.Count = new Box(plate.Right - 70, plate.Y + 4, 62, plateH - 8);
                st.Name = new Box(st.Face.Right + 8, plate.Y + 4, st.Count.X - 6 - (st.Face.Right + 8), plateH - 8);
            }
            float colSeatBottom = top + plateH + 6 + p.BackH;

            // Cột phải: bảng hành động dưới cùng, nút Chưng trên đó.
            float hintH = LineHeight(ActionHintFont) + 2;
            float actH = 12 + 3 * 46 + 2 * 8 + 4 + hintH + 10;
            p.Actions = new Box(rx, h - pad - actH, side, actH);
            var ai = p.Actions.Inset(10, 12);
            p.Play = new Box(ai.X, ai.Y, ai.W, 46);
            p.Hide = new Box(ai.X, p.Play.Bottom + 8, ai.W, 46);
            p.Clear = new Box(ai.X, p.Hide.Bottom + 8, ai.W, 46);
            p.Hint = new Box(ai.X - 4, p.Clear.Bottom + 4, ai.W + 8, hintH);
            p.Chung = new Box(rx, p.Actions.Y - gap - 72, side, 72);
            float iconS = p.Chung.H - 16;
            float textW = TextWidth("Chưng!", ChungFont, FontKind.Bold) + 8;
            float groupX = p.Chung.X + (p.Chung.W - (iconS + 8 + textW)) / 2;
            p.ChungIcon = new Box(groupX, p.Chung.Y + 8, iconS, iconS);
            p.ChungText = new Box(p.ChungIcon.Right + 8, p.Chung.Y + 8, textW, iconS);

            // Cột trái: thẻ tên của mình dưới cùng (chồng bài ăn bên phải thẻ), trên đó là hàng lá bùa, rồi lời nhắn.
            var me = new TamCucSeat { Plate = new Box(lx, h - pad - plateH, side - pileL - 12, plateH) };
            me.Name = new Box(me.Plate.X + 10, me.Plate.Y + 4, 56, plateH - 8);
            me.Count = new Box(me.Name.Right + 6, me.Plate.Y + 4, 62, plateH - 8);
            me.Pile = new Box(me.Plate.Right + 8, me.Plate.Y + plateH / 2 - pileH / 2, pileL, pileH);
            p.Seats[0] = me;
            float msgMin = 3 * LineHeight(17) + 16; // lời nhắn dài nhất cần 3 dòng ở cột hẹp (khung điện thoại)
            p.BuaW = (side - 12 - 4 * 6) / 5f;
            p.BuaH = Math.Min(p.BuaW / CardRatio, me.Plate.Y - gap - (colSeatBottom + gap + msgMin + gap));
            p.BuaW = p.BuaH * CardRatio;
            p.Bua = new Box(lx, me.Plate.Y - gap - p.BuaH, side, p.BuaH);
            p.Message = new Box(lx, colSeatBottom + gap, side, Math.Min(4 * LineHeight(17) + 16, p.Bua.Y - gap - (colSeatBottom + gap)));

            // Giữa chiếu: dưới hàng của Cô Ba, trên tay bài, giữa hai cột.
            float trickTop = top + p.BackH + gap;
            p.Trick = new Box(tx, trickTop, tw, p.HandTouch.Y - gap - trickTop);
            p.TrickMaxW = Math.Min((p.Trick.H - TrickVGap) / 2 * CardRatio, p.HandCardW);
            p.Deck = new Box(p.Trick.X + p.Trick.W / 2 - p.TrickMaxW / 2, p.Trick.Y + (p.Trick.H - p.TrickMaxW / CardRatio) / 2,
                p.TrickMaxW, p.TrickMaxW / CardRatio);
            return p;
        }

        private const float TrickCardGap = 5f, TrickHGap = 22f, TrickVGap = 12f;

        /// <summary>Lá thứ <paramref name="i"/>/<paramref name="n"/> trên tay; lá đang chọn nhô lên.</summary>
        public static Box TamCucHandSlot(TamCucTablePage p, int i, int n, bool selected = false)
        {
            float cx = p.Hand.X + p.Hand.W / 2 + (i - (n - 1) / 2f) * p.HandStep;
            return new Box(cx - p.HandCardW / 2, p.Hand.Y - (selected ? p.HandLift : 0), p.HandCardW, p.HandCardH);
        }

        /// <summary>Lưng bài thứ <paramref name="i"/>/<paramref name="n"/> của ghế máy, chồng lên nhau một chút, căn giữa hàng.</summary>
        public static Box TamCucBackSlot(TamCucTablePage p, int seat, int i, int n)
        {
            var b = p.Seats[seat].Backs;
            float step = p.BackW * BackOverlap;
            float rowW = (n - 1) * step + p.BackW;
            return new Box(b.X + (b.W - rowW) / 2 + i * step, b.Y, p.BackW, p.BackH);
        }

        /// <summary>Lá thứ <paramref name="i"/> của chồng bài đã ăn (nằm ngang, mỗi lá nhích lên một chút).</summary>
        public static Box TamCucPileSlot(TamCucTablePage p, int seat, int i)
        {
            var b = p.Seats[seat].Pile;
            float lw = b.W * CardRatio;
            float k = Math.Min(i, 12) * 1f;
            return new Box(b.X, b.Y + b.H / 2 - lw / 2 - k + 6, b.W, lw);
        }

        /// <summary>Cỡ một lá giữa chiếu khi mỗi người ra <paramref name="perPlay"/> lá: ba nhóm (trái, giữa, phải) vừa bề ngang.</summary>
        public static float TamCucTrickCardW(TamCucTablePage p, int perPlay)
        {
            perPlay = Math.Max(1, perPlay);
            float fit = ((p.Trick.W - 2 * TrickHGap) / 3f - (perPlay - 1) * TrickCardGap) / perPlay;
            return Math.Min(p.TrickMaxW, fit);
        }

        /// <summary>
        /// Lá thứ <paramref name="index"/> của ghế <paramref name="seat"/> giữa chiếu, xếp theo hướng ngồi: Cô Ba (2) trên,
        /// mình (0) dưới, Bà cụ (3) bên trái, Ông đồ (1) bên phải, hai nhóm bên nằm ngang giữa. Cả bốn người ra cùng số lá
        /// nên cỡ lá cố định suốt lượt.
        /// </summary>
        public static Box TamCucTrickSlot(TamCucTablePage p, int perPlay, int seat, int index)
        {
            perPlay = Math.Max(1, perPlay);
            float cw = TamCucTrickCardW(p, perPlay), ch = cw / CardRatio;
            float groupW = perPlay * cw + (perPlay - 1) * TrickCardGap;
            float cx = p.Trick.X + p.Trick.W / 2, cy = p.Trick.Y + p.Trick.H / 2;
            float gx, gy;
            switch (seat)
            {
                case 2: gx = cx - groupW / 2; gy = p.Trick.Y; break;
                case 0: gx = cx - groupW / 2; gy = p.Trick.Bottom - ch; break;
                case 3: gx = cx - groupW / 2 - TrickHGap - groupW; gy = cy - ch / 2; break;
                default: gx = cx + groupW / 2 + TrickHGap; gy = cy - ch / 2; break;
            }
            return new Box(gx + index * (cw + TrickCardGap), gy, cw, ch);
        }

        /// <summary>Lá bùa thứ <paramref name="i"/> (tối đa 5), căn giữa hàng ở cột trái.</summary>
        public static Box TamCucBuaSlot(TamCucTablePage p, int i)
        {
            float rowW = 5 * p.BuaW + 4 * 6;
            return new Box(p.Bua.X + (p.Bua.W - rowW) / 2 + i * (p.BuaW + 6), p.Bua.Y, p.BuaW, p.BuaH);
        }
    }
}
