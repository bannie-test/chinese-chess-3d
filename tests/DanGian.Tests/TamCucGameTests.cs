using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.TamCuc;
using Xunit;
using static DanGian.Tests.TamCucHelpers;

namespace DanGian.Tests
{
    public class TamCucGameTests
    {
        private static TamCucGame StandardTrickSetup(RuleSet? rules = null) => Game(new[]
        {
            new[] { B(CardRank.Horse) },
            new[] { R(CardRank.Chariot) },
            new[] { B(CardRank.Soldier, 0) },
            new[] { R(CardRank.Advisor) },
        }, rules);

        [Fact]
        public void Trick_HighestFaceUpWins_CapturesAllCards_AndLeadsNext()
        {
            var g = StandardTrickSetup();
            g.Play(0, new[] { B(CardRank.Horse) });
            g.Play(1, new[] { R(CardRank.Chariot) });
            g.Play(2, new[] { B(CardRank.Soldier, 0) }, faceDown: true);
            g.Play(3, new[] { R(CardRank.Advisor) });

            var view = g.GetView(3);
            Assert.Equal(new[] { 0, 0, 0, 4 }, view.CapturedCounts);
            Assert.Equal(3, g.Leader);
            Assert.Equal(3, g.ToAct);
            Assert.Equal(1, g.TrickIndex);
            Assert.All(view.HandCounts, c => Assert.Equal(7, c));
            var won = g.Events.OfType<TrickWonEvent>().Single();
            Assert.Equal(3, won.WinnerSeat);
            Assert.Equal(ComboType.Single, won.WinningCombo.Type);
        }

        [Fact]
        public void IllegalActions_Throw_AndDoNotChangeState()
        {
            var g = StandardTrickSetup();
            Assert.Throws<RuleViolationException>(() => g.Play(1, new[] { R(CardRank.Chariot) }));          // sai lượt
            Assert.Throws<RuleViolationException>(() => g.Play(0, new[] { R(CardRank.Chariot) }));          // không có trên tay
            Assert.Throws<RuleViolationException>(() => g.Play(0, new[] { B(CardRank.Horse) }, true));      // dẫn mà úp
            var badPair = g.GetHand(0).Where(c => c != B(CardRank.Horse)).Take(1).Concat(new[] { B(CardRank.Horse) }).ToArray();
            if (ComboEvaluator.ClassifyBase(badPair, RuleSet.Standard) == null)
                Assert.Throws<RuleViolationException>(() => g.Play(0, badPair));                             // bộ không hợp lệ

            g.Play(0, new[] { B(CardRank.Horse) });
            var two = g.GetHand(1).Take(2).ToArray();
            Assert.Throws<RuleViolationException>(() => g.Play(1, two, true));                               // sai số lá
            var weak = g.GetHand(2).First(c => c == B(CardRank.Soldier, 0));
            g.Play(1, new[] { R(CardRank.Chariot) });
            Assert.Throws<RuleViolationException>(() => g.Play(2, new[] { weak }));                          // ngửa mà không chặn được
            Assert.Equal(2, g.ToAct);
            Assert.Equal(8, g.GetHand(2).Count);
        }

        [Fact]
        public void MustBeatIfPossible_ForbidsHidingABeatingCard()
        {
            var g = StandardTrickSetup(new RuleSet { MustBeatIfPossible = true });
            g.Play(0, new[] { B(CardRank.Horse) });
            Assert.Throws<RuleViolationException>(() => g.Play(1, new[] { g.GetHand(1).First() }, true));
            Assert.All(g.GetLegalPlays(1), o => Assert.False(o.FaceDown));
        }

        [Fact]
        public void LegalPlays_AreDeduplicatedByFace_AndAllPlayable()
        {
            var g = TamCucGame.Deal(RuleSet.Standard, seed: 42);
            var opts = g.GetLegalPlays(0);
            Assert.NotEmpty(opts);
            var signatures = opts.Select(o => string.Join(",", o.Cards.Select(c => c.FaceKey).OrderBy(x => x))).ToList();
            Assert.Equal(signatures.Count, signatures.Distinct().Count());
            Assert.Empty(g.GetLegalPlays(1));
        }

        [Fact]
        public void View_HidesOtherPlayersFaceDownCards_AndEventsAreRedacted()
        {
            var g = StandardTrickSetup();
            g.Play(0, new[] { B(CardRank.Horse) });
            g.Play(1, new[] { R(CardRank.Chariot) });
            g.Play(2, new[] { B(CardRank.Soldier, 0) }, faceDown: true);

            var mine = g.GetView(2).CurrentTrick.Single(p => p.Seat == 2);
            var theirs = g.GetView(0).CurrentTrick.Single(p => p.Seat == 2);
            Assert.NotNull(mine.Cards);
            Assert.Null(theirs.Cards);
            Assert.Equal(1, theirs.CardCount);
            Assert.Empty(g.GetView(-1).Hand);
            Assert.Equal(7, g.GetView(0).Hand.Count);

            var redacted = g.GetEventsFor(0).OfType<CardsPlayedEvent>().Single(e => e.Seat == 2);
            Assert.Null(redacted.Cards);
            var own = g.GetEventsFor(2).OfType<CardsPlayedEvent>().Single(e => e.Seat == 2);
            Assert.NotNull(own.Cards);
            Assert.NotNull(g.GetEventsFor(0).OfType<CardsPlayedEvent>().Single(e => e.Seat == 1).Cards);
        }

