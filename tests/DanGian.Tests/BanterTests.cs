using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.Presentation;
using DanGian.TamCuc;
using DanGian.TamCuc.Bots;
using Xunit;

namespace DanGian.Tests
{
    public class BanterTests
    {
        private static TamCucGame Play(ulong seed)
        {
            var game = TamCucGame.Deal(RuleSet.Standard, seed, (int)(seed % 4));
            var bots = Enumerable.Range(0, 4).Select(s => TamCucBots.Create(BotLevel.Medium, seed + (ulong)s)).ToArray();
            while (game.Phase == GamePhase.Playing) TamCucBots.PlayTurn(game, bots[game.ToAct]);
            return game;
        }

        private static List<(TamCucEvent E, IReadOnlyList<BanterLine> Lines)> Run(TamCucGame game, int viewer, double chatter, int seed = 7)
        {
            var b = new TamCucBanter(viewer, seed, chatter);
            return game.GetEventsFor(viewer).Select(e => (e, b.For(e))).ToList();
        }

        [Fact]
        public void ViewerNeverSpeaks_AndEveryLineFitsOneBubble()
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var game = Play(seed);
                int viewer = (int)(seed % 4);
                foreach (var (_, lines) in Run(game, viewer, 1.0))
                    foreach (var l in lines)
                    {
                        Assert.NotEqual(viewer, l.Seat);
                        Assert.InRange(l.Seat, 0, 3);
                        Assert.True(l.Text.Length <= TamCucBanter.MaxChars, $"câu quá dài: {l.Text}");
                        Assert.True(l.Seconds > 1f);
                        Assert.Equal(l.IsCall, l.Text == TamCucBanter.ChungCall || l.Text == TamCucBanter.WinCall);
                    }
            }
        }

        [Fact]
        public void FaceDownPlays_NeverNameACard()
        {
            var names = new[] { "Tướng", "Sĩ", "Tượng", "Xe", "Pháo", "Mã", "Tốt" };
            for (ulong seed = 1; seed <= 40; seed++)
                foreach (var (e, lines) in Run(Play(seed), 0, 1.0))
                    if (e is CardsPlayedEvent p && p.FaceDown && !p.CalledChung)
                        foreach (var l in lines.Where(l => l.Seat == p.Seat))
                        {
                            Assert.Contains(l.Text, TamCucBanter.FoldLines);
                            Assert.DoesNotContain(names, n => l.Text.Contains(n));
                        }
        }

        [Fact]
        public void FullChatter_EveryBotLeadNamesItsCombo_AndEveryBotFoldSpeaks()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                int lastTrick = -1;
                foreach (var (e, lines) in Run(Play(seed), 0, 1.0))
                {
                    if (!(e is CardsPlayedEvent p)) continue;
                    bool lead = p.TrickIndex != lastTrick;
                    lastTrick = p.TrickIndex;
                    if (p.Seat == 0 || p.CalledChung) continue;
                    var mine = lines.Where(l => l.Seat == p.Seat).ToList();
                    if (p.FaceDown) Assert.Contains(mine, l => TamCucBanter.FoldLines.Contains(l.Text));
                    else if (lead) Assert.Contains(mine, l => l.Text == TamCucBanter.LeadLine(p.Combo!));
                    else if (p.IsNowWinning) Assert.Contains(mine, l => TamCucBanter.BeatLines.Contains(l.Text));
                }
            }
        }

        [Fact]
        public void ZeroChatter_OnlyCallsAndEndOfGameSpeak()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var all = Run(Play(seed), 0, 0.0);
                foreach (var (e, lines) in all.Take(all.Count - 1))
                    foreach (var l in lines.Where(l => l.HasText))
                        Assert.True(l.IsCall || TamCucBanter.SurpriseLines.Contains(l.Text), $"nói khi không được nói: {l}");
            }
        }

        [Fact]
        public void EndOfGame_WinnerCallsU_MomSeatLaments()
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var game = Play(seed);
                var end = Run(game, 0, 0.0).Last().Lines;
                var r = game.Result!;
                for (int s = 1; s < 4; s++)
                {
                    var l = end.Single(x => x.Seat == s); // mỗi người máy đều có phản ứng lúc kết ván
                    bool chungBroken = r.Chung != null && !r.Chung.Succeeded && (r.Chung.CallerSeat == s || r.Chung.BeatenBySeat == s);
                    if (chungBroken) continue;
                    if (TamCucBanter.IsDealWinner(r, s)) { Assert.Equal(TamCucBanter.WinCall, l.Text); Assert.True(l.IsCall); Assert.Equal(FolkMood.CuoiLon, l.Mood); }
                    else if (r.Seats[s].IsMom) { Assert.Equal(TamCucBanter.MomLine, l.Text); Assert.Equal(FolkMood.Buon, l.Mood); }
                }
                Assert.True(end.Count(l => l.Text == TamCucBanter.WinCall) <= 1);
            }
        }

        [Fact]
        public void ChungCall_IsRedCalligraphy_AndSomeoneElseIsSurprised()
        {
            int seen = 0;
            for (ulong seed = 1; seed <= 400 && seen < 5; seed++)
            {
                var game = Play(seed);
                foreach (var (e, lines) in Run(game, 0, 0.0))
                    if (e is CardsPlayedEvent p && p.CalledChung)
                    {
                        seen++;
                        if (p.Seat != 0)
                        {
                            var call = lines.Single(l => l.Seat == p.Seat);
                            Assert.Equal(TamCucBanter.ChungCall, call.Text);
                            Assert.True(call.IsCall);
                        }
                        var other = lines.Single(l => l.Seat != p.Seat);
                        Assert.NotEqual(0, other.Seat);
                        Assert.Equal(FolkMood.NgacNhien, other.Mood);
                    }
            }
            Assert.True(seen > 0, "không ván nào có chưng để kiểm");
        }

        [Fact]
        public void SameSeed_SameLines()
        {
            var game = Play(5);
            string Dump(int seed) => string.Join("|", Run(game, 2, 0.5, seed).SelectMany(x => x.Lines).Select(l => l.ToString()));
            Assert.Equal(Dump(3), Dump(3));
        }

        [Fact]
        public void IdleMood_FollowsStanding()
        {
            var game = Play(9);
            var b = new TamCucBanter(0, 1);
            foreach (var e in game.GetEventsFor(0).Where(e => !(e is GameEndedEvent))) b.For(e);
            var r = game.Result!;
            for (int s = 1; s < 4; s++)
            {
                var moods = Enumerable.Range(0, 200).Select(_ => b.IdleMood(s)).ToHashSet();
                Assert.True(moods.Count >= 3, "nét mặt lúc rảnh phải đổi tuỳ hứng");
                if (r.Seats[s].TricksWon == 0) Assert.DoesNotContain(FolkMood.CuoiLon, moods);
            }
        }
    }
}

