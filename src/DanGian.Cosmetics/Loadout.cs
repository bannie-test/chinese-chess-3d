using System;
using System.Collections.Generic;
using System.Linq;

namespace DanGian.Cosmetics
{
    /// <summary>Thời điểm trong ván mà lớp hiển thị cần chọn animation. Ứng dụng tự ánh xạ sự kiện luật sang đây.</summary>
    public enum PresentationTrigger
    {
        PieceMoved,
        PieceCaptured,
        CheckGiven,
        ComboPlayed,
        TrickWon,
        Victory,
    }

    /// <summary>Vật phẩm đang trang bị của một người chơi, theo từng game.</summary>
    public sealed class Loadout
    {
        private readonly CosmeticCatalog _catalog;
        private readonly PlayerInventory _inventory;
        private readonly Dictionary<(GameScope, CosmeticCategory), string> _equipped =
            new Dictionary<(GameScope, CosmeticCategory), string>();

        public Loadout(CosmeticCatalog catalog, PlayerInventory inventory)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        /// <summary>Trang bị vật phẩm cho một game. Ném lỗi nếu chưa sở hữu hoặc sai game.</summary>
        public void Equip(GameScope game, string itemId)
        {
            if (game == GameScope.Any) throw new ArgumentException("Phải chọn game cụ thể.", nameof(game));
            var item = _catalog.Get(itemId);
            if (!_inventory.Owns(itemId)) throw new InvalidOperationException("Chưa sở hữu vật phẩm: " + itemId);
            if (item.Scope != GameScope.Any && item.Scope != game)
                throw new InvalidOperationException(itemId + " không dùng được cho " + game);
            _equipped[(game, item.Category)] = itemId;
        }

        public void Unequip(GameScope game, CosmeticCategory category) => _equipped.Remove((game, category));

        /// <summary>Vật phẩm đang dùng, hoặc mặc định nếu chưa chọn.</summary>
        public CosmeticItem? GetEquipped(GameScope game, CosmeticCategory category)
        {
            if (_equipped.TryGetValue((game, category), out var id) && _catalog.TryGet(id, out var item)) return item;
            return _catalog.DefaultFor(category, game);
        }

        public CosmeticItem? ResolveAnimation(GameScope game, PresentationTrigger trigger)
        {
            CosmeticCategory category;
            switch (trigger)
            {
                case PresentationTrigger.PieceMoved: category = CosmeticCategory.MoveAnimation; break;
                case PresentationTrigger.PieceCaptured: category = CosmeticCategory.CaptureAnimation; break;
                case PresentationTrigger.CheckGiven: category = CosmeticCategory.CheckAnimation; break;
                case PresentationTrigger.ComboPlayed: category = CosmeticCategory.ComboAnimation; break;
                case PresentationTrigger.TrickWon: category = CosmeticCategory.TrickWonAnimation; break;
                default: category = CosmeticCategory.VictoryAnimation; break;
            }
            return GetEquipped(game, category);
        }

        /// <summary>
        /// Phần trang bị gửi cho đối thủ / khán giả: chỉ các loại Public.
        /// Loại ViewerOnly (bộ quân, bàn, mặt bài...) không gửi đi; đối thủ luôn thấy theo lựa chọn của chính họ.
        /// </summary>
        public IReadOnlyDictionary<CosmeticCategory, string> PublicSnapshot(GameScope game)
        {
            var result = new Dictionary<CosmeticCategory, string>();
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
            {
                if (CosmeticItem.VisibilityOf(c) != CosmeticVisibility.Public) continue;
                var item = GetEquipped(game, c);
                if (item != null) result[c] = item.Id;
            }
            return result;
        }
    }

    /// <summary>Giới hạn tần suất biểu cảm để không dùng emote quấy rối / làm phân tâm đối thủ.</summary>
    public sealed class EmoteThrottle
    {
        private readonly int _maxPerWindow;
        private readonly long _windowMs;
        private readonly Queue<long> _recent = new Queue<long>();

        public EmoteThrottle(int maxPerWindow = 3, long windowMs = 10_000)
        {
            _maxPerWindow = maxPerWindow;
            _windowMs = windowMs;
        }

        /// <summary>Thử gửi emote tại thời điểm <paramref name="nowMs"/>; false nếu đang bị giới hạn.</summary>
        public bool TrySend(long nowMs)
        {
            while (_recent.Count > 0 && nowMs - _recent.Peek() >= _windowMs) _recent.Dequeue();
            if (_recent.Count >= _maxPerWindow) return false;
            _recent.Enqueue(nowMs);
            return true;
        }
    }
}
