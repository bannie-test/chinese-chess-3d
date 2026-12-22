using System;
using System.Collections.Generic;
using System.Linq;

namespace DanGian.TamCuc
{
    /// <summary>
    /// Nhận diện bộ bài và so sánh hai bộ theo <see cref="RuleSet"/>, sau đó cho các modifier (nếu có) chỉnh kết quả.
    /// </summary>
    public sealed class ComboEvaluator
    {
        private readonly RuleSet _rules;
        private readonly IReadOnlyList<TamCucModifier> _modifiers;

        public ComboEvaluator(RuleSet rules, IReadOnlyList<TamCucModifier>? modifiers = null)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _modifiers = modifiers ?? Array.Empty<TamCucModifier>();
        }

        public RuleSet Rules => _rules;

        public Combo? Classify(IReadOnlyList<Card> cards, PlayContext context)
        {
            Combo? result = ClassifyBase(cards, _rules);
            foreach (var m in _modifiers) result = m.Classify(cards, result, context);
            return result;
        }

        /// <summary>&gt; 0 nếu challenger chặn được best; null nếu không so sánh được.</summary>
        public int? Compare(Combo challenger, Combo best, PlayContext context)
        {
            int? result = CompareBase(challenger, best, _rules);
            foreach (var m in _modifiers) result = m.Compare(challenger, best, result, context);
            return result;
        }

        public bool Beats(Combo challenger, Combo best, PlayContext context)
        {
            if (challenger.Count != best.Count) return false;
            int? cmp = Compare(challenger, best, context);
            return cmp.HasValue && cmp.Value > 0;
        }

        /// <summary>Nhận diện theo luật gốc, không modifier.</summary>
        public static Combo? ClassifyBase(IReadOnlyList<Card> cards, RuleSet rules)
        {
            if (cards == null || cards.Count == 0) return null;
            if (cards.Select(c => c.Id).Distinct().Count() != cards.Count) return null;

            var sorted = cards.OrderByDescending(c => c.Rank).ThenByDescending(c => c.Color).ToArray();
            bool sameColor = sorted.All(c => c.Color == sorted[0].Color);
            int color = (int)sorted[0].Color;
            bool allSoldiers = sorted.All(c => c.Rank == CardRank.Soldier);

            switch (sorted.Length)
            {
                case 1:
                    return new Combo(ComboType.Single, sorted, sorted[0].SingleStrength);

                case 2:
                    if (sorted[0].SameFace(sorted[1]))
                        return new Combo(ComboType.Pair, sorted, sorted[0].SingleStrength);
                    if (rules.AllowGeneralPair && sorted[0].Rank == CardRank.General && sorted[1].Rank == CardRank.General)
                        return new Combo(ComboType.Pair, sorted, GeneralPairStrength);
                    return null;

                case 3:
                    if (!sameColor) return null;
                    if (HasRanks(sorted, CardRank.General, CardRank.Advisor, CardRank.Elephant))
                        return new Combo(ComboType.TrioUpper, sorted, (rules.TrioUpperBeatsLower ? 2 : 0) + color);
                    if (HasRanks(sorted, CardRank.Chariot, CardRank.Cannon, CardRank.Horse))
                        return new Combo(ComboType.TrioLower, sorted, color);
                    if (allSoldiers && rules.AllowSoldiers3)
                        return new Combo(ComboType.Soldiers3, sorted, color);
                    return null;

                case 4:
                    if (sameColor && allSoldiers && rules.AllowSoldiers4)
                        return new Combo(ComboType.Soldiers4, sorted, color);
                    return null;

                case 5:
                    if (sameColor && allSoldiers && rules.AllowSoldiers5)
                        return new Combo(ComboType.Soldiers5, sorted, color);
                    return null;

                default:
                    return null;
            }
        }

        /// <summary>Đôi Tướng mạnh hơn mọi đôi khác (đôi Sĩ đỏ = 13).</summary>
        public const int GeneralPairStrength = 16;

        /// <summary>So sánh theo luật gốc, không modifier.</summary>
        public static int? CompareBase(Combo challenger, Combo best, RuleSet rules)
        {
            if (challenger.Count != best.Count) return null;
            if (!AreComparable(challenger.Type, best.Type, rules)) return null;
            return challenger.Strength.CompareTo(best.Strength);
        }

        public static bool AreComparable(ComboType a, ComboType b, RuleSet rules)
        {
            if (a == b) return true;
            bool aTrio = a == ComboType.TrioUpper || a == ComboType.TrioLower;
            bool bTrio = b == ComboType.TrioUpper || b == ComboType.TrioLower;
            return aTrio && bTrio && rules.TrioUpperBeatsLower;
        }

        private static bool HasRanks(Card[] cards, params CardRank[] ranks)
        {
            if (cards.Length != ranks.Length) return false;
            var set = new HashSet<CardRank>(cards.Select(c => c.Rank));
            return set.Count == ranks.Length && ranks.All(set.Contains);
        }
    }
}
