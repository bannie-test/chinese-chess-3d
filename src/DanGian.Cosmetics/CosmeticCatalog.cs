using System;
using System.Collections.Generic;
using System.Linq;

namespace DanGian.Cosmetics
{
    /// <summary>Danh mục mọi vật phẩm đang bán / phát thưởng. Mọi vật phẩm phải qua <see cref="CosmeticPolicy"/>.</summary>
    public sealed class CosmeticCatalog
    {
        private readonly Dictionary<string, CosmeticItem> _items = new Dictionary<string, CosmeticItem>();

        public CosmeticPolicy Policy { get; }

        public CosmeticCatalog(CosmeticPolicy? policy = null) { Policy = policy ?? CosmeticPolicy.Default; }

        public IEnumerable<CosmeticItem> Items => _items.Values;

        public void Register(CosmeticItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var errors = Policy.Validate(item);
            if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors), nameof(item));
            if (_items.ContainsKey(item.Id)) throw new ArgumentException("Trùng id: " + item.Id, nameof(item));
            if (item.IsDefault && _items.Values.Any(i => i.IsDefault && i.Category == item.Category && i.Scope == item.Scope))
                throw new ArgumentException("Đã có vật phẩm mặc định cho " + item.Category + "/" + item.Scope, nameof(item));
            _items.Add(item.Id, item);
        }

        public bool TryGet(string id, out CosmeticItem item)
        {
            if (id != null && _items.TryGetValue(id, out var found)) { item = found; return true; }
            item = null!;
            return false;
        }

        public CosmeticItem Get(string id) =>
            TryGet(id, out var item) ? item : throw new KeyNotFoundException("Không có vật phẩm: " + id);

        public CosmeticItem? DefaultFor(CosmeticCategory category, GameScope scope)
        {
            return _items.Values.FirstOrDefault(i => i.IsDefault && i.Category == category && i.Scope == scope)
                ?? _items.Values.FirstOrDefault(i => i.IsDefault && i.Category == category && i.Scope == GameScope.Any);
        }
    }
}
