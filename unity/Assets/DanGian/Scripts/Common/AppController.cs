#nullable enable
using DanGian.Core;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Điểm vào của bản chơi thử. Tự khởi động khi bấm Play ở bất kỳ scene nào (kể cả scene trống),
    /// nên không cần dựng scene bằng tay. Các màn ngoài bàn chơi, chia theo bộ môn:
    /// Giới thiệu → Menu (hai thẻ Cờ tướng, Tam cúc trên nền trống đồng) → màn của trò (chọn chế độ, bộ skin)
    /// → vào ván. Tam cúc gộp ván lẻ và Hành trình thành hai chế độ của một trò. Cài đặt và Bộ sưu tập skin mở từ menu.
    /// </summary>
    public sealed class AppController : MonoBehaviour
    {
        private enum Page { Intro, Menu, Game, Settings, Collection }

        private static readonly string[] LevelNames = { "Dễ", "Vừa", "Khó", "Cao thủ" };
        private const string KeyLevel = "dangian.bot_level";

        private GameObject? _current;
        private int _level = 1;
        private Page _page = Page.Intro;
        private SkinPanel? _collection;
        private UiLayout.Game _game = UiLayout.Game.TamCuc;
        private Page _collectionBack = Page.Menu;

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

        /// <summary>Thoát ván: về màn của trò vừa chơi (chơi tiếp chế độ khác hay về menu từ đó).</summary>
        public void BackToMenu()
        {
            if (_current != null) Destroy(_current);
            _current = null;
            _page = _page == Page.Game ? Page.Game : Page.Menu;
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
            if (page == Page.Collection)
            {
                _collectionBack = _page == Page.Game ? Page.Game : Page.Menu;
                _collection = new SkinPanel(_page == Page.Game && _game == UiLayout.Game.CoTuong ? SkinGame.CoTuong : SkinGame.TamCuc);
            }
            _page = page;
        }

        private void OpenGamePage(UiLayout.Game game)
        {
            _game = game;
            Go(Page.Game);
        }

        private void StartMode(string key)
        {
            _page = Page.Game;
            switch (key)
            {
                case "vs_bot": OpenGame<CoTuongController>("Cờ tướng"); break;
                case "single": OpenGame<TamCucController>("Tam cúc · ván lẻ"); break;
                case "run": OpenGame<TamCucController>("Tam cúc · Hành trình").RunMode = true; break;
            }
        }

        private void OnGUI()
        {
            if (_current != null) return;
            Gui.Begin();
            switch (_page)
            {
                case Page.Intro: DrawIntro(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Game: DrawGame(); break;
                case Page.Collection:
                    if (_collection == null || _collection.DrawCollection()) Go(_collectionBack);
                    break;
                default: DrawMenu(); break;
            }
        }

        // Vị trí mọi phần tử trên các màn này tính ở UiLayout (src/DanGian.Presentation, có test trên nhiều cỡ màn);
        // ở đây chỉ vẽ đúng các ô đó.

        private static GUIStyle? _subtitle, _cardTitle, _body, _sliderLabel, _tagline, _bigButton, _cardHit;
        private static GUIStyle Subtitle => _subtitle ??= new GUIStyle(FolkUi.Big) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        private static GUIStyle CardTitle => _cardTitle ??= new GUIStyle(FolkUi.Title) { fontSize = 28, alignment = TextAnchor.MiddleLeft };
        private static GUIStyle Tagline => _tagline ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 16, wordWrap = true, alignment = TextAnchor.UpperCenter };
        private static GUIStyle BigButton => _bigButton ??= new GUIStyle(FolkUi.Skin.button) { fontSize = 22 };
        /// <summary>Vùng bấm trong suốt phủ cả thẻ trò chơi.</summary>
        private static GUIStyle CardHit => _cardHit ??= new GUIStyle();
        private static GUIStyle Body => _body ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperLeft };
        private static GUIStyle SliderLabel => _sliderLabel ??= new GUIStyle(FolkUi.Skin.label) { alignment = TextAnchor.MiddleLeft };

        // ---------------- Giới thiệu ----------------

        private void DrawIntro()
        {
            var p = UiLayout.Intro(Gui.Width, Gui.Height);
            FolkUi.Backdrop(6f);
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            FolkUi.Banner(Gui.R(p.Banner), "DÂN GIAN", 48);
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

        // ---------------- Menu (chia theo bộ môn) ----------------

        private void DrawMenu()
        {
            var p = UiLayout.Menu(Gui.Width, Gui.Height);
            FolkUi.Backdrop(Gui.R(p.Drum), 0.8f, 3f, 230f, 0.28f);
            FolkUi.DisplayText(Gui.R(p.Title), "DÂN GIAN", (int)UiLayout.MenuTitleFont, FolkUi.Son);
            GUI.Label(Gui.R(p.Subtitle), UiLayout.MenuSubtitle,
                WithColor(new GUIStyle(FolkUi.Big) { fontSize = 17, alignment = TextAnchor.MiddleCenter }, FolkUi.Cham));
            GameCard(p.CoTuong, UiLayout.Game.CoTuong, FolkUi.Son);
            GameCard(p.TamCuc, UiLayout.Game.TamCuc, FolkUi.Cham);
            if (GUI.Button(Gui.R(p.Collection), "Bộ sưu tập skin", FolkUi.ChamButton)) Go(Page.Collection);
            if (GUI.Button(Gui.R(p.Settings), "Cài đặt", FolkUi.ChamButton)) Go(Page.Settings);
            if (GUI.Button(Gui.R(p.Intro), "Giới thiệu", FolkUi.ChamButton)) Go(Page.Intro);
            GUI.Label(Gui.R(p.Footer), "Sức bot: " + LevelNames[_level] + "  ·  đổi trong Cài đặt", FolkUi.Caption);
            DrawResourceWarning();
        }

        private void GameCard(UiLayout.GameCard c, UiLayout.Game game, Color color)
        {
            GUI.Box(Gui.R(c.Card), GUIContent.none);
            GameArt.Draw(Gui.R(c.Art), game);
            FolkUi.DisplayText(Gui.R(c.Name), UiLayout.GameName(game), (int)UiLayout.GameNameFont, color);
            GUI.Label(Gui.R(c.Tagline), UiLayout.GameTagline(game), Tagline);
            bool play = GUI.Button(Gui.R(c.Play), "VÀO CHƠI", game == UiLayout.Game.CoTuong ? GUI.skin.button : FolkUi.ChamButton);
            // Bấm vào bất cứ đâu trên thẻ cũng mở màn của trò (vùng trong suốt, vẽ sau cùng nên nằm trên).
            if (GUI.Button(Gui.R(c.Card), GUIContent.none, CardHit) || play) OpenGamePage(game);
        }

        // ---------------- Màn của một trò: chọn chế độ ----------------

        private void DrawGame()
        {
            var p = UiLayout.GameScreen(Gui.Width, Gui.Height, _game);
            var color = _game == UiLayout.Game.CoTuong ? FolkUi.Son : FolkUi.Cham;
            FolkUi.Backdrop();
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            FolkUi.Banner(Gui.R(p.Banner), UiLayout.GameName(_game), 40);
            GameArt.Draw(Gui.R(p.Art), _game);
            GUI.Label(Gui.R(p.Footer), "Sức bot: " + LevelNames[_level] + " · đổi trong Cài đặt",
                new GUIStyle(FolkUi.Small) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(Gui.R(p.Text), UiLayout.GameText(_game), Body);
            var modes = UiLayout.Modes(_game);
            for (int i = 0; i < modes.Count; i++)
            {
                if (GUI.Button(Gui.R(p.ModeButtons[i]), modes[i].Name, _game == UiLayout.Game.CoTuong ? BigButton : WithBackground(BigButton, FolkUi.ChamButton)))
                {
                    StartMode(modes[i].Key);
                    return;
                }
                GUI.Label(Gui.R(p.ModeNotes[i]), modes[i].Note, new GUIStyle(Body) { fontSize = 15, alignment = TextAnchor.MiddleLeft, normal = { textColor = color } });
            }
            if (GUI.Button(Gui.R(p.Skins), _game == UiLayout.Game.CoTuong ? "Bộ quân" : "Bộ bài", FolkUi.ChamButton)) Go(Page.Collection);
            if (GUI.Button(Gui.R(p.Back), "Về menu", FolkUi.ChamButton)) Go(Page.Menu);
        }

        private static GUIStyle WithBackground(GUIStyle s, GUIStyle from)
        {
            var r = new GUIStyle(s);
            r.normal.background = from.normal.background;
            return r;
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
