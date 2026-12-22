using System;
using System.Collections.Generic;

namespace DanGian.Core
{
    /// <summary>
    /// Bộ sinh số ngẫu nhiên tất định (xoshiro256**), cùng seed cho cùng kết quả trên mọi nền tảng
    /// (Unity/iOS/Android/server). Dùng cho chia bài phía server và phát lại (replay) ván đấu.
    /// Không dùng System.Random vì thuật toán của nó không được cam kết giữ nguyên giữa các runtime.
    /// </summary>
    public sealed class DeterministicRng
    {
        private ulong _s0, _s1, _s2, _s3;

        public DeterministicRng(ulong seed)
        {
            ulong x = seed;
            _s0 = SplitMix64(ref x);
            _s1 = SplitMix64(ref x);
            _s2 = SplitMix64(ref x);
            _s3 = SplitMix64(ref x);
        }

        private static ulong SplitMix64(ref ulong x)
        {
            x += 0x9E3779B97F4A7C15UL;
            ulong z = x;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));

        public ulong NextULong()
        {
            ulong result = Rotl(_s1 * 5, 7) * 9;
            ulong t = _s1 << 17;
            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= t;
            _s3 = Rotl(_s3, 45);
            return result;
        }

        /// <summary>Số nguyên trong [0, maxExclusive), không lệch phân phối.</summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            ulong bound = (ulong)maxExclusive;
            ulong threshold = (0UL - bound) % bound;
            while (true)
            {
                ulong r = NextULong();
                if (r >= threshold) return (int)(r % bound);
            }
        }

        /// <summary>Xáo trộn Fisher–Yates tại chỗ.</summary>
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = NextInt(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
