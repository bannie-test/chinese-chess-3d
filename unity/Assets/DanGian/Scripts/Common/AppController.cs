#nullable enable
using DanGian.Core;
using DanGian.Presentation;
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
        private SkinShopPanel? _shop;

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
            AudioDirector.Instance.PlayMusic(MusicTrack.Menu);
        }

        public BotLevel Level => (BotLevel)_level;

        public void BackToMenu()
        {
            if (_current != null) Destroy(_current);
            _current = null;
            var cam = Visuals.EnsureCameraAndLight();
            cam.backgroundColor = new Color(0.12f, 0.1f, 0.08f);
            AudioDirector.Instance.PlayMusic(MusicTrack.Menu);
        }

        private T OpenGame<T>(string name) where T : MonoBehaviour
        {
            BackToMenu();
            AudioDirector.Instance.Play(SoundCue.UiClick);
            _current = new GameObject(name);
            return _current.AddComponent<T>();
        }

        private void OnGUI()
        {
            if (_current != null) return;
            Gui.Begin();
            if (_shop != null)
            {
                float sw = Screen.width / Gui.Scale, sh = Screen.height / Gui.Scale;
                if (_shop.Draw(new Rect(20, 20, sw - 40, sh - 40))) _shop = null;
                return;
            }
            float w = 440f, h = 600f;
            float cx = Screen.width / Gui.Scale / 2f, cy = Screen.height / Gui.Scale / 2f;
            GUILayout.BeginArea(new Rect(cx - w / 2, cy - h / 2, w, h), GUI.skin.box);
            GUILayout.Label("DÂN GIAN 3D — bản chơi thử");
            GUILayout.Space(10);
            GUILayout.Label("Mức bot:");
            _level = GUILayout.Toolbar(_level, LevelNames, GUILayout.Height(40));
            GUILayout.Space(20);
            if (GUILayout.Button("Cờ tướng", GUILayout.Height(60))) OpenGame<CoTuongController>("Cờ tướng");
            GUILayout.Space(10);
            if (GUILayout.Button("Tam cúc · ván lẻ", GUILayout.Height(60))) OpenGame<TamCucController>("Tam cúc");
            GUILayout.Space(10);
            if (GUILayout.Button("Tam cúc · Hành trình (bản đồ + lá bùa)", GUILayout.Height(60)))
                OpenGame<TamCucController>("Tam cúc · Hành trình").RunMode = true;
            GUILayout.Space(10);
            if (GUILayout.Button("Skin bài Tam cúc  ·  " + PlayerProfile.Instance.Wallet.Balance + " vàng", GUILayout.Height(50)))
            {
                AudioDirector.Instance.Play(SoundCue.UiClick);
                _shop = new SkinShopPanel();
            }
            if (GUILayout.Button("Skin cờ tướng (quân + bàn)", GUILayout.Height(50)))
            {
                AudioDirector.Instance.Play(SoundCue.UiClick);
                _shop = new SkinShopPanel(ShopTab.CoTuong);
            }
            GUILayout.Space(16);
            var audio = AudioDirector.Instance;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Hiệu ứng", GUILayout.Width(90));
            audio.SfxVolume = GUILayout.HorizontalSlider(audio.SfxVolume, 0f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Nhạc nền", GUILayout.Width(90));
            audio.MusicVolume = GUILayout.HorizontalSlider(audio.MusicVolume, 0f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
