#nullable enable
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Dựng hình tạm bằng khối cơ bản (cube, cylinder) và chữ 3D. Khi có concept đồ hoạ,
    /// thay các hàm này bằng prefab thật; phần logic game không phải sửa.
    /// </summary>
    public static class Visuals
    {
        private static Font? _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
#if UNITY_2022_2_OR_NEWER
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                    _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                }
                return _font;
            }
        }

        public static readonly Color Wood = new Color(0.86f, 0.68f, 0.42f);
        public static readonly Color DarkWood = new Color(0.45f, 0.28f, 0.14f);
        public static readonly Color Ink = new Color(0.15f, 0.1f, 0.05f);
        public static readonly Color Cinnabar = new Color(0.78f, 0.12f, 0.1f);
        public static readonly Color Paper = new Color(0.96f, 0.92f, 0.8f);
        public static readonly Color Mat = new Color(0.55f, 0.6f, 0.35f);

        public static GameObject Prim(PrimitiveType type, string name, Transform? parent, Vector3 position, Vector3 scale, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return go;
        }

        /// <summary>Chữ 3D nằm ngửa trên mặt bàn (nhìn từ trên xuống).</summary>
        public static TextMesh Label(Transform parent, string text, Vector3 localPosition, float size, Color color, float yaw = 0f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(90f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return tm;
        }

        public static T? FindAny<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        /// <summary>Đảm bảo scene có camera chính và đèn.</summary>
        public static Camera EnsureCameraAndLight()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.1f, 0.08f);
            if (FindAny<Light>() == null)
            {
                var lightGo = new GameObject("Đèn");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.shadows = LightShadows.Soft;
                lightGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            }
            return cam;
        }

        /// <summary>Điểm trên mặt bàn (y = 0) dưới vị trí chạm / chuột.</summary>
        public static bool PointerOnTable(Camera cam, Vector3 screenPosition, out Vector3 point)
        {
            var ray = cam.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (plane.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }
            point = default;
            return false;
        }
    }

    /// <summary>
    /// IMGUI co giãn theo màn hình (khung thiết kế 1100 x 720; điện thoại 960 x 540, xem UiLayout.Scale).
    /// Giao diện nằm trong vùng an toàn của máy (Screen.safeArea: chừa tai thỏ, góc bo, thanh vuốt);
    /// nền giấy, chiếu và lớp mờ phủ cả màn (<see cref="Full"/>).
    /// </summary>
    public static class Gui
    {
        private static Rect Safe
        {
            get
            {
                var a = Screen.safeArea;
                return a.width < 8 || a.height < 8 ? new Rect(0, 0, Screen.width, Screen.height) : a;
            }
        }

        /// <summary>
        /// Điểm giao diện sang pixel. Màn nhỏ hơn khung (kể cả cửa sổ Game nhỏ trong Editor) thì thu lại,
        /// màn lớn thì phóng to; điện thoại (theo Screen.dpi) dùng khung nhỏ hơn cho chữ và nút to hơn.
        /// Công thức ở UiLayout (có test).
        /// </summary>
        public static float Scale
        {
            get { var a = Safe; return UiLayout.Scale(a.width, a.height, Screen.dpi); }
        }

        /// <summary>Góc trên trái của vùng an toàn, tính bằng pixel từ góc trên trái màn hình.</summary>
        public static Vector2 OffsetPx
        {
            get { var a = Safe; return new Vector2(a.x, Screen.height - a.yMax); }
        }

        /// <summary>Đổi ô của bố cục thuần (UiLayout) sang Rect của Unity.</summary>
        public static Rect R(Box b) => new Rect(b.X, b.Y, b.W, b.H);

        public static void Begin()
        {
            float s = Scale;
            var o = OffsetPx;
            GUI.matrix = Matrix4x4.TRS(new Vector3(o.x, o.y, 0f), Quaternion.identity, new Vector3(s, s, 1f));
            GUI.skin = FolkUi.Skin; // giao diện dân gian cho mọi màn
        }

        /// <summary>Kích thước vùng giao diện (vùng an toàn), tính bằng điểm.</summary>
        public static float Width => Safe.width / Scale;
        public static float Height => Safe.height / Scale;

        /// <summary>Cả màn hình (kể cả phần ngoài vùng an toàn), tính bằng điểm giao diện: để vẽ nền phủ kín.</summary>
        public static Rect Full
        {
            get
            {
                float s = Scale;
                var o = OffsetPx;
                return new Rect(-o.x / s, -o.y / s, Screen.width / s, Screen.height / s);
            }
        }

        /// <summary>Đổi toạ độ màn hình (pixel, gốc dưới trái) sang toạ độ GUI (gốc trên trái vùng an toàn, đã chia tỉ lệ).</summary>
        public static Vector2 ToGui(Vector3 screenPosition)
        {
            float s = Scale;
            var o = OffsetPx;
            return new Vector2((screenPosition.x - o.x) / s, (Screen.height - screenPosition.y - o.y) / s);
        }

        /// <summary>Điểm giao diện sang pixel màn hình (gốc trên trái), cho GUIUtility.RotateAroundPivot.</summary>
        public static Vector2 ToScreenPx(Vector2 gui) => OffsetPx + gui * Scale;

        /// <summary>Vị trí con trỏ có nằm trong vùng giao diện không (để không bấm xuyên xuống bàn).</summary>
        public static bool PointerOver(Rect guiRect, Vector3 screenPosition) => guiRect.Contains(ToGui(screenPosition));
    }
}
