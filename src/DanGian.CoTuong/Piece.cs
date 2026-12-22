namespace DanGian.CoTuong
{
    public enum Side : byte
    {
        /// <summary>Đỏ, đi trước, ở dưới bàn cờ (hàng 0..4).</summary>
        Red = 0,
        /// <summary>Đen, ở trên bàn cờ (hàng 5..9).</summary>
        Black = 1,
    }

    public enum PieceType : byte
    {
        None = 0,
        /// <summary>Tướng.</summary>
        General = 1,
        /// <summary>Sĩ.</summary>
        Advisor = 2,
        /// <summary>Tượng.</summary>
        Elephant = 3,
        /// <summary>Mã.</summary>
        Horse = 4,
        /// <summary>Xe.</summary>
        Chariot = 5,
        /// <summary>Pháo.</summary>
        Cannon = 6,
        /// <summary>Tốt.</summary>
        Soldier = 7,
    }

    /// <summary>Quân cờ: mã hoá gọn thành sbyte (+loại = đỏ, -loại = đen, 0 = trống).</summary>
    public readonly struct Piece : System.IEquatable<Piece>
    {
        internal readonly sbyte Code;

        internal Piece(sbyte code) { Code = code; }

        public Piece(Side side, PieceType type)
        {
            Code = type == PieceType.None ? (sbyte)0 : (sbyte)(side == Side.Red ? (int)type : -(int)type);
        }

        public static Piece None => default;
        public bool IsNone => Code == 0;
        public PieceType Type => (PieceType)(Code < 0 ? -Code : Code);
        public Side Side => Code < 0 ? Side.Black : Side.Red;

        public bool Equals(Piece other) => Code == other.Code;
        public override bool Equals(object? obj) => obj is Piece p && Equals(p);
        public override int GetHashCode() => Code;
        public static bool operator ==(Piece a, Piece b) => a.Code == b.Code;
        public static bool operator !=(Piece a, Piece b) => a.Code != b.Code;

        /// <summary>Ký tự FEN: chữ hoa là đỏ.</summary>
        public char FenChar
        {
            get
            {
                char c;
                switch (Type)
                {
                    case PieceType.General: c = 'k'; break;
                    case PieceType.Advisor: c = 'a'; break;
                    case PieceType.Elephant: c = 'b'; break;
                    case PieceType.Horse: c = 'n'; break;
                    case PieceType.Chariot: c = 'r'; break;
                    case PieceType.Cannon: c = 'c'; break;
                    case PieceType.Soldier: c = 'p'; break;
                    default: return '.';
                }
                return Side == Side.Red ? char.ToUpperInvariant(c) : c;
            }
        }

        public static bool TryFromFenChar(char ch, out Piece piece)
        {
            PieceType t;
            switch (char.ToLowerInvariant(ch))
            {
                case 'k': t = PieceType.General; break;
                case 'a': t = PieceType.Advisor; break;
                case 'b': case 'e': t = PieceType.Elephant; break;
                case 'n': case 'h': t = PieceType.Horse; break;
                case 'r': t = PieceType.Chariot; break;
                case 'c': t = PieceType.Cannon; break;
                case 'p': t = PieceType.Soldier; break;
                default: piece = None; return false;
            }
            piece = new Piece(char.IsUpper(ch) ? Side.Red : Side.Black, t);
            return true;
        }

        public string DisplayName
        {
            get
            {
                string n;
                switch (Type)
                {
                    case PieceType.General: n = "Tướng"; break;
                    case PieceType.Advisor: n = "Sĩ"; break;
                    case PieceType.Elephant: n = "Tượng"; break;
                    case PieceType.Horse: n = "Mã"; break;
                    case PieceType.Chariot: n = "Xe"; break;
                    case PieceType.Cannon: n = "Pháo"; break;
                    case PieceType.Soldier: n = "Tốt"; break;
                    default: return "Trống";
                }
                return n + (Side == Side.Red ? " đỏ" : " đen");
            }
        }

        public override string ToString() => DisplayName;
    }

    public static class SideExtensions
    {
        public static Side Opponent(this Side side) => side == Side.Red ? Side.Black : Side.Red;
    }
}
