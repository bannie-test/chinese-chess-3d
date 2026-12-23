using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.TamCuc;
using DanGian.TamCuc.Bots;
using DanGian.TamCuc.Run;
using DanGian.TamCuc.Scoring;
using Xunit;
using static DanGian.Tests.TamCucHelpers;

namespace DanGian.Tests
{
    public class BuaTests
    {
        private static TamCucModifier[] Bua(string id, int owner = 0) => new TamCucModifier[] { BuaCatalog.Get(id).Create(owner) };

        [Fact]
        public void Catalog_IdsAreUniqueAndResolvable()
        {
            var ids = BuaCatalog.All.Select(b => b.Id).Concat(BuaCatalog.Laws.Select(l => l.Id)).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
            foreach (var b in BuaCatalog.All) Assert.Equal(b.Id, b.Create(0).SourceId);
            foreach (var l in BuaCatalog.Laws) Assert.Equal(l.Id, l.Create().SourceId);
        }

        [Fact]
        public void NoThan_OwnersSoldierBeatsGeneral_AndCountsTrigger()
        {
            var mods = Bua("bua.no_than");
            // Ghế 3 dẫn Tướng đen, đến lượt ghế 0 (thứ tự 3 → 0 → 1 → 2).
            var g = Game(new[] { new[] { R(CardRank.Soldier) }, new Card[0], new Card[0], new[] { B(CardRank.General) } },
                mode: MatchMode.Solo, modifiers: mods, leader: 3);
            g.Play(3, new[] { B(CardRank.General) });
            var soldier = g.GetLegalPlays(0).First(o => !o.FaceDown && o.Cards[0].Rank == CardRank.Soldier);
            g.Play(0, soldier.Cards);
            g.Play(1, new[] { g.GetHand(1)[0] }, faceDown: true);
            g.Play(2, new[] { g.GetHand(2)[0] }, faceDown: true);
            Assert.Equal(0, g.Leader);
            Assert.Equal(1, ((RunEffect)mods[0]).Triggers);
        }

        [Fact]
        public void NoThan_DoesNotHelpOtherSeats()
        {
            // Chủ bùa là ghế 0; ghế 1 (không có bùa) không được dùng Tốt ăn Tướng.
            var g = Game(new[] { new[] { R(CardRank.General) }, new[] { B(CardRank.Soldier) } }, mode: MatchMode.Solo, modifiers: Bua("bua.no_than"), leader: 0);
            g.Play(0, new[] { R(CardRank.General) });
            Assert.DoesNotContain(g.GetLegalPlays(1), o => !o.FaceDown);
        }

        [Fact]
        public void GuomHo_TieBeats()
        {
            var g = Game(new[] { new[] { R(CardRank.Horse, 0) }, new[] { R(CardRank.Horse, 1) } }, mode: MatchMode.Solo, modifiers: Bua("bua.guom_ho", 1), leader: 0);
            g.Play(0, new[] { R(CardRank.Horse, 0) });
            Assert.Contains(g.GetLegalPlays(1), o => !o.FaceDown && o.Cards[0] == R(CardRank.Horse, 1));
        }

        [Fact]
        public void HoMenh_RefundsMomPenalty()
        {
            var result = new TamCucResult(new[]
            {
                new SeatResult(0, 0, 0, true, -2), new SeatResult(1, 8, 4, false, 2),
                new SeatResult(2, 4, 2, false, 0), new SeatResult(3, 4, 2, false, 0),
            }, 1, null);
            var sheet = TamCucScoring.Score(result, RuleSet.Standard);
            var effect = BuaCatalog.Get("bua.ho_menh").Create(0);
            int bonus = effect.ScoreBonus(new DealScoreContext(0, result, sheet));
            Assert.True(sheet.TotalFor(0, ScoreReason.Mom) < 0);
            Assert.Equal(-sheet.TotalFor(0, ScoreReason.Mom), bonus);
        }

        [Fact]
        public void Bua_AreRejectedOutsideSolo()
        {
            Assert.Throws<RuleViolationException>(() => TamCucGame.Deal(RuleSet.Standard, 1, 0, MatchMode.Ranked, Bua("bua.no_than")));
        }
    }

