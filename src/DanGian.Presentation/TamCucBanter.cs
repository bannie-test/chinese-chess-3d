#nullable enable
using System;
using System.Collections.Generic;
using DanGian.TamCuc;

namespace DanGian.Presentation
{
    /// <summary>
    /// Bảy nét mặt của người chơi máy, vẽ bằng nét mực kiểu tranh khắc (không tô má). Thứ tự khớp tên ảnh
    /// Resources/DanGian/TamCuc/Faces/face_&lt;người&gt;_&lt;số&gt; do tools/build_dongho_art.py sinh.
    /// </summary>
    public enum FolkMood { Vui, CuoiLon, DacY, NgacNhien, CauCo, SuyNghi, Buon }

    /// <summary>
    /// Một câu thoại (hoặc chỉ đổi nét mặt khi <see cref="Text"/> rỗng) của một ghế.
    /// <see cref="IsCall"/>: lời hô (Chưng!, Ù!) vẽ trên giấy đỏ bằng chữ thư pháp.
    /// </summary>
    public readonly struct BanterLine
    {
        public readonly int Seat;
        public readonly string Text;
        public readonly FolkMood Mood;
        public readonly bool IsCall;
        public readonly float Seconds;
        public BanterLine(int seat, string text, FolkMood mood, bool isCall = false, float seconds = TamCucBanter.LineSeconds)
        {
            Seat = seat; Text = text; Mood = mood; IsCall = isCall; Seconds = seconds;
        }
        public bool HasText => Text.Length > 0;
        public override string ToString() => $"[{Seat}] {Mood} \"{Text}\"";
    }

    /// <summary>
    /// Lời thoại và nét mặt của ba người chơi máy quanh chiếu, theo sự kiện ván bài.
    /// - Ra bài (lá dẫn): nói tên bộ vừa ra ("Xe Pháo Mã đây!"); úp: "Thôi, úp vậy…"; chặn được: "Đè nhé!".
    /// - Chưng: lời hô "Chưng!" trên giấy đỏ; một người khác ngạc nhiên. Kết ván: người thắng hô "Ù!", người móm than.
    /// - Không phải nước nào cũng nói (<see cref="Chatter"/>), để bàn bài không ồn; lời hô và kết ván thì luôn nói.
    /// Chỉ dùng sự kiện đã che theo góc nhìn người chơi (<see cref="TamCucGame.GetEventsFor"/>), nên không bao giờ
    /// lộ lá úp: câu úp bài không nhắc tên lá. Ghế người chơi (<c>viewer</c>) không có mặt nên không có thoại.
    /// "Ù" vốn là tiếng của tổ tôm, chắn; ở đây dùng như câu reo vui của người thắng ván (cách tính như âm thanh:
    /// chưng thành công, hoặc ăn nhiều lượt nhất không chia ngôi).
    /// </summary>
    public sealed class TamCucBanter
    {
        public const float LineSeconds = 2.6f, CallSeconds = 3.2f;
        /// <summary>Câu thoại dài nhất (ký tự), để ô thoại luôn nằm một dòng.</summary>
        public const int MaxChars = 26;

        public static readonly string[] FoldLines = { "Thôi, úp vậy…", "Chịu, nhường đấy.", "Để dành lượt sau." };
        public static readonly string[] BeatLines = { "Đè nhé!", "Chưa ăn được đâu.", "Cao hơn một bậc!" };
        public static readonly string[] BeatenLines = { "Ối, bị đè rồi!", "Khá lắm!", "Được, để xem." };
        public static readonly string[] SurpriseLines = { "Ối giời, thật à?", "Chưng sớm thế!", "Bài đâu mà lắm thế!" };
        public static readonly string[] LoseLines = { "Ván sau gỡ!", "Hôm nay đen quá.", "Chia lại đi nào!" };
        public const string ChungCall = "Chưng!", WinCall = "Ù!", MomLine = "Móm rồi, khổ thân tôi!";
        public const string ChungBroken = "Hỏng chưng rồi!", ChungStopped = "Đè chưng nhé!";

        private readonly int _viewer;
        private readonly Random _rng;
        private readonly int[] _tricks = new int[4];
        private int _trick = -1, _winning = -1;

        /// <summary>Xác suất một nước đánh thường (dẫn, úp, chặn) có câu nói.</summary>
        public double Chatter { get; }

        public TamCucBanter(int viewerSeat, int seed, double chatter = 0.55)
        {
            _viewer = viewerSeat;
            _rng = new Random(seed);
            Chatter = chatter;
        }

        public bool Speaks(int seat) => seat != _viewer && seat >= 0 && seat < 4;

