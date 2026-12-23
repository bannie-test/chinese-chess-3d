#nullable enable
using DanGian.Core;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Điểm vào của bản chơi thử. Tự khởi động khi bấm Play ở bất kỳ scene nào (kể cả scene trống),
    /// nên không cần dựng scene bằng tay. Các màn ngoài bàn chơi: Giới thiệu → Menu → Cài đặt / Bộ sưu tập skin,
    /// vẽ theo phong cách dân gian (<see cref="FolkUi"/>).
    /// </summary>
    public sealed class AppController : MonoBehaviour
    {
        private enum Page { Intro, Menu, Settings, Collection }

        private static readonly string[] LevelNames = { "Dễ", "Vừa", "Khó", "Cao thủ" };
        private const string KeyLevel = "dangian.bot_level";

        private GameObject? _current;
        private int _level = 1;
        private Page _page = Page.Intro;
        private SkinPanel? _collection;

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
            _level = Mathf.Clamp(PlayerPrefs.GetInt(KeyLevel, 1), 0, LevelNames.Length - 1);
            Visuals.EnsureCameraAndLight();
            AudioDirector.Instance.PlayMusic(MusicTrack.Menu);
        }

        public BotLevel Level => (BotLevel)_level;

        public void BackToMenu()
        {
            if (_current != null) Destroy(_current);
            _current = null;
            _page = Page.Menu;
            var cam = Visuals.EnsureCameraAndLight();
            cam.orthographic = false;
            cam.backgroundColor = FolkUi.Paper;
            AudioDirector.Instance.PlayMusic(MusicTrack.Menu);
        }

        private T OpenGame<T>(string name) where T : MonoBehaviour
        {
            BackToMenu();
            AudioDirector.Instance.Play(SoundCue.UiClick);
            _current = new GameObject(name);
            return _current.AddComponent<T>();
        }

        private void Go(Page page)
        {
            AudioDirector.Instance.Play(SoundCue.UiClick);
            _page = page;
            if (page == Page.Collection) _collection = new SkinPanel(SkinGame.TamCuc);
        }

        private void OnGUI()
        {
            if (_current != null) return;
            Gui.Begin();
            switch (_page)
            {
                case Page.Intro: DrawIntro(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Collection:
                    if (_collection == null || _collection.DrawCollection()) Go(Page.Menu);
                    break;
                default: DrawMenu(); break;
            }
        }

        // Vị trí mọi phần tử trên các màn này tính ở UiLayout (src/DanGian.Presentation, có test trên nhiều cỡ màn);
        // ở đây chỉ vẽ đúng các ô đó.

        private static GUIStyle? _subtitle, _cardTitle, _body, _sliderLabel;
        private static GUIStyle Subtitle => _subtitle ??= new GUIStyle(FolkUi.Big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        private static GUIStyle CardTitle => _cardTitle ??= new GUIStyle(FolkUi.Title) { fontSize = 30, alignment = TextAnchor.MiddleLeft };
        private static GUIStyle Body => _body ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperLeft };
        private static GUIStyle SliderLabel => _sliderLabel ??= new GUIStyle(FolkUi.Skin.label) { alignment = TextAnchor.MiddleLeft };

        // ---------------- Giới thiệu ----------------

        private void DrawIntro()
        {
            var p = UiLayout.Intro(Gui.Width, Gui.Height);
            FolkUi.Backdrop(6f);
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            FolkUi.Banner(Gui.R(p.Banner), "DÂN GIAN", 52);
            GUI.Label(Gui.R(p.Subtitle), UiLayout.IntroSubtitle, Subtitle);

            FolkUi.Drum(Gui.R(p.LeftDrum), FolkUi.Son, 10f);
            GUI.Label(Gui.R(p.LeftTitle), "Cờ tướng", WithColor(CardTitle, FolkUi.Son));
            GUI.Label(Gui.R(p.LeftText), UiLayout.IntroCoTuong, Body);
            FolkUi.Drum(Gui.R(p.RightDrum), FolkUi.Cham, -10f);
            GUI.Label(Gui.R(p.RightTitle), "Tam cúc", WithColor(CardTitle, FolkUi.Cham));
            GUI.Label(Gui.R(p.RightText), UiLayout.IntroTamCuc, Body);
            GUI.Label(Gui.R(p.Note), UiLayout.IntroNote, FolkUi.Small);

            if (GUI.Button(Gui.R(p.Play), "VÀO CHƠI", WithFont(GUI.skin.button, 22))) Go(Page.Menu);
        }

        // ---------------- Menu ----------------

        private void DrawMenu()
        {
            var p = UiLayout.Menu(Gui.Width, Gui.Height);
            FolkUi.Backdrop();
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            FolkUi.Banner(Gui.R(p.Banner), "DÂN GIAN", 52);
            if (GUI.Button(Gui.R(p.CoTuong), "Cờ tướng")) OpenGame<CoTuongController>("Cờ tướng");
            if (GUI.Button(Gui.R(p.TamCuc), "Tam cúc · ván lẻ")) OpenGame<TamCucController>("Tam cúc");
            if (GUI.Button(Gui.R(p.Run), "Tam cúc · Hành trình"))
                OpenGame<TamCucController>("Tam cúc · Hành trình").RunMode = true;
            if (GUI.Button(Gui.R(p.Collection), "Bộ sưu tập skin", FolkUi.ChamButton)) Go(Page.Collection);
            if (GUI.Button(Gui.R(p.Settings), "Cài đặt", FolkUi.ChamButton)) Go(Page.Settings);
            if (GUI.Button(Gui.R(p.Intro), "Giới thiệu", FolkUi.ChamButton)) Go(Page.Intro);
            GUI.Label(Gui.R(p.Footer), "Bot: " + LevelNames[_level] + "  ·  đổi trong Cài đặt", FolkUi.Caption);
            DrawResourceWarning();
        }

        // ---------------- Cài đặt ----------------

        private void DrawSettings()
        {
            var p = UiLayout.Settings(Gui.Width, Gui.Height, LevelNames.Length);
            FolkUi.Backdrop();
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            FolkUi.Banner(Gui.R(p.Banner), "CÀI ĐẶT", 40);

            GUI.Label(Gui.R(p.BotHeader), "Sức bot", FolkUi.Big);
            for (int i = 0; i < LevelNames.Length; i++)
            {
                bool on = GUI.Toggle(Gui.R(p.BotLevels[i]), _level == i, LevelNames[i], GUI.skin.button);
                if (on && _level != i)
                {
                    _level = i;
                    PlayerPrefs.SetInt(KeyLevel, i);
                    AudioDirector.Instance.Play(SoundCue.UiClick);
                }
            }

            GUI.Label(Gui.R(p.SoundHeader), "Âm thanh", FolkUi.Big);
            var audio = AudioDirector.Instance;
            GUI.Label(Gui.R(p.SfxLabel), "Hiệu ứng", SliderLabel);
            audio.SfxVolume = Slider(Gui.R(p.Sfx), audio.SfxVolume);
            GUI.Label(Gui.R(p.MusicLabel), "Nhạc nền", SliderLabel);
            audio.MusicVolume = Slider(Gui.R(p.Music), audio.MusicVolume);

            GUI.Label(Gui.R(p.BoardHeader), "Bàn chơi", FolkUi.Big);
            bool flat = PlayerPrefs.GetInt(TamCucController.KeyFlat, 0) == 1;
            if (GUI.Button(Gui.R(p.TamCucView), "Tam cúc: " + (flat ? "nhìn 2D từ trên" : "nhìn 3D")))
                PlayerPrefs.SetInt(TamCucController.KeyFlat, flat ? 0 : 1);
            bool board = PlayerPrefs.GetInt(CoTuongController.KeyBoardView, 0) == 1;
            if (GUI.Button(Gui.R(p.CoTuongView), "Cờ tướng: " + (board ? "bàn cờ theo skin" : "sa bàn chiến trường")))
                PlayerPrefs.SetInt(CoTuongController.KeyBoardView, board ? 0 : 1);

            if (GUI.Button(Gui.R(p.Done), "Xong"))
            {
                PlayerPrefs.Save();
                Go(Page.Menu);
            }
        }

        /// <summary>Thanh trượt nằm giữa theo chiều dọc của ô bấm (ô cao 44 điểm cho dễ chạm).</summary>
        private static float Slider(Rect touch, float value)
        {
            var bar = new Rect(touch.x + 8, touch.y + touch.height / 2 - 8, touch.width - 16, 16);
            return GUI.HorizontalSlider(bar, value, 0f, 1f);
        }

        /// <summary>Thiếu ảnh giao diện hay ảnh skin thì báo ngay trên menu (và trong Console), không để lỗi âm thầm.</summary>
        private static void DrawResourceWarning()
        {
            var missing = ResourceCheck.Missing;
            if (missing.Count == 0) return;
            var r = new Rect(12, Gui.Height - 64, Gui.Width - 24, 52);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, new Color(0.55f, 0.1f, 0.08f, 0.92f), 0, 6);
            GUI.Label(new Rect(r.x + 12, r.y + 4, r.width - 24, r.height - 8),
                "Thiếu " + missing.Count + " tài nguyên (vd: " + missing[0] + "). Trong Editor chạy menu Dân Gian > Kiểm tra tài nguyên để xem chi tiết.",
                WithColor(FolkUi.Small, Color.white));
        }

        private static GUIStyle WithColor(GUIStyle s, Color c) => new GUIStyle(s) { normal = { textColor = c } };
        private static GUIStyle WithFont(GUIStyle s, int size) => new GUIStyle(s) { fontSize = size };
    }
}