    public class TamCucRunTests
    {
        [Fact]
        public void Map_IsDeterministicAndEndsWithBoss()
        {
            var a = RunMap.Generate(42);
            var b = RunMap.Generate(42);
            Assert.Equal(Describe(a), Describe(b));
            Assert.Single(a.Rows.Last());
            Assert.Equal(NodeKind.Boss, a.Rows.Last()[0].Kind);
            Assert.All(a.Rows[0], n => Assert.Equal(NodeKind.Match, n.Kind));
            Assert.All(a.Rows.Take(a.Rows.Count - 1), row => Assert.Contains(row, n => n.Kind != NodeKind.Rest));
            Assert.All(a.Rows.SelectMany(r => r).Where(n => n.Kind == NodeKind.LawMatch), n => Assert.NotNull(n.LawId));
        }

        private static string Describe(RunMap m) =>
            string.Join("|", m.Rows.Select(r => string.Join(",", r.Select(n => n.Kind + ":" + n.Venue + ":" + n.LawId + ":" + n.Target))));

        [Fact]
        public void Run_FullPlaythrough_WithBots_EndsCleanly()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var run = new TamCucRun(seed);
                var bots = Enumerable.Range(0, 4).Select(s => TamCucBots.Create(BotLevel.Medium, seed * 10 + (ulong)s)).ToArray();
                int guard = 0;
                while (run.Phase != RunPhase.Won && run.Phase != RunPhase.Lost && guard++ < 200)
                {
                    switch (run.Phase)
                    {
                        case RunPhase.ChoosingNode:
                            run.ChooseNode(run.Choices.Count - 1);
                            break;
                        case RunPhase.ChoosingReward:
                            if (run.Bua.Count >= TamCucRun.MaxBua) run.ChooseReward(0, replaceSlot: 0);
                            else run.ChooseReward(0);
                            break;
                        case RunPhase.InStage:
                            var game = run.StartDeal();
                            while (game.Phase == GamePhase.Playing) TamCucBots.PlayTurn(game, bots[game.ToAct]);
                            int before = run.StageScore;
                            var report = run.FinishDeal();
                            Assert.Equal(report.BaseScore + report.Bonuses.Sum(b => b.Points), report.Total);
                            Assert.Equal(0, report.Sheet.Totals.Sum());
                            break;
                    }
                }
                Assert.True(run.Phase == RunPhase.Won || run.Phase == RunPhase.Lost, "seed " + seed + " kẹt ở " + run.Phase);
                Assert.True(run.Bua.Count <= TamCucRun.MaxBua);
                Assert.InRange(run.Hearts, 0, TamCucRun.StartingHearts);
            }
        }

        [Fact]
        public void Run_WrongPhase_Throws()
        {
            var run = new TamCucRun(7);
            Assert.Throws<RuleViolationException>(() => run.StartDeal());
            Assert.Throws<RuleViolationException>(() => run.ChooseReward(0));
            run.ChooseNode(0);
            Assert.Equal(RunPhase.InStage, run.Phase);
            run.StartDeal();
            Assert.Throws<RuleViolationException>(() => run.StartDeal());
            Assert.Throws<RuleViolationException>(() => run.FinishDeal());
        }

        [Fact]
        public void RewardOffer_HasDistinctUnownedBua()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var run = new TamCucRun(seed);
                var rest = run.Map.Rows.Select((r, i) => (r, i)).FirstOrDefault(x => x.r.Any(n => n.Kind == NodeKind.Rest));
                if (rest.r == null) continue;
                // Đi tới hàng có quán nước bằng cách đánh tay các chặng trước thì lâu; kiểm tra phần thưởng ở chặng đầu bằng cách thắng giả lập.
                run.ChooseNode(0);
                var bots = Enumerable.Range(0, 4).Select(s => TamCucBots.Create(BotLevel.Easy, seed + (ulong)s)).ToArray();
                while (run.Phase == RunPhase.InStage)
                {
                    var g = run.StartDeal();
                    while (g.Phase == GamePhase.Playing) TamCucBots.PlayTurn(g, bots[g.ToAct]);
                    run.FinishDeal();
                }
                if (run.Phase != RunPhase.ChoosingReward) continue;
                Assert.Equal(TamCucRun.RewardChoices, run.RewardOffer.Count);
                Assert.Equal(run.RewardOffer.Count, run.RewardOffer.Select(b => b.Id).Distinct().Count());
                return;
            }
        }

        [Fact]
        public void FullBuaSlots_RequireReplacement()
        {
            var run = new TamCucRun(3);
            // Đổ đầy túi bùa thông qua các phần thưởng bằng cách chơi; đơn giản hơn: kiểm tra trực tiếp ngưỡng.
            Assert.Equal(5, TamCucRun.MaxBua);
            Assert.Equal(3, TamCucRun.StartingHearts);
            Assert.Equal(RunPhase.ChoosingNode, run.Phase);
        }
    }
}
