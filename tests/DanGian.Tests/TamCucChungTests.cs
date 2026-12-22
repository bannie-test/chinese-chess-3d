using System.Linq;
using DanGian.Core;
using DanGian.TamCuc;
using Xunit;
using static DanGian.Tests.TamCucHelpers;

namespace DanGian.Tests
{
    /// <summary>
    /// Chưng: người dẫn lượt chót gọi chưng bằng đôi (từ đôi Xe đỏ trở xuống) hoặc Xe–Pháo–Mã.
    /// Thắng lượt chót thì ăn thưởng, bị đè thì phải đền cho người đè.
    /// </summary>
    public class TamCucChungTests
    {
        internal static readonly Card[] StrongSingles =
        {
            R(CardRank.General), B(CardRank.General), R(CardRank.Advisor, 0),
            R(CardRank.Advisor, 1), R(CardRank.Elephant, 0), R(CardRank.Elephant, 1),
        };

        internal static readonly Card[] BlackSoldierPair = { B(CardRank.Soldier, 0), B(CardRank.Soldier, 1) };
        private static readonly Card[] RedSoldierPair = { R(CardRank.Soldier, 0), R(CardRank.Soldier, 1) };

        /// <summary>Ghế 0 thắng 6 lượt lẻ đầu (người khác úp), giữ lại 2 lá cho lượt chót.</summary>
        internal static TamCucGame PlayToLastTrick(Card[] seat0Singles, Card[] seat0Keep, Card[]? seat1Keep = null, RuleSet? rules = null)
        {
            seat1Keep ??= new Card[0];
            var g = Game(new[] { seat0Singles.Concat(seat0Keep).ToArray(), seat1Keep }, rules);
            foreach (var single in seat0Singles)
            {
                g.Play(0, new[] { single });
                for (int s = 1; s < 4; s++)
                    g.Play(s, new[] { g.GetHand(s).First(c => !seat1Keep.Contains(c)) }, faceDown: true);
            }
            Assert.Equal(6, g.TrickIndex);
            Assert.Equal(0, g.Leader);
            return g;
        }

        [Fact]
        public void ChungWithBlackSoldierPair_Succeeds_WhenNobodyBeatsIt()
        {
            var g = PlayToLastTrick(StrongSingles, BlackSoldierPair);
            Assert.Contains(g.GetLegalPlays(0), o => o.CallChung);
            g.Play(0, BlackSoldierPair, callChung: true);
            Assert.Equal(0, g.GetView(1).ChungCaller);
            for (int s = 1; s < 4; s++) g.Play(s, g.GetHand(s).ToArray(), faceDown: true);

            var r = g.Result!;
            Assert.NotNull(r.Chung);
            Assert.True(r.Chung!.Succeeded);
            Assert.Equal(0, r.Chung.CallerSeat);
            Assert.Equal(ComboType.Pair, r.Chung.Combo.Type);
            Assert.Equal(7, r.Seats[0].TricksWon);
            Assert.Equal(5, r.Seats[0].TricksVsBreakEven);
            Assert.True(r.Seats[1].IsMom);
            Assert.False(r.Seats[0].IsMom);
        }

        [Fact]
        public void Chung_BeatenByHigherPair_RecordsWhoBeatIt()
        {
            var g = PlayToLastTrick(StrongSingles, BlackSoldierPair, RedSoldierPair);
            g.Play(0, BlackSoldierPair, callChung: true);
            g.Play(1, RedSoldierPair);
            g.Play(2, g.GetHand(2).ToArray(), true);
            g.Play(3, g.GetHand(3).ToArray(), true);

            var chung = g.Result!.Chung!;
            Assert.False(chung.Succeeded);
            Assert.Equal(1, chung.BeatenBySeat);
            Assert.Equal(1, g.Result.LastTrickWinner);
        }

        [Fact]
        public void Chung_NotAllowedBeforeTheLastTrick()
        {
            var g = Game(new[] { StrongSingles.Concat(BlackSoldierPair).ToArray() });
            Assert.Throws<RuleViolationException>(() => g.Play(0, BlackSoldierPair, callChung: true));
            Assert.DoesNotContain(g.GetLegalPlays(0), o => o.CallChung);
        }

        [Fact]
        public void Chung_RejectsPairsAboveRedChariot()
        {
            var singles = new[]
            {
                R(CardRank.General), B(CardRank.General), R(CardRank.Elephant, 0),
                R(CardRank.Elephant, 1), B(CardRank.Advisor, 0), B(CardRank.Advisor, 1),
            };
            var redAdvisors = new[] { R(CardRank.Advisor, 0), R(CardRank.Advisor, 1) };
            var g = PlayToLastTrick(singles, redAdvisors);
            Assert.Throws<RuleViolationException>(() => g.Play(0, redAdvisors, callChung: true));
            Assert.DoesNotContain(g.GetLegalPlays(0), o => o.CallChung);
            g.Play(0, redAdvisors); // vẫn được ra bình thường
        }

        [Fact]
        public void Chung_RedChariotPairIsTheHighestAllowed()
        {
            var g = new TamCucGame(RuleSet.Standard, TamCucGame.Deal(RuleSet.Standard, 1).GetHandsForTest());
            Assert.True(g.IsChungEligible(Classify(RuleSet.Standard, R(CardRank.Chariot, 0), R(CardRank.Chariot, 1))!));
            Assert.True(g.IsChungEligible(Classify(RuleSet.Standard, B(CardRank.Soldier, 0), B(CardRank.Soldier, 1))!));
            Assert.True(g.IsChungEligible(Classify(RuleSet.Standard, R(CardRank.Chariot), R(CardRank.Cannon), R(CardRank.Horse))!));
            Assert.False(g.IsChungEligible(Classify(RuleSet.Standard, B(CardRank.Elephant, 0), B(CardRank.Elephant, 1))!));
            Assert.False(g.IsChungEligible(Classify(RuleSet.Standard, R(CardRank.General), R(CardRank.Advisor), R(CardRank.Elephant))!));
            Assert.False(g.IsChungEligible(Classify(RuleSet.Standard, R(CardRank.Horse))!));
        }

        [Fact]
        public void OnlyTheLeaderCanCallChung_AndItCanBeDisabled()
        {
            var g = PlayToLastTrick(StrongSingles, BlackSoldierPair, RedSoldierPair);
            g.Play(0, BlackSoldierPair);
            Assert.Throws<RuleViolationException>(() => g.Play(1, RedSoldierPair, callChung: true));
            Assert.Null(FinishWithFaceDowns(g).Chung);

            var off = PlayToLastTrick(StrongSingles, BlackSoldierPair, rules: new RuleSet { EnableChung = false });
            Assert.Throws<RuleViolationException>(() => off.Play(0, BlackSoldierPair, callChung: true));
            Assert.DoesNotContain(off.GetLegalPlays(0), o => o.CallChung);
        }

        private static TamCucResult FinishWithFaceDowns(TamCucGame g)
        {
            while (g.Phase == GamePhase.Playing) g.Play(g.ToAct, g.GetHand(g.ToAct).ToArray(), true);
            return g.Result!;
        }
    }

    internal static class TamCucGameTestExtensions
    {
        public static System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<Card>> GetHandsForTest(this TamCucGame g) =>
            Enumerable.Range(0, 4).Select(s => g.GetHand(s).ToArray()).ToArray();
    }
}
