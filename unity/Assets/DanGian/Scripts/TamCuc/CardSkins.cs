#nullable enable
using DanGian.Cosmetics;
using DanGian.TamCuc;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Ảnh skin bài Tam cúc. Mỗi bộ là một tấm ghép 8 x 2 ô (176 x 690 px mỗi ô):
    /// hàng trên 7 quân đỏ + mặt lưng, hàng dưới 7 quân xanh (đen trong luật).
    /// Thứ tự cột: Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt.
    /// Ảnh lưu dạng JPG (Resources/DanGian/TamCuc/Skins/&lt;key&gt;.jpg.bytes) cho nhẹ,
    /// góc bo lấy từ một mặt nạ chung (mask.png.bytes) rồi ghép lúc nạp.
    /// Chỉ giữ một bộ trong bộ nhớ (bộ đang dùng); ảnh bìa cửa hàng là một tấm nhỏ riêng.
    /// </summary>
    public static class CardSkins
    {
        private const string Folder = "DanGian/TamCuc/Skins/";
        private const int Cols = 8, Rows = 2;
        private const int CoverCols = 7, CoverRows = 3;

        private static Texture2D? _atlas;
        private static string? _atlasKey;
        private static Color32[]? _mask;
        private static int _maskW, _maskH;
        private static Texture2D? _covers;
        private static bool _coversTried;

        /// <summary>Tấm ghép của bộ đang dùng; null nếu thiếu file (khi đó dùng mặt bài cũ).</summary>
        public static Texture2D? Current
        {
            get
            {
                var info = TamCucCardSkins.Find(PlayerProfile.Instance.CardSkinId);
                return info == null ? null : Load(info.Key);
            }
        }

        public static Rect FaceUv(CardRank rank, CardColor color)
        {
            int col = Mathf.Clamp(7 - (int)rank, 0, 6);
            int row = color == CardColor.Red ? 0 : 1;
            return Cell(col, row);
        }

        public static Rect BackUv => Cell(7, 0);

        private static Rect Cell(int col, int row) =>
            new Rect(col / (float)Cols, 1f - (row + 1) / (float)Rows, 1f / Cols, 1f / Rows);

        /// <summary>Ảnh bìa (lá Tướng đỏ) của 21 bộ, xếp 7 x 3 theo thứ tự <see cref="TamCucCardSkins.All"/>.</summary>
        public static Texture2D? Covers
        {
            get
            {
                if (_coversTried) return _covers;
                _coversTried = true;
                var asset = Resources.Load<TextAsset>(Folder + "covers.jpg");
                if (asset == null) return null;
                _covers = NewTexture(2, 2, false);
                _covers.LoadImage(asset.bytes);
                return _covers;
            }
        }

        public static Rect CoverUv(int index) =>
            new Rect(index % CoverCols / (float)CoverCols, 1f - (index / CoverCols + 1) / (float)CoverRows, 1f / CoverCols, 1f / CoverRows);

        private static Texture2D? Load(string key)
        {
            if (_atlas != null && _atlasKey == key) return _atlas;
            var asset = Resources.Load<TextAsset>(Folder + key + ".jpg");
            if (asset == null) return null;

            var jpg = NewTexture(2, 2, false);
            jpg.LoadImage(asset.bytes);
            var pixels = jpg.GetPixels32();
            int w = jpg.width, h = jpg.height;
            Object.Destroy(jpg);
            Resources.UnloadAsset(asset);

            var mask = Mask();
            if (mask != null && _maskW == w && _maskH == h)
                for (int i = 0; i < pixels.Length; i++) pixels[i].a = mask[i].a;

            if (_atlas != null) Object.Destroy(_atlas);
            _atlas = NewTexture(w, h, true);
            _atlas.SetPixels32(pixels);
            _atlas.Apply(true, true); // không cần đọc lại: giải phóng bản trên CPU
            _atlasKey = key;
            return _atlas;
        }

        private static Color32[]? Mask()
        {
            if (_mask != null) return _mask;
            var asset = Resources.Load<TextAsset>(Folder + "mask.png");
            if (asset == null) return null;
            var tex = NewTexture(2, 2, false);
            tex.LoadImage(asset.bytes);
            _mask = tex.GetPixels32();
            _maskW = tex.width;
            _maskH = tex.height;
            Object.Destroy(tex);
            Resources.UnloadAsset(asset);
            return _mask;
        }

        private static Texture2D NewTexture(int w, int h, bool mips) =>
            new Texture2D(w, h, TextureFormat.RGBA32, mips)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 4,
            };
    }
}
