using System;

namespace DanGian.TamCuc
{
    public enum CardColor : byte
    {
        /// <summary>Đen.</summary>
        Black = 0,
        /// <summary>Đỏ. Cùng bậc thì đỏ thắng đen.</summary>
        Red = 1,
    }

    /// <summary>Bậc lá bài, số càng lớn càng mạnh.</summary>
    public enum CardRank : byte
    {
        /// <summary>Tốt.</summary>
        Soldier = 1,
        /// <summary>Mã.</summary>
        Horse = 2,
        /// <summary>Pháo.</summary>
        Cannon = 3,
        /// <summary>Xe.</summary>
        Chariot = 4,
        /// <summary>Tượng.</summary>
        Elephant = 5,
        /// <summary>Sĩ.</summary>
        Advisor = 6,
        /// <summary>Tướng (Tướng ông = đỏ, Tướng bà = đen).</summary>
        General = 7,
    }

    /// <summary>
    /// Một lá bài Tam cúc. Mỗi lá có <see cref="Id"/> riêng (0..31) để theo dõi lá vật lý,
    /// dù hai lá cùng mặt (ví dụ 2 Sĩ đỏ) hoàn toàn tương đương về luật.
    /// Chỉ lấy lá bài qua <see cref="Deck"/>, không tự tạo.
    /// </summary>
    public readonly struct Card : IEquatable<Card>
    {
        public byte Id { get; }
        public CardRank Rank { get; }
        public CardColor Color { get; }

        internal Card(byte id, CardRank rank, CardColor color)
        {
            Id = id;
            Rank = rank;
            Color = color;
        }

        /// <summary>Cùng mặt bài (cùng bậc, cùng màu).</summary>
        public bool SameFace(Card other) => Rank == other.Rank && Color == other.Color;

        /// <summary>Sức mạnh khi đánh lẻ: bậc * 2 + màu.</summary>
        public int SingleStrength => (int)Rank * 2 + (int)Color;

        /// <summary>Khoá mặt bài dùng để gộp các lựa chọn trùng nhau (0..15).</summary>
        public int FaceKey => ((int)Rank - 1) * 2 + (int)Color;

        public bool Equals(Card other) => Id == other.Id;
        public override bool Equals(object? obj) => obj is Card c && Equals(c);
        public override int GetHashCode() => Id;
        public static bool operator ==(Card a, Card b) => a.Equals(b);
        public static bool operator !=(Card a, Card b) => !a.Equals(b);

        public string DisplayName => RankName(Rank) + " " + (Color == CardColor.Red ? "đỏ" : "đen");

        public override string ToString() => DisplayName + "#" + Id;

        public static string RankName(CardRank rank)
        {
            switch (rank)
            {
                case CardRank.Soldier: return "Tốt";
                case CardRank.Horse: return "Mã";
                case CardRank.Cannon: return "Pháo";
                case CardRank.Chariot: return "Xe";
                case CardRank.Elephant: return "Tượng";
                case CardRank.Advisor: return "Sĩ";
                case CardRank.General: return "Tướng";
                default: return rank.ToString();
            }
        }
    }
}
