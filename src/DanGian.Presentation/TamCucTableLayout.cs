#nullable enable
using System;
using System.Collections.Generic;

namespace DanGian.Presentation
{
    public static partial class UiLayout
    {
        // ------------------------------------------------------------------ Chiếu Tam cúc 2D

        /// <summary>Lá Tam cúc dọc dài: rộng / dài (ảnh skin 176 x 690, lá 3D 0,48 x 1,9).</summary>
        public const float CardRatio = 0.48f / 1.9f;

        public const float SeatNameFont = 18f, SeatCountFont = 15f, TrickLabelFont = 15f, ActionHintFont = 14f;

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
            /// <summary>Giữa chiếu: các lá của lượt đang đánh, dựng thẳng cho dễ xem tranh; tên người ra dưới mỗi nhóm.</summary>
            public Box Trick, TrickLabels;
            public float TrickMaxW;
            /// <summary>Lời nhắn (ai ăn lượt, lệ làng) ở cột trái.</summary>
            public Box Message;
            /// <summary>Bảng hành động ở cột phải dưới cùng, nút Chưng ngay trên.</summary>
            public Box Actions, Play, Hide, Clear, Hint, Chung;
            /// <summary>Hàng lá bùa (Hành trình) ở góc trái dưới.</summary>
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
                yield return new Part("trick-labels", TrickLabels, false, TamCucLongestSeat, TrickLabelFont);
                yield return new Part("message", Message, false, TamCucLongestMessage, 17);
                yield return new Part("actions", Actions, false, "", 0, FontKind.Auto, container: true, framed: false);
                yield return new Part("actions.play", Play, true, "Đánh →", 18);
                yield return new Part("actions.hide", Hide, true, "← Úp", 18);
                yield return new Part("actions.clear", Clear, true, "Bỏ chọn", 18);
                yield return new Part("actions.hint", Hint, false, TamCucActionHint, ActionHintFont);
                yield return new Part("chung", Chung, true, "Chưng!", 22);
                if (run) yield return new Part("bua", Bua);
            }
        }

        public const string TamCucLongestSeat = "Ông đồ";

        /// <summary>Lưng bài của người máy chồng lên nhau như bài cầm trên tay: mỗi lá lộ ra chừng này bề rộng.</summary>
        public const float BackOverlap = 0.6f;

        /// <summary>Mảnh giấy ghi tên người ra dưới mỗi nhóm lá giữa chiếu.</summary>
        public static Box TamCucTrickLabel(Box group, string name) =>
            TrickLabelBox(group, Math.Min(group.W, TextWidth(name, TrickLabelFont, FontKind.Body) + 24));

        private static Box TrickLabelBox(Box group, float lw) => new Box(group.X + (group.W - lw) / 2, group.Y, lw, group.H);

        /// <summary>
        /// Chiếu Tam cúc 2D, dưới thanh trên của <see cref="TamCucHud"/>. Lá bài là phần chính: tay bài của mình cao
        /// khoảng một phần ba màn, lá giữa chiếu to hết mức vùng giữa cho phép. Ba người máy ngồi thành hàng trên
        /// (trái, giữa, phải); cột trái giữ lời nhắn và ghế mình, cột phải giữ nút.
        /// </summary>
        public static TamCucTablePage TamCucTable(float w, float h)
        {
            const float pad = 14f, gap = 10f;
            var p = new TamCucTablePage();
            float top = TamCucBarH + 6 + gap;

            // Tay bài: 8 lá xếp hàng, cách nhau 8 điểm.
            // Hai cột bên giữ tối thiểu TamCucSideMin; màn gần vuông thì lá thôi to thêm.
            float maxHandW = w - 2 * (pad + gap + TamCucSideMin) - 8;
            p.HandCardH = Math.Min(Math.Min(Math.Max(h * 0.32f, 220f), 330f), (maxHandW - 56f) / 8f / CardRatio);
            p.HandCardW = p.HandCardH * CardRatio;
            p.HandStep = p.HandCardW + 8f;
            p.HandLift = p.HandCardH * 0.12f;
            float handW = 7 * p.HandStep + p.HandCardW;
            p.Hand = new Box(w / 2 - handW / 2, h - pad - p.HandCardH, handW, p.HandCardH);
            p.HandTouch = new Box(p.Hand.X - 4, p.Hand.Y - p.HandLift - 4, handW + 8, p.HandCardH + p.HandLift + 4);

            float side = Math.Min(300f, p.HandTouch.X - pad - gap);

            // Hàng ghế máy: thẻ tên ở trên, lưng bài và chồng bài ăn ở dưới.
            p.BackH = 70f;
            p.BackW = p.BackH * CardRatio;
            float plateH = 48f, seatW = Math.Min(270f, (w - 2 * pad - 2 * gap) / 3f);
            float seatH = plateH + 6 + p.BackH;
            float[] seatX = { 0, w - pad - seatW, w / 2 - seatW / 2, pad };
            for (int s = 1; s < 4; s++)
            {
                var plate = new Box(seatX[s], top, seatW, plateH);
                var st = new TamCucSeat { Plate = plate };
                st.Face = new Box(plate.X + 6, plate.Y + 4, plateH - 8, plateH - 8);
                st.Count = new Box(plate.Right - 70, plate.Y + 4, 62, plateH - 8);
                st.Name = new Box(st.Face.Right + 8, plate.Y + 4, st.Count.X - 6 - (st.Face.Right + 8), plateH - 8);
                st.Backs = new Box(plate.X + 4, plate.Bottom + 6, 7 * (p.BackW * BackOverlap) + p.BackW, p.BackH);
                float pileL = p.BackH * 0.9f;
                st.Pile = new Box(plate.Right - 4 - pileL, st.Backs.Y + p.BackH / 2 - pileL * CardRatio / 2 - 6, pileL, pileL * CardRatio + 12);
                p.Seats[s] = st;
            }
            float rowBottom = top + seatH;

            // Cột phải: bảng hành động dưới cùng, nút Chưng trên đó.
            float rx = w - pad - side;
            float hintH = LineHeight(ActionHintFont) + 2;
            float actH = 12 + 3 * 46 + 2 * 8 + 4 + hintH + 10;
            p.Actions = new Box(rx, h - pad - actH, side, actH);
            var ai = p.Actions.Inset(10, 12);
            p.Play = new Box(ai.X, ai.Y, ai.W, 46);
            p.Hide = new Box(ai.X, p.Play.Bottom + 8, ai.W, 46);
            p.Clear = new Box(ai.X, p.Hide.Bottom + 8, ai.W, 46);
            p.Hint = new Box(ai.X - 4, p.Clear.Bottom + 4, ai.W + 8, hintH);
            p.Chung = new Box(rx, p.Actions.Y - gap - 72, side, 72);

            // Cột trái: bùa (Hành trình) dưới cùng, ghế mình, rồi lời nhắn.
            p.BuaH = Math.Min(120f, p.HandCardH * 0.5f);
            p.BuaW = p.BuaH * CardRatio;
            p.Bua = new Box(pad, h - pad - p.BuaH, Math.Min(side, 4 * (p.BuaW + 6) + p.BuaW + 12), p.BuaH);
            // Thẻ tên của mình ngắn lại; chồng bài đã ăn nằm bên phải thẻ, không dưới thẻ (thẻ vẽ đè lên lá).
            float myPileL = p.BackH * 0.9f;
            var me = new TamCucSeat { Plate = new Box(pad, p.Bua.Y - gap - plateH, side - myPileL - 12, plateH) };
            me.Name = new Box(me.Plate.X + 10, me.Plate.Y + 4, 56, plateH - 8);
            me.Count = new Box(me.Name.Right + 6, me.Plate.Y + 4, 62, plateH - 8);
            me.Pile = new Box(me.Plate.Right + 8, me.Plate.Y + 4, myPileL, plateH - 8);
            p.Seats[0] = me;
            p.Message = new Box(pad, rowBottom + gap, side, Math.Min(4 * LineHeight(17) + 16, me.Plate.Y - gap - rowBottom - gap));

            // Giữa chiếu: từ dưới hàng ghế tới trên tay bài, giữa hai cột.
            float tx = pad + side + gap, tw = rx - gap - tx;
            float labelH = LineHeight(TrickLabelFont) + 2;
            var trickAll = new Box(tx, rowBottom + gap, tw, p.HandTouch.Y - gap - (rowBottom + gap));
            p.Trick = new Box(trickAll.X, trickAll.Y, trickAll.W, trickAll.H - labelH - 4);
            p.TrickLabels = new Box(trickAll.X, p.Trick.Bottom + 4, trickAll.W, labelH);
            p.TrickMaxW = Math.Min(p.Trick.H * CardRatio, p.HandCardW);
            p.Deck = new Box(p.Trick.X + p.Trick.W / 2 - p.TrickMaxW / 2, p.Trick.Y + (p.Trick.H - p.TrickMaxW / CardRatio) / 2,
                p.TrickMaxW, p.TrickMaxW / CardRatio);
            return p;
        }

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

        /// <summary>Cỡ một lá giữa chiếu khi mỗi người ra <paramref name="perPlay"/> lá.</summary>
        public static float TamCucTrickCardW(TamCucTablePage p, int perPlay)
        {
            perPlay = Math.Max(1, perPlay);
            const float cardGap = 5f, groupGap = 18f;
            float fit = (p.Trick.W - (TrickPlays - 1) * groupGap - TrickPlays * (perPlay - 1) * cardGap) / (TrickPlays * perPlay);
            return Math.Min(p.TrickMaxW, fit);
        }

        /// <summary>
        /// Lá thứ <paramref name="index"/> trong nhóm thứ <paramref name="play"/> (thứ tự ra trong lượt) giữa chiếu, và
        /// vùng nhóm đó (để ghi tên người ra bên dưới). Bốn nhóm luôn chia đều bề ngang nên lá không nhảy chỗ khi lượt dài thêm.
        /// </summary>
        public static (Box Card, Box Group) TamCucTrickSlot(TamCucTablePage p, int perPlay, int play, int index)
        {
            perPlay = Math.Max(1, perPlay);
            float cw = TamCucTrickCardW(p, perPlay), ch = cw / CardRatio;
            const float cardGap = 5f;
            float groupW = perPlay * cw + (perPlay - 1) * cardGap;
            float slotW = p.Trick.W / TrickPlays;
            float gx = p.Trick.X + play * slotW + (slotW - groupW) / 2;
            float y = p.Trick.Y + (p.Trick.H - ch) / 2;
            var group = new Box(p.Trick.X + play * slotW, p.TrickLabels.Y, slotW, p.TrickLabels.H);
            return (new Box(gx + index * (cw + cardGap), y, cw, ch), group);
        }

        /// <summary>Lá bùa thứ <paramref name="i"/> (tối đa 5) ở góc trái dưới.</summary>
        public static Box TamCucBuaSlot(TamCucTablePage p, int i) =>
            new Box(p.Bua.X + 6 + i * (p.BuaW + 6), p.Bua.Y, p.BuaW, p.BuaH);
    }
}