        public IReadOnlyList<BanterLine> For(TamCucEvent e)
        {
            var lines = new List<BanterLine>(3);
            switch (e)
            {
                case GameStartedEvent _:
                    Array.Clear(_tricks, 0, 4);
                    _trick = -1;
                    _winning = -1;
                    break;

                case CardsPlayedEvent p:
                    bool lead = p.TrickIndex != _trick;
                    _trick = p.TrickIndex;
                    int before = lead ? -1 : _winning;
                    if (lead || p.IsNowWinning) _winning = p.Seat;
                    if (p.CalledChung)
                    {
                        if (Speaks(p.Seat)) lines.Add(new BanterLine(p.Seat, ChungCall, FolkMood.CuoiLon, true, CallSeconds));
                        int other = PickOther(p.Seat);
                        if (other >= 0) lines.Add(new BanterLine(other, Pick(SurpriseLines), FolkMood.NgacNhien));
                        break;
                    }
                    if (p.FaceDown)
                    {
                        if (Speaks(p.Seat)) lines.Add(Maybe(p.Seat, Pick(FoldLines), _rng.Next(2) == 0 ? FolkMood.Buon : FolkMood.SuyNghi));
                    }
                    else if (lead)
                    {
                        if (Speaks(p.Seat) && p.Combo != null) lines.Add(Maybe(p.Seat, LeadLine(p.Combo), _rng.Next(3) == 0 ? FolkMood.DacY : FolkMood.Vui));
                    }
                    else if (p.IsNowWinning)
                    {
                        if (Speaks(p.Seat)) lines.Add(Maybe(p.Seat, Pick(BeatLines), FolkMood.DacY));
                        if (Speaks(before)) lines.Add(Maybe(before, Pick(BeatenLines), FolkMood.CauCo));
                    }
                    break;

                case TrickWonEvent w:
                    if (w.WinnerSeat >= 0 && w.WinnerSeat < 4) _tricks[w.WinnerSeat]++;
                    if (Speaks(w.WinnerSeat) && !w.IsLastTrick) lines.Add(new BanterLine(w.WinnerSeat, "", FolkMood.Vui));
                    break;

                case GameEndedEvent end:
                    var r = end.Result;
                    if (r.Chung != null && !r.Chung.Succeeded)
                    {
                        if (Speaks(r.Chung.BeatenBySeat)) lines.Add(new BanterLine(r.Chung.BeatenBySeat, ChungStopped, FolkMood.DacY));
                        if (Speaks(r.Chung.CallerSeat)) lines.Add(new BanterLine(r.Chung.CallerSeat, ChungBroken, FolkMood.Buon));
                    }
                    for (int s = 0; s < 4; s++)
                    {
                        if (!Speaks(s) || lines.Exists(l => l.Seat == s)) continue;
                        if (IsDealWinner(r, s)) lines.Add(new BanterLine(s, WinCall, FolkMood.CuoiLon, true, CallSeconds));
                        else if (r.Seats[s].IsMom) lines.Add(new BanterLine(s, MomLine, FolkMood.Buon));
                        else lines.Add(Maybe(s, Pick(LoseLines), _rng.Next(2) == 0 ? FolkMood.CauCo : FolkMood.SuyNghi));
                    }
                    break;
            }
            return lines;
        }

        /// <summary>
        /// Nét mặt lúc rảnh, đổi tuỳ hứng vài giây một lần: đang ăn nhiều lượt thì hay vui, đắc ý;
        /// đang kém thì hay suy nghĩ, cau có. Gọi lại mỗi lần muốn đổi.
        /// </summary>
        public FolkMood IdleMood(int seat)
        {
            int mine = _tricks[seat], best = 0, total = 0;
            for (int s = 0; s < 4; s++) { total += _tricks[s]; if (s != seat) best = Math.Max(best, _tricks[s]); }
            FolkMood[] bag;
            if (total == 0) bag = new[] { FolkMood.Vui, FolkMood.Vui, FolkMood.SuyNghi, FolkMood.SuyNghi, FolkMood.DacY };
            else if (mine > best) bag = new[] { FolkMood.Vui, FolkMood.Vui, FolkMood.DacY, FolkMood.DacY, FolkMood.CuoiLon, FolkMood.SuyNghi };
            else if (mine == 0) bag = new[] { FolkMood.SuyNghi, FolkMood.SuyNghi, FolkMood.CauCo, FolkMood.Buon, FolkMood.Vui };
            else bag = new[] { FolkMood.Vui, FolkMood.SuyNghi, FolkMood.SuyNghi, FolkMood.CauCo, FolkMood.DacY };
            return bag[_rng.Next(bag.Length)];
        }

        /// <summary>Câu khi dẫn bài: gọi tên bộ đã ra (bài lật, ai cũng thấy).</summary>
        public static string LeadLine(Combo c)
        {
            switch (c.Type)
            {
                case ComboType.Single:
                    return c.Cards[0].Rank == CardRank.General ? "Tướng ra đây!" : Card.RankName(c.Cards[0].Rank) + " đi trước nhé.";
                case ComboType.Pair:
                    return c.Cards[0].Rank == CardRank.General && !c.Cards[0].SameFace(c.Cards[1]) ? "Đôi Tướng đây!" : "Đôi " + Card.RankName(c.Cards[0].Rank) + " này.";
                case ComboType.TrioUpper: return "Tướng Sĩ Tượng đây!";
                case ComboType.TrioLower: return "Xe Pháo Mã đây!";
                case ComboType.Soldiers3: return "Ba Tốt một lượt!";
                case ComboType.Soldiers4: return "Tứ tử đây!";
                default: return "Ngũ tử, ai đỡ nổi!";
            }
        }

        private BanterLine Maybe(int seat, string text, FolkMood mood) =>
            new BanterLine(seat, _rng.NextDouble() < Chatter ? text : "", mood);

        private string Pick(string[] bag) => bag[_rng.Next(bag.Length)];

        private int PickOther(int exclude)
        {
            var c = new List<int>(3);
            for (int s = 0; s < 4; s++) if (s != exclude && Speaks(s)) c.Add(s);
            return c.Count == 0 ? -1 : c[_rng.Next(c.Count)];
        }

        /// <summary>Thắng ván: chưng thành công, hoặc ăn nhiều lượt nhất không chia ngôi (như TamCucCueTracker).</summary>
        public static bool IsDealWinner(TamCucResult r, int seat)
        {
            if (r.Chung != null && r.Chung.Succeeded) return r.Chung.CallerSeat == seat;
            int mine = r.Seats[seat].TricksWon;
            foreach (var s in r.Seats)
                if (s.Seat != seat && s.TricksWon >= mine) return false;
            return true;
        }
    }
}
