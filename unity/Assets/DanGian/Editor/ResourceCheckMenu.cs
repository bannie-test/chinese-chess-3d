using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DanGian.Game.Editor
{
    /// <summary>
    /// Menu "Dân Gian → Kiểm tra tài nguyên": nạp từng ảnh bắt buộc qua Resources và giải mã thử bằng LoadImage,
    /// báo đủ / thiếu / hỏng kèm kích thước. Chạy sau mỗi lần kéo code hoặc nhập skin mới.
    /// </summary>
    public static class ResourceCheckMenu
    {
        [MenuItem("Dân Gian/Kiểm tra tài nguyên")]
        public static void Run()
        {
            int ok = 0;
            var bad = new List<string>();
            foreach (var path in ResourceCheck.RequiredPaths())
            {
                var a = Resources.Load<TextAsset>(path);
                if (a == null) { bad.Add(path + ": không nạp được"); continue; }
                var t = new Texture2D(2, 2);
                bool decoded = t.LoadImage(a.bytes);
                if (!decoded || t.width < 8) bad.Add(path + ": không giải mã được ảnh");
                else ok++;
                Object.DestroyImmediate(t);
            }
            int fonts = 0;
            foreach (var path in ResourceCheck.FontPaths())
            {
                if (Resources.Load<Font>(path) == null) bad.Add(path + ": không nạp được phông");
                else fonts++;
            }
            string msg = "Đủ " + ok + " ảnh, " + fonts + " phông" + (bad.Count == 0 ? ", không thiếu gì." : ", lỗi " + bad.Count + ":\n" + string.Join("\n", bad));
            if (bad.Count == 0) Debug.Log("[Dân Gian] Kiểm tra tài nguyên: " + msg);
            else Debug.LogError("[Dân Gian] Kiểm tra tài nguyên: " + msg);
            EditorUtility.DisplayDialog("Kiểm tra tài nguyên", msg.Length > 1500 ? msg.Substring(0, 1500) + "..." : msg, "OK");
        }
    }
}
