using System.Collections.Generic;

namespace DanGian.TamCuc.Bots
{
    /// <summary>Bộ bài dạng gọn cho mô phỏng (không cấp phát Combo, không LINQ).</summary>
    public readonly struct SimCombo
    {
        public Card[] Cards { get; }
        public ComboType Type { get; }
        public int Strength { get; }
        public bool IsGeneralPair { get; }

        public SimCombo(Card[] cards, ComboType type, int strength, bool isGeneralPair = false)
        {
            Cards = cards;
            Type = type;
            Strength = strength;
            IsGeneralPair = isGeneralPair;
        }

        public int Count => Cards.Length;
    }

    /// <summary>
    /// Liệt kê nhanh mọi bộ hợp lệ trên tay (mỗi tổ hợp mặt bài một lần), dựa trên đếm theo mặt bài.
    /// Kết quả phải trùng khớp với <see cref="ComboEvaluator.ClassifyBase"/> (có test đối chiếu).
    /// </summary>
    public static class ComboEnumerator
    {
        public static int Face(CardRank rank, CardColor color) => ((int)rank - 1) * 2 + (int)color;

        public static List<SimCombo> All(IReadOnlyList<Card> hand, RuleSet rules, int count = 0)
        {
            var buckets = new List<Card>?[16];
            foreach (var c in hand) (buckets[c.FaceKey] ??= new List<Card>(5)).Add(c);
            var result = new List<SimCombo>();

            if (count == 0 || count == 1)
                for (int f = 15; f >= 0; f--)
                    if (buckets[f] != null)
                        result.Add(new SimCombo(new[] { buckets[f]![0] }, ComboType.Single, buckets[f]![0].SingleStrength));

            if (count == 0 || count == 2)
            {
                for (int f = 15; f >= 0; f--)
                    if (buckets[f] != null && buckets[f]!.Count >= 2)
                        result.Add(new SimCombo(new[] { buckets[f]![0], buckets[f]![1] }, ComboType.Pair, buckets[f]![0].SingleStrength));
                var rg = buckets[Face(CardRank.General, CardColor.Red)];
                var bg = buckets[Face(CardRank.General, CardColor.Black)];
                if (rules.AllowGeneralPair && rg != null && bg != null)
                    result.Add(new SimCombo(new[] { rg[0], bg[0] }, ComboType.Pair, ComboEvaluator.GeneralPairStrength, true));
            }

            for (int color = 1; color >= 0; color--)
            {
                var col = (CardColor)color;
                if (count == 0 || count == 3)
                {
                    var g = buckets[Face(CardRank.General, col)];
                    var a = buckets[Face(CardRank.Advisor, col)];
                    var e = buckets[Face(CardRank.Elephant, col)];
                    if (g != null && a != null && e != null)
                        result.Add(new SimCombo(new[] { g[0], a[0], e[0] }, ComboType.TrioUpper, (rules.TrioUpperBeatsLower ? 2 : 0) + color));
                    var ch = buckets[Face(CardRank.Chariot, col)];
                    var ca = buckets[Face(CardRank.Cannon, col)];
                    var h = buckets[Face(CardRank.Horse, col)];
                    if (ch != null && ca != null && h != null)
                        result.Add(new SimCombo(new[] { ch[0], ca[0], h[0] }, ComboType.TrioLower, color));
                }
                var soldiers = buckets[Face(CardRank.Soldier, col)];
                int n = soldiers?.Count ?? 0;
                if ((count == 0 || count == 3) && rules.AllowSoldiers3 && n >= 3)
                    result.Add(new SimCombo(soldiers!.GetRange(0, 3).ToArray(), ComboType.Soldiers3, color));
                if ((count == 0 || count == 4) && rules.AllowSoldiers4 && n >= 4)
                    result.Add(new SimCombo(soldiers!.GetRange(0, 4).ToArray(), ComboType.Soldiers4, color));
                if ((count == 0 || count == 5) && rules.AllowSoldiers5 && n >= 5)
                    result.Add(new SimCombo(soldiers!.GetRange(0, 5).ToArray(), ComboType.Soldiers5, color));
            }
            return result;
        }

        public static bool Beats(RuleSet rules, ComboType type, int strength, int count, ComboType bestType, int bestStrength, int bestCount) =>
            count == bestCount && ComboEvaluator.AreComparable(type, bestType, rules) && strength > bestStrength;
    }
}
