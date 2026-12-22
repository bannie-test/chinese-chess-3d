using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.Core;

namespace DanGian.TamCuc.Bots
{
    /// <summary>Bot ngẫu nhiên (mức tập chơi, và làm đối chứng khi đo sức bot).</summary>
    public sealed class RandomTamCucBot : ITamCucBot
    {
        private readonly DeterministicRng _rng;
        public RandomTamCucBot(ulong seed) { _rng = new DeterministicRng(seed); }
        public PlayOption Choose(TamCucBotInput input) => input.LegalPlays[_rng.NextInt(input.LegalPlays.Count)];
    }

    /// <summary>Bot theo kinh nghiệm: dẫn bộ nhiều lá / lá đầu bảng, chặn rẻ nhất, úp lá rác, để dành đôi chưng.</summary>
    public sealed class HeuristicTamCucBot : ITamCucBot
    {
        private readonly DeterministicRng _rng;
        private readonly double _noise;

        /// <param name="noise">Xác suất đi ngẫu nhiên (0..1), dùng để hạ sức bot.</param>
        public HeuristicTamCucBot(ulong seed, double noise = 0)
        {
            _rng = new DeterministicRng(seed);
            _noise = noise;
        }

        public PlayOption Choose(TamCucBotInput input)
        {
            var options = input.LegalPlays;
            if (options.Count == 1) return options[0];
            var hand = input.View.Hand;
            if (input.IsLeading)
            {
                var lead = TamCucHeuristics.ChooseLead(hand, input.Rules, _rng, _noise, out bool chung);
                return TamCucHeuristics.Match(options, lead.Cards, false, chung);
            }
            var best = input.View.CurrentTrick.First(p => p.Seat == input.View.WinningSeat).Combo!;
            var f = TamCucHeuristics.ChooseFollow(hand, input.Rules, best.Type, best.Strength, best.Count, _rng, _noise);
            return TamCucHeuristics.Match(options, f.Cards, f.FaceDown, false);
        }
    }

    public sealed class MonteCarloOptions
    {
        /// <summary>Số lần đoán bài đối thủ; mỗi lần đánh thử mọi ứng viên đến hết ván.</summary>
        public int Samples { get; init; } = 120;

        /// <summary>Độ nhiễu của các ván đánh thử, giúp không quá tin vào một lối chơi.</summary>
        public double RolloutNoise { get; init; } = 0.1;

        /// <summary>Số cách úp bài (ít giá trị nhất) được xem xét.</summary>
        public int DiscardCandidates { get; init; } = 3;

        public TamCucBotUtility Utility { get; init; } = TamCucBotUtility.Default;
    }

    /// <summary>
    /// Bot Monte Carlo cho trò chơi ẩn thông tin: mỗi lượt, nhiều lần chia ngẫu nhiên các lá chưa lộ
    /// cho đối thủ (đúng số lá họ đang cầm), đánh thử từng ứng viên đến hết ván rồi chọn ứng viên có
    /// điểm trung bình cao nhất. Chỉ dựa trên <see cref="TamCucBotInput"/>, không nhìn trộm bài thật.
    /// </summary>
    public sealed class MonteCarloTamCucBot : ITamCucBot
    {
        private readonly DeterministicRng _rng;
        private readonly MonteCarloOptions _options;

        public MonteCarloTamCucBot(ulong seed, MonteCarloOptions? options = null)
        {
            _rng = new DeterministicRng(seed);
            _options = options ?? new MonteCarloOptions();
        }

