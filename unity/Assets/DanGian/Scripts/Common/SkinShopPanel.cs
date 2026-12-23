#nullable enable
using System;
using DanGian.Cosmetics;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    public enum ShopTab { TamCuc, CoTuong }

    /// <summary>
    /// Cửa hàng skin (IMGUI): ví vàng, xem quảng cáo, nạp vàng; thẻ Tam cúc (21 bộ bài)
    /// và thẻ cờ tướng (13 bộ quân + bàn). Dùng chung cho menu chính và bàn chơi.
    /// </summary>
    public sealed class SkinShopPanel
    {
        private const float TileW = 120f, TileH = 300f, Gap = 10f;
        private const float PieceTileW = 150f, PieceTileH = 260f;

        private ShopTab _tab;

        public SkinShopPanel(ShopTab tab = ShopTab.TamCuc) => _tab = tab;

        private Vector2 _scroll;
        private string _status = "";
        private bool _showPacks;

        private static PlayerProfile Profile => PlayerProfile.Instance;

        /// <summary>Vẽ cửa hàng trong vùng <paramref name="area"/>; trả true khi người chơi bấm Đóng.</summary>
        public bool Draw(Rect area)
        {
            bool close = false;
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label(_tab == ShopTab.TamCuc ? "SKIN BÀI TAM CÚC" : "SKIN CỜ TƯỚNG", Bold(22));
            GUILayout.Space(16);
            if (GUILayout.Toggle(_tab == ShopTab.TamCuc, "Bài Tam cúc", GUI.skin.button, GUILayout.Height(32), GUILayout.Width(130))) _tab = ShopTab.TamCuc;
            if (GUILayout.Toggle(_tab == ShopTab.CoTuong, "Cờ tướng", GUI.skin.button, GUILayout.Height(32), GUILayout.Width(130))) _tab = ShopTab.CoTuong;
            GUILayout.FlexibleSpace();
            GUILayout.Label("Vàng: " + Profile.Wallet.Balance, Bold(22));
            GUILayout.EndHorizontal();

            string free = _tab == ShopTab.TamCuc ? "Gốc và Thủy mặc" : "Gỗ khắc và Đông Hồ";
            if (DemoBuild.UnlockAllSkins)
                GUILayout.Label("Bản demo: mọi skin đã mở khoá. Bản phát hành chỉ tặng " + free + "; bộ khác mua bằng vàng.", Small());
            else
                GUILayout.Label("Miễn phí: " + free + ". Bộ khác mua bằng vàng (nạp tiền hoặc xem quảng cáo). Skin chỉ đổi hình, không đổi luật.", Small());

            GUILayout.BeginHorizontal();
            var now = DateTime.UtcNow;
            GUI.enabled = Profile.Ads.CanWatch(now);
            string adLabel = Profile.Ads.RemainingToday(now) == 0 ? "Hết lượt quảng cáo hôm nay"
                : Profile.Ads.CooldownLeft(now) > TimeSpan.Zero ? "Quảng cáo: chờ " + Math.Ceiling(Profile.Ads.CooldownLeft(now).TotalSeconds) + " giây"
                : "Xem quảng cáo +" + Profile.Ads.GoldPerAd + " vàng (" + Profile.Ads.RemainingToday(now) + " lượt)";
            if (GUILayout.Button(adLabel, GUILayout.Height(40)))
            {
                int got = Profile.WatchRewardedAd();
                _status = got > 0 ? "Nhận " + got + " vàng (quảng cáo giả lập trong bản demo)." : "Chưa xem được quảng cáo.";
                AudioDirector.Instance.Play(got > 0 ? SoundCue.BuaTrigger : SoundCue.UiClick);
            }
            GUI.enabled = true;
            if (GUILayout.Button(_showPacks ? "Ẩn gói nạp" : "Nạp vàng", GUILayout.Height(40), GUILayout.Width(160))) _showPacks = !_showPacks;
            if (GUILayout.Button("Đóng", GUILayout.Height(40), GUILayout.Width(110))) close = true;
            GUILayout.EndHorizontal();

            if (_showPacks)
            {
                GUILayout.BeginHorizontal();
                foreach (var pack in GoldPacks.All)
                {
                    string label = pack.Gold + (pack.BonusGold > 0 ? " + " + pack.BonusGold : "") + " vàng\n" + pack.PriceLabel;
                    if (GUILayout.Button(label, GUILayout.Height(56)))
                    {
                        Profile.TopUp(pack.Id);
                        _status = "Đã cộng " + pack.TotalGold + " vàng (thanh toán giả lập, chưa gắn cửa hàng ứng dụng).";
                        AudioDirector.Instance.Play(SoundCue.BuaTrigger);
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (_status.Length > 0) GUILayout.Label(_status, Small());

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (_tab == ShopTab.CoTuong)
            {
                DrawPieceGrid(area);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return close;
            }
            int perRow = Mathf.Max(1, (int)((area.width - 40f) / (TileW + Gap)));
            string? group = null;
            int col = 0;
            for (int i = 0; i < TamCucCardSkins.All.Count; i++)
            {
                var s = TamCucCardSkins.All[i];
                if (s.Group != group)
                {
                    if (col > 0) GUILayout.EndHorizontal();
                    col = 0;
                    group = s.Group;
                    GUILayout.Space(6);
                    GUILayout.Label(group, Bold(18));
                }
                if (col == 0) GUILayout.BeginHorizontal();
                DrawTile(i, s);
                col++;
                if (col == perRow)
                {
                    GUILayout.EndHorizontal();
                    col = 0;
                }
            }
            if (col > 0) GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            return close;
        }

        private void DrawTile(int index, CardSkinInfo s)
        {
            GUILayout.BeginVertical(GUILayout.Width(TileW), GUILayout.Height(TileH));
            var rect = GUILayoutUtility.GetRect(TileW, TileW * 393f / 200f * 0.95f);
            var covers = CardSkins.Covers;
            if (covers != null) GUI.DrawTextureWithTexCoords(rect, covers, CardSkins.CoverUv(index));
            else GUI.Box(rect, s.Name);

            bool owned = Profile.Inventory.Owns(s.Id);
            bool equipped = Profile.CardSkinId == s.Id;
            if (!owned)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(rect.x, rect.center.y - 14, rect.width, 28), "KHOÁ", Centered(18));
            }

            GUILayout.Label(s.Name, Centered(15));
            if (equipped)
            {
                GUI.enabled = false;
                GUILayout.Button("Đang dùng", GUILayout.Height(34));
                GUI.enabled = true;
            }
            else if (owned)
            {
                if (GUILayout.Button(s.IsDefault || s.IsFree ? "Dùng (miễn phí)" : "Dùng", GUILayout.Height(34)))
                {
                    Profile.EquipCardSkin(s.Id);
                    AudioDirector.Instance.Play(SoundCue.CardPlace);
                    _status = "Đang dùng skin " + s.Name + ".";
                }
            }
            else
            {
                var can = Profile.Shop.CanBuy(s.Id);
                GUI.enabled = can == PurchaseResult.Ok;
                if (GUILayout.Button("Mua " + s.Price + " vàng", GUILayout.Height(34)))
                {
                    var r = Profile.Buy(s.Id);
                    if (r == PurchaseResult.Ok)
                    {
                        Profile.EquipCardSkin(s.Id);
                        AudioDirector.Instance.Play(SoundCue.BuaTrigger);
                        _status = "Đã mua và dùng skin " + s.Name + ".";
                    }
                }
                GUI.enabled = true;
                if (can == PurchaseResult.NotEnoughGold)
                    GUILayout.Label("Thiếu " + (s.Price - Profile.Wallet.Balance) + " vàng", Centered(13));
            }
            GUILayout.EndVertical();
            GUILayout.Space(Gap);
        }

        private void DrawPieceGrid(Rect area)
        {
            int perRow = Mathf.Max(1, (int)((area.width - 40f) / (PieceTileW + Gap)));
            string? group = null;
            int col = 0;
            foreach (var s in CoTuongSkins.All)
            {
                if (s.Group != group)
                {
                    if (col > 0) GUILayout.EndHorizontal();
                    col = 0;
                    group = s.Group;
                    GUILayout.Space(6);
                    GUILayout.Label(group, Bold(18));
                }
                if (col == 0) GUILayout.BeginHorizontal();
                DrawPieceTile(s);
                if (++col == perRow)
                {
                    GUILayout.EndHorizontal();
                    col = 0;
                }
            }
            if (col > 0) GUILayout.EndHorizontal();
        }

        private void DrawPieceTile(PieceSkinInfo s)
        {
            GUILayout.BeginVertical(GUILayout.Width(PieceTileW), GUILayout.Height(PieceTileH));
            var rect = GUILayoutUtility.GetRect(PieceTileW, PieceTileW * 1.1f);
            bool art = PieceSkins.HasArt(s.Key);
            var thumb = art ? PieceSkins.Thumb(s.Key) : null;
            if (thumb != null) GUI.DrawTexture(rect, thumb, ScaleMode.ScaleToFit);
            else GUI.Box(rect, s.Name + (art ? "" : "\n\nSắp có"), Centered(16));

            bool owned = Profile.Inventory.Owns(s.Id);
            bool equipped = Profile.PieceSkinId == s.Id;
            if (!owned && art)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(rect.x, rect.center.y - 14, rect.width, 28), "KHOÁ", Centered(18));
            }

            GUILayout.Label(s.Name, Centered(15));
            if (!art)
            {
                GUI.enabled = false;
                GUILayout.Button(owned ? "Chưa có ảnh" : "Sắp mở bán", GUILayout.Height(34));
                GUI.enabled = true;
            }
            else if (equipped)
            {
                GUI.enabled = false;
                GUILayout.Button("Đang dùng", GUILayout.Height(34));
                GUI.enabled = true;
            }
            else if (owned)
            {
                if (GUILayout.Button(s.IsDefault || s.IsFree ? "Dùng (miễn phí)" : "Dùng", GUILayout.Height(34)))
                {
                    Profile.EquipPieceSkin(s.Id);
                    AudioDirector.Instance.Play(SoundCue.PieceMove);
                    _status = "Đang dùng bộ cờ " + s.Name + ".";
                }
            }
            else
            {
                var can = Profile.Shop.CanBuy(s.Id);
                GUI.enabled = can == PurchaseResult.Ok;
                if (GUILayout.Button("Mua " + s.Price + " vàng", GUILayout.Height(34)))
                {
                    if (Profile.Buy(s.Id) == PurchaseResult.Ok)
                    {
                        Profile.EquipPieceSkin(s.Id);
                        AudioDirector.Instance.Play(SoundCue.BuaTrigger);
                        _status = "Đã mua và dùng bộ cờ " + s.Name + ".";
                    }
                }
                GUI.enabled = true;
                if (can == PurchaseResult.NotEnoughGold)
                    GUILayout.Label("Thiếu " + (s.Price - Profile.Wallet.Balance) + " vàng", Centered(13));
            }
            GUILayout.EndVertical();
            GUILayout.Space(Gap);
        }

        private static GUIStyle Bold(int size) => new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold };
        private static GUIStyle Small() => new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
        private static GUIStyle Centered(int size) =>
            new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.MiddleCenter, wordWrap = true };
    }
}
