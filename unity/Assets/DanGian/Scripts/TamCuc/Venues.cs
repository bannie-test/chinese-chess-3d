#nullable enable
using DanGian.TamCuc.Run;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Khung cảnh từng địa danh: màu nền, chiếu, khay sơn mài và vài đạo cụ dựng bằng khối cơ bản.
    /// Thay bằng prefab môi trường thật khi có concept đồ hoạ; tên địa danh giữ nguyên.
    /// </summary>
    public static class Venues
    {
        public sealed class Theme
        {
            public Color Sky, Ground, Mat, Tray, TrayRim, Light;
        }

        public static Theme For(Venue v)
        {
            switch (v)
            {
                case Venue.ChoPhien:
                    return new Theme { Sky = new Color(0.55f, 0.7f, 0.85f), Ground = new Color(0.6f, 0.5f, 0.38f), Mat = new Color(0.72f, 0.62f, 0.38f),
                        Tray = new Color(0.35f, 0.12f, 0.08f), TrayRim = new Color(0.8f, 0.6f, 0.25f), Light = new Color(1f, 0.96f, 0.88f) };
                case Venue.BenDo:
                    return new Theme { Sky = new Color(0.62f, 0.74f, 0.78f), Ground = new Color(0.52f, 0.47f, 0.36f), Mat = new Color(0.6f, 0.58f, 0.42f),
                        Tray = new Color(0.22f, 0.12f, 0.08f), TrayRim = new Color(0.7f, 0.55f, 0.3f), Light = new Color(0.92f, 0.95f, 1f) };
                case Venue.LangGom:
                    return new Theme { Sky = new Color(0.8f, 0.62f, 0.45f), Ground = new Color(0.55f, 0.36f, 0.24f), Mat = new Color(0.7f, 0.5f, 0.32f),
                        Tray = new Color(0.3f, 0.15f, 0.1f), TrayRim = new Color(0.85f, 0.65f, 0.35f), Light = new Color(1f, 0.85f, 0.7f) };
                case Venue.PhuQuan:
                    return new Theme { Sky = new Color(0.12f, 0.08f, 0.1f), Ground = new Color(0.25f, 0.1f, 0.08f), Mat = new Color(0.5f, 0.12f, 0.1f),
                        Tray = new Color(0.1f, 0.05f, 0.04f), TrayRim = new Color(0.95f, 0.75f, 0.3f), Light = new Color(1f, 0.8f, 0.6f) };
                default: // Sân đình
                    return new Theme { Sky = new Color(0.16f, 0.13f, 0.1f), Ground = new Color(0.55f, 0.25f, 0.18f), Mat = new Color(0.55f, 0.6f, 0.35f),
                        Tray = new Color(0.32f, 0.08f, 0.06f), TrayRim = new Color(0.85f, 0.65f, 0.3f), Light = new Color(1f, 0.92f, 0.8f) };
            }
        }

        /// <summary>Dựng nền, chiếu và đạo cụ của địa danh dưới <paramref name="root"/>.</summary>
        public static Theme Build(Transform root, Venue venue, Camera cam)
        {
            var th = For(venue);
            cam.backgroundColor = th.Sky;
            var light = Visuals.FindAny<Light>();
            if (light != null) light.color = th.Light;

            Visuals.Prim(PrimitiveType.Cube, "Nền", root, new Vector3(0, -0.2f, 2f), new Vector3(30f, 0.1f, 24f), th.Ground);
            Visuals.Prim(PrimitiveType.Cube, "Chiếu", root, new Vector3(0, -0.12f, 0), new Vector3(10.5f, 0.06f, 10.5f), th.Mat);
            for (int i = -5; i <= 5; i++) // vân chiếu cói
                Visuals.Prim(PrimitiveType.Cube, "Vân", root, new Vector3(0, -0.085f, i * 0.95f), new Vector3(10.5f, 0.005f, 0.04f), th.Mat * 0.85f);

            switch (venue)
            {
                case Venue.SanDinh:
                    for (int i = 0; i < 2; i++) Pillar(root, new Vector3(i == 0 ? -6.5f : 6.5f, 0, 7f), new Color(0.5f, 0.08f, 0.06f));
                    Visuals.Prim(PrimitiveType.Cube, "Mái đình", root, new Vector3(0, 4.2f, 8f), new Vector3(16f, 0.5f, 3f), new Color(0.35f, 0.2f, 0.15f));
                    break;
                case Venue.ChoPhien:
                    for (int i = 0; i < 5; i++)
                        Visuals.Prim(PrimitiveType.Sphere, "Đèn lồng", root, new Vector3(-6f + i * 3f, 3.2f, 7.5f), new Vector3(0.6f, 0.75f, 0.6f), new Color(0.9f, 0.2f, 0.1f));
                    Visuals.Prim(PrimitiveType.Cube, "Dây", root, new Vector3(0, 3.6f, 7.5f), new Vector3(13f, 0.03f, 0.03f), Visuals.Ink);
                    for (int i = 0; i < 3; i++)
                        Visuals.Prim(PrimitiveType.Cylinder, "Thúng", root, new Vector3(-7f + i * 0.9f, 0.1f, 5.5f + (i % 2) * 0.7f), new Vector3(0.8f, 0.25f, 0.8f), new Color(0.65f, 0.5f, 0.25f));
                    break;
                case Venue.BenDo:
                    var water = Visuals.Prim(PrimitiveType.Cube, "Sông", root, new Vector3(0, -0.16f, 11f), new Vector3(30f, 0.05f, 8f), new Color(0.25f, 0.45f, 0.5f));
                    water.AddComponent<WaterBob>();
                    var boat = Visuals.Prim(PrimitiveType.Cube, "Đò", root, new Vector3(-4f, 0f, 9.5f), new Vector3(3.5f, 0.35f, 0.9f), new Color(0.3f, 0.2f, 0.12f));
                    boat.AddComponent<WaterBob>();
                    break;
                case Venue.LangGom:
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -7.5f + (i % 3) * 0.9f + (i / 3) * 13.5f;
                        Visuals.Prim(PrimitiveType.Sphere, "Chum", root, new Vector3(x, 0.35f, 5f + (i % 2)), new Vector3(0.8f, 1f, 0.8f), new Color(0.55f, 0.3f, 0.18f));
                    }
                    break;
                case Venue.PhuQuan:
                    for (int i = 0; i < 4; i++) Pillar(root, new Vector3(-7.5f + i * 5f, 0, 7.5f), new Color(0.6f, 0.08f, 0.05f));
                    Visuals.Prim(PrimitiveType.Cube, "Hoành phi", root, new Vector3(0, 3.4f, 7.4f), new Vector3(5f, 1f, 0.15f), new Color(0.15f, 0.05f, 0.03f));
                    var title = Visuals.Label(root, "PHỦ QUAN", new Vector3(0, 3.4f, 7.3f), 0.09f, new Color(0.95f, 0.78f, 0.35f));
                    title.transform.localRotation = Quaternion.identity;
                    break;
            }
            return th;
        }

        private static void Pillar(Transform root, Vector3 at, Color color)
        {
            Visuals.Prim(PrimitiveType.Cylinder, "Cột", root, at + new Vector3(0, 2f, 0), new Vector3(0.6f, 2f, 0.6f), color);
            Visuals.Prim(PrimitiveType.Cube, "Chân cột", root, at + new Vector3(0, 0.1f, 0), new Vector3(0.9f, 0.2f, 0.9f), new Color(0.45f, 0.42f, 0.38f));
        }

        /// <summary>Khay sơn mài: đáy + 4 gờ viền vàng.</summary>
        public static Transform Tray(Transform root, string name, Vector3 center, Vector2 size, float yaw, Theme th)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = center;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            Visuals.Prim(PrimitiveType.Cube, "Đáy khay", t, new Vector3(0, -0.04f, 0), new Vector3(size.x, 0.06f, size.y), th.Tray);
            float h = 0.1f, w = 0.08f;
            Visuals.Prim(PrimitiveType.Cube, "Gờ", t, new Vector3(0, 0.0f, size.y / 2), new Vector3(size.x + w, h, w), th.TrayRim);
            Visuals.Prim(PrimitiveType.Cube, "Gờ", t, new Vector3(0, 0.0f, -size.y / 2), new Vector3(size.x + w, h, w), th.TrayRim);
            Visuals.Prim(PrimitiveType.Cube, "Gờ", t, new Vector3(size.x / 2, 0.0f, 0), new Vector3(w, h, size.y), th.TrayRim);
            Visuals.Prim(PrimitiveType.Cube, "Gờ", t, new Vector3(-size.x / 2, 0.0f, 0), new Vector3(w, h, size.y), th.TrayRim);
            return t;
        }
    }

    /// <summary>Nhấp nhô nhẹ trên mặt nước.</summary>
    public sealed class WaterBob : MonoBehaviour
    {
        private Vector3 _base;
        private float _phase;

        private void Start()
        {
            _base = transform.localPosition;
            _phase = Random.value * 6f;
        }

        private void Update()
        {
            float t = Time.time + _phase;
            transform.localPosition = _base + Vector3.up * (Mathf.Sin(t * 1.3f) * 0.04f);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 1.5f, 0, Mathf.Sin(t * 1.1f) * 1.2f);
        }
    }
}
