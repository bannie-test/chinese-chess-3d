#nullable enable
using DanGian.Core;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Điểm vào của bản chơi thử. Tự khởi động khi bấm Play ở bất kỳ scene nào (kể cả scene trống),
    /// nên không cần dựng scene bằng tay. Menu chọn game và mức bot.
    /// </summary>
    public sealed class AppController : MonoBehaviour
    {
        private static readonly string[] LevelNames = { "Dễ", "Vừa", "Khó", "Cao thủ" };

        private GameObject? _current;
        private int _level = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Visuals.FindAny<AppController>() != null) return;
            var go = new GameObject("Dân Gian");
            go.AddComponent<AppController>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Visuals.EnsureCameraAndLight();
        }

        public BotLevel Level => (BotLevel)_level;

        public void BackToMenu()
        {
            if (_current != null) Destroy(_current);
            _current = null;
        }

        private void OpenGame<T>(string name) where T : MonoBehaviour
        {
            BackToMenu();
            _current = new GameObject(name);
            _current.AddComponent<T>();
        }

        private void OnGUI()
        {
            if (_current != null) return;
            Gui.Begin();
            float w = 420f, h = 340f;
            float cx = Screen.width / Gui.Scale / 2f, cy = Screen.height / Gui.Scale / 2f;
            GUILayout.BeginArea(new Rect(cx - w / 2, cy - h / 2, w, h), GUI.skin.box);
            GUILayout.Label("DÂN GIAN 3D — bản chơi thử");
            GUILayout.Space(10);
            GUILayout.Label("Mức bot:");
            _level = GUILayout.Toolbar(_level, LevelNames, GUILayout.Height(40));
            GUILayout.Space(20);
            if (GUILayout.Button("Cờ tướng", GUILayout.Height(60))) OpenGame<CoTuongController>("Cờ tướng");
            GUILayout.Space(10);
            if (GUILayout.Button("Tam cúc", GUILayout.Height(60))) OpenGame<TamCucController>("Tam cúc");
            GUILayout.EndArea();
        }
    }
}
