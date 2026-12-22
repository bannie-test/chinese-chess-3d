using System;

namespace DanGian.CoTuong
{
    /// <summary>
    /// Nước đi từ ô <see cref="From"/> đến ô <see cref="To"/>. Ô được đánh số rank * 9 + file,
    /// với file 0..8 (a..i, từ trái sang phải phía Đỏ) và rank 0..9 (0 = hàng cuối của Đỏ).
    /// </summary>
    public readonly struct Move : IEquatable<Move>
    {
        public byte From { get; }
        public byte To { get; }

        public Move(int from, int to)
        {
            if (!Square.IsValid(from) || !Square.IsValid(to)) throw new ArgumentOutOfRangeException();
            From = (byte)from;
            To = (byte)to;
        }

        public bool Equals(Move other) => From == other.From && To == other.To;
        public override bool Equals(object? obj) => obj is Move m && Equals(m);
        public override int GetHashCode() => From * 90 + To;
        public static bool operator ==(Move a, Move b) => a.Equals(b);
        public static bool operator !=(Move a, Move b) => !a.Equals(b);

        /// <summary>Ký hiệu ICCS, ví dụ "h2e2" (Pháo 2 bình 5).</summary>
        public override string ToString() => Square.ToIccs(From) + Square.ToIccs(To);

        public static Move Parse(string iccs)
        {
            if (iccs == null || iccs.Length != 4) throw new FormatException("Nước đi ICCS phải có dạng 'h2e2'.");
            return new Move(Square.ParseIccs(iccs.Substring(0, 2)), Square.ParseIccs(iccs.Substring(2, 2)));
        }
    }

    public static class Square
    {
        public const int Files = 9;
        public const int Ranks = 10;
        public const int Count = Files * Ranks;

        public static bool IsValid(int sq) => sq >= 0 && sq < Count;
        public static int Of(int file, int rank) => rank * Files + file;
        public static int File(int sq) => sq % Files;
        public static int Rank(int sq) => sq / Files;
        public static bool OnBoard(int file, int rank) => file >= 0 && file < Files && rank >= 0 && rank < Ranks;

        public static string ToIccs(int sq) => ((char)('a' + File(sq))).ToString() + (char)('0' + Rank(sq));

        public static int ParseIccs(string s)
        {
            if (s.Length != 2) throw new FormatException(s);
            int f = char.ToLowerInvariant(s[0]) - 'a';
            int r = s[1] - '0';
            if (!OnBoard(f, r)) throw new FormatException("Ô không hợp lệ: " + s);
            return Of(f, r);
        }

        public static bool InPalace(Side side, int file, int rank) =>
            file >= 3 && file <= 5 && (side == Side.Red ? rank <= 2 : rank >= 7);

        public static bool OnOwnHalf(Side side, int rank) => side == Side.Red ? rank <= 4 : rank >= 5;
    }
}
