#nullable enable
using System.Collections.Generic;
using DanGian.Cosmetics;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Danh sách mọi ảnh game nạp bằng Resources (dạng .bytes, đọc bằng TextAsset rồi LoadImage) và phép kiểm
    /// xem chúng có thật sự nạp được không. Lỗi ngày 23/12: tên kiểu "frame.png.bytes" khiến Resources.Load trả null,
    /// cả giao diện rơi về khung xám mặc định mà không báo gì. Từ nay thiếu là báo đỏ trên menu và vào Console.
    /// Quy ước: tên file chỉ có một dấu chấm, "&lt;tên&gt;.bytes".
    /// </summary>
    public static class ResourceCheck
    {
        public static readonly string[] UiNames =
        {
            "paper", "drum", "disc", "frame", "divider", "corner", "shade",
            "button", "button_active", "button_ghost", "button_ghost_active", "button_gold", "button_gold_active",
            "button_son", "button_son_active", "button_unsel", "button_off", "icon_back", "icon_close",
            "coin", "track", "track_fill", "scroll_track", "scroll_thumb", "seal",
            "bubble", "bubble_call", "tail", "tail_call",
            "dao_branch", "mai_branch", "dao_vase", "mai_pot", "couplet_left", "couplet_right",
            "piece_back_red", "piece_back_black", "mark_shadow", "mark_glow", "mark_dot", "mark_ring", "icon_chung",
        };

        /// <summary>Bảy nét mặt người chơi máy (FolkMood), Resources/DanGian/TamCuc/Folk/face_0..6.</summary>
        public const int FaceCount = 7;

        /// <summary>Ảnh khung cảnh bàn Tam cúc 3D (tools/build_tamcuc_scene.py).</summary>
        public static readonly string[] SceneNames = { "mat", "floor", "couplet_left", "couplet_right" };

        /// <summary>Đường dẫn Resources (không đuôi) của mọi ảnh bắt buộc.</summary>
        public static IEnumerable<string> RequiredPaths()
        {
            foreach (var n in UiNames) yield return "DanGian/UI/" + n;
            foreach (var n in SceneNames) yield return "DanGian/TamCuc/Scene/" + n;
            for (int i = 0; i < FaceCount; i++) yield return "DanGian/TamCuc/Folk/face_" + i;
            yield return "DanGian/TamCuc/Skins/covers";
            yield return "DanGian/TamCuc/Skins/mask";
            foreach (var b in DanGian.TamCuc.Run.BuaCatalog.All) yield return DanGian.Presentation.BuaArt.ResourcePath(b.Id);
            foreach (var s in TamCucCardSkins.All) yield return "DanGian/TamCuc/Skins/" + s.Key;
            foreach (var s in CoTuongSkins.All)
                foreach (var f in new[] { "pieces", "board", "thumb" })
                    yield return "DanGian/CoTuong/Skins/" + s.Key + "/" + f;
        }

        /// <summary>Phông nạp bằng Resources.Load&lt;Font&gt; (file .ttf, không phải .bytes).</summary>
        public static IEnumerable<string> FontPaths()
        {
            foreach (var n in FolkUi.FontNames) yield return "DanGian/Fonts/" + n;
        }

        private static List<string>? _missing;

        /// <summary>Các đường dẫn không nạp được (tính một lần, có ghi Console).</summary>
        public static IReadOnlyList<string> Missing
        {
            get
            {
                if (_missing != null) return _missing;
                _missing = new List<string>();
                foreach (var path in RequiredPaths())
                {
                    var a = Resources.Load<TextAsset>(path);
                    if (a == null || a.bytes == null || a.bytes.Length < 8) _missing.Add(path);
                    if (a != null) Resources.UnloadAsset(a);
                }
                foreach (var path in FontPaths())
                    if (Resources.Load<Font>(path) == null) _missing.Add(path);
                if (_missing.Count > 0)
                    Debug.LogError("[Dân Gian] Thiếu " + _missing.Count + " tài nguyên: " + string.Join(", ", _missing));
                return _missing;
            }
        }
    }
}
