using System;
using System.Collections.Generic;
using System.Linq;

namespace DanGian.Cosmetics
{
    /// <summary>
    /// Pha sẵn sàng đầu ván: mỗi người chơi được chọn skin trong tối đa <see cref="DefaultSeconds"/> giây.
    /// Ván bắt đầu ngay khi mọi người bấm sẵn sàng, hoặc khi hết giờ. Từ lúc bắt đầu, skin bị khoá đến hết ván.
    /// Thời gian truyền vào dạng giây (đồng hồ của client hoặc server), để lớp này không phụ thuộc engine.
    /// </summary>
    public sealed class SkinPickPhase
    {
        public const double DefaultSeconds = 60.0;

        private readonly Dictionary<string, string> _skins = new Dictionary<string, string>();
        private readonly HashSet<string> _ready = new HashSet<string>();
        private readonly Func<string, bool> _canUse;
        private readonly double _start;
        private double? _startedAt;

        /// <param name="initialSkins">Người chơi → skin chọn sẵn (thường là skin đã dùng lần trước).</param>
        /// <param name="canUse">Skin nào người chơi được phép dùng (mặc định: mọi skin).</param>
        public SkinPickPhase(IReadOnlyDictionary<string, string> initialSkins, double now, double seconds = DefaultSeconds, Func<string, bool>? canUse = null)
        {
            if (initialSkins.Count == 0) throw new ArgumentException("cần ít nhất một người chơi", nameof(initialSkins));
            if (seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            foreach (var kv in initialSkins) _skins[kv.Key] = kv.Value;
            _canUse = canUse ?? (_ => true);
            _start = now;
            Seconds = seconds;
        }

        public double Seconds { get; }
        public IEnumerable<string> Players => _skins.Keys;

        /// <summary>Cập nhật trạng thái theo giờ hiện tại; trả true nếu ván đã bắt đầu.</summary>
        public bool Tick(double now)
        {
            if (_startedAt == null && now - _start >= Seconds) _startedAt = _start + Seconds;
            return _startedAt != null;
        }

        public bool IsStarted(double now) => Tick(now);

        /// <summary>Thời điểm ván bắt đầu (null nếu chưa).</summary>
        public double? StartedAt => _startedAt;

        public double Remaining(double now) => Tick(now) ? 0 : Math.Max(0, Seconds - (now - _start));

        public string SkinOf(string player) => _skins[player];

        public bool IsReady(string player) => _ready.Contains(player);

        /// <summary>Đổi skin; bị từ chối khi đã sẵn sàng, ván đã bắt đầu hoặc không được dùng skin đó.</summary>
        public bool Choose(string player, string skinId, double now)
        {
            if (Tick(now) || !_skins.ContainsKey(player) || _ready.Contains(player) || !_canUse(skinId)) return false;
            _skins[player] = skinId;
            return true;
        }

        /// <summary>Bấm sẵn sàng (không huỷ được). Đủ mọi người thì ván bắt đầu ngay.</summary>
        public bool SetReady(string player, double now)
        {
            if (Tick(now) || !_skins.ContainsKey(player)) return false;
            _ready.Add(player);
            if (_skins.Keys.All(_ready.Contains)) _startedAt = now;
            return true;
        }
    }
}
