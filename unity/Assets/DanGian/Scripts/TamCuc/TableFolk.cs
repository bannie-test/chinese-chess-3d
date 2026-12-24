#nullable enable
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Ba người chơi máy ngồi xếp bằng quanh chiếu, hai tay cầm quạt bài trước ngực (mặt bài quay về phía họ,
    /// người chơi thấy lưng bài). Dựng bằng khối cơ bản, cỡ "búp bê" cho cân với lá bài to; thay bằng mô hình thật khi có.
    /// Ba vai: ông đồ (khăn xếp, áo the), bà cụ (khăn vấn, áo nâu), cô gái (khăn mỏ quạ, áo tứ thân, yếm).
    /// Có cử động nhỏ: thở, quay đầu nhìn người đang đánh, cúi nhìn bài khi tới lượt mình, vươn tay khi ra bài.
    /// Mặt vẽ bằng nét mực kiểu tranh khắc (mày, mắt, miệng; không tô má), bảy nét mặt (<see cref="FolkMood"/>)
    /// dán lên mặt trước của đầu, đổi theo lời thoại và tuỳ hứng lúc rảnh (TamCucBanter). Ảnh: Resources/DanGian/TamCuc/Folk.
    /// </summary>
    public sealed class TableFolk : MonoBehaviour
    {
        public enum Look { OngDo, BaCu, CoGai }

        /// <summary>
        /// Gốc quạt bài (chỗ hai bàn tay cầm), tính từ chỗ ngồi theo hướng nhìn vào giữa chiếu. Quạt ngả về phía người
        /// cầm <see cref="FanLean"/> độ; lá thu nhỏ <see cref="HeldScale"/> để đỉnh quạt ở dưới cằm, không che mặt
        /// khi nhìn từ camera (cao hơn, chếch xuống).
        /// </summary>
        public const float HandForward = 0.52f * Size, HandHeight = 0.62f * Size, FanLean = 15f, FanSpread = 50f;
        /// <summary>Lá bài trên tay thu nhỏ còn chừng này so với lá nằm trên chiếu.</summary>
        public const float HeldScale = 0.62f;
        /// <summary>
        /// Cỡ người so với khung dựng (ngồi cao ~1.8). Lá bài Tam cúc trong game to hơn thật nhiều lần để đọc được,
        /// nên người cũng phóng lên cho cân; 1.7 là cỡ lớn nhất mà đầu người ngồi trên vẫn nằm dưới thanh trên ở màn 20:9.
        /// </summary>
        public const float Size = 1.7f;

        private static readonly Color Skin = new Color32(226, 190, 156, 255);
        private static readonly Color Hair = new Color32(40, 34, 30, 255);

        private Transform _torso = null!, _head = null!, _armR = null!;
        private SpriteRenderer? _face;
        private FolkMood _mood = FolkMood.Vui;
        private float _laugh;
        private static Sprite?[]? _faces;
        private float _phase;
        private Vector3 _lookTarget;
        private bool _thinking;
        private float _reach;
        private Quaternion _headBase;

        public static TableFolk Build(Transform parent, Vector3 seat, Vector3 faceDir, Look look)
        {
            var root = new GameObject("Người chơi · " + look).transform;
            root.SetParent(parent, false);
            root.localPosition = seat;
            root.localRotation = Quaternion.LookRotation(faceDir, Vector3.up);
            root.localScale = Vector3.one * Size;
            var f = root.gameObject.AddComponent<TableFolk>();
            f._phase = Random.value * 6f;

            Color shirt, trousers, scarf;
            switch (look)
            {
                case Look.OngDo: shirt = new Color32(58, 64, 78, 255); trousers = new Color32(222, 214, 196, 255); scarf = new Color32(30, 28, 30, 255); break;
                case Look.BaCu: shirt = new Color32(122, 90, 66, 255); trousers = new Color32(48, 40, 36, 255); scarf = new Color32(82, 58, 44, 255); break;
                default: shirt = new Color32(150, 118, 86, 255); trousers = new Color32(52, 46, 40, 255); scarf = new Color32(46, 40, 36, 255); break;
            }

            // Ngồi xếp bằng: hai cẳng chân bắt chéo thành một khối dẹt; thân, đầu.
            Visuals.Prim(PrimitiveType.Sphere, "Chân xếp bằng", root, new Vector3(0, 0.16f, 0.12f), new Vector3(1.25f, 0.32f, 0.85f), trousers);
            f._torso = new GameObject("Thân").transform;
            f._torso.SetParent(root, false);
            f._torso.localPosition = new Vector3(0, 0.3f, -0.05f);
            Visuals.Prim(PrimitiveType.Capsule, "Áo", f._torso, new Vector3(0, 0.5f, 0), new Vector3(0.78f, 0.52f, 0.56f), shirt);
            if (look == Look.CoGai)
                Visuals.Prim(PrimitiveType.Cube, "Yếm", f._torso, new Vector3(0, 0.62f, 0.25f), new Vector3(0.3f, 0.34f, 0.05f), new Color32(178, 104, 84, 255));
            if (look == Look.OngDo) // nút áo the
                Visuals.Prim(PrimitiveType.Cube, "Vạt áo", f._torso, new Vector3(0.1f, 0.55f, 0.27f), new Vector3(0.04f, 0.6f, 0.03f), new Color32(32, 34, 42, 255));

            f._head = new GameObject("Đầu").transform;
            f._head.SetParent(f._torso, false);
            f._head.localPosition = new Vector3(0, 1.17f, 0.02f);
            f._headBase = f._head.localRotation;
            Visuals.Prim(PrimitiveType.Sphere, "Mặt", f._head, Vector3.zero, new Vector3(0.48f, 0.54f, 0.48f), Skin);
            f._face = FaceSprite(f._head);
            f.SetMood(FolkMood.Vui);
            switch (look)
            {
                case Look.OngDo:
                    Visuals.Prim(PrimitiveType.Cylinder, "Khăn xếp", f._head, new Vector3(0, 0.2f, -0.01f), new Vector3(0.52f, 0.09f, 0.52f), scarf);
                    Visuals.Prim(PrimitiveType.Cube, "Râu", f._head, new Vector3(0, -0.24f, 0.17f), new Vector3(0.12f, 0.16f, 0.05f), new Color32(220, 218, 210, 255));
                    break;
                case Look.BaCu:
                    Visuals.Prim(PrimitiveType.Sphere, "Tóc bạc", f._head, new Vector3(0, 0.08f, -0.05f), new Vector3(0.5f, 0.46f, 0.48f), new Color32(200, 196, 190, 255));
                    var ring = Visuals.Prim(PrimitiveType.Cylinder, "Khăn vấn", f._head, new Vector3(0, 0.2f, -0.02f), new Vector3(0.56f, 0.07f, 0.56f), scarf);
                    ring.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
                    break;
                default:
                    Visuals.Prim(PrimitiveType.Sphere, "Tóc", f._head, new Vector3(0, 0.07f, -0.04f), new Vector3(0.5f, 0.48f, 0.48f), Hair);
                    var mq = Visuals.Prim(PrimitiveType.Cube, "Khăn mỏ quạ", f._head, new Vector3(0, 0.25f, 0.05f), new Vector3(0.42f, 0.06f, 0.36f), scarf);
                    mq.transform.localRotation = Quaternion.Euler(-18f, 0, 0);
                    break;
            }

            // Hai tay đưa ra trước ngực, bàn tay đỡ quạt bài.
            f._armR = Arm(f._torso, "Tay phải", 1f, shirt);
            Arm(f._torso, "Tay trái", -1f, shirt);
            return f;
        }

        private const float ArmPitch = 39f, ArmYaw = 25f;

        /// <summary>
        /// Tấm mặt: ảnh nét mực nền trong suốt, đặt sát mặt trước quả cầu đầu (bán kính 0,24), quay ra phía trước.
        /// Dùng SpriteRenderer (shader Sprites/Default luôn có trong bản build), không cần vật liệu trong suốt riêng.
        /// Thiếu ảnh thì vẽ lại hai chấm mắt như trước.
        /// </summary>
        private static SpriteRenderer? FaceSprite(Transform head)
        {
            if (Face(0) == null)
            {
                Visuals.Prim(PrimitiveType.Sphere, "Mắt trái", head, new Vector3(-0.09f, 0.03f, 0.22f), new Vector3(0.05f, 0.04f, 0.03f), Hair);
                Visuals.Prim(PrimitiveType.Sphere, "Mắt phải", head, new Vector3(0.09f, 0.03f, 0.22f), new Vector3(0.05f, 0.04f, 0.03f), Hair);
                return null;
            }
            var go = new GameObject("Nét mặt");
            go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(0f, -0.005f, 0.243f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // ảnh 2D nhìn từ -z; người nhìn vào mặt từ +z
            go.transform.localScale = Vector3.one * 0.4f;
            return go.AddComponent<SpriteRenderer>();
        }

        /// <summary>Ảnh nét mặt (bàn 2D vẽ trên thẻ tên của ghế).</summary>
        public static Texture2D? FaceTexture(FolkMood mood) => Face((int)mood)?.texture;

        private static Sprite? Face(int i)
        {
            if (_faces == null)
            {
                _faces = new Sprite?[ResourceCheck.FaceCount];
                for (int k = 0; k < _faces.Length; k++)
                {
                    var a = Resources.Load<TextAsset>("DanGian/TamCuc/Folk/face_" + k);
                    if (a == null) continue;
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 };
                    t.LoadImage(a.bytes);
                    Resources.UnloadAsset(a);
                    _faces[k] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
                }
            }
            return i >= 0 && i < _faces.Length ? _faces[i] : null;
        }

        /// <summary>Đổi nét mặt. Cười lớn thì đầu rung nhẹ một lúc.</summary>
        public void SetMood(FolkMood mood)
        {
            if (mood == FolkMood.CuoiLon && _mood != FolkMood.CuoiLon) _laugh = 1f;
            _mood = mood;
            if (_face != null) _face.sprite = Face((int)mood);
        }

        public FolkMood Mood => _mood;

        /// <summary>Đỉnh đầu (trên khăn) trong toạ độ thế giới, để đặt ô thoại.</summary>
        public Vector3 HeadTop => _head.TransformPoint(new Vector3(0f, 0.36f, 0f));

        private static Transform Arm(Transform torso, string name, float side, Color sleeve)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(torso, false);
            // Vai ở (±0.36, 1.12, -0.03) so với chỗ ngồi; bàn tay tới gốc quạt (±0.1, 0.62, 0.52): dài 0.79, chúc 39°, khép 25°.
            pivot.localPosition = new Vector3(0.36f * side, 0.82f, 0.02f);
            pivot.localRotation = Quaternion.Euler(ArmPitch, -ArmYaw * side, 0);
            Visuals.Prim(PrimitiveType.Capsule, "Ống tay", pivot, new Vector3(0, 0, 0.36f), new Vector3(0.18f, 0.36f, 0.18f), sleeve)
                .transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Visuals.Prim(PrimitiveType.Sphere, "Bàn tay", pivot, new Vector3(0, 0, 0.76f), new Vector3(0.14f, 0.14f, 0.14f), Skin);
            return pivot;
        }

        /// <summary>Nhìn về một điểm trên chiếu (người đang đánh, giữa chiếu).</summary>
        public void LookAt(Vector3 worldPoint) => _lookTarget = worldPoint;

        /// <summary>Tới lượt: cúi nhìn bài trên tay.</summary>
        public void SetThinking(bool on) => _thinking = on;

        /// <summary>Đang chia bài: tay phải đưa ra, nhịp theo từng lá.</summary>
        public bool Dealing { get; set; }

        /// <summary>Vươn tay phải ra giữa chiếu (lúc ra bài).</summary>
        public void Reach() => _reach = 1f;

        private void Update()
        {
            float t = Time.time + _phase;
            _torso.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 1.7f) * 0.015f, 1f);
            _torso.localRotation = Quaternion.Euler(_thinking ? 8f : 2f + Mathf.Sin(t * 0.6f) * 1.5f, 0, 0);

            var want = _headBase;
            if (_lookTarget != Vector3.zero)
            {
                var local = transform.InverseTransformPoint(_lookTarget);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.1f, local.z)) * Mathf.Rad2Deg, -55f, 55f);
                want = Quaternion.Euler(_thinking ? 24f : 12f, yaw, 0);
            }
            if (_laugh > 0f)
            {
                _laugh = Mathf.Max(0f, _laugh - Time.deltaTime * 0.8f);
                want *= Quaternion.Euler(Mathf.Sin(Time.time * 22f) * 5f * _laugh, 0f, 0f);
            }
            _head.localRotation = Quaternion.Slerp(_head.localRotation, want, 1f - Mathf.Exp(-Time.deltaTime * (_laugh > 0f ? 14f : 4f)));

            if (Dealing)
            {
                float k = 0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.PI * 2f / 0.3f);
                _armR.localRotation = Quaternion.Euler(ArmPitch - 30f * k, -ArmYaw + 15f * k, 0);
            }
            else if (_reach > 0f)
            {
                _reach = Mathf.Max(0f, _reach - Time.deltaTime * 2.2f);
                float k = Mathf.Sin(_reach * Mathf.PI);
                _armR.localRotation = Quaternion.Euler(ArmPitch - 30f * k, -ArmYaw + 15f * k, 0);
            }
            else _armR.localRotation = Quaternion.Euler(ArmPitch, -ArmYaw, 0);
        }
    }
}