namespace DanGian.Tests
{
    public class BubbleLayoutTests
    {
        public static IEnumerable<object[]> Canvases => new[]
        {
            new object[] { 1100f, 720f }, new object[] { 1280f, 720f }, new object[] { 1600f, 720f }, new object[] { 1100f, 825f },
        };

        private static readonly string[] Longest =
            TamCucBanter.FoldLines.Concat(TamCucBanter.BeatLines).Concat(TamCucBanter.BeatenLines)
                .Concat(TamCucBanter.SurpriseLines).Concat(TamCucBanter.LoseLines)
                .Concat(new[] { TamCucBanter.MomLine, TamCucBanter.ChungBroken, TamCucBanter.ChungStopped, "Ngũ tử, ai đỡ nổi!", "Tướng Sĩ Tượng đây!" })
                .ToArray();

        [Theory, MemberData(nameof(Canvases))]
        public void BubblesBesideEachSeat_StayOnScreen_AvoidHud_AndPointAtTheHead(float w, float h)
        {
            var bar = new Box(0, 0, w, UiLayout.TamCucBarH + 12);
            var hand = new Box(w * 0.25f, h * 0.62f, w * 0.5f, h * 0.38f);
            // Đỉnh đầu ba người máy trên màn (ước chừng theo ảnh chiếu phối cảnh của bàn 3D, docs/scene-check).
            var heads = new[] { (w * 0.2f, h * 0.38f), (w * 0.5f, h * 0.16f), (w * 0.8f, h * 0.38f) };
            foreach (var text in Longest)
                foreach (bool call in new[] { false, true })
                {
                    if (call && text.Length > 4) continue;
                    var placed = new List<Box> { bar, hand };
                    foreach (var (hx, hy) in heads)
                    {
                        var b = UiLayout.PlaceBubble(w, h, hx, hy, call ? TamCucBanter.ChungCall : text, call, placed);
                        Assert.True(b.Box.X >= UiLayout.BubbleMargin - 0.01f && b.Box.Right <= w - UiLayout.BubbleMargin + 0.01f
                                    && b.Box.Y >= UiLayout.BubbleMargin - 0.01f && b.Box.Bottom <= h - UiLayout.BubbleMargin + 0.01f, $"{text}: ô thoại ra ngoài màn {b.Box}");
                        foreach (var a in placed) Assert.False(b.Box.Overlaps(a), $"{w}x{h} {text} ở ({hx},{hy}): {b.Box} đè lên {a}");
                        Assert.InRange(b.TailLength, 6f, 90f);
                        Assert.True(System.Math.Abs(b.TipX - hx) + System.Math.Abs(b.TipY - hy) <= 12f, "đuôi không chỉ vào người nói");
                        Assert.False(b.Box.Overlaps(new Box(hx - 6, hy - 6, 12, 12)), "ô thoại che đầu người nói");
                        var (bw, bh) = UiLayout.BubbleSize(text, call);
                        var font = call ? FontKind.Display : FontKind.Bold;
                        Assert.Equal(1, UiLayout.EstimateLines(call ? TamCucBanter.ChungCall : text, call ? UiLayout.BubbleCallFont : UiLayout.BubbleFont, b.Box.W - 2 * UiLayout.BubblePadX + 0.5f, font));
                        placed.Add(b.Box);
                    }
                }
        }
    }
}
