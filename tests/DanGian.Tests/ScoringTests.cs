using System.Linq;
using DanGian.Core;
using DanGian.CoTuong;
using DanGian.TamCuc;
using DanGian.TamCuc.Scoring;
using Xunit;
using static DanGian.Tests.TamCucHelpers;

namespace DanGian.Tests
{
    public class TamCucScoringTests
    {
        private static readonly RuleSet Std = RuleSet.Standard;
        private static readonly TamCucScoreTable Table = TamCucScoreTable.Standard;

        [Fact]
        public void ChungValues_WeakerPairPaysMore()
        {
            int Pair(CardRank r, CardColor c) => Table.ChungValue(ComboType.Pair, (int)r * 2 + (int)c, Std);
            Assert.Equal(1, Pair(CardRank.Chariot, CardColor.Red));
            Assert.Equal(2, Pair(CardRank.Chariot, CardColor.Black));
            Assert.Equal(7, Pair(CardRank.Soldier, CardColor.Red));
            Assert.Equal(8, Pair(CardRank.Soldier, CardColor.Black));
            Assert.Equal(0, Pair(CardRank.Advisor, CardColor.Red));
            Assert.Equal(4, Table.ChungValue(ComboType.TrioLower, 1, Std));
            Assert.Equal(5, Table.ChungValue(ComboType.TrioLower, 0, Std));
            Assert.Equal(0, Table.ChungValue(ComboType.TrioUpper, 3, Std));
        }

        [Fact]
        public void AllSinglesGame_EqualsFourTimesTricksAboveBreakEven()
        {
            var sheet = TamCucScoring.Score(new[] { 4, 2, 2, 0 }, -1, ComboType.Single, 0, 0, Std);
            // Lượt: 4 × (t − 2) = 8, 0, 0, −8. Móm: ghế 3 trả 2 cho mỗi người trong 3 người còn lại.
            Assert.Equal(new[] { 10, 2, 2, -14 }, sheet.Totals);
            Assert.Equal(-8, sheet.TotalFor(3, ScoreReason.Tricks));
            Assert.Equal(-6, sheet.TotalFor(3, ScoreReason.Mom));
        }

        [Fact]
        public void SuccessfulChung_EachOfThreeOthersPays()
        {
            var g = TamCucChungTests.PlayToLastTrick(TamCucChungTests.StrongSingles, TamCucChungTests.BlackSoldierPair);
            g.Play(0, TamCucChungTests.BlackSoldierPair, callChung: true);
            for (int s = 1; s < 4; s++) g.Play(s, g.GetHand(s).ToArray(), faceDown: true);

            var sheet = TamCucScoring.Score(g.Result!, Std);
            // Lượt: 4×7 − 7 = 21; móm: 3 × 2 = 6; chưng đôi Tốt đen: 3 × 8 = 24.
            Assert.Equal(21, sheet.TotalFor(0, ScoreReason.Tricks));
            Assert.Equal(6, sheet.TotalFor(0, ScoreReason.Mom));
            Assert.Equal(24, sheet.TotalFor(0, ScoreReason.Chung));
            Assert.Equal(new[] { 51, -17, -17, -17 }, sheet.Totals);
        }

        [Fact]
        public void BeatenChung_CallerPaysBeaterThreeTimesTheValue()
        {
            var redSoldiers = new[] { R(CardRank.Soldier, 0), R(CardRank.Soldier, 1) };
            var g = TamCucChungTests.PlayToLastTrick(TamCucChungTests.StrongSingles, TamCucChungTests.BlackSoldierPair, redSoldiers);
            g.Play(0, TamCucChungTests.BlackSoldierPair, callChung: true);
            g.Play(1, redSoldiers);
            g.Play(2, g.GetHand(2).ToArray(), true);
            g.Play(3, g.GetHand(3).ToArray(), true);

            var sheet = TamCucScoring.Score(g.Result!, Std);
            var beaten = sheet.Transfers.Single(t => t.Reason == ScoreReason.ChungBeaten);
            Assert.Equal(0, beaten.From);
            Assert.Equal(1, beaten.To);
            Assert.Equal(24, beaten.Amount);
            Assert.Equal(0, sheet.Totals.Sum());
        }

