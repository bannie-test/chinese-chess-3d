using System.Linq;
using DanGian.Core;
using DanGian.CoTuong;
using Xunit;

namespace DanGian.Tests
{
    public class CoTuongMoveGenTests
    {
        [Theory]
        [InlineData(1, 44)]
        [InlineData(2, 1920)]
        [InlineData(3, 79666)]
        [InlineData(4, 3290240)]
        public void Perft_FromInitialPosition_MatchesKnownValues(int depth, long expected)
        {
            Assert.Equal(expected, Position.Initial().Perft(depth));
        }

        [Fact]
        public void MakeUnmake_RestoresHashAndFen()
        {
            var p = Position.Initial();
            string fen = p.ToFen();
            ulong hash = p.Hash;
            foreach (var m in p.GenerateLegalMoves())
            {
                var cap = p.MakeMove(m);
                p.UnmakeMove(m, cap);
                Assert.Equal(fen, p.ToFen());
                Assert.Equal(hash, p.Hash);
            }
        }

        [Fact]
        public void Fen_RoundTrips()
        {
            const string fen = "r1bakab1r/9/1cn4c1/p1p1p1p1p/9/9/P1P1P1P1P/1C2C1N2/9/RNBAKAB1R b - - 0 1";
            Assert.Equal(fen, Position.FromFen(fen).ToFen());
        }

        [Fact]
        public void FlyingGeneral_PieceCannotLeaveTheFileBetweenGenerals()
        {
            // Tướng đen e9, Tướng đỏ e0, chỉ có Xe đỏ e4 chắn giữa: Xe không được rời cột e.
            var p = Position.FromFen("4k4/9/9/9/9/4R4/9/9/9/4K4 w - - 0 1");
            var moves = p.GenerateLegalMoves().Select(m => m.ToString()).ToList();
            Assert.Contains("e4e8", moves);
            Assert.DoesNotContain("e4a4", moves);
            Assert.DoesNotContain("e4d4", moves);
        }

        [Fact]
        public void HorseLeg_And_ElephantEye_Block()
        {
            var p = Position.FromFen("3k5/9/9/9/9/9/9/2P6/1N7/2B1K4 w - - 0 1");
            var moves = p.GenerateLegalMoves().Select(m => m.ToString()).ToList();
            // Mã b1: chân b2 trống → c3 hợp lệ; chân c1 trống → d2, d0 hợp lệ.
            Assert.Contains("b1c3", moves);
            Assert.Contains("b1d2", moves);
            // Tượng c0: mắt b1 bị Mã chắn → không đi a2; mắt d1 trống → e2 hợp lệ.
            Assert.DoesNotContain("c0a2", moves);
            Assert.Contains("c0e2", moves);
        }

        [Fact]
        public void Elephant_CannotCrossRiver()
        {
            var p = Position.FromFen("3k5/9/9/9/9/9/9/9/9/2B1K4 w - - 0 1");
            p.MakeMove(Move.Parse("c0e2"));
            p.MakeMove(Move.Parse("d9d8"));
            p.MakeMove(Move.Parse("e2c4"));
            p.MakeMove(Move.Parse("d8d9"));
            var moves = p.GenerateLegalMoves().Select(m => m.ToString()).ToList();
            Assert.DoesNotContain("c4a6", moves);
            Assert.DoesNotContain("c4e6", moves);
            Assert.Contains("c4a2", moves);
        }

        [Fact]
        public void Cannon_CapturesOnlyOverExactlyOneScreen()
        {
            var p = Position.FromFen("3k5/9/9/9/r8/p8/9/9/C8/4K4 w - - 0 1");
            var moves = p.GenerateLegalMoves().Select(m => m.ToString()).ToList();
            Assert.Contains("a1a5", moves);          // ăn Xe đen qua ngòi Tốt a4
            Assert.DoesNotContain("a1a4", moves);    // không ăn trực tiếp
            Assert.Contains("a1a3", moves);          // đi thường
        }

        [Fact]
        public void Soldier_MovesSidewaysOnlyAfterCrossingRiver()
        {
            var before = Position.FromFen("4k4/9/9/9/9/9/4P4/9/9/3K5 w - - 0 1");
            var m1 = before.GenerateLegalMoves().Where(m => m.From == Square.ParseIccs("e3")).Select(m => m.ToString()).ToList();
            Assert.Equal(new[] { "e3e4" }, m1);
            var after = Position.FromFen("4k4/9/9/9/4P4/9/9/9/9/3K5 w - - 0 1");
            var m2 = after.GenerateLegalMoves().Where(m => m.From == Square.ParseIccs("e5")).Select(m => m.ToString()).OrderBy(x => x).ToList();
            Assert.Equal(new[] { "e5d5", "e5e6", "e5f5" }, m2);
        }
    }

