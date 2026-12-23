#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Bản đồ cho bàn cờ tướng: bàn cờ là một "sa bàn" có sông thật chảy ngang giữa,
    /// đặt trong các khung cảnh khác nhau. Mọi thứ dựng bằng khối cơ bản; thay bằng prefab khi có đồ hoạ.
    /// </summary>
    public static class BattleMaps
    {
        public sealed class Map
        {
            public string Id = "", Name = "", Description = "";
            public Color Sky, Land, LandSide, Line, Water, Riverbed, Bank;
            public float RiverWaves = 0.04f, FlowSpeed = 0.6f;
        }

        public static readonly IReadOnlyList<Map> All = new[]
        {
            new Map
            {
                Id = "tien_co", Name = "Bàn cờ tiên", Description = "Hai vị tiên ngồi trên đỉnh núi mây, đấu trí trên sa bàn có suối tiên chảy giữa.",
                Sky = new Color(0.62f, 0.72f, 0.86f), Land = new Color(0.72f, 0.66f, 0.5f), LandSide = new Color(0.5f, 0.45f, 0.38f),
                Line = new Color(0.25f, 0.18f, 0.12f), Water = new Color(0.35f, 0.65f, 0.75f), Riverbed = new Color(0.3f, 0.35f, 0.33f),
                Bank = new Color(0.55f, 0.55f, 0.5f), RiverWaves = 0.03f, FlowSpeed = 0.5f,
            },
            new Map
            {
                Id = "bach_dang", Name = "Sông Bạch Đằng", Description = "Cửa sông rộng, cọc gỗ cắm giữa dòng nước triều.",
                Sky = new Color(0.55f, 0.6f, 0.62f), Land = new Color(0.47f, 0.42f, 0.3f), LandSide = new Color(0.33f, 0.28f, 0.2f),
                Line = new Color(0.18f, 0.13f, 0.08f), Water = new Color(0.25f, 0.4f, 0.42f), Riverbed = new Color(0.2f, 0.22f, 0.18f),
                Bank = new Color(0.4f, 0.36f, 0.26f), RiverWaves = 0.06f, FlowSpeed = 1.1f,
            },
            new Map
            {
                Id = "dong_lua", Name = "Đồng lúa làng quê", Description = "Hai bên là ruộng lúa, giữa là con kênh nhỏ, xa xa luỹ tre.",
                Sky = new Color(0.68f, 0.82f, 0.95f), Land = new Color(0.55f, 0.68f, 0.32f), LandSide = new Color(0.42f, 0.32f, 0.2f),
                Line = new Color(0.3f, 0.22f, 0.1f), Water = new Color(0.4f, 0.55f, 0.45f), Riverbed = new Color(0.3f, 0.28f, 0.2f),
                Bank = new Color(0.45f, 0.55f, 0.28f), RiverWaves = 0.025f, FlowSpeed = 0.35f,
            },
        };

        /// <summary>Khoảng hở thêm giữa hàng 4 và hàng 5 dành cho dòng sông (mỗi bên).</summary>
        public const float RiverGap = 0.45f;

        public static float RankZ(int rank) => rank - 4.5f + (rank <= 4 ? -RiverGap : RiverGap);

        public static int ZToRank(float z)
        {
            float shifted = z < 0 ? z + RiverGap : z - RiverGap;
            return Mathf.RoundToInt(shifted + 4.5f);
        }

        public static void Build(Transform root, Map map, Camera cam)
        {
            cam.backgroundColor = map.Sky;
            float edge = RankZ(9) + 0.7f;          // mép ngoài sa bàn
            float landDepth = edge - (0.5f + RiverGap - 0.25f);
            float landCenter = edge - landDepth / 2f;

            // Hai bờ đất (sa bàn), phía dưới là thành đất.
            foreach (float sign in new[] { -1f, 1f })
            {
                Visuals.Prim(PrimitiveType.Cube, "Đất", root, new Vector3(0, -0.15f, sign * landCenter), new Vector3(9.4f, 0.3f, landDepth), map.Land);
                Visuals.Prim(PrimitiveType.Cube, "Thành đất", root, new Vector3(0, -0.6f, sign * landCenter), new Vector3(9.6f, 0.6f, landDepth + 0.2f), map.LandSide);
            }

            // Lòng sông thấp hơn mặt đất; nước chảy ngang, tràn ra hai bên sa bàn.
            float riverWidth = 2f * (0.5f + RiverGap - 0.25f);
            Visuals.Prim(PrimitiveType.Cube, "Lòng sông", root, new Vector3(0, -0.75f, 0), new Vector3(30f, 0.2f, riverWidth + 0.4f), map.Riverbed);
            var water = new GameObject("Sông");
            water.transform.SetParent(root, false);
            water.transform.localPosition = new Vector3(0, -0.32f, 0);
            var river = water.AddComponent<RiverSurface>();
            river.Init(30f, riverWidth + 0.2f, map.Water, map.RiverWaves, map.FlowSpeed);

            // Bờ đá, lau sậy dọc hai bờ (dưới mép sa bàn để không che giao điểm).
            var rng = new System.Random(map.Id.GetHashCode());
            for (int i = 0; i < 40; i++)
            {
                float x = -14f + (float)rng.NextDouble() * 28f;
                if (Mathf.Abs(x) < 4.9f && rng.NextDouble() < 0.7) continue;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float z = side * (riverWidth / 2f + 0.05f);
                float s = 0.2f + (float)rng.NextDouble() * 0.35f;
                Visuals.Prim(PrimitiveType.Sphere, "Đá", root, new Vector3(x, -0.35f, z), new Vector3(s * 1.4f, s * 0.7f, s), map.Bank);
                if (rng.NextDouble() < 0.5)
                    for (int k = 0; k < 4; k++)
                        Visuals.Prim(PrimitiveType.Cylinder, "Sậy", root, new Vector3(x + k * 0.07f, -0.05f, z + side * 0.08f),
                            new Vector3(0.025f, 0.35f + k * 0.05f, 0.025f), new Color(0.4f, 0.55f, 0.25f));
            }

            switch (map.Id)
            {
                case "tien_co": BuildImmortals(root, edge); break;
                case "bach_dang": BuildStakes(root, riverWidth, rng); break;
                case "dong_lua": BuildPaddies(root, edge, rng); break;
            }
        }

        private static void BuildImmortals(Transform root, float edge)
        {
            // Núi mây dưới sa bàn.
            Visuals.Prim(PrimitiveType.Cylinder, "Đỉnh núi", root, new Vector3(0, -2.5f, 0), new Vector3(18f, 2f, 16f), new Color(0.45f, 0.48f, 0.45f));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var cloud = Visuals.Prim(PrimitiveType.Sphere, "Mây", root, new Vector3(Mathf.Cos(a) * 11f, -1.2f + (i % 3) * 0.4f, Mathf.Sin(a) * 10f),
                    new Vector3(4f, 1.3f, 2.5f), new Color(0.97f, 0.97f, 1f));
                cloud.AddComponent<Drift>();
            }
            // Hai vị tiên khổng lồ ngồi hai đầu: tiên áo đỏ (phía người chơi) và tiên áo đen (phía đối thủ).
            Immortal(root, new Vector3(0, -1f, edge + 4.2f), 180f, new Color(0.15f, 0.15f, 0.2f));
            Immortal(root, new Vector3(0, -1f, -edge - 6.5f), 0f, new Color(0.6f, 0.1f, 0.08f));
        }

        private static void Immortal(Transform root, Vector3 at, float yaw, Color robe)
        {
            var t = new GameObject("Vị tiên").transform;
            t.SetParent(root, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            var skin = new Color(0.93f, 0.8f, 0.65f);
            Visuals.Prim(PrimitiveType.Capsule, "Thân", t, new Vector3(0, 2.6f, 0), new Vector3(3.2f, 2.6f, 2.4f), robe);
            Visuals.Prim(PrimitiveType.Cube, "Vạt áo", t, new Vector3(0, 0.6f, 1.4f), new Vector3(4.2f, 1.2f, 2.6f), robe * 0.9f);
            Visuals.Prim(PrimitiveType.Sphere, "Đầu", t, new Vector3(0, 5.6f, 0.2f), new Vector3(1.4f, 1.6f, 1.4f), skin);
            Visuals.Prim(PrimitiveType.Cube, "Râu", t, new Vector3(0, 4.8f, 0.85f), new Vector3(0.6f, 1.2f, 0.2f), new Color(0.95f, 0.95f, 0.95f));
            Visuals.Prim(PrimitiveType.Cylinder, "Mũ", t, new Vector3(0, 6.5f, 0.1f), new Vector3(0.9f, 0.4f, 0.9f), Visuals.Ink);
            foreach (float sx in new[] { -1f, 1f })
                Visuals.Prim(PrimitiveType.Capsule, "Tay", t, new Vector3(sx * 1.4f, 2.2f, 1.6f), new Vector3(0.8f, 1.4f, 0.8f), robe)
                    .transform.localRotation = Quaternion.Euler(70f, 0, sx * 10f);
            t.gameObject.AddComponent<Breathe>();
        }

        private static void BuildStakes(Transform root, float riverWidth, System.Random rng)
        {
            Visuals.Prim(PrimitiveType.Cube, "Bãi bồi", root, new Vector3(0, -0.9f, 0), new Vector3(40f, 0.2f, 30f), new Color(0.35f, 0.32f, 0.24f));
            for (int i = 0; i < 26; i++)
            {
                float x = -13f + i * 1.05f + (float)rng.NextDouble() * 0.3f;
                if (Mathf.Abs(x) < 4.8f) continue;
                float z = ((float)rng.NextDouble() - 0.5f) * (riverWidth - 0.3f);
                var stake = Visuals.Prim(PrimitiveType.Cylinder, "Cọc", root, new Vector3(x, -0.15f, z), new Vector3(0.1f, 0.35f, 0.1f), new Color(0.3f, 0.2f, 0.12f));
                stake.transform.localRotation = Quaternion.Euler(25f, 0, ((float)rng.NextDouble() - 0.5f) * 20f);
            }
        }

        private static void BuildPaddies(Transform root, float edge, System.Random rng)
        {
            for (int i = -3; i <= 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    float z = (j == 0 ? -1 : 1) * (edge + 2f);
                    Visuals.Prim(PrimitiveType.Cube, "Ruộng", root, new Vector3(i * 4.2f, -0.5f, z), new Vector3(4f, 0.1f, 3.6f),
                        new Color(0.45f + (float)rng.NextDouble() * 0.1f, 0.62f, 0.25f));
                }
            for (int i = 0; i < 30; i++)
            {
                float x = -16f + i * 1.1f;
                Visuals.Prim(PrimitiveType.Cylinder, "Tre", root, new Vector3(x, 1.2f, edge + 6f + (i % 3) * 0.4f), new Vector3(0.15f, 2.4f + (i % 4) * 0.3f, 0.15f),
                    new Color(0.3f, 0.5f, 0.2f));
            }
        }
    }

    /// <summary>Mặt nước: lưới đỉnh dao động theo sóng chạy dọc dòng, có bọt / lá trôi.</summary>
    public sealed class RiverSurface : MonoBehaviour
    {
        private Mesh _mesh = null!;
        private Vector3[] _base = null!, _verts = null!;
        private float _waves, _flow, _length, _width;
        private readonly List<Transform> _foam = new List<Transform>();

        public void Init(float length, float width, Color color, float waves, float flow)
        {
            _waves = waves;
            _flow = flow;
            _length = length;
            _width = width;
            int nx = 120, nz = 8;
            _base = new Vector3[(nx + 1) * (nz + 1)];
            var tris = new int[nx * nz * 6];
            for (int z = 0, v = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++, v++)
                    _base[v] = new Vector3(-length / 2 + length * x / nx, 0, -width / 2 + width * z / nz);
            for (int z = 0, t = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int v = z * (nx + 1) + x;
                    tris[t++] = v; tris[t++] = v + nx + 1; tris[t++] = v + 1;
                    tris[t++] = v + 1; tris[t++] = v + nx + 1; tris[t++] = v + nx + 2;
                }
            _verts = (Vector3[])_base.Clone();
            _mesh = new Mesh { name = "Sông" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            var prim = GameObject.CreatePrimitive(PrimitiveType.Cube); // lấy material mặc định của pipeline hiện tại
            r.sharedMaterial = new Material(prim.GetComponent<Renderer>().sharedMaterial) { color = color };
            Destroy(prim);
            if (r.sharedMaterial.HasProperty("_Glossiness")) r.sharedMaterial.SetFloat("_Glossiness", 0.92f);
            if (r.sharedMaterial.HasProperty("_Smoothness")) r.sharedMaterial.SetFloat("_Smoothness", 0.92f);

            var rng = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                var f = Visuals.Prim(PrimitiveType.Cube, "Bọt", transform, new Vector3(-length / 2 + (float)rng.NextDouble() * length, 0.03f,
                    ((float)rng.NextDouble() - 0.5f) * width * 0.8f), new Vector3(0.18f, 0.01f, 0.1f),
                    i % 4 == 0 ? new Color(0.35f, 0.5f, 0.2f) : new Color(0.9f, 0.95f, 0.95f));
                _foam.Add(f.transform);
            }
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _verts.Length; i++)
            {
                var b = _base[i];
                float y = Mathf.Sin(b.x * 1.7f - t * _flow * 3f + b.z * 2f) * _waves
                        + Mathf.Sin(b.x * 3.9f - t * _flow * 5f - b.z * 3f) * _waves * 0.4f;
                _verts[i] = new Vector3(b.x, y, b.z);
            }
            _mesh.vertices = _verts;
            _mesh.RecalculateNormals();
            foreach (var f in _foam)
            {
                var p = f.localPosition;
                p.x += Time.deltaTime * _flow;
                if (p.x > _length / 2) p.x -= _length;
                p.y = Mathf.Sin(p.x * 1.7f - t * _flow * 3f + p.z * 2f) * _waves + 0.02f;
                f.localPosition = p;
                f.localRotation = Quaternion.Euler(0, p.x * 20f, 0);
            }
        }
    }

    /// <summary>Mây trôi chậm.</summary>
    public sealed class Drift : MonoBehaviour
    {
        private Vector3 _base;
        private float _phase;
        private void Start() { _base = transform.localPosition; _phase = Random.value * 10f; }
        private void Update() => transform.localPosition = _base + new Vector3(Mathf.Sin(Time.time * 0.1f + _phase) * 1.5f, Mathf.Sin(Time.time * 0.3f + _phase) * 0.15f, 0);
    }

    /// <summary>Thở nhẹ (nhân vật đứng yên vẫn có sức sống).</summary>
    public sealed class Breathe : MonoBehaviour
    {
        private Vector3 _scale;
        private void Start() => _scale = transform.localScale;
        private void Update() => transform.localScale = _scale * (1f + Mathf.Sin(Time.time * 1.2f) * 0.01f);
    }

    /// <summary>Hiệu ứng nước bắn: vài giọt nước văng lên rồi rơi xuống.</summary>
    public sealed class SplashFx : MonoBehaviour
    {
        private readonly List<(Transform t, Vector3 v)> _drops = new List<(Transform, Vector3)>();
        private float _age;

        public static void Spawn(Transform parent, Vector3 at, Color water)
        {
            var go = new GameObject("Nước bắn");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var fx = go.AddComponent<SplashFx>();
            for (int i = 0; i < 14; i++)
            {
                var d = Visuals.Prim(PrimitiveType.Sphere, "Giọt", go.transform, Vector3.zero, Vector3.one * Random.Range(0.06f, 0.12f), Color.Lerp(water, Color.white, 0.5f));
                var dir = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * new Vector3(Random.Range(0.4f, 1.2f), Random.Range(2f, 3.5f), 0);
                fx._drops.Add((d.transform, dir));
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            for (int i = 0; i < _drops.Count; i++)
            {
                var (t, v) = _drops[i];
                v += Vector3.down * 9f * Time.deltaTime;
                t.localPosition += v * Time.deltaTime;
                _drops[i] = (t, v);
            }
            if (_age > 0.9f) Destroy(gameObject);
        }
    }

    /// <summary>Quân bị ăn: bị đánh văng lên, xoay, thu nhỏ rồi biến mất.</summary>
    public sealed class KnockOut : MonoBehaviour
    {
        private Vector3 _velocity;
        private Vector3 _spin;
        private float _delay, _age;
        private Vector3 _scale;

        public static void Apply(GameObject piece, Vector3 awayFrom, float delay)
        {
            var k = piece.AddComponent<KnockOut>();
            var dir = piece.transform.localPosition - awayFrom;
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.back;
            k._velocity = dir.normalized * 3.5f + Vector3.up * 5f;
            k._spin = new Vector3(Random.Range(-720f, 720f), 0, Random.Range(-720f, 720f));
            k._delay = delay;
            k._scale = piece.transform.localScale;
        }

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }
            _age += Time.deltaTime;
            _velocity += Vector3.down * 14f * Time.deltaTime;
            transform.localPosition += _velocity * Time.deltaTime;
            transform.localRotation *= Quaternion.Euler(_spin * Time.deltaTime);
            transform.localScale = _scale * Mathf.Max(0f, 1f - _age / 0.8f);
            if (_age > 0.8f) Destroy(gameObject);
        }
    }
}
