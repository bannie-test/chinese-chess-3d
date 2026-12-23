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
        private Vector2 _introScroll;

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

        // ---------------- Giới thiệu ----------------

        private void DrawIntro()
        {
            float w = Gui.Width, h = Gui.Height;
            FolkUi.Backdrop(6f);
            FolkUi.Banner(new Rect(w / 2 - 330, 14, 660, 138), "DÂN GIAN", 52);
            GUI.Label(new Rect(0, 140, w, 30), "Cờ tướng và Tam cúc trên sân đình", Centered(FolkUi.Big));

            float cw = Mathf.Min(980f, w - 60f), ch = h - 290f;
            var area = new Rect(w / 2 - cw / 2, 180, cw, ch);
            GUILayout.BeginArea(area, GUI.skin.box);
            _introScroll = GUILayout.BeginScrollView(_introScroll);
            GUILayout.BeginHorizontal();
            IntroCard("Cờ tướng",
                "Hai quân Đỏ và Đen giao tranh qua dòng sông. Chơi trên sa bàn chiến trường (bến Bạch Đằng, đồng lúa, bàn cờ tiên) " +
                "hoặc trên bàn cờ phẳng theo bộ quân bạn chọn: gỗ khắc, Đông Hồ, sơn mài và mười bộ khắp thế giới.", FolkUi.Son);
            GUILayout.Space(16);
            IntroCard("Tam cúc",
                "Bốn người, ba mươi hai lá bài dọc. Ra đôi, ba, chưng bộ để ăn lượt; hết bài mà chưa ăn lượt nào là móm. " +
                "Hành trình đưa bạn qua nhiều chặng với lá bùa và lệ làng riêng của từng nơi.", FolkUi.Cham);
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.Label("Mọi skin đều miễn phí. Đầu mỗi ván có tối đa một phút để chọn skin; cả bàn sẵn sàng là vào ván ngay, và skin khoá đến hết ván. " +
                            "Skin chỉ đổi cách bạn nhìn bàn chơi, không đổi luật hay sức mạnh.", FolkUi.Small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            if (GUI.Button(new Rect(w / 2 - 170, h - 96, 340, 64), "VÀO CHƠI")) Go(Page.Menu);
        }

        private static void IntroCard(string title, string text, Color drum)
        {
            GUILayout.BeginVertical(GUILayout.MinWidth(200));
            var head = GUILayoutUtility.GetRect(200, 90);
            FolkUi.Drum(new Rect(head.x, head.y, 90, 90), drum, 10f);
            GUI.Label(new Rect(head.x + 100, head.y + 20, head.width - 100, 50), title,
                new GUIStyle(FolkUi.Title) { fontSize = 32, alignment = TextAnchor.MiddleLeft, normal = { textColor = drum } });
            GUILayout.Label(text);
            GUILayout.EndVertical();
        }

        // ---------------- Menu ----------------

        private void DrawMenu()
        {
            float w = Gui.Width, h = Gui.Height;
            FolkUi.Backdrop();
            FolkUi.Banner(new Rect(w / 2 - 330, 14, 660, 138), "DÂN GIAN", 52);

            float bw = 440f;
            GUILayout.BeginArea(new Rect(w / 2 - bw / 2, 160, bw, Mathf.Min(470f, h - 180)), GUI.skin.box);
            if (GUILayout.Button("Cờ tướng", GUILayout.Height(62))) OpenGame<CoTuongController>("Cờ tướng");
            GUILayout.Space(6);
            if (GUILayout.Button("Tam cúc · ván lẻ", GUILayout.Height(62))) OpenGame<TamCucController>("Tam cúc");
            GUILayout.Space(6);
            if (GUILayout.Button("Tam cúc · Hành trình", GUILayout.Height(62)))
                OpenGame<TamCucController>("Tam cúc · Hành trình").RunMode = true;
            GUILayout.Space(12);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Bộ sưu tập skin", FolkUi.ChamButton, GUILayout.Height(52))) Go(Page.Collection);
            if (GUILayout.Button("Cài đặt", FolkUi.ChamButton, GUILayout.Height(52))) Go(Page.Settings);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Giới thiệu", FolkUi.ChamButton, GUILayout.Height(46))) Go(Page.Intro);
            GUILayout.FlexibleSpace();
            GUILayout.Label("Bot: " + LevelNames[_level] + "  ·  đổi trong Cài đặt", FolkUi.Caption);
            GUILayout.EndArea();
        }

        // ---------------- Cài đặt ----------------

        private void DrawSettings()
        {
            float w = Gui.Width, h = Gui.Height;
            FolkUi.Backdrop();
            FolkUi.Banner(new Rect(w / 2 - 260, 14, 520, 120), "CÀI ĐẶT", 38);
            float bw = 560f;
            GUILayout.BeginArea(new Rect(w / 2 - bw / 2, 140, bw, Mathf.Min(530f, h - 160)), GUI.skin.box);
            GUILayout.Label("Sức bot", FolkUi.Big);
            int level = GUILayout.Toolbar(_level, LevelNames, GUILayout.Height(46));
            if (level != _level)
            {
                _level = level;
                PlayerPrefs.SetInt(KeyLevel, level);
                AudioDirector.Instance.Play(SoundCue.UiClick);
            }
            GUILayout.Space(10);
            GUILayout.Label("Âm thanh", FolkUi.Big);
            var audio = AudioDirector.Instance;
            audio.SfxVolume = Slider("Hiệu ứng", audio.SfxVolume);
            audio.MusicVolume = Slider("Nhạc nền", audio.MusicVolume);
            GUILayout.Space(10);
            GUILayout.Label("Bàn chơi", FolkUi.Big);
            bool flat = PlayerPrefs.GetInt(TamCucController.KeyFlat, 0) == 1;
            if (GUILayout.Button("Tam cúc: " + (flat ? "nhìn 2D từ trên" : "nhìn 3D"), GUILayout.Height(44)))
                PlayerPrefs.SetInt(TamCucController.KeyFlat, flat ? 0 : 1);
            bool board = PlayerPrefs.GetInt(CoTuongController.KeyBoardView, 0) == 1;
            if (GUILayout.Button("Cờ tướng: " + (board ? "bàn cờ theo skin" : "sa bàn chiến trường"), GUILayout.Height(44)))
                PlayerPrefs.SetInt(CoTuongController.KeyBoardView, board ? 0 : 1);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Xong", GUILayout.Height(50)))
            {
                PlayerPrefs.Save();
                Go(Page.Menu);
            }
            GUILayout.EndArea();
        }

        private static float Slider(string label, float value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(110));
            GUILayout.BeginVertical();
            GUILayout.Space(12);
            value = GUILayout.HorizontalSlider(value, 0f, 1f);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            return value;
        }

        private static GUIStyle Centered(GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.MiddleCenter };
    }
}
