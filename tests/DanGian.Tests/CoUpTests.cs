using System.Linq;
using System.Threading;
using DanGian.Core;
using DanGian.CoTuong;
using DanGian.CoTuong.Bots;
using Xunit;

namespace DanGian.Tests
{
    public class CoUpTests
    {
        private static Move M(string iccs) => Move.Parse(iccs);

        [Fact]
        public void DealHidesAllButGenerals_AndKeepsEachSidesPiecesOnItsOwnSlots()
        {
            var b = CoUpBoard.Deal(42);
            var init = Position.Initial();
            int hidden = 0;
            for (int sq = 0; sq < Square.Count; sq++)
            {
                var start = init[sq];
                var seen = b.See(sq);
                if (start.IsNone) { Assert.True(seen.IsNone); continue; }
                Assert.Equal(start.Side, seen.Side);
                if (start.Type == PieceType.General) { Assert.False(seen.Hidden); Assert.Equal(PieceType.General, seen.Type); continue; }
                Assert.True(seen.Hidden);
                Assert.Equal(PieceType.None, seen.Type); // người chơi không thấy loại quân úp
                hidden++;
            }
            Assert.Equal(30, hidden);
            // Mỗi bên vẫn đủ bộ 15 quân (2 Xe, 2 Mã, 2 Tượng, 2 Sĩ, 2 Pháo, 5 Tốt).
            foreach (var side in new[] { Side.Red, Side.Black })
            {
                var types = Enumerable.Range(0, Square.Count).Select(b.Actual).Where(p => !p.IsNone && p.Side == side && p.Type != PieceType.General)
                    .GroupBy(p => p.Type).ToDictionary(g => g.Key, g => g.Count());
                Assert.Equal(5, types[PieceType.Soldier]);
                Assert.Equal(2, types[PieceType.Chariot]);
                Assert.Equal(2, types[PieceType.Advisor]);
            }
        }

        [Fact]
        public void DealIsShuffledAndDeterministic()
        {
            string Layout(ulong seed) { var b = CoUpBoard.Deal(seed); return string.Concat(Enumerable.Range(0, Square.Count).Select(s => b.Actual(s).FenChar)); }
            Assert.Equal(Layout(7), Layout(7));
            Assert.NotEqual(Layout(7), Layout(8));
            Assert.NotEqual(Position.Initial().ToFen().Split(' ')[0], Layout(7));
        }

        [Fact]
        public void HiddenPieceMovesLikeItsSlot_ThenFlipsAndMovesLikeItself()
        {
            // Quân úp ở ô Xe (a0) thật ra là Tốt: lúc úp đi như Xe, lật ra thì chỉ đi như Tốt.
            var g = new CoUpGame(CoUpBoard.FromFen("3k5/9/9/9/9/9/9/9/9/P?3K4 w"));
            Assert.Contains(M("a0a5"), g.LegalMoves);
            Assert.Contains(M("a0d0"), g.LegalMoves);
            var r = g.Play(M("a0a5"));
            Assert.True(r.Revealed);
            Assert.Equal(PieceType.Soldier, r.Moved.Type);
            Assert.Equal(PieceType.Soldier, g.See(Square.ParseIccs("a5")).Type);
            Assert.False(g.See(Square.ParseIccs("a5")).Hidden);
            g.Play(M("d9d8"));
            var from = g.LegalMoves.Where(m => m.From == Square.ParseIccs("a5")).Select(m => m.ToString()).OrderBy(x => x).ToList();
            Assert.Equal(new[] { "a5a6", "a5b5" }, from); // Tốt đã qua sông: tới hoặc sang ngang
        }

        [Fact]
        public void RevealedAdvisorAndElephantRoamTheWholeBoard()
        {
            // Sĩ lật đứng giữa bàn đi chéo bốn hướng; Tượng lật qua được sông.
            var g = new CoUpGame(CoUpBoard.FromFen("3k5/9/9/9/4A4/9/2B6/9/9/4K4 w"));
            var adv = g.LegalMoves.Where(m => m.From == Square.ParseIccs("e5")).Select(m => m.ToString()).OrderBy(x => x).ToList();
            Assert.Equal(new[] { "e5d4", "e5d6", "e5f4", "e5f6" }, adv);
            Assert.Contains(M("c3a5"), g.LegalMoves); // Tượng sang bên kia sông
        }

        [Fact]
        public void HiddenAdvisorSlotStaysInPalace()
        {
            // Quân úp ở ô Sĩ (d0) đi như Sĩ, chỉ trong cung.
            var g = new CoUpGame(CoUpBoard.FromFen("3k5/9/9/9/9/9/9/9/9/3R?K4 w"));
            var moves = g.LegalMoves.Where(m => m.From == Square.ParseIccs("d0")).Select(m => m.ToString()).ToList();
            Assert.Equal(new[] { "d0e1" }, moves);
        }

        [Fact]
        public void FlyingGeneralsAreIllegal()
        {
            // Đỏ không được bỏ quân chắn giữa hai Tướng.
            var g = new CoUpGame(CoUpBoard.FromFen("4k4/9/9/9/9/9/9/9/4R4/4K4 w"));
            Assert.DoesNotContain(g.LegalMoves, m => m.From == Square.ParseIccs("e1") && Square.File(m.To) != 4);
        }

