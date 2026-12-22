using System;

namespace DanGian.CoTuong.Bots
{
    /// <summary>Hàm lượng giá thế cờ: giá trị quân + thưởng vị trí đơn giản. Điểm tính theo bên đang đi.</summary>
    public static class Evaluator
    {
        // Chỉ số theo PieceType: None, General, Advisor, Elephant, Horse, Chariot, Cannon, Soldier.
        public static readonly int[] PieceValue = { 0, 0, 200, 200, 400, 900, 450, 100 };

        public static int Evaluate(Position p)
        {
            int red = 0;
            for (int sq = 0; sq < Square.Count; sq++)
            {
                sbyte code = p.RawAt(sq);
                if (code == 0) continue;
                var type = (PieceType)(code < 0 ? -code : code);
                bool isRed = code > 0;
                int file = Square.File(sq);
                int rank = Square.Rank(sq);
                int rel = isRed ? rank : 9 - rank; // hàng tính từ phía mình
                int v = PieceValue[(int)type] + Positional(type, file, rel);
                red += isRed ? v : -v;
            }
            return p.SideToMove == Side.Red ? red : -red;
        }

        private static int Positional(PieceType type, int file, int rel)
        {
            int center = 4 - Math.Abs(file - 4);
            switch (type)
            {
                case PieceType.Soldier:
                    if (rel < 5) return 0;
                    // Tốt qua sông mạnh gấp đôi, càng gần cung tướng địch và càng vào giữa càng tốt; xuống đáy thì yếu đi.
                    return rel == 9 ? 60 : 100 + (rel - 5) * 12 + (file >= 3 && file <= 5 ? 25 : center * 3);
                case PieceType.Horse:
                    return center * 6 + (rel >= 3 && rel <= 7 ? 12 : 0) - (rel == 0 ? 10 : 0);
                case PieceType.Cannon:
                    return (file == 4 && rel <= 2 ? 25 : center * 2);
                case PieceType.Chariot:
                    return (rel >= 5 ? 12 : 0) + center * 2;
                default:
                    return 0;
            }
        }
    }
}