        [Fact]
        public void RandomGames_AreZeroSum_AndFastPathMatchesLedger()
        {
            int chung = 0;
            var tables = new[] { Table, new TamCucScoreTable { PointsPerTrickDifference = 3, MomPenalty = 5, ChungUnit = 2, ChungBeatenMultiplier = 1 } };
            for (ulong seed = 1; seed <= 1500; seed++)
            {
                var g = TamCucGame.Deal(Std, seed, (int)(seed % 4));
                var rng = new DeterministicRng(seed);
                while (g.Phase == GamePhase.Playing) RandomBot.PlayTurn(g, rng);
                var r = g.Result!;
                if (r.Chung != null) chung++;
                var tricks = Enumerable.Range(0, 4).Select(s => r.Seats[s].TricksWon).ToArray();
                foreach (var table in tables)
                {
                    var sheet = TamCucScoring.Score(r, Std, table);
                    Assert.Equal(0, sheet.Totals.Sum());
                    Assert.All(sheet.Transfers, t => Assert.True(t.Amount > 0 && t.From != t.To));
                    for (int s = 0; s < 4; s++)
                        Assert.Equal(sheet.Totals[s], TamCucScoring.TotalFor(s, tricks, r.Chung?.CallerSeat ?? -1,
                            r.Chung?.Combo.Type ?? ComboType.Single, r.Chung?.Combo.Strength ?? 0, r.LastTrickWinner, Std, table));
                }
            }
            Assert.True(chung > 0);
        }
    }

    public class RatingTests
    {
        [Fact]
        public void OnlyRankedMatchesAreRated()
        {
            Assert.True(Elo.ShouldRate(MatchMode.Ranked));
            Assert.False(Elo.ShouldRate(MatchMode.Casual));
            Assert.False(Elo.ShouldRate(MatchMode.Solo));
        }

        [Fact]
        public void TwoPlayer_EqualRatings_WinnerGainsHalfK()
        {
            var a = new PlayerRating(1500, 50);
            var b = new PlayerRating(1500, 50);
            var (na, nb) = Elo.UpdateTwoPlayer(a, b, 1);
            Assert.Equal(1510, na.Rating);
            Assert.Equal(1490, nb.Rating);
            Assert.Equal(51, na.GamesPlayed);

            var (da, db) = Elo.UpdateTwoPlayer(a, b, 0.5);
            Assert.Equal(1500, da.Rating);
            Assert.Equal(1500, db.Rating);
        }

        [Fact]
        public void UpsetsMoveMore_ProvisionalMovesFaster_AndFloorHolds()
        {
            var strong = new PlayerRating(1800, 100);
            var weak = new PlayerRating(1400, 100);
            var (s1, w1) = Elo.UpdateTwoPlayer(strong, weak, 0);
            var (s2, w2) = Elo.UpdateTwoPlayer(strong, weak, 1);
            Assert.True(w1.Rating - weak.Rating > w2.Rating - weak.Rating + 10);

            var fresh = PlayerRating.New();
            Assert.Equal(1200, fresh.Rating);
            var (f, _) = Elo.UpdateTwoPlayer(fresh, new PlayerRating(1200, 100), 1);
            Assert.Equal(1220, f.Rating);

            var bottom = new PlayerRating(105, 100);
            var (b, _) = Elo.UpdateTwoPlayer(bottom, new PlayerRating(105, 100), 0);
            Assert.Equal(100, b.Rating);
        }

        [Fact]
        public void FourPlayer_OrderFollowsMatchScore_AndIsBalanced()
        {
            var players = Enumerable.Range(0, 4).Select(_ => new PlayerRating(1500, 100)).ToArray();
            var updated = Elo.UpdateMultiplayer(players, new double[] { 51, -17, -17, -17 });
            Assert.Equal(1510, updated[0].Rating);
            Assert.All(updated.Skip(1), p => Assert.True(p.Rating < 1500));
            Assert.Equal(updated[1].Rating, updated[2].Rating);
            Assert.InRange(updated.Sum(p => p.Rating) - 6000, -3, 3);
        }

        [Fact]
        public void CoTuong_ScoreFor_FollowsResult()
        {
            var g = new CoTuongGame();
            Assert.Throws<RuleViolationException>(() => g.ScoreFor(Side.Red));
            g.Resign(Side.Black);
            Assert.Equal(1, g.ScoreFor(Side.Red));
            Assert.Equal(0, g.ScoreFor(Side.Black));
            var d = new CoTuongGame();
            d.AgreeDraw();
            Assert.Equal(0.5, d.ScoreFor(Side.Red));
        }
    }
}
