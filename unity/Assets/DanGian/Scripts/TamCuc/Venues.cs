#nullable enable
using DanGian.TamCuc.Run;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Khung cảnh bàn Tam cúc 3D: một gian nhà ngày Tết. Chiếu hoa cói (kiểu chiếu Nga Sơn) trải trên sàn ván,
    /// góc chiếu có ấm chén và khay trầu cau ("miếng trầu là đầu câu chuyện"), quanh chiếu có bình đào, bánh chưng,
    /// đèn dầu; bên trái chiếu bày giấy đỏ, nghiên mực, bút lông như cảnh "Ông đồ" (Vũ Đình Liên: "Bày mực tàu giấy đỏ"),
    /// trên giấy là đôi câu đối Tết dân gian "Thịt mỡ dưa hành câu đối đỏ / Cây nêu tràng pháo bánh chưng xanh".
    /// Câu đối trải dưới sàn chứ không treo tường: camera nhìn dốc xuống chiếu, vật treo cao bị thanh trên che mất
    /// (kiểm bằng ảnh chiếu phối cảnh), còn giấy trải nằm thì đọc được.
    /// Mỗi địa danh của Hành trình đổi phần phông sau (cột đình, đèn lồng chợ, bến sông, lò gốm, công đường) và ánh sáng.
    /// Màu gỗ mộc, cói, nâu trầm; đỏ chỉ còn là điểm nhấn nhỏ (câu đối, hoa đào). Ảnh sinh bằng tools/build_tamcuc_scene.py.
    /// Đồ vật dựng bằng khối cơ bản, thay bằng mô hình thật khi có.
    /// </summary>
    public static class Venues
    {
        public sealed class Theme
        {
            public Color Sky, Floor, Tray, TrayRim, Light;
        }

        private static readonly Color Wood = new Color32(128, 94, 66, 255);
        private static readonly Color WoodDark = new Color32(86, 62, 44, 255);
        private static readonly Color Lacquer = new Color32(92, 58, 40, 255);
        private static readonly Color Brass = new Color32(176, 142, 82, 255);
        private static readonly Color Ceramic = new Color32(222, 226, 214, 255);
        private static readonly Color Blue = new Color32(70, 96, 128, 255);
        private static readonly Color LeafGreen = new Color32(74, 112, 66, 255);
        private static readonly Color Blossom = new Color32(232, 160, 168, 255);

        public static Theme For(Venue v)
        {
            // Khay: gỗ mộc sáng, gờ gỗ sẫm (trước đây khay sơn mài đỏ thẫm, viền vàng: quá nặng màu).
            var tray = new Color32(150, 116, 82, 255);
            var rim = new Color32(104, 76, 54, 255);
            switch (v)
            {
                case Venue.ChoPhien:
                    return new Theme { Sky = new Color32(196, 208, 210, 255), Floor = new Color32(150, 128, 100, 255), Tray = tray, TrayRim = rim, Light = new Color(1f, 0.97f, 0.9f) };
                case Venue.BenDo:
                    return new Theme { Sky = new Color32(184, 204, 206, 255), Floor = new Color32(140, 126, 104, 255), Tray = tray, TrayRim = rim, Light = new Color(0.94f, 0.97f, 1f) };
                case Venue.LangGom:
                    return new Theme { Sky = new Color32(212, 190, 164, 255), Floor = new Color32(150, 112, 84, 255), Tray = tray, TrayRim = rim, Light = new Color(1f, 0.9f, 0.78f) };
                case Venue.PhuQuan:
                    return new Theme { Sky = new Color32(58, 48, 44, 255), Floor = new Color32(120, 96, 76, 255), Tray = tray, TrayRim = rim, Light = new Color(1f, 0.88f, 0.72f) };
                default: // Sân đình, cũng là bàn của ván lẻ: gian nhà ngày Tết
                    return new Theme { Sky = new Color32(70, 56, 46, 255), Floor = Color.white, Tray = tray, TrayRim = rim, Light = new Color(1f, 0.93f, 0.84f) };
            }
        }

        private static readonly System.Collections.Generic.Dictionary<string, Texture2D?> Cache = new System.Collections.Generic.Dictionary<string, Texture2D?>();

        /// <summary>Ảnh khung cảnh trong Resources/DanGian/TamCuc/Scene (PNG lưu dạng .bytes).</summary>
        public static Texture2D? Tex(string name)
        {
            if (Cache.TryGetValue(name, out var t)) return t;
            var a = Resources.Load<TextAsset>("DanGian/TamCuc/Scene/" + name);
            if (a != null)
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
                t.LoadImage(a.bytes);
                Resources.UnloadAsset(a);
            }
            Cache[name] = t;
            return t;
        }

        private static GameObject Textured(GameObject go, string tex, Vector2 tiling)
        {
            var t = Tex(tex);
            if (t == null) return go;
            var m = go.GetComponent<Renderer>().material;
            m.mainTexture = t;
            m.mainTextureScale = tiling;
            return go;
        }

        /// <summary>Tấm phẳng nằm ngang (quad xoay 90 độ) có ảnh.</summary>
        private static GameObject FlatQuad(Transform root, string name, Vector3 at, Vector2 size, Color tint, string tex, Vector2 tiling)
        {
            var q = Visuals.Prim(PrimitiveType.Quad, name, root, at, new Vector3(size.x, size.y, 1f), tint);
            q.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            return Textured(q, tex, tiling);
        }

        /// <summary>Dựng sàn, chiếu, đồ Tết và phông sau của địa danh dưới <paramref name="root"/>.</summary>
        public static Theme Build(Transform root, Venue venue, Camera cam)
        {
            var th = For(venue);
            cam.backgroundColor = th.Sky;
            var light = Visuals.FindAny<Light>();
            if (light != null) light.color = th.Light;

            FlatQuad(root, "Sàn ván", new Vector3(0, -0.16f, 3f), new Vector2(40f, 30f), th.Floor, "floor", new Vector2(10f, 7.5f));
            var matTint = new Color32(255, 250, 240, 255);
            FlatQuad(root, "Chiếu hoa", new Vector3(0, -0.1f, 0.2f), new Vector2(11.2f, 11.2f), matTint, "mat", Vector2.one);
            // Mép chiếu hơi dày cho khỏi trông như tờ giấy.
            Visuals.Prim(PrimitiveType.Cube, "Mép chiếu", root, new Vector3(0, -0.13f, 0.2f), new Vector3(11.3f, 0.05f, 11.3f), new Color32(170, 146, 100, 255));

            TeaSet(root, new Vector3(-4.35f, -0.1f, 4.45f));
            BetelTray(root, new Vector3(4.35f, -0.1f, 4.45f));
            PeachBlossom(root, new Vector3(-6.6f, -0.16f, 4.4f), 0.7f);
            OilLamp(root, new Vector3(6.6f, -0.16f, 4.4f));
            BanhChung(root, new Vector3(6.7f, -0.16f, 1.2f));
            CalligraphyCorner(root, new Vector3(-6.7f, -0.15f, 0.7f));

            switch (venue)
            {
                case Venue.SanDinh:
                    BackWall(root, WoodDark);
                    for (int i = 0; i < 2; i++) Pillar(root, new Vector3(i == 0 ? -7.6f : 7.6f, -0.16f, 6.6f), Wood);
                    break;
                case Venue.ChoPhien:
                    // Dây đèn lồng giấy dó (màu ngà) và thúng mủng bên chiếu.
                    Visuals.Prim(PrimitiveType.Cube, "Dây", root, new Vector3(0, 3.6f, 8.5f), new Vector3(16f, 0.03f, 0.03f), WoodDark);
                    for (int i = 0; i < 6; i++)
                        Visuals.Prim(PrimitiveType.Sphere, "Đèn lồng", root, new Vector3(-7.5f + i * 3f, 3.15f, 8.5f), new Vector3(0.6f, 0.78f, 0.6f),
                            i % 2 == 0 ? new Color32(238, 222, 186, 255) : new Color32(196, 150, 110, 255));
                    for (int i = 0; i < 3; i++)
                        Visuals.Prim(PrimitiveType.Cylinder, "Thúng", root, new Vector3(-7.6f + i * 0.95f, 0.0f, 2.4f + (i % 2) * 0.8f), new Vector3(0.85f, 0.16f, 0.85f), new Color32(170, 136, 84, 255));
                    break;
                case Venue.BenDo:
                    var water = Visuals.Prim(PrimitiveType.Cube, "Sông", root, new Vector3(0, -0.12f, 12f), new Vector3(40f, 0.05f, 8f), new Color32(104, 140, 140, 255));
                    water.AddComponent<WaterBob>();
                    var boat = Visuals.Prim(PrimitiveType.Cube, "Đò", root, new Vector3(-4f, 0.05f, 10.2f), new Vector3(3.6f, 0.3f, 0.9f), WoodDark);
                    boat.AddComponent<WaterBob>();
                    Visuals.Prim(PrimitiveType.Cube, "Bến", root, new Vector3(0, -0.14f, 8.4f), new Vector3(40f, 0.05f, 0.6f), Wood);
                    break;
                case Venue.LangGom:
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -8.4f + (i % 3) * 0.95f + (i / 3) * 14.9f;
                        Visuals.Prim(PrimitiveType.Sphere, "Chum", root, new Vector3(x, 0.3f, 7.4f + (i % 2) * 0.8f), new Vector3(0.85f, 1f, 0.85f), new Color32(146, 100, 68, 255));
                    }
                    break;
                case Venue.PhuQuan:
                    BackWall(root, Lacquer);
                    for (int i = 0; i < 4; i++) Pillar(root, new Vector3(-7.6f + i * 5.07f, -0.16f, 6.6f), Lacquer);
                    Visuals.Prim(PrimitiveType.Cube, "Hoành phi", root, new Vector3(0, 1.3f, 6.75f), new Vector3(4f, 0.8f, 0.12f), WoodDark);
                    var title = Visuals.Label(root, "PHỦ QUAN", new Vector3(0, 1.3f, 6.67f), 0.08f, Brass);
                    title.transform.localRotation = Quaternion.identity;
                    break;
            }
            return th;
        }

        private static void BackWall(Transform root, Color color)
        {
            Visuals.Prim(PrimitiveType.Cube, "Vách", root, new Vector3(0, 2.4f, 6.9f), new Vector3(24f, 5.2f, 0.2f), color);
            for (int i = -5; i <= 5; i++) // nẹp ván dọc
                Visuals.Prim(PrimitiveType.Cube, "Nẹp", root, new Vector3(i * 2.2f, 2.4f, 6.78f), new Vector3(0.08f, 5.2f, 0.05f), color * 0.85f);
        }

        /// <summary>
        /// Góc ông đồ: đôi câu đối giấy đỏ trải trên sàn (vế trên bên phải khi nhìn vào, đọc từ xa xuống gần),
        /// nghiên mực và bút lông gác bên cạnh.
        /// </summary>
        private static void CalligraphyCorner(Transform root, Vector3 at)
        {
            FlatQuad(root, "Câu đối (vế trên)", at + new Vector3(0.35f, 0.005f, 0), new Vector2(0.5f, 3f), Color.white, "couplet_right", Vector2.one);
            FlatQuad(root, "Câu đối (vế dưới)", at + new Vector3(-0.35f, 0.005f, 0), new Vector2(0.5f, 3f), Color.white, "couplet_left", Vector2.one);
            var ink = at + new Vector3(0, 0, -1.95f);
            Visuals.Prim(PrimitiveType.Cube, "Nghiên mực", root, ink + new Vector3(0, 0.04f, 0), new Vector3(0.5f, 0.08f, 0.34f), new Color32(48, 48, 52, 255));
            Visuals.Prim(PrimitiveType.Cube, "Mực", root, ink + new Vector3(0, 0.085f, 0.03f), new Vector3(0.36f, 0.01f, 0.2f), new Color32(18, 18, 20, 255));
            var brush = Visuals.Prim(PrimitiveType.Cylinder, "Bút lông", root, ink + new Vector3(0.45f, 0.04f, 0.05f), new Vector3(0.035f, 0.32f, 0.035f), new Color32(150, 118, 70, 255));
            brush.transform.localRotation = Quaternion.Euler(90f, 20f, 0);
        }

        private static void Pillar(Transform root, Vector3 at, Color color)
        {
            Visuals.Prim(PrimitiveType.Cylinder, "Cột", root, at + new Vector3(0, 2.6f, 0), new Vector3(0.55f, 2.6f, 0.55f), color);
            Visuals.Prim(PrimitiveType.Cylinder, "Chân tảng", root, at + new Vector3(0, 0.08f, 0), new Vector3(0.85f, 0.08f, 0.85f), new Color32(150, 144, 132, 255));
        }

        /// <summary>Ấm trà và bốn chén men trắng vẽ lam trên khay gỗ.</summary>
        private static void TeaSet(Transform root, Vector3 at)
        {
            Visuals.Prim(PrimitiveType.Cylinder, "Khay trà", root, at + new Vector3(0, 0.02f, 0), new Vector3(1.3f, 0.03f, 1.3f), Wood);
            Visuals.Prim(PrimitiveType.Sphere, "Ấm", root, at + new Vector3(-0.2f, 0.22f, 0.15f), new Vector3(0.48f, 0.38f, 0.48f), Ceramic);
            Visuals.Prim(PrimitiveType.Cylinder, "Nắp ấm", root, at + new Vector3(-0.2f, 0.42f, 0.15f), new Vector3(0.16f, 0.03f, 0.16f), Blue);
            var spout = Visuals.Prim(PrimitiveType.Cylinder, "Vòi ấm", root, at + new Vector3(0.08f, 0.26f, 0.15f), new Vector3(0.06f, 0.14f, 0.06f), Ceramic);
            spout.transform.localRotation = Quaternion.Euler(0, 0, -55f);
            Visuals.Prim(PrimitiveType.Cylinder, "Vành ấm", root, at + new Vector3(-0.2f, 0.22f, 0.15f), new Vector3(0.5f, 0.015f, 0.5f), Blue);
            for (int i = 0; i < 4; i++)
            {
                var c = at + new Vector3(0.15f + (i % 2) * 0.28f, 0.08f, -0.25f + (i / 2) * 0.3f);
                Visuals.Prim(PrimitiveType.Cylinder, "Chén", root, c, new Vector3(0.18f, 0.06f, 0.18f), Ceramic);
                Visuals.Prim(PrimitiveType.Cylinder, "Nước trà", root, c + new Vector3(0, 0.05f, 0), new Vector3(0.14f, 0.005f, 0.14f), new Color32(150, 120, 50, 255));
            }
        }

        /// <summary>Khay trầu: lá trầu xếp quạt, quả cau bổ, vôi trong cối nhỏ.</summary>
        private static void BetelTray(Transform root, Vector3 at)
        {
            Visuals.Prim(PrimitiveType.Cylinder, "Khay trầu", root, at + new Vector3(0, 0.03f, 0), new Vector3(1.1f, 0.04f, 1.1f), Lacquer);
            Visuals.Prim(PrimitiveType.Cylinder, "Viền khay", root, at + new Vector3(0, 0.05f, 0), new Vector3(1.14f, 0.01f, 1.14f), Brass);
            for (int i = 0; i < 5; i++)
            {
                var leaf = Visuals.Prim(PrimitiveType.Sphere, "Lá trầu", root, at + new Vector3(-0.12f, 0.09f + i * 0.01f, 0.05f), new Vector3(0.26f, 0.02f, 0.4f), LeafGreen);
                leaf.transform.localRotation = Quaternion.Euler(0, -40f + i * 20f, 0);
            }
            for (int i = 0; i < 3; i++)
                Visuals.Prim(PrimitiveType.Sphere, "Cau", root, at + new Vector3(0.22f + (i % 2) * 0.14f, 0.12f, -0.2f + i * 0.14f), new Vector3(0.14f, 0.12f, 0.14f), new Color32(120, 140, 72, 255));
            Visuals.Prim(PrimitiveType.Cylinder, "Cối vôi", root, at + new Vector3(0.25f, 0.12f, 0.25f), new Vector3(0.16f, 0.07f, 0.16f), Ceramic);
        }

        /// <summary>Bình gốm cắm cành đào.</summary>
        private static void PeachBlossom(Transform parent, Vector3 at, float scale)
        {
            // Dựng ở cỡ gốc trong một nút con rồi thu cả cụm lại.
            var root = new GameObject("Bình đào").transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            root.localScale = Vector3.one * scale;
            at = Vector3.zero;
            Visuals.Prim(PrimitiveType.Sphere, "Bình", root, at + new Vector3(0, 0.45f, 0), new Vector3(0.75f, 0.9f, 0.75f), new Color32(92, 112, 120, 255));
            Visuals.Prim(PrimitiveType.Cylinder, "Cổ bình", root, at + new Vector3(0, 0.95f, 0), new Vector3(0.32f, 0.16f, 0.32f), new Color32(92, 112, 120, 255));
            var rnd = new System.Random(11);
            var branch = new Color32(74, 52, 40, 255);
            for (int b = 0; b < 5; b++)
            {
                float yaw = b * 72f + 20f, tilt = 18f + b % 3 * 9f, len = 1.5f + (b % 2) * 0.5f;
                var dir = Quaternion.Euler(tilt, yaw, 0) * Vector3.up;
                var mid = at + new Vector3(0, 1.05f, 0) + dir * len / 2f;
                var stick = Visuals.Prim(PrimitiveType.Cylinder, "Cành", root, mid, new Vector3(0.05f, len / 2f, 0.05f), branch);
                stick.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                for (int k = 0; k < 7; k++)
                {
                    var p = at + new Vector3(0, 1.05f, 0) + dir * len * (0.35f + 0.65f * (float)rnd.NextDouble())
                        + new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.25f;
                    float s = 0.1f + 0.06f * (float)rnd.NextDouble();
                    Visuals.Prim(PrimitiveType.Sphere, "Hoa đào", root, p, new Vector3(s, s, s), k % 3 == 0 ? (Color)new Color32(246, 206, 210, 255) : Blossom);
                }
            }
        }

        /// <summary>Đèn dầu: đế, bầu dầu, bóng thuỷ tinh, ánh lửa vàng ấm.</summary>
        private static void OilLamp(Transform root, Vector3 at)
        {
            Visuals.Prim(PrimitiveType.Cylinder, "Đế đèn", root, at + new Vector3(0, 0.04f, 0), new Vector3(0.5f, 0.04f, 0.5f), Brass);
            Visuals.Prim(PrimitiveType.Sphere, "Bầu dầu", root, at + new Vector3(0, 0.22f, 0), new Vector3(0.42f, 0.3f, 0.42f), new Color32(170, 190, 170, 255));
            Visuals.Prim(PrimitiveType.Cylinder, "Bóng đèn", root, at + new Vector3(0, 0.62f, 0), new Vector3(0.24f, 0.26f, 0.24f), new Color32(236, 232, 214, 255));
            var flame = Visuals.Prim(PrimitiveType.Sphere, "Ngọn lửa", root, at + new Vector3(0, 0.56f, 0), new Vector3(0.07f, 0.14f, 0.07f), new Color32(255, 200, 90, 255));
            var glow = new GameObject("Ánh đèn").AddComponent<Light>();
            glow.transform.SetParent(flame.transform.parent, false);
            glow.transform.localPosition = at + new Vector3(0, 0.8f, 0);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.78f, 0.45f);
            glow.range = 4.5f;
            glow.intensity = 0.9f;
        }

        /// <summary>Hai cặp bánh chưng gói lá dong, buộc lạt.</summary>
        private static void BanhChung(Transform root, Vector3 at)
        {
            for (int i = 0; i < 2; i++)
            {
                var c = at + new Vector3(0, 0.16f + i * 0.32f, 0);
                var cake = Visuals.Prim(PrimitiveType.Cube, "Bánh chưng", root, c, new Vector3(0.75f, 0.3f, 0.75f), new Color32(78, 112, 70, 255));
                cake.transform.localRotation = Quaternion.Euler(0, i * 12f, 0);
                foreach (float off in new[] { -0.18f, 0.18f })
                {
                    Visuals.Prim(PrimitiveType.Cube, "Lạt", cake.transform, new Vector3(off, 0, 0), new Vector3(0.05f, 1.02f, 1.02f), new Color32(190, 176, 130, 255));
                    Visuals.Prim(PrimitiveType.Cube, "Lạt", cake.transform, new Vector3(0, 0, off), new Vector3(1.02f, 1.02f, 0.05f), new Color32(190, 176, 130, 255));
                }
            }
        }

        /// <summary>Khay gỗ mộc của mỗi người: đáy + 4 gờ gỗ sẫm.</summary>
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
