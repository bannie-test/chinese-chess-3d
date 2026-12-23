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
    /// Lưới chọn skin (mọi skin đều miễn phí và mở sẵn). Hai cách dùng:
    /// - Bộ sưu tập ở menu: chọn skin mặc định cho các ván sau.
    /// - Màn sẵn sàng đầu ván (<see cref="MatchReady"/>): có đếm ngược, bấm "Sẵn sàng" là khoá.
    /// Chọn skin nào là đổi ngay (bài / quân trên bàn đổi theo để xem trước).
    /// </summary>
    public sealed class SkinPanel
    {
        private const float CardTileW = 112f, PieceTileW = 140f, Gap = 10f;

        private Vector2 _scroll;
        public SkinGame Game { get; private set; }
        /// <summary>Cho đổi thẻ Tam cúc / cờ tướng (chỉ ở bộ sưu tập).</summary>
        public bool AllowTabs { get; set; } = true;
        /// <summary>false khi đã khoá (đã sẵn sàng hoặc ván đã bắt đầu).</summary>
        public bool Editable { get; set; } = true;

        public SkinPanel(SkinGame game) => Game = game;

        private static PlayerProfile Profile => PlayerProfile.Instance;

        public string CurrentId => Game == SkinGame.TamCuc ? Profile.CardSkinId : Profile.PieceSkinId;

        /// <summary>Báo skin vừa được chọn (để màn sẵn sàng ghi vào pha chọn).</summary>
        public event System.Action<string>? Chosen;

        /// <summary>Vẽ thẻ chọn trò (nếu cho phép) và lưới skin trong khung hiện tại của GUILayout.</summary>
        public void DrawGrid(float width)
        {
            if (AllowTabs)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(Game == SkinGame.TamCuc, "Bài Tam cúc", GUI.skin.button, GUILayout.Height(44))) Game = SkinGame.TamCuc;
                if (GUILayout.Toggle(Game == SkinGame.CoTuong, "Cờ tướng", GUI.skin.button, GUILayout.Height(44))) Game = SkinGame.CoTuong;
                GUILayout.EndHorizontal();
            }
            _scroll = GUILayout.BeginScrollView(_scroll);
            if (Game == SkinGame.TamCuc)
                Grid(width, CardTileW, TamCucCardSkins.All.Select((s, i) => (s.Id, s.Name, s.Group, i, true)).ToList());
            else
                Grid(width, PieceTileW, CoTuongSkins.All.Select((s, i) => (s.Id, s.Name, s.Group, i, PieceSkins.HasArt(s.Key))).ToList());
            GUILayout.EndScrollView();
        }

        private void Grid(float width, float tileW, List<(string id, string name, string group, int index, bool art)> items)
        {
            int perRow = Mathf.Max(1, (int)((width - 50f) / (tileW + Gap)));
            string? group = null;
            int col = 0;
            foreach (var it in items)
            {
                if (it.group != group)
                {
                    if (col > 0) GUILayout.EndHorizontal();
                    col = 0;
                    group = it.group;
                    GUILayout.Space(4);
                    GUILayout.Label(group, FolkUi.Big);
                }
                if (col == 0) GUILayout.BeginHorizontal();
                Tile(it.id, it.name, it.index, it.art, tileW);
                if (++col == perRow)
                {
                    GUILayout.EndHorizontal();
                    col = 0;
                }
            }
            if (col > 0) GUILayout.EndHorizontal();
        }

        private void Tile(string id, string name, int index, bool art, float tileW)
        {
            bool current = CurrentId == id;
            GUILayout.BeginVertical(GUILayout.Width(tileW));
            float imgH = Game == SkinGame.TamCuc ? tileW * 393f / 200f * 0.9f : tileW * 1.1f;
            var rect = GUILayoutUtility.GetRect(tileW, imgH);
            if (current) GUI.Box(new Rect(rect.x - 6, rect.y - 6, rect.width + 12, rect.height + 12), GUIContent.none, FolkUi.ChamButton);
            if (Game == SkinGame.TamCuc)
            {
                var covers = CardSkins.Covers;
                if (covers != null) GUI.DrawTextureWithTexCoords(rect, covers, CardSkins.CoverUv(index));
                else GUI.Box(rect, name);
            }
            else
            {
                var key = id.Substring(CoTuongSkins.IdPrefix.Length);
                var thumb = art ? PieceSkins.Thumb(key) : null;
                if (thumb != null) GUI.DrawTexture(rect, thumb, ScaleMode.ScaleToFit);
                else GUI.Box(rect, name + (art ? "" : "\n\nchưa có ảnh"), FolkUi.Caption);
            }
            GUILayout.Label(name, FolkUi.Caption);
            GUI.enabled = Editable && art && !current;
            if (GUILayout.Button(current ? "Đang dùng" : art ? "Chọn" : "Sắp có", current ? FolkUi.ChamButton : GUI.skin.button, GUILayout.Height(38)))
            {
                bool ok = Game == SkinGame.TamCuc ? Profile.EquipCardSkin(id) : Profile.EquipPieceSkin(id);
                if (ok)
                {
                    AudioDirector.Instance.Play(Game == SkinGame.TamCuc ? SoundCue.CardPlace : SoundCue.PieceMove);
                    Chosen?.Invoke(id);
                }
            }
            GUI.enabled = true;
            GUILayout.EndVertical();
            GUILayout.Space(Gap);
        }

        /// <summary>Bộ sưu tập toàn màn (menu). Trả true khi bấm Đóng.</summary>
        public bool DrawCollection()
        {
            float w = Gui.Width, h = Gui.Height;
            FolkUi.Backdrop();
            FolkUi.Banner(new Rect(w / 2 - 300, 8, 600, 125), "BỘ SƯU TẬP SKIN", 34);
            var area = new Rect(24, 128, w - 48, h - 146);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label("Mọi skin đều miễn phí. Skin chọn ở đây là mặc định cho ván sau; đầu mỗi ván bạn còn được đổi trong lúc chờ sẵn sàng. Skin chỉ đổi cách bạn nhìn, không đổi luật.", FolkUi.Small);
            bool close = false;
            DrawGrid(area.width);
            if (GUILayout.Button("Đóng", GUILayout.Height(46))) close = true;
            GUILayout.EndArea();
            return close;
        }
    }
}
