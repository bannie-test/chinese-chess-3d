#nullable enable
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Hình học bàn cờ 3D: toạ độ z của từng hàng (giữa hàng 4 và 5 có thêm khoảng cho dải sông của ảnh bàn cờ).
    /// Trước đây file này còn dựng "sa bàn chiến trường" (sông chảy, cỏ, núi, cây quanh bàn); đã bỏ theo góp ý
    /// người chơi (bối cảnh quanh bàn rối mắt) — giờ chỉ còn bàn cờ trên nền trơn.
    /// </summary>
    public static class BoardGeometry
    {
        /// <summary>Khoảng hở thêm giữa hàng 4 và hàng 5 dành cho dòng sông (mỗi bên).</summary>
        public const float RiverGap = 0.45f;

        public static float RankZ(int rank) => rank - 4.5f + (rank <= 4 ? -RiverGap : RiverGap);

        public static int ZToRank(float z)
        {
            float shifted = z < 0 ? z + RiverGap : z - RiverGap;
            return Mathf.RoundToInt(shifted + 4.5f);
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
