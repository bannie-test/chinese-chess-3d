#nullable enable
using DanGian.CoTuong;
using DanGian.Presentation;
using DanGian.TamCuc;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Ảnh minh hoạ của mỗi trò trên menu và màn của trò, lấy từ skin người chơi đang dùng
    /// (đổi skin là ảnh menu đổi theo): Cờ tướng là hai quân Tướng Đỏ và Đen, Tam cúc là quạt ba lá bài.
    /// Thiếu ảnh skin thì vẽ mặt trống đồng nhỏ thay vào.
    /// </summary>
    public static class GameArt
    {
        public static void Draw(Rect r, UiLayout.Game game)
        {
            if (game == UiLayout.Game.CoTuong) DrawPieces(r);
            else DrawCards(r);
        }

        private static void DrawPieces(Rect r)
        {
            var atlas = PieceSkins.Pieces;
            if (atlas == null) { Fallback(r, FolkUi.Dong); return; }
            float d = Mathf.Min(r.width * 0.6f, r.height * 0.76f);
            var black = new Rect(r.xMax - d - r.width * 0.06f, r.y + r.height * 0.02f, d, d);
            var red = new Rect(r.x + r.width * 0.06f, r.yMax - d - r.height * 0.02f, d, d);
            GUI.DrawTextureWithTexCoords(black, atlas, PieceSkins.FaceUv(PieceType.General, Side.Black));
            GUI.DrawTextureWithTexCoords(red, atlas, PieceSkins.FaceUv(PieceType.General, Side.Red));
        }

        private static void DrawCards(Rect r)
        {
            var atlas = CardSkins.Current;
            if (atlas == null) { Fallback(r, FolkUi.Dong); return; }
            float aspect = (atlas.width / 8f) / (atlas.height / 2f);
            float ch = r.height * 0.84f, cw = ch * aspect; // chừa chỗ cho góc lá xoay ở hai bên khỏi lấn xuống dưới ô
            var pivot = new Vector2(r.center.x, r.yMax + ch * 0.12f);
            var card = new Rect(r.center.x - cw / 2, r.yMax - ch - r.height * 0.1f, cw, ch);
            var faces = new[]
            {
                (-20f, CardSkins.FaceUv(CardRank.Chariot, CardColor.Red)),
                (20f, CardSkins.FaceUv(CardRank.Horse, CardColor.Black)),
                (0f, CardSkins.FaceUv(CardRank.General, CardColor.Red)),
            };
            foreach (var (angle, uv) in faces)
            {
                // Xoay quanh điểm trục tính trong toạ độ giao diện (nhân sau ma trận phóng của Gui.Begin),
                // không dùng GUIUtility.RotateAroundPivot vì hàm đó lấy trục theo điểm ảnh màn hình (dễ lệch tâm).
                var m = GUI.matrix;
                GUI.matrix = m * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.Translate(-(Vector3)pivot);
                GUI.DrawTextureWithTexCoords(card, atlas, uv);
                GUI.matrix = m;
            }
        }

        private static void Fallback(Rect r, Color c)
        {
            float s = Mathf.Min(r.width, r.height);
            FolkUi.Drum(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), c);
        }
    }
}
