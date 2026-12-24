#nullable enable
using System.Collections.Generic;
using DanGian.CoTuong;
using DanGian.Cosmetics;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Ảnh skin cờ tướng. Mỗi bộ nằm ở Resources/DanGian/CoTuong/Skins/&lt;key&gt;/:
    /// - pieces.bytes (PNG): tấm ghép 7 x 2 ô vuông, mặt quân đã cắt tròn. Hàng trên Đỏ, hàng dưới Đen;
    ///   cột theo <see cref="PieceType"/>: Tướng, Sĩ, Tượng, Mã, Xe, Pháo, Tốt.
    /// - board.bytes (JPG): bàn 1000 x 1100, giao điểm cột f hàng r ở (100 + 100f, 1000 - 100r) tính từ góc trên trái.
    /// - thumb.bytes (PNG): ảnh nhỏ cho cửa hàng.
    /// Dựng bằng tools/build_cotuong_skin.py. Chỉ giữ bộ đang dùng trong bộ nhớ.
    /// </summary>
    public static class PieceSkins
    {
        private const string Folder = "DanGian/CoTuong/Skins/";
        private const int Cols = 7, Rows = 2;
        public const float BoardW = 1000f, BoardH = 1100f;

        private static Texture2D? _pieces, _board;
        private static string? _piecesKey, _boardKey;
        private static Color _rimRed = Visuals.Cinnabar, _rimBlack = Visuals.Ink;
        private static readonly Dictionary<string, Texture2D?> Thumbs = new Dictionary<string, Texture2D?>();
        private static readonly Dictionary<string, bool> Present = new Dictionary<string, bool>();
        private static Mesh? _disc;

        /// <summary>Bộ có đủ ảnh trong bản build chưa (bộ chưa nhập ảnh hiện "Sắp có" trong cửa hàng).</summary>
        public static bool HasArt(string key)
        {
            if (Present.TryGetValue(key, out var ok)) return ok;
            var a = Resources.Load<TextAsset>(Folder + key + "/pieces");
            ok = a != null;
            if (a != null) Resources.UnloadAsset(a);
            return Present[key] = ok;
        }

        /// <summary>Bộ sẽ vẽ: bộ đang dùng nếu có ảnh, không thì bộ mặc định, không nữa thì null (quân khối cũ).</summary>
        public static string? ActiveKey
        {
            get
            {
                var info = CoTuongSkins.Find(PlayerProfile.Instance.PieceSkinId);
                if (info != null && HasArt(info.Key)) return info.Key;
                var def = CoTuongSkins.Find(CoTuongSkins.DefaultId);
                return def != null && HasArt(def.Key) ? def.Key : null;
            }
        }

        public static Texture2D? Pieces
        {
            get
            {
                var key = ActiveKey;
                if (key == null) return null;
                if (_pieces != null && _piecesKey == key) return _pieces;
                var asset = Resources.Load<TextAsset>(Folder + key + "/pieces");
                if (asset == null) return null;
                var tex = NewTexture(true);
                tex.LoadImage(asset.bytes, false);
                Resources.UnloadAsset(asset);
                // Màu thành quân lấy từ viền mặt quân (mép trái ô Tướng mỗi hàng).
                int cell = tex.width / Cols;
                _rimRed = tex.GetPixel(cell / 20, tex.height - cell / 2);
                _rimBlack = tex.GetPixel(cell / 20, cell / 2);
                tex.Apply(true, true);
                if (_pieces != null) Object.Destroy(_pieces);
                _pieces = tex;
                _piecesKey = key;
                return _pieces;
            }
        }

        public static Texture2D? Board
        {
            get
            {
                var key = ActiveKey;
                if (key == null) return null;
                if (_board != null && _boardKey == key) return _board;
                var asset = Resources.Load<TextAsset>(Folder + key + "/board");
                if (asset == null) return null;
                var tex = NewTexture(true);
                tex.LoadImage(asset.bytes, true);
                Resources.UnloadAsset(asset);
                if (_board != null) Object.Destroy(_board);
                _board = tex;
                _boardKey = key;
                return _board;
            }
        }

        private static Texture2D? _standard;
        private static bool _standardTried;

        /// <summary>
        /// Quân của bộ mặc định (Gỗ khắc) cho ảnh đại diện trò trên menu: ảnh đại diện luôn là cờ gỗ tiêu chuẩn,
        /// không đổi theo skin người chơi chọn (người chơi đã thấy quân wayang làm ảnh đại diện và thấy lạ, 24/12).
        /// </summary>
        public static Texture2D? Standard
        {
            get
            {
                if (_standardTried) return _standard;
                _standardTried = true;
                var def = CoTuongSkins.Find(CoTuongSkins.DefaultId);
                if (def == null) return null;
                if (_pieces != null && _piecesKey == def.Key) return _pieces;
                var asset = Resources.Load<TextAsset>(Folder + def.Key + "/pieces");
                if (asset == null) return null;
                _standard = NewTexture(true);
                _standard.LoadImage(asset.bytes, true);
                Resources.UnloadAsset(asset);
                return _standard;
            }
        }

        public static Texture2D? Thumb(string key)
        {
            if (Thumbs.TryGetValue(key, out var t)) return t;
            var asset = Resources.Load<TextAsset>(Folder + key + "/thumb");
            Texture2D? tex = null;
            if (asset != null)
            {
                tex = NewTexture(false);
                tex.LoadImage(asset.bytes, true);
                Resources.UnloadAsset(asset);
            }
            return Thumbs[key] = tex;
        }

        public static Color Rim(Side side) => side == Side.Red ? _rimRed : _rimBlack;

        public static Rect FaceUv(PieceType type, Side side)
        {
            int col = Mathf.Clamp((int)type - 1, 0, Cols - 1);
            int row = side == Side.Red ? 0 : 1;
            return new Rect(col / (float)Cols, 1f - (row + 1) / (float)Rows, 1f / Cols, 1f / Rows);
        }

        /// <summary>Đĩa tròn bán kính 0.5 nằm ngửa (pháp tuyến +Y), UV trải vừa một ô; dùng chung cho mọi quân.</summary>
        public static Mesh Disc
        {
            get
            {
                if (_disc != null) return _disc;
                const int n = 48;
                var v = new Vector3[n + 1];
                var uv = new Vector2[n + 1];
                var tri = new int[n * 3];
                v[0] = Vector3.zero;
                uv[0] = new Vector2(0.5f, 0.5f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    v[i + 1] = new Vector3(c * 0.5f, 0f, s * 0.5f);
                    uv[i + 1] = new Vector2(0.5f + c * 0.495f, 0.5f + s * 0.495f);
                    tri[i * 3] = 0;
                    tri[i * 3 + 1] = (i + 1) % n + 1;
                    tri[i * 3 + 2] = i + 1;
                }
                _disc = new Mesh { name = "Mặt quân", vertices = v, uv = uv, triangles = tri };
                _disc.RecalculateNormals();
                _disc.RecalculateBounds();
                return _disc;
            }
        }

        /// <summary>Gắn mặt quân lên đỉnh một khối trụ (trụ primitive cao 2 đơn vị cục bộ).</summary>
        public static void AddFace(Transform body, Texture2D atlas, PieceType type, Side side)
        {
            var go = new GameObject("Mặt");
            go.transform.SetParent(body, false);
            go.transform.localPosition = new Vector3(0, 1.01f, 0);
            go.AddComponent<MeshFilter>().sharedMesh = Disc;
            var r = go.AddComponent<MeshRenderer>();
            var src = body.GetComponent<Renderer>().sharedMaterial;
            var m = new Material(src) { color = Color.white, mainTexture = atlas };
            var uv = FaceUv(type, side);
            m.mainTextureScale = uv.size;
            m.mainTextureOffset = uv.position;
            r.sharedMaterial = m;
        }

        private static Texture2D NewTexture(bool mips) =>
            new Texture2D(2, 2, TextureFormat.RGBA32, mips)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 4,
            };
    }
}
