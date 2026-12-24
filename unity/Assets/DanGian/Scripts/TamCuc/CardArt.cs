#nullable enable
using System.Collections.Generic;
using DanGian.TamCuc;
using DanGian.TamCuc.Run;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Ảnh mặt bài Tam cúc dạng dọc, giữ nguyên nét vẽ phẳng truyền thống.
    /// Đọc từ Resources/DanGian/TamCuc/Faces/&lt;hạng&gt;_&lt;màu&gt;.png (ví dụ horse_red.png);
    /// thiếu ảnh thì vẽ tạm mặt bài bằng code để game vẫn chạy.
    /// </summary>
    public static class CardArt
    {
        /// <summary>Tỉ lệ rộng / dài của lá bài (bài Tam cúc rất dài, khoảng 1 : 4).</summary>
        public const float Width = 0.48f;
        public const float Length = 1.9f;

        private static readonly Dictionary<int, Texture2D> Faces = new Dictionary<int, Texture2D>();
        private static Texture2D? _back, _buaFace, _fallbackFace;

        public static string FileName(CardRank rank, CardColor color) =>
            rank.ToString().ToLowerInvariant() + "_" + (color == CardColor.Red ? "red" : "black");

        /// <summary>Ảnh mặt bài; null nghĩa là không có file, dùng mặt vẽ tạm (<see cref="FallbackFace"/>) + chữ.</summary>
        public static Texture2D? Face(Card card)
        {
            if (!Faces.TryGetValue(card.FaceKey, out var tex))
            {
                tex = Resources.Load<Texture2D>("DanGian/TamCuc/Faces/" + FileName(card.Rank, card.Color));
                Faces[card.FaceKey] = tex!;
            }
            return tex;
        }

        public static Texture2D FallbackFace => _fallbackFace ??= Paper(new Color(0.97f, 0.95f, 0.9f), new Color(0.75f, 0.15f, 0.12f), false);

        /// <summary>Lưng bài: nền đỏ son, hoa văn mắt cáo vàng.</summary>
        public static Texture2D Back
        {
            get
            {
                if (_back != null) return _back;
                var custom = Resources.Load<Texture2D>("DanGian/TamCuc/back");
                if (custom != null) return _back = custom;
                const int w = 48, h = 192;
                var t = NewTex(w, h);
                var bg = new Color(0.55f, 0.08f, 0.07f);
                var gold = new Color(0.86f, 0.68f, 0.3f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        bool border = x < 3 || y < 3 || x >= w - 3 || y >= h - 3;
                        bool lattice = ((x + y) % 12 == 0) || ((x - y + 1200) % 12 == 0);
                        t.SetPixel(x, y, border ? gold : lattice ? Color.Lerp(bg, gold, 0.55f) : bg);
                    }
                t.Apply();
                return _back = t;
            }
        }

        /// <summary>Nền lá bùa: giấy điều vàng nghệ, viền son.</summary>
        private static readonly Dictionary<string, Texture2D?> BuaArtCache = new Dictionary<string, Texture2D?>();

        /// <summary>Ảnh lá bùa vẽ kiểu Đông Hồ (hình khắc, tên thư pháp, màu giấy theo độ hiếm); null nếu thiếu file.</summary>
        public static Texture2D? BuaArt(string id)
        {
            if (BuaArtCache.TryGetValue(id, out var t)) return t;
            var a = Resources.Load<TextAsset>(DanGian.Presentation.BuaArt.ResourcePath(id));
            if (a != null)
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, filterMode = FilterMode.Trilinear };
                t.LoadImage(a.bytes);
                Resources.UnloadAsset(a);
            }
            BuaArtCache[id] = t;
            return t;
        }

        public static Texture2D BuaFace => _buaFace ??= Paper(new Color(0.96f, 0.82f, 0.36f), new Color(0.7f, 0.1f, 0.08f), true);

        private static Texture2D Paper(Color paper, Color ink, bool doubleBorder)
        {
            const int w = 48, h = 192;
            var t = NewTex(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
                    bool line = d == 2 || (doubleBorder && d == 5);
                    float grain = 0.97f + 0.03f * Mathf.PerlinNoise(x * 0.3f, y * 0.3f);
                    t.SetPixel(x, y, line ? ink : paper * grain);
                }
            t.Apply();
            return t;
        }

        private static Texture2D NewTex(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

        public static Color BuaColor(BuaRarity rarity) =>
            rarity == BuaRarity.Legendary ? new Color(0.85f, 0.35f, 0.95f)
            : rarity == BuaRarity.Rare ? new Color(0.3f, 0.6f, 1f)
            : new Color(0.95f, 0.95f, 0.95f);
    }

    /// <summary>
    /// Một lá bài 3D dẹt: thân giấy + mặt trước + mặt lưng. Lá tự trượt mượt tới vị trí đích,
    /// nên controller chỉ cần đặt đích (bay ra chiếu, gom về, lật mặt... đều thành hoạt ảnh).
    /// </summary>
    public sealed class CardView : MonoBehaviour
    {
        private Renderer _front = null!;
        private Renderer _back = null!;
        private Transform _labels = null!;
        private Vector3 _targetPos;
        private Quaternion _targetRot;
        private float _delay;
        private float _arc;
        private Vector3 _from;
        private float _travel = 1f;
        private float _pulse;
        private float _scale = 1f, _targetScale = 1f;

        public Card? Card { get; private set; }
        public bool IsBua { get; private set; }
        /// <summary>Lá bùa đang hiện (để chạm vào xem tác dụng).</summary>
        public BuaDefinition? Bua { get; private set; }

        public static CardView Create(Transform parent, Vector3 position)
        {
            var root = new GameObject("Lá bài");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            var view = root.AddComponent<CardView>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Thân";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(CardArt.Width, 0.012f, CardArt.Length);
            body.GetComponent<Renderer>().material.color = new Color(0.93f, 0.9f, 0.82f);

            view._front = Quad(root.transform, "Mặt", 0.0065f, 90f);
            view._back = Quad(root.transform, "Lưng", -0.0065f, -90f);
            view.ApplyBack();
            view._labels = new GameObject("Chữ").transform;
            view._labels.SetParent(root.transform, false);

            view._targetPos = position;
            view._targetRot = Quaternion.identity;
            return view;
        }

        private static Renderer Quad(Transform parent, string name, float y, float pitch)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = new Vector3(0, y, 0);
            q.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            q.transform.localScale = new Vector3(CardArt.Width * 0.98f, CardArt.Length * 0.98f, 1f);
            var r = q.GetComponent<Renderer>();
            r.material.color = Color.white;
            if (r.material.HasProperty("_Glossiness")) r.material.SetFloat("_Glossiness", 0.05f);
            return r;
        }

        private void OnEnable() => PlayerProfile.Instance.SkinChanged += RefreshSkin;
        private void OnDisable() => PlayerProfile.Instance.SkinChanged -= RefreshSkin;

        /// <summary>Vẽ lại mặt và lưng theo skin đang dùng (gọi khi người chơi đổi skin).</summary>
        public void RefreshSkin()
        {
            ApplyBack();
            if (IsBua || !Card.HasValue) return;
            var card = Card;
            Card = null;
            SetCard(card);
        }

        private void ApplyBack()
        {
            var skin = CardSkins.Current;
            if (skin != null) SetUv(_back, skin, CardSkins.BackUv);
            else SetUv(_back, CardArt.Back, new Rect(0, 0, 1, 1));
        }

        private static void SetUv(Renderer r, Texture tex, Rect uv)
        {
            var m = r.material;
            m.mainTexture = tex;
            m.mainTextureScale = uv.size;
            m.mainTextureOffset = uv.position;
        }

        /// <summary>Gán mặt bài (null = chưa biết, chỉ thấy lưng).</summary>
        public void SetCard(Card? card)
        {
            if (Card.HasValue == card.HasValue && (!card.HasValue || Card!.Value.Id == card.Value.Id)) return;
            Card = card;
            IsBua = false;
            foreach (Transform c in _labels) Destroy(c.gameObject);
            if (!card.HasValue) return;
            var skin = CardSkins.Current;
            if (skin != null)
            {
                SetUv(_front, skin, CardSkins.FaceUv(card.Value.Rank, card.Value.Color));
                return;
            }
            SetUv(_front, Texture2D.whiteTexture, new Rect(0, 0, 1, 1));
            var tex = CardArt.Face(card.Value);
            if (tex != null)
            {
                _front.material.mainTexture = tex;
                return;
            }
            // Không có ảnh: vẽ tạm chữ lên nền giấy.
            _front.material.mainTexture = CardArt.FallbackFace;
            var ink = card.Value.Color == CardColor.Red ? Visuals.Cinnabar : Visuals.Ink;
            string name = DanGian.TamCuc.Card.RankName(card.Value.Rank);
            Visuals.Label(_labels, name, new Vector3(0, 0.01f, 0.55f), 0.03f, ink);
            Visuals.Label(_labels, name, new Vector3(0, 0.01f, -0.55f), 0.03f, ink, 180f);
            Visuals.Prim(PrimitiveType.Cube, "Tranh", _labels, new Vector3(0, 0.008f, 0), new Vector3(CardArt.Width * 0.75f, 0.001f, 0.7f),
                card.Value.Color == CardColor.Red ? new Color(0.9f, 0.75f, 0.35f) : new Color(0.4f, 0.65f, 0.4f));
        }

        /// <summary>Biến lá thành lá bùa (mặt vàng, tên viết dọc).</summary>
        public void SetBua(BuaDefinition bua)
        {
            Card = null;
            IsBua = true;
            foreach (Transform c in _labels) Destroy(c.gameObject);
            if (CardArt.BuaArt(bua.Id) is Texture2D art)
            {
                // Ảnh đã có tên, hình khắc và màu giấy theo độ hiếm: không cần chữ nổi.
                SetUv(_front, art, new Rect(0, 0, 1, 1));
                _front.material.color = Color.white;
                Bua = bua;
                return;
            }
            SetUv(_front, CardArt.BuaFace, new Rect(0, 0, 1, 1));
            _front.material.color = Color.Lerp(Color.white, CardArt.BuaColor(bua.Rarity), 0.35f);
            Bua = bua;
            string vertical = bua.Name.Replace(' ', '\n');
            Visuals.Label(_labels, vertical, new Vector3(0, 0.01f, 0.1f), 0.028f, new Color(0.6f, 0.08f, 0.06f));
        }

        /// <summary>Đặt đích; <paramref name="faceUp"/> quyết định lật mặt. Có thể trễ và bay theo đường vòng cung.</summary>
        public void MoveTo(Vector3 position, float yaw, bool faceUp, float delay = 0f, float arc = 0f) =>
            MoveTo(position, Quaternion.Euler(0, yaw, faceUp ? 0f : 180f), 1f, delay, arc);

        /// <summary>
        /// Đặt đích với hướng tuỳ ý và cỡ (lá cầm trên tay nhân vật thì dựng đứng và nhỏ lại).
        /// Mặt trước của lá là trục +y cục bộ; chiều dài lá là trục z cục bộ.
        /// </summary>
        public void MoveTo(Vector3 position, Quaternion rot, float scale, float delay = 0f, float arc = 0f)
        {
            if ((position - _targetPos).sqrMagnitude < 1e-6f && Quaternion.Angle(rot, _targetRot) < 0.1f && Mathf.Abs(scale - _targetScale) < 1e-4f) return;
            _from = transform.localPosition;
            _targetPos = position;
            _targetRot = rot;
            _targetScale = scale;
            _delay = delay;
            _arc = arc;
            _travel = 0f;
        }

        public void Snap()
        {
            transform.localPosition = _targetPos;
            transform.localRotation = _targetRot;
            _scale = _targetScale;
            transform.localScale = Vector3.one * _scale;
            _travel = 1f;
        }

        /// <summary>Nháy sáng (lá bùa kích hoạt).</summary>
        public void Pulse() => _pulse = 1f;

        public bool Settled => _travel >= 1f;

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }
            if (_travel < 1f)
            {
                float dist = Vector3.Distance(_from, _targetPos);
                float duration = Mathf.Clamp(0.18f + dist * 0.05f, 0.18f, 0.5f);
                _travel = Mathf.Min(1f, _travel + Time.deltaTime / duration);
                float e = 1f - Mathf.Pow(1f - _travel, 3f);
                var p = Vector3.Lerp(_from, _targetPos, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * _arc);
                transform.localPosition = p;
            }
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _targetRot, 1f - Mathf.Exp(-Time.deltaTime * 14f));
            _scale = Mathf.Lerp(_scale, _targetScale, 1f - Mathf.Exp(-Time.deltaTime * 12f));
            float k = 1f;
            if (_pulse > 0f)
            {
                _pulse = Mathf.Max(0f, _pulse - Time.deltaTime * 1.5f);
                k = 1f + 0.25f * Mathf.Sin(_pulse * Mathf.PI);
            }
            transform.localScale = new Vector3(_scale * k, _scale, _scale * k);
        }
    }
}
