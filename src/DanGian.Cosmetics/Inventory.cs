using System;
using System.Collections.Generic;

namespace DanGian.Cosmetics
{
    public enum GrantSource
    {
        Purchase,
        Reward,
        Event,
        Season,
        Gift,
    }

    /// <summary>Vật phẩm một người chơi sở hữu. Trên production, server là nguồn sự thật (client chỉ hiển thị).</summary>
    public sealed class PlayerInventory
    {
        private readonly CosmeticCatalog _catalog;
        private readonly Dictionary<string, GrantSource> _owned = new Dictionary<string, GrantSource>();

        public PlayerInventory(CosmeticCatalog catalog) { _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog)); }

        public IReadOnlyDictionary<string, GrantSource> Owned => _owned;

        /// <summary>Cấp vật phẩm (sau khi server xác nhận giao dịch / phần thưởng). Trả false nếu đã có.</summary>
        public bool Grant(string itemId, GrantSource source)
        {
            _catalog.Get(itemId);
            if (_owned.ContainsKey(itemId)) return false;
            _owned.Add(itemId, source);
            return true;
        }

        public bool Owns(string itemId) =>
            _owned.ContainsKey(itemId) || (_catalog.TryGet(itemId, out var item) && item.IsDefault);
    }
}
