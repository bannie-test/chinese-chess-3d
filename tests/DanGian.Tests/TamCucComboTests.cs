using System.Linq;
using DanGian.TamCuc;
using Xunit;
using static DanGian.Tests.TamCucHelpers;

namespace DanGian.Tests
{
    public class TamCucComboTests
    {
        private static readonly RuleSet Std = RuleSet.Standard;

        [Fact]
        public void Deck_Has32UniqueCards_WithCorrectCounts()
        {
            Assert.Equal(32, Deck.All.Count);
            Assert.Equal(32, Deck.All.Select(c => c.Id).Distinct().Count());
            foreach (var color in new[] { CardColor.Red, CardColor.Black })
            {
                Assert.Equal(16, Deck.All.Count(c => c.Color == color));
                Assert.Equal(1, Deck.All.Count(c => c.Color == color && c.Rank == CardRank.General));
                Assert.Equal(5, Deck.All.Count(c => c.Color == color && c.Rank == CardRank.Soldier));
                Assert.Equal(2, Deck.All.Count(c => c.Color == color && c.Rank == CardRank.Horse));
            }
        }

        [Fact]
        public void Single_RedBeatsBlackOfSameRank_HigherRankBeatsLower()
        {
            Assert.True(Beats(Std, new[] { R(CardRank.Horse) }, new[] { B(CardRank.Horse) }));
            Assert.False(Beats(Std, new[] { B(CardRank.Horse) }, new[] { R(CardRank.Horse) }));
            Assert.True(Beats(Std, new[] { B(CardRank.Chariot) }, new[] { R(CardRank.Cannon) }));
            Assert.True(Beats(Std, new[] { B(CardRank.General) }, new[] { R(CardRank.Advisor) }));
        }

        [Fact]
        public void Single_EqualFaceDoesNotBeat()
        {
            Assert.False(Beats(Std, new[] { R(CardRank.Advisor, 1) }, new[] { R(CardRank.Advisor, 0) }));
        }

        [Fact]
        public void Pair_MustBeSameFace()
        {
            Assert.Equal(ComboType.Pair, Classify(Std, R(CardRank.Horse, 0), R(CardRank.Horse, 1))!.Type);
            Assert.Null(Classify(Std, R(CardRank.Horse), B(CardRank.Horse)));
            Assert.Null(Classify(Std, R(CardRank.Horse), R(CardRank.Cannon)));
        }

        [Fact]
        public void GeneralPair_IsInvalidByDefault_ButCanBeEnabledAsStrongestPair()
        {
            var generals = new[] { R(CardRank.General), B(CardRank.General) };
            var redAdvisors = new[] { R(CardRank.Advisor, 0), R(CardRank.Advisor, 1) };
            Assert.Null(Classify(Std, generals));
            var house = new RuleSet { AllowGeneralPair = true };
            Assert.Equal(ComboType.Pair, Classify(house, generals)!.Type);
            Assert.True(Beats(house, generals, redAdvisors));
        }

        [Fact]
        public void Trios_MustBeSameColor()
        {
            Assert.Equal(ComboType.TrioUpper, Classify(Std, R(CardRank.General), R(CardRank.Advisor), R(CardRank.Elephant))!.Type);
            Assert.Equal(ComboType.TrioLower, Classify(Std, B(CardRank.Chariot), B(CardRank.Cannon), B(CardRank.Horse))!.Type);
            Assert.Null(Classify(Std, R(CardRank.Chariot), B(CardRank.Cannon), R(CardRank.Horse)));
            Assert.Null(Classify(Std, R(CardRank.Chariot), R(CardRank.Cannon), R(CardRank.Soldier)));
        }

        [Fact]
        public void TrioUpperBeatsLower_IsConfigurable()
        {
            var upperBlack = new[] { B(CardRank.General), B(CardRank.Advisor), B(CardRank.Elephant) };
            var lowerRed = new[] { R(CardRank.Chariot), R(CardRank.Cannon), R(CardRank.Horse) };
            Assert.True(Beats(Std, upperBlack, lowerRed));
            var separate = new RuleSet { TrioUpperBeatsLower = false };
            Assert.False(Beats(separate, upperBlack, lowerRed));
            Assert.False(Beats(separate, lowerRed, upperBlack));
        }

        [Fact]
        public void SoldierGroups_SameColorOnly_RedBeatsBlack()
        {
            var red3 = new[] { R(CardRank.Soldier, 0), R(CardRank.Soldier, 1), R(CardRank.Soldier, 2) };
            var black3 = new[] { B(CardRank.Soldier, 0), B(CardRank.Soldier, 1), B(CardRank.Soldier, 2) };
            Assert.Null(Classify(Std, red3)); // luật chuẩn: không có bộ Ba Tốt
            var house = new RuleSet { AllowSoldiers3 = true };
            Assert.Equal(ComboType.Soldiers3, Classify(house, red3)!.Type);
            Assert.True(Beats(house, red3, black3));
            Assert.Null(Classify(house, R(CardRank.Soldier, 0), R(CardRank.Soldier, 1), B(CardRank.Soldier, 0)));

            var red4 = Enumerable.Range(0, 4).Select(i => R(CardRank.Soldier, i)).ToArray();
            var black4 = Enumerable.Range(0, 4).Select(i => B(CardRank.Soldier, i)).ToArray();
            Assert.True(Beats(Std, red4, black4));

            var red5 = Enumerable.Range(0, 5).Select(i => R(CardRank.Soldier, i)).ToArray();
            Assert.Equal(ComboType.Soldiers5, Classify(Std, red5)!.Type);
            Assert.Null(Classify(new RuleSet { AllowSoldiers5 = false }, red5));
            Assert.Equal(ComboType.Soldiers4, Classify(Std, red5.Take(4).ToArray())!.Type);
        }

        [Fact]
        public void DifferentShapes_AreNotComparable()
        {
            var house = new RuleSet { AllowSoldiers3 = true };
            var soldiers3 = new[] { R(CardRank.Soldier, 0), R(CardRank.Soldier, 1), R(CardRank.Soldier, 2) };
            var lowerBlack = new[] { B(CardRank.Chariot), B(CardRank.Cannon), B(CardRank.Horse) };
            Assert.False(Beats(house, soldiers3, lowerBlack));
            Assert.False(Beats(house, lowerBlack, soldiers3));
        }

        [Fact]
        public void InvalidSizes_AreRejected()
        {
            Assert.Null(Classify(Std));
            var six = Deck.All.Where(c => c.Rank == CardRank.Soldier).Take(6).ToArray();
            Assert.Null(Classify(Std, six));
        }
    }
}
