#nullable enable
using System.Collections.Generic;
using System.Linq;
using DanGian.Cosmetics;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    public enum SkinGame { TamCuc, CoTuong }

    /// <summary>
    /// Lưới skin (mọi skin đều miễn phí và mở sẵn). Hai cách dùng:
    /// - Bộ sưu tập ở menu: chỉ xem, không có nút chọn (<see cref="ViewOnly"/>).
    /// - Màn sẵn sàng đầu ván (<see cref="MatchReady"/>): chọn bộ cho ván, có đếm ngược, bấm "Sẵn sàng" là khoá.
    /// Chọn skin nào là đổi ngay (bài / quân trên bàn đổi theo để xem trước).
    /// Vị trí mọi ô tính ở <see cref="UiLayout.SkinGrid"/> (có test trên nhiều cỡ màn); ở đây chỉ vẽ.
    /// </summary>
    public sealed class SkinPanel
    {
        private Vector2 _scroll;
        public SkinGame Game { get; private set; }
        /// <summary>false khi đã khoá (đã sẵn sàng hoặc ván đã bắt đầu).</summary>
        public bool Editable { get; set; } = true;
        /// <summary>Bộ sưu tập: chỉ xem ảnh và tên, không có nút chọn, không tô ô đang dùng.</summary>
        public bool ViewOnly { get; set; }

        public SkinPanel(SkinGame game) => Game = game;

        private static PlayerProfile Profile => PlayerProfile.Instance;

        public string CurrentId => Game == SkinGame.TamCuc ? Profile.CardSkinId : Profile.PieceSkinId;

        /// <summary>Báo skin vừa được chọn (để màn sẵn sàng ghi vào pha chọn).</summary>
        public event System.Action<string>? Chosen;

        private static GUIStyle? _caption, _captionOn, _tileButton, _tileButtonOn, _header, _missing;

        private static GUIStyle CaptionStyle => _caption ??= new GUIStyle(FolkUi.Caption)
        {
            fontSize = (int)UiLayout.CaptionFont, wordWrap = true, alignment = TextAnchor.UpperCenter,
        };

        /// <summary>Tên skin đang dùng nằm trên nền chàm: chữ màu giấy cho dễ đọc.</summary>
        private static GUIStyle CaptionOn => _captionOn ??= new GUIStyle(CaptionStyle) { normal = { textColor = FolkUi.Paper } };

        private static GUIStyle TileButton => _tileButton ??= new GUIStyle(FolkUi.Skin.button)
        {
            fontSize = (int)UiLayout.TileButtonFont,
            padding = new RectOffset((int)UiLayout.TileButtonPadX, (int)UiLayout.TileButtonPadX, 6, 10),
        };

        private static GUIStyle TileButtonOn => _tileButtonOn ??= new GUIStyle(FolkUi.Secondary)
        {
            fontSize = (int)UiLayout.TileButtonFont,
            padding = new RectOffset((int)UiLayout.TileButtonPadX, (int)UiLayout.TileButtonPadX, 6, 10),
        };

        private static GUIStyle Header => _header ??= new GUIStyle(FolkUi.Big) { fontSize = 22, alignment = TextAnchor.MiddleLeft };

        private static GUIStyle Missing => _missing ??= new GUIStyle(FolkUi.Caption) { fontSize = 13, wordWrap = true };

        public void SetGame(SkinGame game)
        {
            if (game == Game) return;
            Game = game;
            _scroll = Vector2.zero;
        }

        private List<(string id, string key, UiLayout.GridItem item, bool art)> Items() => Game == SkinGame.TamCuc
            ? TamCucCardSkins.All.Select(s => (s.Id, s.Key, new UiLayout.GridItem(s.Group, s.Name), true)).ToList()
            : CoTuongSkins.All.Select(s => (s.Id, s.Key, new UiLayout.GridItem(s.Group, s.Name), PieceSkins.HasArt(s.Key))).ToList();

        /// <summary>Vẽ lưới skin cuộn được trong khung <paramref name="view"/> (toạ độ giao diện).</summary>
        public void DrawGrid(Rect view)
        {
            var items = Items();
            var kind = Game == SkinGame.TamCuc ? UiLayout.GridKind.Cards : UiLayout.GridKind.Pieces;
            var grid = UiLayout.SkinGrid(view.width, kind, items.Select(i => i.item).ToList(), view.height, !ViewOnly);
            var content = new Rect(0, 0, grid.ContentWidth, Mathf.Max(grid.ContentHeight, view.height));
            _scroll = GUI.BeginScrollView(view, _scroll, content, false, true);

            foreach (var (text, box) in grid.Headers) GUI.Label(Gui.R(box), text, Header);
            string current = CurrentId;
            foreach (var t in grid.Tiles)
            {
                var (id, key, item, art) = items[t.Index];
                bool on = !ViewOnly && current == id;
                var img = Gui.R(t.Image);
                if (on) GUI.Box(Gui.R(t.Bounds), GUIContent.none, FolkUi.Secondary);
                if (Game == SkinGame.TamCuc)
                {
                    var covers = CardSkins.Covers;
                    if (covers != null) GUI.DrawTextureWithTexCoords(img, covers, CardSkins.CoverUv(t.Index));
                    else GUI.Box(img, "thiếu ảnh", Missing);
                }
                else
                {
                    var thumb = art ? PieceSkins.Thumb(key) : null;
                    if (thumb != null) GUI.DrawTexture(img, thumb, ScaleMode.ScaleToFit);
                    else GUI.Box(img, "thiếu ảnh", Missing);
                }
                GUI.Label(Gui.R(t.Caption), item.Name, on ? CaptionOn : CaptionStyle);
                if (ViewOnly) continue;
                GUI.enabled = Editable && art && !on;
                if (GUI.Button(Gui.R(t.Button), on ? "Đang dùng" : art ? "Chọn" : "Thiếu ảnh", on ? TileButtonOn : TileButton))
                {
                    bool ok = Game == SkinGame.TamCuc ? Profile.EquipCardSkin(id) : Profile.EquipPieceSkin(id);
                    if (ok)
                    {
                        AudioDirector.Instance.Play(Game == SkinGame.TamCuc ? SoundCue.CardPlace : SoundCue.PieceMove);
                        Chosen?.Invoke(id);
                    }
                }
                GUI.enabled = true;
            }
            GUI.EndScrollView();
        }

        /// <summary>Bộ sưu tập toàn màn (menu). Trả true khi bấm Trở lại.</summary>
        public bool DrawCollection()
        {
            float w = Gui.Width, h = Gui.Height;
            var p = UiLayout.Collection(w, h);
            FolkUi.Backdrop();
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            FolkUi.Banner(Gui.R(p.Banner), "Bộ sưu tập", 36);
            // Bật-tắt: tab đang chọn là nút chàm, tab kia là nút giấy mờ (trước đây đỏ / chàm, dễ nhầm).
            if (GUI.Toggle(Gui.R(p.TabCards), Game == SkinGame.TamCuc, "Bài Tam cúc", FolkUi.Toggle)) SetGame(SkinGame.TamCuc);
            if (GUI.Toggle(Gui.R(p.TabPieces), Game == SkinGame.CoTuong, "Cờ tướng", FolkUi.Toggle)) SetGame(SkinGame.CoTuong);
            DrawGrid(Gui.R(p.View));
            return FolkUi.Back(Gui.R(p.Back));
        }
    }
}
