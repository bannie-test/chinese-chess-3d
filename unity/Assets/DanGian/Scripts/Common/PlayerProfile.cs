#nullable enable
using System;
using DanGian.Cosmetics;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>Cờ của bản build. Bản demo mở khoá mọi skin; bản phát hành đặt false.</summary>
    public static class DemoBuild
    {
        /// <summary>
        /// true: mọi skin đều dùng được, không cần vàng (bản demo).
        /// false: chỉ bộ mặc định + một bộ tặng mỗi game là miễn phí (Tam cúc: Gốc, Thủy mặc; cờ tướng: Gỗ khắc, Đông Hồ), các bộ khác mua bằng vàng.
        /// </summary>
        public static readonly bool UnlockAllSkins = true;
    }

    /// <summary>
    /// Hồ sơ người chơi trên máy: ví vàng, đồ đã mua, skin đang dùng. Lưu bằng PlayerPrefs.
    /// Bản demo giữ mọi thứ trên máy. Bản phát hành phải để server giữ số dư và xác minh
    /// biên nhận nạp tiền / quảng cáo; client chỉ hiển thị.
    /// </summary>
    public sealed class PlayerProfile
    {
        private const string KeyGold = "dangian.gold";
        private const string KeyOwned = "dangian.owned";
        private const string KeyAds = "dangian.ads";
        private const string KeyReceipts = "dangian.receipts";
        private const string KeySkin = "dangian.card_skin";
        private const string KeyPieceSkin = "dangian.piece_skin";

        private static PlayerProfile? _instance;
        public static PlayerProfile Instance => _instance ??= new PlayerProfile();

        public CosmeticCatalog Catalog { get; } = new CosmeticCatalog();
        public PlayerInventory Inventory { get; }
        public GoldWallet Wallet { get; }
        public RewardedAdTracker Ads { get; } = new RewardedAdTracker();
        public TopUpProcessor TopUps { get; } = new TopUpProcessor();
        public CosmeticShop Shop { get; }
        public Loadout Loadout { get; }

        /// <summary>Báo khi skin đang dùng đổi (để vẽ lại bài).</summary>
        public event Action? SkinChanged;

        /// <summary>Báo khi bộ quân cờ tướng đang dùng đổi (để vẽ lại quân và bàn).</summary>
        public event Action? PieceSkinChanged;

        private PlayerProfile()
        {
            TamCucCardSkins.Register(Catalog);
            CoTuongSkins.Register(Catalog);
            Inventory = new PlayerInventory(Catalog, DemoBuild.UnlockAllSkins);
            Inventory.Import(PlayerPrefs.GetString(KeyOwned, ""));
            Wallet = new GoldWallet(Mathf.Max(0, PlayerPrefs.GetInt(KeyGold, 0)));
            Ads.Import(PlayerPrefs.GetString(KeyAds, ""));
            TopUps.Restore(PlayerPrefs.GetString(KeyReceipts, "").Split(';'));
            Shop = new CosmeticShop(Catalog, Inventory, Wallet);
            Loadout = new Loadout(Catalog, Inventory);
            var skin = PlayerPrefs.GetString(KeySkin, "");
            if (Catalog.TryGet(skin, out _) && Inventory.Owns(skin)) Loadout.Equip(GameScope.TamCuc, skin);
            var pieces = PlayerPrefs.GetString(KeyPieceSkin, "");
            if (Catalog.TryGet(pieces, out _) && Inventory.Owns(pieces)) Loadout.Equip(GameScope.CoTuong, pieces);
        }

        public string PieceSkinId =>
            Loadout.GetEquipped(GameScope.CoTuong, CosmeticCategory.PieceSet)?.Id ?? CoTuongSkins.DefaultId;

        public bool EquipPieceSkin(string id)
        {
            if (!Inventory.Owns(id)) return false;
            Loadout.Equip(GameScope.CoTuong, id);
            PlayerPrefs.SetString(KeyPieceSkin, id);
            Save();
            PieceSkinChanged?.Invoke();
            return true;
        }

        public string CardSkinId =>
            Loadout.GetEquipped(GameScope.TamCuc, CosmeticCategory.CardFace)?.Id ?? TamCucCardSkins.DefaultId;

        public bool EquipCardSkin(string id)
        {
            if (!Inventory.Owns(id)) return false;
            Loadout.Equip(GameScope.TamCuc, id);
            PlayerPrefs.SetString(KeySkin, id);
            Save();
            SkinChanged?.Invoke();
            return true;
        }

        public PurchaseResult Buy(string id)
        {
            var r = Shop.Buy(id);
            if (r == PurchaseResult.Ok) Save();
            return r;
        }

        /// <summary>
        /// Xem quảng cáo có thưởng. Chưa gắn SDK quảng cáo: bản demo coi như đã xem xong.
        /// Khi gắn SDK, gọi hàm này trong callback "đã xem hết", sau khi server xác minh.
        /// </summary>
        public int WatchRewardedAd()
        {
            int gold = Ads.Claim(Wallet, DateTime.UtcNow);
            if (gold > 0) Save();
            return gold;
        }

        /// <summary>
        /// Nạp vàng. Chưa gắn Unity IAP: bản demo tạo biên nhận giả để thử luồng.
        /// Khi gắn IAP, truyền mã giao dịch thật sau khi server xác minh với cửa hàng ứng dụng.
        /// </summary>
        public bool TopUp(string packId, string? receiptId = null)
        {
            bool ok = TopUps.Apply(Wallet, packId, receiptId ?? "demo-" + Guid.NewGuid().ToString("N"));
            if (ok) Save();
            return ok;
        }

        private void Save()
        {
            PlayerPrefs.SetInt(KeyGold, Wallet.Balance);
            PlayerPrefs.SetString(KeyOwned, Inventory.Export());
            PlayerPrefs.SetString(KeyAds, Ads.Export());
            PlayerPrefs.SetString(KeyReceipts, string.Join(";", TopUps.Receipts));
            PlayerPrefs.Save();
        }
    }
}
