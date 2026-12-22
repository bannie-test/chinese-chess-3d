using System.Diagnostics;
using System.Linq;
using System.Threading;
using DanGian.Core;
using DanGian.CoTuong;
using DanGian.CoTuong.Bots;
using Xunit;

namespace DanGian.Tests
{
    public class CoTuongBotTests
    {
        [Theory]
        [InlineData(BotLevel.Medium)]
        [InlineData(BotLevel.Hard)]
        public void FindsMateInOne(BotLevel level)
        {
            var g = new CoTuongGame(startFen: "4k4/R8/9/9/9/9/9/9/9/1R1K5 w - - 0 1");
            var r = CoTuongBots.Create(level).Think(g);
            Assert.Equal("b0b9", r.BestMove.ToString());
            Assert.True(r.Score > CoTuongBot.MateScore - 100);
        }

        [Fact]
        public void FindsMateInTwo()
        {
            // Hai Xe: chiếu dồn Tướng lên hàng 9 rồi chiếu bí.
            var g = new CoTuongGame(startFen: "9/4k4/9/9/9/9/9/9/R8/1R1K5 w - - 0 1");
            var bot = new CoTuongBot(new CoTuongBotOptions { MaxDepth = 4 });
            var r = bot.Think(g);
            Assert.True(r.Score > CoTuongBot.MateScore - 100, "score " + r.Score + " move " + r.BestMove);
        }

        [Fact]
        public void CapturesHangingChariot()
        {
            // Không có chiếu bí ngay: nước tốt nhất là ăn Xe đen không được bảo vệ.
            var g = new CoTuongGame(startFen: "r3k4/9/9/9/9/9/9/9/9/R2K5 w - - 0 1");
            Assert.Equal("a0a9", new CoTuongBot(new CoTuongBotOptions { MaxDepth = 2 }).ChooseMove(g).ToString());
        }

        [Fact]
        public void AvoidsPerpetualCheckRepetition()
        {
            var g = new CoTuongGame(startFen: "3k5/7R1/9/9/9/9/9/9/9/4K4 w - - 0 1");
            g.MakeMove("h8h9"); g.MakeMove("d9d8");
            g.MakeMove("h9h8"); g.MakeMove("d8d9");
            var move = new CoTuongBot(new CoTuongBotOptions { MaxDepth = 3 }).ChooseMove(g);
            Assert.NotEqual("h8h9", move.ToString()); // lặp lại nước chiếu này sẽ bị xử thua chiếu dai
            g.MakeMove(move);
            Assert.NotEqual(EndReason.PerpetualCheck, g.EndReason);
            Assert.NotEqual(GameStatus.BlackWins, g.Status);
        }

        [Fact]
        public void MediumBot_BeatsRandomMover()
        {
            for (ulong seed = 1; seed <= 2; seed++)
            {
                var g = new CoTuongGame();
                var bot = CoTuongBots.Create(BotLevel.Medium, seed);
                var rng = new DeterministicRng(seed);
                while (g.Status == GameStatus.Ongoing && g.Ply < 300)
                    g.MakeMove(g.SideToMove == Side.Red ? bot.ChooseMove(g) : g.LegalMoves[rng.NextInt(g.LegalMoves.Count)]);
                Assert.Equal(GameStatus.RedWins, g.Status);
            }
        }

        [Fact]
        public void RespectsTimeLimit_AndCancellation()
        {
            var bot = new CoTuongBot(new CoTuongBotOptions { MaxDepth = 30, TimeLimitMs = 300 });
            var sw = Stopwatch.StartNew();
            var r = bot.Think(Position.Initial());
            Assert.True(sw.ElapsedMilliseconds < 1500, "took " + sw.ElapsedMilliseconds);
            Assert.True(r.Depth >= 2);
            Assert.Contains(r.BestMove, Position.Initial().GenerateLegalMoves());

            var cts = new CancellationTokenSource();
            cts.Cancel();
            var cancelled = new CoTuongBot(new CoTuongBotOptions { MaxDepth = 30 }).Think(Position.Initial(), null, cts.Token);
            Assert.Contains(cancelled.BestMove, Position.Initial().GenerateLegalMoves());
        }

        [Fact]
        public void EasyBot_VariesWithSeed_ButStaysLegal()
        {
            var moves = Enumerable.Range(1, 8)
                .Select(i => CoTuongBots.Create(BotLevel.Easy, (ulong)i).ChooseMove(new CoTuongGame()).ToString())
                .ToList();
            Assert.True(moves.Distinct().Count() > 1);
            var legal = Position.Initial().GenerateLegalMoves().Select(m => m.ToString()).ToList();
            Assert.All(moves, m => Assert.Contains(m, legal));
        }

        [Fact]
        public void Hint_OnlyInSoloMode()
        {
            Assert.Throws<RuleViolationException>(() => CoTuongBots.Hint(new CoTuongGame()));
            var solo = new CoTuongGame(mode: MatchMode.Solo);
            Assert.Contains(CoTuongBots.Hint(solo), solo.LegalMoves);
        }
    }
}