        [Fact]
        public void CapturingAHiddenPieceRevealsIt_AndCheckmateEndsTheGame()
        {
            // Xe ăn quân úp ở ô Tốt đen a6.
            var g2 = new CoUpGame(CoUpBoard.FromFen("3k5/9/9/p?8/9/9/9/9/9/R3K4 w"), MatchMode.Solo);
            var r = g2.Play(M("a0a6"));
            Assert.True(r.IsCapture);
            Assert.True(r.CapturedWasHidden);
            Assert.Equal(PieceType.Soldier, r.Captured.Type);
            // Chiếu bí bằng hai Xe.
            var mate = new CoUpGame(CoUpBoard.FromFen("3k5/R8/9/9/9/9/9/9/9/1R2K4 w"));
            var last = mate.Play(M("b0b9"));
            Assert.True(last.GivesCheck);
            Assert.Equal(GameStatus.RedWins, mate.Status);
            Assert.Equal(EndReason.Checkmate, mate.EndReason);
        }

        [Fact]
        public void UndoRestoresHiddenState()
        {
            var g = new CoUpGame(99);
            var before = Enumerable.Range(0, Square.Count).Select(g.See).ToArray();
            var m = g.LegalMoves.First(x => g.See(x.From).Hidden);
            g.Play(m);
            Assert.False(g.See(m.To).Hidden);
            g.Undo();
            var after = Enumerable.Range(0, Square.Count).Select(g.See).ToArray();
            Assert.Equal(before, after);
        }

        [Fact]
        public void HiddenPoolShrinksAsPiecesAreRevealed()
        {
            var g = new CoUpGame(5);
            Assert.Equal(15, g.HiddenPool(Side.Red).Count);
            var m = g.LegalMoves.First(x => g.See(x.From).Hidden);
            var r = g.Play(m);
            var pool = g.HiddenPool(Side.Red);
            Assert.Equal(14, pool.Count);
            // Đếm theo loại: quân vừa lật bị trừ đi đúng một.
            int startCount = Position.Initial().ToFen().Count(c => c == r.Moved.FenChar);
            Assert.Equal(startCount - 1, pool.Count(t => t == r.Moved.Type));
        }

        [Fact]
        public void BotSeesOnlyPublicInfo_AndPlaysLegalMovesToTheEnd()
        {
            // Bàn công khai không chứa loại thật của quân úp.
            var g = new CoUpGame(11);
            var pub = g.PublicBoard;
            for (int sq = 0; sq < Square.Count; sq++)
                if (pub.IsHidden(sq)) Assert.Equal(CoUpBoard.SlotType[sq], pub.Actual(sq).Type);
            // Hai bot đánh với nhau tới hết ván (hoặc 160 nửa nước), mọi nước đều hợp lệ.
            var red = new CoUpBot(BotLevel.Medium, 1);
            var black = new CoUpBot(BotLevel.Easy, 2);
            for (int i = 0; i < 160 && g.Status == GameStatus.Ongoing; i++)
            {
                var (b, hr, hb) = CoUpBot.InputFrom(g);
                var m = (g.SideToMove == Side.Red ? red : black).Choose(b, hr, hb, CancellationToken.None);
                Assert.Contains(m, g.LegalMoves);
                g.Play(m);
            }
        }

        [Fact]
        public void BotTakesAFreeChariot()
        {
            // Xe đen lật nằm trong tầm Xe đỏ, không được bảo vệ: bot phải ăn.
            var g = new CoUpGame(CoUpBoard.FromFen("3k5/9/9/r8/9/9/9/9/9/R3K4 w"));
            var (b, hr, hb) = CoUpBot.InputFrom(g);
            Assert.Equal(M("a0a6"), new CoUpBot(BotLevel.Hard, 3).Choose(b, hr, hb));
        }

        [Fact]
        public void ClassicGameImplementsTheSameMatchInterface()
        {
            ICoTuongMatch g = new CoTuongGame(mode: MatchMode.Solo);
            Assert.Equal(PieceType.Chariot, g.See(Square.ParseIccs("a0")).Type);
            var r = g.Play(M("h2e2"));
            Assert.False(r.Revealed);
            Assert.Equal(PieceType.Cannon, r.Moved.Type);
            g.Undo();
            Assert.Equal(PieceType.Cannon, g.See(Square.ParseIccs("h2")).Type);
        }
    }

    public class TurnClockTests
    {
        [Fact]
        public void PerMoveLimitFlagsBeforeMainTime()
        {
            var c = new TurnClock(600, 60) { Running = true };
            Assert.False(c.Tick(59.5f));
            Assert.True(c.IsLow);
            Assert.True(c.Tick(1f));
            Assert.Equal(0, c.Flagged);
            Assert.False(c.Tick(1f)); // chỉ báo một lần
        }

        [Fact]
        public void SwitchRefillsMoveTimeButNotMainTime()
        {
            var c = new TurnClock(100, 60) { Running = true };
            c.Tick(50);
            c.Switch();
            Assert.Equal(1, c.Active);
            Assert.Equal(60, c.MoveLeft, 3);
            Assert.Equal(50, c.MainLeft(0), 3);
            c.Switch();
            Assert.Equal(50, c.ActiveLeft, 3); // quỹ cả ván còn 50 < 60 giây một nước
            Assert.True(c.Tick(50.5f));
        }

        [Fact]
        public void FormatShowsMinutesAndSeconds()
        {
            Assert.Equal("10:00", TurnClock.Format(600));
            Assert.Equal("0:09", TurnClock.Format(8.2f));
            Assert.Equal("0:00", TurnClock.Format(-3));
        }

        [Fact]
        public void BotAcceptsDrawOnlyWhenEvenLateOrBehind()
        {
            Assert.False(DrawOffer.BotAccepts(0, 10));        // còn khai cuộc
            Assert.True(DrawOffer.BotAccepts(0, 40));         // cân bằng, đã đánh lâu
            Assert.False(DrawOffer.BotAccepts(300, 80));      // máy đang hơn rõ
            Assert.True(DrawOffer.BotAccepts(-250, 4));       // máy đang kém
        }
    }
}