        [Fact]
        public void Chung_OnlyBeforeFirstCard()
        {
            var g = StandardTrickSetup();
            g.DeclareChung(2);
            Assert.Throws<RuleViolationException>(() => g.DeclareChung(2));
            g.Play(0, new[] { B(CardRank.Horse) });
            Assert.Throws<RuleViolationException>(() => g.DeclareChung(1));
            Assert.True(g.GetView(0).ChungDeclared[2]);

            var off = StandardTrickSetup(new RuleSet { EnableChung = false });
            Assert.Throws<RuleViolationException>(() => off.DeclareChung(0));
        }

        [Fact]
        public void Deal_IsDeterministicPerSeed()
        {
            var a = TamCucGame.Deal(RuleSet.Standard, 7);
            var b = TamCucGame.Deal(RuleSet.Standard, 7);
            var c = TamCucGame.Deal(RuleSet.Standard, 8);
            for (int s = 0; s < 4; s++) Assert.Equal(a.GetHand(s), b.GetHand(s));
            Assert.NotEqual(a.GetHand(0), c.GetHand(0));
        }

        [Fact]
        public void InvalidHands_AreRejected()
        {
            var dup = Enumerable.Range(0, 4).Select(_ => (IReadOnlyList<Card>)Deck.All.Take(8).ToArray()).ToList();
            Assert.Throws<ArgumentException>(() => new TamCucGame(RuleSet.Standard, dup));
            var tooFew = Enumerable.Range(0, 4).Select(s => (IReadOnlyList<Card>)Deck.All.Skip(s * 7).Take(7).ToArray()).ToList();
            Assert.Throws<ArgumentException>(() => new TamCucGame(RuleSet.Standard, tooFew));
        }

        [Fact]
        public void RandomGames_SatisfyInvariants_AndReplayDeterministically()
        {
            for (ulong seed = 1; seed <= 2000; seed++)
            {
                var g = PlaySimulated(seed, out var signature);
                Assert.Equal(GamePhase.Finished, g.Phase);
                var r = g.Result!;
                Assert.Equal(32, r.Seats.Sum(s => s.CapturedCards));
                Assert.Equal(g.TrickIndex, r.Seats.Sum(s => s.TricksWon));
                Assert.All(Enumerable.Range(0, 4), s => Assert.Empty(g.GetHand(s)));
                foreach (var s in r.Seats)
                {
                    Assert.Equal(s.CapturedCards >= RuleSet.Standard.MinCapturedCardsToSurvive, s.Survived);
                    Assert.Equal(s.Seat == 0, s.DeclaredChung);
                    Assert.Equal(s.Seat == 0 && r.LastTrickWinner == 0, s.ChungSucceeded);
                }
                Assert.Equal(r.LastTrickWinner, g.Events.OfType<TrickWonEvent>().Last().WinnerSeat);
                Assert.True(g.Events.OfType<TrickWonEvent>().Last().IsLastTrick);
                Assert.Equal(Enumerable.Range(0, g.Events.Count), g.Events.Select(e => e.Sequence));

                if (seed % 100 == 0)
                {
                    PlaySimulated(seed, out var again);
                    Assert.Equal(signature, again);
                }
            }
        }

        private static TamCucGame PlaySimulated(ulong seed, out string signature)
        {
            var g = TamCucGame.Deal(RuleSet.Standard, seed, firstLeader: (int)(seed % 4));
            g.DeclareChung(0);
            var rng = new DeterministicRng(seed * 31 + 1);
            int guard = 0;
            while (g.Phase == GamePhase.Playing)
            {
                RandomBot.PlayTurn(g, rng);
                Assert.True(++guard < 100);
            }
            signature = string.Join("|", g.Events.OfType<CardsPlayedEvent>()
                .Select(e => e.Seat + ":" + string.Join(",", e.Cards!.Select(c => c.Id)) + (e.FaceDown ? "D" : "U")));
            return g;
        }
    }

    public class TamCucModifierTests
    {
        /// <summary>Bùa mẫu "Nỏ Thần": với ghế sở hữu, một lá Tốt đen đánh lẻ chặn được mọi lá lẻ.</summary>
        private sealed class NoThan : TamCucModifier
        {
            private readonly int _owner;
            public int TricksWonByOwner;
            public NoThan(int owner) { _owner = owner; }
            public override string Id => "bua.no_than";

            public override int? Compare(Combo challenger, Combo best, int? current, PlayContext context)
            {
                if (context.Seat == _owner && challenger.Type == ComboType.Single && best.Type == ComboType.Single &&
                    challenger.Cards[0].Rank == CardRank.Soldier && challenger.Cards[0].Color == CardColor.Black)
                    return 1;
                return current;
            }

            public override void OnTrickWon(TrickWonContext context)
            {
                if (context.WinnerSeat == _owner) TricksWonByOwner++;
            }
        }

        [Theory]
        [InlineData(MatchMode.Casual)]
        [InlineData(MatchMode.Ranked)]
        public void Modifiers_AreRejectedInMatchesWithRealPlayers(MatchMode mode)
        {
            Assert.Throws<RuleViolationException>(() =>
                TamCucGame.Deal(RuleSet.Standard, 1, 0, mode, new TamCucModifier[] { new NoThan(0) }));
        }

        [Fact]
        public void SoloModifier_ChangesComparison_AndReceivesHooks()
        {
            var bua = new NoThan(1);
            var g = Game(new[]
            {
                new[] { R(CardRank.General) },
                new[] { B(CardRank.Soldier, 0) },
            }, mode: MatchMode.Solo, modifiers: new TamCucModifier[] { bua });

            g.Play(0, new[] { R(CardRank.General) });
            g.Play(1, new[] { B(CardRank.Soldier, 0) });
            g.Play(2, new[] { g.GetHand(2).First() }, true);
            g.Play(3, new[] { g.GetHand(3).First() }, true);
            Assert.Equal(1, g.Leader);
            Assert.Equal(1, bua.TricksWonByOwner);
        }
    }
}
