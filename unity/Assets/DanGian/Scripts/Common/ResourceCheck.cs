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
            "paper", "drum", "disc", "frame", "banner", "divider", "corner", "shade",
            "button", "button_hover", "button_active", "button_ghost", "button_ghost_hover", "button_ghost_active",
            "button_unsel", "button_off", "icon_back", "icon_close", "coin", "track", "scroll_track", "scroll_thumb",
        };

        /// <summary>Ảnh khung cảnh bàn Tam cúc 3D (tools/build_tamcuc_scene.py).</summary>
        public static readonly string[] SceneNames = { "mat", "floor", "couplet_left", "couplet_right" };

        /// <summary>Đường dẫn Resources (không đuôi) của mọi ảnh bắt buộc.</summary>
        public static IEnumerable<string> RequiredPaths()
        {
            foreach (var n in UiNames) yield return "DanGian/UI/" + n;
            foreach (var n in SceneNames) yield return "DanGian/TamCuc/Scene/" + n;
            yield return "DanGian/TamCuc/Skins/covers";
            yield return "DanGian/TamCuc/Skins/mask";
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
