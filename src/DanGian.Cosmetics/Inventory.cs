using System;
using System.Collections.Generic;
using System.Linq;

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

        /// <param name="unlockAll">Bản demo: coi như sở hữu mọi vật phẩm (không ghi gì vào danh sách đã mua).</param>
        public PlayerInventory(CosmeticCatalog catalog, bool unlockAll = false)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            UnlockAll = unlockAll;
        }

        /// <summary>Bản demo mở khoá tất cả.</summary>
        public bool UnlockAll { get; }

        public IReadOnlyDictionary<string, GrantSource> Owned => _owned;

        /// <summary>Cấp vật phẩm (sau khi server xác nhận giao dịch / phần thưởng). Trả false nếu đã có.</summary>
        public bool Grant(string itemId, GrantSource source)
        {
            _catalog.Get(itemId);
            if (_owned.ContainsKey(itemId)) return false;
            _owned.Add(itemId, source);
            return true;
        }

        /// <summary>Có trong danh sách đã nhận / đã mua (không tính mặc định, miễn phí hay chế độ demo).</summary>
        public bool HasGrant(string itemId) => _owned.ContainsKey(itemId);

        public bool Owns(string itemId)
        {
            if (_owned.ContainsKey(itemId)) return true;
            if (!_catalog.TryGet(itemId, out var item)) return false;
            return UnlockAll || item.IsDefault || item.IsFree;
        }

        /// <summary>Lưu danh sách đã nhận thành chuỗi "id:Nguồn;id:Nguồn".</summary>
        public string Export() =>
            string.Join(";", _owned.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + ":" + kv.Value));

        /// <summary>Nạp lại từ <see cref="Export"/>; bỏ qua mục hỏng hoặc vật phẩm không còn trong catalog.</summary>
        public void Import(string? data)
        {
            if (string.IsNullOrEmpty(data)) return;
            foreach (var part in data!.Split(';'))
            {
                var bits = part.Split(':');
                if (bits.Length != 2 || !_catalog.TryGet(bits[0], out _)) continue;
                if (!Enum.TryParse<GrantSource>(bits[1], out var source)) continue;
                if (!_owned.ContainsKey(bits[0])) _owned.Add(bits[0], source);
            }
        }
    }
}
