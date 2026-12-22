using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.TamCuc;
using DanGian.TamCuc.Bots;
using Xunit;

namespace DanGian.Tests
{
    public class TamCucBotTests
    {
        [Fact]
        public void ComboEnumerator_MatchesRuleEngine_ForRandomHands()
        {
            var variants = new[]
            {
                RuleSet.Standard,
                new RuleSet { AllowGeneralPair = true, AllowSoldiers3 = true },
                new RuleSet { TrioUpperBeatsLower = false, AllowSoldiers5 = false },
            };
            for (ulong seed = 1; seed <= 300; seed++)
            {
                var game = TamCucGame.Deal(RuleSet.Standard, seed);
                foreach (var rules in variants)
                {
                    var hand = game.GetHand((int)(seed % 4)).Take(2 + (int)(seed % 7)).ToList();
                    var fast = new HashSet<string>(ComboEnumerator.All(hand, rules)
                        .Select(c => TamCucHeuristics.Signature(c.Cards) + "|" + c.Type + "|" + c.Strength));
                    var slow = new HashSet<string>();
                    for (int mask = 1; mask < (1 << hand.Count); mask++)
                    {
                        var subset = hand.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
                        var combo = ComboEvaluator.ClassifyBase(subset, rules);
                        if (combo != null) slow.Add(TamCucHeuristics.Signature(subset) + "|" + combo.Type + "|" + combo.Strength);
                    }
                    Assert.Equal(slow.OrderBy(x => x), fast.OrderBy(x => x));
                }
            }
        }

        [Fact]
        public void BotInput_OnlyContainsWhatTheSeatMaySee()
        {
            var g = TamCucGame.Deal(RuleSet.Standard, 5);
            var rng = new DeterministicRng(3);
            while (g.TrickIndex < 3) RandomBot.PlayTurn(g, rng);
            int seat = g.ToAct;
            var input = TamCucBotInput.From(g, seat);

            foreach (var e in input.Events.OfType<CardsPlayedEvent>())
                if (e.FaceDown && e.Seat != seat) Assert.Null(e.Cards);

            var unseen = input.UnseenCards();
            Assert.DoesNotContain(unseen, c => g.GetHand(seat).Contains(c));
            for (int s = 0; s < 4; s++)
                if (s != seat) Assert.All(g.GetHand(s), c => Assert.Contains(c, unseen)); // bài người khác: bot chỉ biết là "chưa thấy"
            int faceDownByOthers = g.Events.OfType<CardsPlayedEvent>().Where(e => e.FaceDown && e.Seat != seat).Sum(e => e.CardCount);
            int othersInHand = Enumerable.Range(0, 4).Where(s => s != seat).Sum(s => g.GetHand(s).Count);
            Assert.Equal(othersInHand + faceDownByOthers, unseen.Count);
        }

        [Fact]
        public void AllLevels_PlayCompleteLegalGames()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var g = TamCucGame.Deal(RuleSet.Standard, seed, (int)(seed % 4));
                var bots = new[]
                {
                    TamCucBots.Create(BotLevel.Easy, seed), TamCucBots.Create(BotLevel.Medium, seed),
                    TamCucBots.Create(BotLevel.Hard, seed), seed <= 2 ? TamCucBots.Create(BotLevel.Expert, seed) : new RandomTamCucBot(seed),
                };
                while (g.Phase == GamePhase.Playing) TamCucBots.PlayTurn(g, bots[g.ToAct]);
                Assert.Equal(32, g.Result!.Seats.Sum(s => s.CapturedCards));
            }
        }

        private static double[] AverageUtility(System.Func<int, ulong, ITamCucBot> make, int games)
        {
            var sum = new double[4];
            for (int i = 0; i < games; i++)
            {
                var g = TamCucGame.Deal(RuleSet.Standard, (ulong)(500 + i), i % 4);
                var bots = Enumerable.Range(0, 4).Select(s => make(s, (ulong)(i * 10 + s + 1))).ToArray();
                while (g.Phase == GamePhase.Playing) TamCucBots.PlayTurn(g, bots[g.ToAct]);
                for (int s = 0; s < 4; s++) sum[s] += TamCucBotUtility.Default.Evaluate(s, g.Result!, RuleSet.Standard);
            }
            return sum.Select(x => x / games).ToArray();
        }

        [Fact]
        public void Heuristic_ClearlyBeatsRandom()
        {
            var r = AverageUtility((s, seed) => s == 0 ? new HeuristicTamCucBot(seed) : new RandomTamCucBot(seed), 150);
            Assert.True(r[0] > r.Skip(1).Average() + 2, "heuristic " + r[0] + " vs random " + r.Skip(1).Average());
        }

        [Fact]
        public void MonteCarlo_BeatsHeuristic()
        {
            var r = AverageUtility((s, seed) => s == 0
                ? new MonteCarloTamCucBot(seed, new MonteCarloOptions { Samples = 40 })
                : (ITamCucBot)new HeuristicTamCucBot(seed), 120);
            Assert.True(r[0] > r.Skip(1).Average() + 0.5, "monte carlo " + r[0] + " vs heuristic " + r.Skip(1).Average());
        }

        [Fact]
        public void MonteCarlo_IsDeterministicPerSeed()
        {
            var g = TamCucGame.Deal(RuleSet.Standard, 77);
            var input = TamCucBotInput.From(g, 0);
            var a = new MonteCarloTamCucBot(9, new MonteCarloOptions { Samples = 30 }).Choose(input);
            var b = new MonteCarloTamCucBot(9, new MonteCarloOptions { Samples = 30 }).Choose(input);
            Assert.Equal(TamCucHeuristics.Signature(a.Cards), TamCucHeuristics.Signature(b.Cards));
            Assert.Equal(a.FaceDown, b.FaceDown);
        }

        [Fact]
        public void MonteCarlo_CallsChung_WithAPairThatIsLikelyToHold()
        {
            var g = TamCucChungTests.PlayToLastTrick(TamCucChungTests.StrongSingles, TamCucChungTests.BlackSoldierPair);
            var choice = TamCucBots.Create(BotLevel.Hard, 1).Choose(TamCucBotInput.From(g, 0));
            Assert.True(choice.CallChung);
        }

        [Fact]
        public void Hint_OnlyInSoloMode()
        {
            var casual = TamCucGame.Deal(RuleSet.Standard, 3);
            Assert.Throws<RuleViolationException>(() => TamCucBots.Hint(casual, 0));
            var solo = TamCucGame.Deal(RuleSet.Standard, 3, mode: MatchMode.Solo);
            var hint = TamCucBots.Hint(solo, 0);
            Assert.Contains(solo.GetLegalPlays(0), o => TamCucHeuristics.Signature(o.Cards) == TamCucHeuristics.Signature(hint.Cards));
        }
    }
}
