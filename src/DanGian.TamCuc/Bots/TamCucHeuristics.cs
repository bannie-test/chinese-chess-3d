using System.Collections.Generic;
using System.Linq;
using DanGian.Core;

namespace DanGian.TamCuc.Bots
{
    /// <summary>Cách theo bài: chặn bằng một bộ, hoặc úp các lá.</summary>
    public readonly struct FollowChoice
    {
        public Card[] Cards { get; }
        public bool FaceDown { get; }
        public SimCombo Combo { get; }

        private FollowChoice(Card[] cards, bool faceDown, SimCombo combo)
        {
            Cards = cards;
            FaceDown = faceDown;
            Combo = combo;
        }

        public static FollowChoice Beat(SimCombo combo) => new FollowChoice(combo.Cards, false, combo);
        public static FollowChoice Hide(Card[] cards) => new FollowChoice(cards, true, default);
    }

    /// <summary>Chiến thuật đơn giản dùng cho bot Dễ/Vừa và cho các ván đánh thử trong Monte Carlo.</summary>
    public static class TamCucHeuristics
    {
        /// <summary>Giá trị giữ lại một lá: lá mạnh, lá nằm trong đôi / bộ ba / nhóm Tốt thì đáng giữ hơn.</summary>
        public static int KeepValue(Card card, IReadOnlyList<Card> hand, RuleSet rules)
        {
            int value = card.SingleStrength;
            int sameFace = 0, sameColorSoldiers = 0;
            bool hasUpper = true, hasLower = true;
            foreach (var c in hand)
            {
                if (c.SameFace(card)) sameFace++;
                if (c.Rank == CardRank.Soldier && c.Color == card.Color) sameColorSoldiers++;
            }
            if (sameFace >= 2) value += 6;
            if (card.Rank == CardRank.Soldier && sameColorSoldiers >= 4) value += 8;
            if (card.Rank >= CardRank.Elephant)
                foreach (var r in new[] { CardRank.General, CardRank.Advisor, CardRank.Elephant })
                    hasUpper &= hand.Any(c => c.Rank == r && c.Color == card.Color);
            else hasUpper = false;
            if (card.Rank >= CardRank.Horse && card.Rank <= CardRank.Chariot)
                foreach (var r in new[] { CardRank.Chariot, CardRank.Cannon, CardRank.Horse })
                    hasLower &= hand.Any(c => c.Rank == r && c.Color == card.Color);
            else hasLower = false;
            if (hasUpper || hasLower) value += 5;
            return value;
        }

        /// <summary>Đôi yếu nhất đủ điều kiện chưng: nên để dành cho lượt chót.</summary>
        public static SimCombo? ChungReserve(IReadOnlyList<Card> hand, RuleSet rules)
        {
            if (!rules.EnableChung) return null;
            SimCombo? best = null;
            foreach (var c in ComboEnumerator.All(hand, rules, 2))
                if (TamCucGame.IsChungEligible(rules, c.Type, c.Strength, c.IsGeneralPair) && (best == null || c.Strength < best.Value.Strength))
                    best = c;
            return best;
        }

        public static SimCombo ChooseLead(IReadOnlyList<Card> hand, RuleSet rules, DeterministicRng rng, double noise, out bool callChung)
        {
            var combos = ComboEnumerator.All(hand, rules);
            callChung = false;
            foreach (var c in combos)
            {
                if (c.Count == hand.Count)
                {
                    callChung = rules.EnableChung && TamCucGame.IsChungEligible(rules, c.Type, c.Strength, c.IsGeneralPair);
                    return c;
                }
            }
            if (noise > 0 && rng.NextInt(1000) < noise * 1000) return combos[rng.NextInt(combos.Count)];

            var reserve = hand.Count > 2 ? ChungReserve(hand, rules) : null;
            bool UsesReserve(SimCombo c) => reserve != null && c.Cards.Any(x => reserve.Value.Cards.Any(r => r.SameFace(x)));

            // Bộ nhiều lá khó bị chặn: dẫn bộ nhiều lá mạnh nhất (không đụng vào đôi để dành chưng).
            SimCombo? multi = null;
            foreach (var c in combos)
                if (c.Count >= 2 && !UsesReserve(c) && (multi == null || c.Count > multi.Value.Count ||
                    (c.Count == multi.Value.Count && c.Strength > multi.Value.Strength)))
                    multi = c;
            if (multi != null) return multi.Value;

            var singles = combos.Where(c => c.Count == 1).OrderByDescending(c => c.Strength).ToList();
            var free = singles.Where(c => !UsesReserve(c)).ToList();
            if (free.Count == 0) free = singles;
            // Lá đầu bảng (Tướng, Sĩ đỏ) gần như chắc thắng: dẫn để ăn lượt. Không thì dẫn lá rác.
            return free[0].Strength >= 13 ? free[0] : free[free.Count - 1];
        }

        /// <summary>Chọn cách theo: chặn rẻ nhất nếu được, không thì úp các lá ít giá trị nhất.</summary>
        public static FollowChoice ChooseFollow(IReadOnlyList<Card> hand, RuleSet rules,
            ComboType bestType, int bestStrength, int leadCount, DeterministicRng rng, double noise)
        {
            var beating = new List<SimCombo>();
            foreach (var c in ComboEnumerator.All(hand, rules, leadCount))
                if (ComboEnumerator.Beats(rules, c.Type, c.Strength, c.Count, bestType, bestStrength, leadCount))
                    beating.Add(c);
            bool random = noise > 0 && rng.NextInt(1000) < noise * 1000;
            if (beating.Count > 0)
            {
                if (random)
                    return rng.NextInt(2) == 0
                        ? FollowChoice.Beat(beating[rng.NextInt(beating.Count)])
                        : FollowChoice.Hide(Discard(hand, rules, leadCount));
                var cheapest = beating[0];
                foreach (var c in beating) if (c.Strength < cheapest.Strength) cheapest = c;
                return FollowChoice.Beat(cheapest);
            }
            return FollowChoice.Hide(Discard(hand, rules, leadCount));
        }

        public static Card[] Discard(IReadOnlyList<Card> hand, RuleSet rules, int count) =>
            hand.OrderBy(c => KeepValue(c, hand, rules)).ThenBy(c => c.Id).Take(count).ToArray();

        /// <summary>Tìm lựa chọn hợp lệ trùng mặt bài với các lá đã chọn.</summary>
        public static PlayOption Match(IReadOnlyList<PlayOption> options, IReadOnlyList<Card> cards, bool faceDown, bool callChung)
        {
            string sig = Signature(cards);
            foreach (var o in options)
                if (o.FaceDown == faceDown && o.CallChung == callChung && Signature(o.Cards) == sig) return o;
            foreach (var o in options)
                if (o.FaceDown == faceDown && Signature(o.Cards) == sig) return o;
            return options[0];
        }

        public static string Signature(IReadOnlyList<Card> cards) =>
            string.Join(",", cards.Select(c => c.FaceKey).OrderBy(k => k));
    }
}
