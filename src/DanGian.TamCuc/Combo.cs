using System;
using System.Collections.Generic;
using System.Linq;

namespace DanGian.TamCuc
{
    public enum ComboType
    {
        /// <summary>Đánh lẻ 1 lá.</summary>
        Single,
        /// <summary>Đôi: 2 lá cùng mặt, hoặc đôi Tướng ông + Tướng bà (nếu luật cho phép).</summary>
        Pair,
        /// <summary>Bộ ba trên: Tướng – Sĩ – Tượng cùng màu.</summary>
        TrioUpper,
        /// <summary>Bộ ba dưới: Xe – Pháo – Mã cùng màu.</summary>
        TrioLower,
        /// <summary>3 Tốt cùng màu.</summary>
        Soldiers3,
        /// <summary>Tứ tử: 4 Tốt cùng màu.</summary>
        Soldiers4,
        /// <summary>Ngũ tử: 5 Tốt cùng màu.</summary>
        Soldiers5,
    }

    /// <summary>
    /// Một bộ bài hợp lệ. <see cref="Strength"/> chỉ so sánh được giữa các bộ cùng nhóm
    /// (xem <see cref="ComboEvaluator.Compare"/>).
    /// </summary>
    public sealed class Combo
    {
        public ComboType Type { get; }
        public IReadOnlyList<Card> Cards { get; }
        public int Strength { get; }

        public Combo(ComboType type, IReadOnlyList<Card> cards, int strength)
        {
            Type = type;
            Cards = cards.ToArray();
            Strength = strength;
        }

        public int Count => Cards.Count;

        public string DisplayName
        {
            get
            {
                switch (Type)
                {
                    case ComboType.Single: return "Lẻ " + Cards[0].DisplayName;
                    case ComboType.Pair:
                        return Cards[0].Rank == CardRank.General && !Cards[0].SameFace(Cards[1])
                            ? "Đôi Tướng"
                            : "Đôi " + Cards[0].DisplayName;
                    case ComboType.TrioUpper: return "Tướng – Sĩ – Tượng " + ColorName;
                    case ComboType.TrioLower: return "Xe – Pháo – Mã " + ColorName;
                    case ComboType.Soldiers3: return "Ba Tốt " + ColorName;
                    case ComboType.Soldiers4: return "Tứ tử " + ColorName;
                    case ComboType.Soldiers5: return "Ngũ tử " + ColorName;
                    default: return Type.ToString();
                }
            }
        }

        private string ColorName => Cards[0].Color == CardColor.Red ? "đỏ" : "đen";

        public override string ToString() => DisplayName + " (" + Strength + ")";
    }
}
