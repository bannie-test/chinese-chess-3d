using System.Collections.Generic;
using DanGian.Core;

namespace DanGian.TamCuc.Bots
{
    /// <summary>
    /// Bộ mô phỏng ván Tam cúc gọn nhẹ cho bot đánh thử hàng nghìn lần (không phát sự kiện, ít cấp phát).
    /// Chạy theo luật gốc trong <see cref="RuleSet"/>; không áp dụng modifier roguelike.
    /// </summary>
    internal sealed class TamCucSimulator
    {
        private readonly RuleSet _rules;
        public readonly List<Card>[] Hands = { new List<Card>(8), new List<Card>(8), new List<Card>(8), new List<Card>(8) };
        public readonly int[] Tricks = new int[4];
        public int ToAct, TrickIndex, PlaysInTrick, LeadCount, BestSeat = -1, BestStrength;
        public ComboType BestType;
        public int ChungCaller = -1, LastWinner = -1, ChungStrength;
        public ComboType ChungType;
        public bool Finished;

        public TamCucSimulator(RuleSet rules) { _rules = rules; }

        public void Init(TamCucBotInput input, List<Card>[] hiddenHands)
        {
            var v = input.View;
            for (int s = 0; s < 4; s++)
            {
                Hands[s].Clear();
                Hands[s].AddRange(s == input.Seat ? v.Hand : hiddenHands[s]);
                Tricks[s] = v.TricksWon[s];
            }
            ToAct = v.ToAct;
            TrickIndex = v.TrickIndex;
            PlaysInTrick = v.CurrentTrick.Count;
            LeadCount = PlaysInTrick > 0 ? v.CurrentTrick[0].CardCount : 0;
            BestSeat = v.WinningSeat;
            if (BestSeat >= 0)
            {
                foreach (var p in v.CurrentTrick)
                    if (p.Seat == BestSeat && p.Combo != null) { BestType = p.Combo.Type; BestStrength = p.Combo.Strength; }
            }
            ChungCaller = v.ChungCaller;
            if (ChungCaller >= 0 && v.CurrentTrick.Count > 0 && v.CurrentTrick[0].Combo != null)
            {
                ChungType = v.CurrentTrick[0].Combo!.Type;
                ChungStrength = v.CurrentTrick[0].Combo!.Strength;
            }
            LastWinner = -1;
            Finished = v.Phase == GamePhase.Finished;
        }

        public void CopyFrom(TamCucSimulator o)
        {
            for (int s = 0; s < 4; s++)
            {
                Hands[s].Clear();
                Hands[s].AddRange(o.Hands[s]);
                Tricks[s] = o.Tricks[s];
            }
            ToAct = o.ToAct; TrickIndex = o.TrickIndex; PlaysInTrick = o.PlaysInTrick; LeadCount = o.LeadCount;
            BestSeat = o.BestSeat; BestStrength = o.BestStrength; BestType = o.BestType;
            ChungCaller = o.ChungCaller; ChungType = o.ChungType; ChungStrength = o.ChungStrength; LastWinner = o.LastWinner; Finished = o.Finished;
        }

        public void Lead(SimCombo combo, bool callChung)
        {
            Remove(combo.Cards);
            LeadCount = combo.Count;
            BestSeat = ToAct;
            BestType = combo.Type;
            BestStrength = combo.Strength;
            if (callChung)
            {
                ChungCaller = ToAct;
                ChungType = combo.Type;
                ChungStrength = combo.Strength;
            }
            Advance();
        }

        public void Follow(FollowChoice choice)
        {
            Remove(choice.Cards);
            if (!choice.FaceDown)
            {
                BestSeat = ToAct;
                BestType = choice.Combo.Type;
                BestStrength = choice.Combo.Strength;
            }
            Advance();
        }

        private void Remove(Card[] cards)
        {
            var hand = Hands[ToAct];
            foreach (var c in cards) hand.Remove(c);
        }

        private void Advance()
        {
            PlaysInTrick++;
            if (PlaysInTrick < 4)
            {
                ToAct = (ToAct + 1) & 3;
                return;
            }
            Tricks[BestSeat]++;
            ToAct = BestSeat;
            TrickIndex++;
            PlaysInTrick = 0;
            LeadCount = 0;
            if (Hands[0].Count == 0)
            {
                Finished = true;
                LastWinner = BestSeat;
            }
            BestSeat = -1;
        }

        /// <summary>Đánh nốt ván bằng heuristic có nhiễu.</summary>
        public void Rollout(DeterministicRng rng, double noise)
        {
            while (!Finished)
            {
                var hand = Hands[ToAct];
                if (PlaysInTrick == 0)
                {
                    var combo = TamCucHeuristics.ChooseLead(hand, _rules, rng, noise, out bool chung);
                    Lead(combo, chung);
                }
                else
                {
                    Follow(TamCucHeuristics.ChooseFollow(hand, _rules, BestType, BestStrength, LeadCount, rng, noise));
                }
            }
        }
    }
}
