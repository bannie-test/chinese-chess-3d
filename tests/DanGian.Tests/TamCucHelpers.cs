using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.TamCuc;

namespace DanGian.Tests
{
    internal static class TamCucHelpers
    {
        public static Card R(CardRank rank, int copy = 0) => Deck.Find(rank, CardColor.Red, copy);
        public static Card B(CardRank rank, int copy = 0) => Deck.Find(rank, CardColor.Black, copy);

        public static Combo? Classify(RuleSet rules, params Card[] cards) => ComboEvaluator.ClassifyBase(cards, rules);

        public static bool Beats(RuleSet rules, Card[] challenger, Card[] best)
        {
            var ev = new ComboEvaluator(rules);
            var ctx = new PlayContext(0, 0, false);
            var a = ev.Classify(challenger, ctx);
            var b = ev.Classify(best, ctx);
            return a != null && b != null && ev.Beats(a, b, ctx);
        }

        /// <summary>Tạo ván với một số lá cố định cho từng ghế; phần còn lại lấp bằng các lá chưa dùng.</summary>
        public static TamCucGame Game(Card[][] fixedCards, RuleSet? rules = null, MatchMode mode = MatchMode.Casual,
            IReadOnlyList<TamCucModifier>? modifiers = null, int leader = 0)
        {
            var used = new HashSet<int>(fixedCards.SelectMany(h => h).Select(c => (int)c.Id));
            var pool = new Queue<Card>(Deck.All.Where(c => !used.Contains(c.Id)));
            var hands = new List<IReadOnlyList<Card>>();
            for (int s = 0; s < 4; s++)
            {
                var hand = (s < fixedCards.Length ? fixedCards[s] : new Card[0]).ToList();
                while (hand.Count < 8) hand.Add(pool.Dequeue());
                hands.Add(hand);
            }
            return new TamCucGame(rules ?? RuleSet.Standard, hands, leader, mode, modifiers);
        }
    }
}
