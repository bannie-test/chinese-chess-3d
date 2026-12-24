using DanGian.Presentation;
using DanGian.TamCuc;
using DanGian.TamCuc.Run;

namespace DanGian.Web.Game
{
    /// <summary>
    /// Một lá trên chiếu (như CardView của Unity): vị trí đích là một ô của UiLayout.TamCucTable; trình duyệt tự trượt lá
    /// tới chỗ mới (CSS transition) và lật lá (xoay quanh trục dọc). Mỗi lá giữ một khoá cố định để hoạt ảnh liền mạch.
    /// </summary>
    public sealed class CardView
    {
        private static int _next;
        public readonly int Key = ++_next;
        /// <summary>Mặt lá; null khi chưa biết (lá úp của người máy).</summary>
        public Card? Card;
        public BuaDefinition? Bua;
        public Box Box;
        public bool FaceUp;
        /// <summary>Nằm ngang (chồng bài đã ăn).</summary>
        public bool Horizontal;
        public float Z;
        public bool Selected;
        /// <summary>Lúc lá bùa nháy sáng (kích hoạt hoặc được chạm).</summary>
        public float PulseAt = -10f;

        public void Place(Box b, bool faceUp, float z, bool horizontal = false)
        {
            Box = b;
            FaceUp = faceUp;
            Z = z;
            Horizontal = horizontal;
        }
    }
}