        public PlayOption Choose(TamCucBotInput input)
        {
            var options = input.LegalPlays;
            if (options.Count == 1) return options[0];
            var rules = input.Rules;
            var hand = input.View.Hand;

            var candidates = options.Where(o => !o.FaceDown).ToList();
            candidates.AddRange(options.Where(o => o.FaceDown)
                .OrderBy(o => o.Cards.Sum(c => TamCucHeuristics.KeepValue(c, hand, rules)))
                .Take(_options.DiscardCandidates));
            if (candidates.Count == 1) return candidates[0];

            int me = input.Seat;
            var unseen = input.UnseenCards();
            var hidden = new[] { new List<Card>(8), new List<Card>(8), new List<Card>(8), new List<Card>(8) };
            var template = new TamCucSimulator(rules);
            var work = new TamCucSimulator(rules);
            var totals = new double[candidates.Count];

            for (int sample = 0; sample < _options.Samples; sample++)
            {
                _rng.Shuffle(unseen);
                int k = 0;
                for (int s = 0; s < 4; s++)
                {
                    hidden[s].Clear();
                    if (s == me) continue;
                    for (int i = 0; i < input.View.HandCounts[s]; i++) hidden[s].Add(unseen[k++]);
                }
                template.Init(input, hidden);
                ulong rolloutSeed = _rng.NextULong();

                for (int i = 0; i < candidates.Count; i++)
                {
                    work.CopyFrom(template);
                    Apply(work, candidates[i]);
                    // Cùng seed cho mọi ứng viên trong một lần đoán: so sánh công bằng, giảm nhiễu.
                    work.Rollout(new DeterministicRng(rolloutSeed), _options.RolloutNoise);
                    totals[i] += _options.Utility.Evaluate(me, work.Tricks, work.ChungCaller, work.ChungType, work.ChungStrength, work.LastWinner, rules);
                }
            }

            int best = 0;
            for (int i = 1; i < totals.Length; i++) if (totals[i] > totals[best]) best = i;
            return candidates[best];
        }

        private static void Apply(TamCucSimulator sim, PlayOption option)
        {
            if (option.FaceDown)
            {
                sim.Follow(FollowChoice.Hide(option.Cards.ToArray()));
                return;
            }
            var c = option.Combo!;
            var combo = new SimCombo(c.Cards.ToArray(), c.Type, c.Strength,
                c.Type == ComboType.Pair && !c.Cards[0].SameFace(c.Cards[1]));
            if (sim.PlaysInTrick == 0) sim.Lead(combo, option.CallChung);
            else sim.Follow(FollowChoice.Beat(combo));
        }
    }

    /// <summary>Tạo bot theo mức độ, chạy một lượt, và gợi ý nước đi.</summary>
    public static class TamCucBots
    {
        public static ITamCucBot Create(BotLevel level, ulong seed)
        {
            switch (level)
            {
                case BotLevel.Easy: return new HeuristicTamCucBot(seed, noise: 0.45);
                case BotLevel.Medium: return new HeuristicTamCucBot(seed, noise: 0.05);
                case BotLevel.Hard: return new MonteCarloTamCucBot(seed, new MonteCarloOptions { Samples = 150 });
                default: return new MonteCarloTamCucBot(seed, new MonteCarloOptions { Samples = 800 });
            }
        }

        /// <summary>Cho bot đi lượt hiện tại.</summary>
        public static PlayOption PlayTurn(TamCucGame game, ITamCucBot bot)
        {
            int seat = game.ToAct;
            var choice = bot.Choose(TamCucBotInput.From(game, seat));
            game.Play(seat, choice.Cards, choice.FaceDown, choice.CallChung);
            return choice;
        }

        /// <summary>Gợi ý nước đi cho người chơi. Chỉ có ở chế độ chơi đơn: trận có người thật không được trợ giúp.</summary>
        public static PlayOption Hint(TamCucGame game, int seat, ulong seed = 1)
        {
            if (!game.Mode.AllowsRuleModifiers()) throw new RuleViolationException("Chỉ có gợi ý khi chơi đơn.");
            if (game.ToAct != seat) throw new RuleViolationException("Chưa đến lượt ghế " + seat + ".");
            return Create(BotLevel.Hard, seed).Choose(TamCucBotInput.From(game, seat));
        }
    }
}
