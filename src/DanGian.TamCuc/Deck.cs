using System;
using System.Collections.Generic;

namespace DanGian.TamCuc
{
    /// <summary>
    /// Bộ bài Tam cúc 32 lá: mỗi màu có 1 Tướng, 2 Sĩ, 2 Tượng, 2 Xe, 2 Pháo, 2 Mã, 5 Tốt.
    /// Id 0..15 là màu đỏ, 16..31 là màu đen.
    /// </summary>
    public static class Deck
    {
        public const int Size = 32;

        private static readonly Card[] Cards = Build();

        public static IReadOnlyList<Card> All => Cards;

        public static int CopiesOf(CardRank rank)
        {
            switch (rank)
            {
                case CardRank.General: return 1;
                case CardRank.Soldier: return 5;
                default: return 2;
            }
        }

        private static Card[] Build()
        {
            var list = new List<Card>(Size);
            byte id = 0;
            foreach (var color in new[] { CardColor.Red, CardColor.Black })
            {
                for (int r = (int)CardRank.General; r >= (int)CardRank.Soldier; r--)
                {
                    var rank = (CardRank)r;
                    for (int i = 0; i < CopiesOf(rank); i++)
                    {
                        list.Add(new Card(id++, rank, color));
                    }
                }
            }
            return list.ToArray();
        }

        public static Card Get(int id)
        {
            if (id < 0 || id >= Size) throw new ArgumentOutOfRangeException(nameof(id));
            return Cards[id];
        }

        /// <summary>Lấy lá thứ <paramref name="copy"/> (0-based) của một mặt bài.</summary>
        public static Card Find(CardRank rank, CardColor color, int copy = 0)
        {
            int seen = 0;
            foreach (var c in Cards)
            {
                if (c.Rank == rank && c.Color == color)
                {
                    if (seen == copy) return c;
                    seen++;
                }
            }
            throw new ArgumentOutOfRangeException(nameof(copy), "Bộ bài không có đủ số lá " + Card.RankName(rank));
        }
    }
}
