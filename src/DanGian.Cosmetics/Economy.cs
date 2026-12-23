using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DanGian.Cosmetics
{
    /// <summary>Nguồn vàng. Vàng chỉ dùng mua đồ trang trí, không bao giờ mua được lợi thế trong ván.</summary>
    public enum GoldSource
    {
        /// <summary>Nạp tiền (mua gói vàng qua cửa hàng ứng dụng).</summary>
        TopUp,
        /// <summary>Xem quảng cáo có thưởng.</summary>
        RewardedAd,
        /// <summary>Quà / bồi thường do hệ thống phát.</summary>
        Grant,
        /// <summary>Tiêu vàng (số âm).</summary>
        Spend,
    }

    public readonly struct GoldEntry
    {
        public GoldEntry(GoldSource source, int amount, string reference)
        {
            Source = source;
            Amount = amount;
            Reference = reference;
        }

        public GoldSource Source { get; }
        public int Amount { get; }
        public string Reference { get; }
    }

    /// <summary>
    /// Ví vàng. Bản demo giữ trên máy; production thì server giữ số dư và client chỉ hiển thị.
    /// Mọi thay đổi đi qua sổ cái để đối soát.
    /// </summary>
    public sealed class GoldWallet
    {
        private readonly List<GoldEntry> _ledger = new List<GoldEntry>();

        public GoldWallet(int balance = 0)
        {
            if (balance < 0) throw new ArgumentOutOfRangeException(nameof(balance));
            Balance = balance;
        }

        public int Balance { get; private set; }
        public IReadOnlyList<GoldEntry> Ledger => _ledger;

        public void Credit(GoldSource source, int amount, string reference = "")
        {
            if (source == GoldSource.Spend) throw new ArgumentException("Dùng TrySpend để tiêu vàng.", nameof(source));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            checked { Balance += amount; }
            _ledger.Add(new GoldEntry(source, amount, reference));
        }

        public bool TrySpend(int amount, string reference)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > Balance) return false;
            Balance -= amount;
            _ledger.Add(new GoldEntry(GoldSource.Spend, -amount, reference));
            return true;
        }
    }

    /// <summary>Gói nạp vàng. Giá tiền thật do cửa hàng ứng dụng quyết định theo từng nước; ở đây chỉ là nhãn.</summary>
    public sealed class GoldPack
    {
        public string Id { get; init; } = "";
        public int Gold { get; init; }
        public int BonusGold { get; init; }
        public string PriceLabel { get; init; } = "";
        public int TotalGold => Gold + BonusGold;
    }

    public static class GoldPacks
    {
        public static IReadOnlyList<GoldPack> All { get; } = new[]
        {
            new GoldPack { Id = "gold.pack_small", Gold = 500, PriceLabel = "22.000 ₫" },
            new GoldPack { Id = "gold.pack_medium", Gold = 1200, BonusGold = 200, PriceLabel = "49.000 ₫" },
            new GoldPack { Id = "gold.pack_large", Gold = 2600, BonusGold = 700, PriceLabel = "99.000 ₫" },
        };

        public static GoldPack Get(string id) =>
            All.FirstOrDefault(p => p.Id == id) ?? throw new KeyNotFoundException("Không có gói: " + id);
    }

    /// <summary>
    /// Nhận vàng từ nạp tiền. Mỗi biên nhận chỉ cộng một lần (cửa hàng ứng dụng có thể gửi lại cùng giao dịch).
    /// Production: server xác minh biên nhận với Apple / Google trước khi gọi.
    /// </summary>
    public sealed class TopUpProcessor
    {
        private readonly HashSet<string> _receipts = new HashSet<string>(StringComparer.Ordinal);

        public IEnumerable<string> Receipts => _receipts;

        public bool Apply(GoldWallet wallet, string packId, string receiptId)
        {
            if (string.IsNullOrEmpty(receiptId)) throw new ArgumentException("Thiếu mã biên nhận.", nameof(receiptId));
            var pack = GoldPacks.Get(packId);
            if (!_receipts.Add(receiptId)) return false;
            wallet.Credit(GoldSource.TopUp, pack.TotalGold, packId + "#" + receiptId);
            return true;
        }

        public void Restore(IEnumerable<string> receipts)
        {
            foreach (var r in receipts) if (!string.IsNullOrEmpty(r)) _receipts.Add(r);
        }
    }

    /// <summary>
    /// Quảng cáo có thưởng: số vàng mỗi lần, trần mỗi ngày và khoảng nghỉ giữa hai lần.
    /// Ngày tính theo UTC. Production: chỉ cộng khi server nhận xác minh phía máy chủ (SSV) của mạng quảng cáo.
    /// </summary>
    public sealed class RewardedAdTracker
    {
        public int GoldPerAd { get; init; } = 30;
        public int MaxPerDay { get; init; } = 8;
        public TimeSpan Cooldown { get; init; } = TimeSpan.FromSeconds(30);

        public DateTime Day { get; private set; } = DateTime.MinValue;
        public int WatchedToday { get; private set; }
        public DateTime LastWatched { get; private set; } = DateTime.MinValue;

        public int RemainingToday(DateTime utcNow) => utcNow.Date == Day ? Math.Max(0, MaxPerDay - WatchedToday) : MaxPerDay;

        public TimeSpan CooldownLeft(DateTime utcNow)
        {
            var left = LastWatched + Cooldown - utcNow;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }

        public bool CanWatch(DateTime utcNow) => RemainingToday(utcNow) > 0 && CooldownLeft(utcNow) == TimeSpan.Zero;

        /// <summary>Gọi khi người chơi xem hết quảng cáo. Trả số vàng nhận được (0 nếu không hợp lệ).</summary>
        public int Claim(GoldWallet wallet, DateTime utcNow)
        {
            if (!CanWatch(utcNow)) return 0;
            if (utcNow.Date != Day)
            {
                Day = utcNow.Date;
                WatchedToday = 0;
            }
            WatchedToday++;
            LastWatched = utcNow;
            wallet.Credit(GoldSource.RewardedAd, GoldPerAd, "ad@" + utcNow.ToString("o", CultureInfo.InvariantCulture));
            return GoldPerAd;
        }

        public string Export() =>
            Day.Ticks.ToString(CultureInfo.InvariantCulture) + "|" + WatchedToday.ToString(CultureInfo.InvariantCulture) + "|" +
            LastWatched.Ticks.ToString(CultureInfo.InvariantCulture);

        public void Import(string? data)
        {
            var bits = (data ?? "").Split('|');
            if (bits.Length != 3) return;
            if (long.TryParse(bits[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var day) &&
                int.TryParse(bits[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var watched) &&
                long.TryParse(bits[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var last) &&
                day >= 0 && day <= DateTime.MaxValue.Ticks && last >= 0 && last <= DateTime.MaxValue.Ticks && watched >= 0)
            {
                Day = new DateTime(day, DateTimeKind.Utc);
                WatchedToday = watched;
                LastWatched = new DateTime(last, DateTimeKind.Utc);
            }
        }
    }

    public enum PurchaseResult
    {
        Ok,
        AlreadyOwned,
        NotForSale,
        NotEnoughGold,
    }

    /// <summary>Cửa hàng: đổi vàng lấy vật phẩm trang trí.</summary>
    public sealed class CosmeticShop
    {
        private readonly CosmeticCatalog _catalog;
        private readonly PlayerInventory _inventory;
        private readonly GoldWallet _wallet;

        public CosmeticShop(CosmeticCatalog catalog, PlayerInventory inventory, GoldWallet wallet)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        }

        public PurchaseResult CanBuy(string itemId)
        {
            var item = _catalog.Get(itemId);
            if (_inventory.Owns(itemId)) return PurchaseResult.AlreadyOwned;
            if (item.PriceGold <= 0) return PurchaseResult.NotForSale;
            if (_wallet.Balance < item.PriceGold) return PurchaseResult.NotEnoughGold;
            return PurchaseResult.Ok;
        }

        /// <summary>Mua bằng vàng: trừ vàng và cấp vật phẩm cùng lúc, hoặc không làm gì.</summary>
        public PurchaseResult Buy(string itemId)
        {
            var result = CanBuy(itemId);
            if (result != PurchaseResult.Ok) return result;
            var item = _catalog.Get(itemId);
            if (!_wallet.TrySpend(item.PriceGold, itemId)) return PurchaseResult.NotEnoughGold;
            _inventory.Grant(itemId, GrantSource.Purchase);
            return PurchaseResult.Ok;
        }
    }
}