    public class CoTuongGameTests
    {
        [Fact]
        public void Checkmate_EndsGame_WithWinner()
        {
            var g = new CoTuongGame(startFen: "4k4/R8/9/9/9/9/9/9/9/1R1K5 w - - 0 1");
            g.MakeMove("b0b9");
            Assert.Equal(GameStatus.RedWins, g.Status);
            Assert.Equal(EndReason.Checkmate, g.EndReason);
            Assert.Empty(g.LegalMoves);
            var last = g.Events.OfType<MoveMadeEvent>().Last();
            Assert.True(last.GivesCheck);
            Assert.Throws<RuleViolationException>(() => g.MakeMove("e9e8"));
        }

        [Fact]
        public void PerpetualCheck_LosesForTheCheckingSide()
        {
            var g = new CoTuongGame(startFen: "3k5/7R1/9/9/9/9/9/9/9/4K4 w - - 0 1");
            for (int i = 0; i < 2 && g.Status == GameStatus.Ongoing; i++)
            {
                g.MakeMove("h8h9"); g.MakeMove("d9d8");
                g.MakeMove("h9h8"); g.MakeMove("d8d9");
            }
            Assert.Equal(GameStatus.BlackWins, g.Status);
            Assert.Equal(EndReason.PerpetualCheck, g.EndReason);
        }

        [Fact]
        public void Repetition_WithoutPerpetualCheck_IsDraw()
        {
            var g = new CoTuongGame();
            for (int i = 0; i < 2 && g.Status == GameStatus.Ongoing; i++)
            {
                g.MakeMove("b0c2"); g.MakeMove("b9c7");
                g.MakeMove("c2b0"); g.MakeMove("c7b9");
            }
            Assert.Equal(GameStatus.Draw, g.Status);
            Assert.Equal(EndReason.Repetition, g.EndReason);
        }

        [Fact]
        public void MoveLimit_WithoutCapture_IsDraw()
        {
            var g = new CoTuongGame(new CoTuongRules { MaxPliesWithoutCapture = 4 });
            g.MakeMove("h2e2"); g.MakeMove("h7e7"); g.MakeMove("b0c2"); g.MakeMove("b9c7");
            Assert.Equal(GameStatus.Draw, g.Status);
            Assert.Equal(EndReason.MoveLimit, g.EndReason);
        }

        [Fact]
        public void IllegalMove_Throws_AndNothingChanges()
        {
            var g = new CoTuongGame();
            Assert.Throws<RuleViolationException>(() => g.MakeMove("a0a5"));
            Assert.Throws<RuleViolationException>(() => g.MakeMove("a9a8")); // quân đen đi khi đến lượt đỏ
            Assert.Equal(0, g.Ply);
            Assert.Equal(Position.InitialFen, g.Position.ToFen());
        }

        [Fact]
        public void Undo_OnlyInSoloMode()
        {
            var casual = new CoTuongGame();
            casual.MakeMove("h2e2");
            Assert.Throws<RuleViolationException>(() => casual.Undo());

            var solo = new CoTuongGame(mode: MatchMode.Solo);
            solo.MakeMove("h2e2");
            solo.MakeMove("h9g7");
            solo.MakeMove("e2e6"); // Pháo ăn Tốt
            Assert.True(solo.Events.OfType<MoveMadeEvent>().Last().IsCapture);
            solo.Undo(); solo.Undo(); solo.Undo();
            Assert.Equal(Position.InitialFen, solo.Position.ToFen());
            Assert.Equal(44, solo.LegalMoves.Count);
        }

        [Fact]
        public void Resign_And_Timeout_EndTheGame()
        {
            var g = new CoTuongGame();
            g.Resign(Side.Red);
            Assert.Equal(GameStatus.BlackWins, g.Status);
            Assert.Throws<RuleViolationException>(() => g.Timeout(Side.Black));

            var t = new CoTuongGame();
            t.Timeout(Side.Black);
            Assert.Equal(GameStatus.RedWins, t.Status);
            Assert.Equal(EndReason.Timeout, t.EndReason);
        }
    }
}
