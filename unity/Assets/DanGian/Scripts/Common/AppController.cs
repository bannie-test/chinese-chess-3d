#nullable enable
using DanGian.Core;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Điểm vào của bản chơi thử. Tự khởi động khi bấm Play ở bất kỳ scene nào (kể cả scene trống),
    /// nên không cần dựng scene bằng tay. Các màn ngoài bàn chơi, chia theo bộ môn:
    /// Menu (hai thẻ Cờ tướng, Tam cúc trên nền trống đồng) → màn của trò (chọn chế độ, bộ quân/bộ bài) → vào ván.
    /// Tam cúc gộp ván lẻ và Hành trình thành hai chế độ của một trò. Cài đặt, Bộ sưu tập và Giới thiệu
    /// (lịch sử, cách chơi) mở từ menu; Giới thiệu tự mở ở lần chạy đầu tiên. Mọi màn phụ có nút Trở lại ở góc trên trái.
    /// </summary>
    public sealed class AppController : MonoBehaviour
    {
        private enum Page { Intro, Menu, Game, Settings, Collection }

        private static readonly string[] LevelNames = { "Dễ", "Vừa", "Khó", "Cao thủ" };
        private const string KeyLevel = "dangian.bot_level";
        private const string KeyIntroSeen = "dangian.intro_seen";

        private GameObject? _current;
        private int _level = 1;
        private Page _page = Page.Intro;
        private SkinPanel? _collection;
        private UiLayout.Game _game = UiLayout.Game.TamCuc;
        private Page _collectionBack = Page.Menu;
        private UiLayout.Game _introGame = UiLayout.Game.CoTuong;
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
            // Điện thoại: 60 khung hình, chỉ màn nằm ngang (xoay hai chiều ngang được), tắt đa chạm (bàn cờ, lá bài
            // chỉ cần một ngón; Input.mousePosition giả lập từ chạm, ngón thứ hai chỉ gây bấm nhầm).
            Application.targetFrameRate = 60;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Input.multiTouchEnabled = false;
            _level = Mathf.Clamp(PlayerPrefs.GetInt(KeyLevel, 1), 0, LevelNames.Length - 1);
            _page = PlayerPrefs.GetInt(KeyIntroSeen, 0) == 1 ? Page.Menu : Page.Intro;
            Visuals.EnsureCameraAndLight();
            AudioDirector.Instance.PlayMusic(MusicTrack.Menu);
        }

        public BotLevel Level => (BotLevel)_level;

        /// <summary>Thoát ván: về màn của trò vừa chơi (chơi tiếp chế độ khác hay về menu từ đó).</summary>
        public void BackToMenu()
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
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
                _collection = new SkinPanel(_page == Page.Game && _game == UiLayout.Game.CoTuong ? SkinGame.CoTuong : SkinGame.TamCuc) { ViewOnly = true };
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
            // Trong ván màn không tự tắt khi người chơi ngồi nghĩ lâu; ra menu thì theo cài đặt của máy.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            switch (key)
            {
                case "vs_bot": OpenGame<CoTuongController>("Cờ tướng"); break;
                case "coup": OpenGame<CoTuongController>("Cờ úp").CoUp = true; break;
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

        private static GUIStyle? _subtitle, _tagline, _bigButton, _cardHit, _body, _sliderLabel, _note, _header, _introBody;
        private static GUIStyle Subtitle => _subtitle ??= new GUIStyle(FolkUi.Skin.label)
            { fontSize = 17, alignment = TextAnchor.MiddleCenter, normal = { textColor = FolkUi.Cham } };
        private static GUIStyle Tagline => _tagline ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperCenter };
        private static GUIStyle BigButton => _bigButton ??= new GUIStyle(FolkUi.Skin.button) { fontSize = 22 };
        /// <summary>Vùng bấm trong suốt phủ cả thẻ trò chơi.</summary>
        private static GUIStyle CardHit => _cardHit ??= new GUIStyle();
        private static GUIStyle Body => _body ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 18, wordWrap = true, alignment = TextAnchor.UpperLeft };
        private static GUIStyle Note => _note ??= new GUIStyle(FolkUi.Skin.label)
            { fontSize = 16, wordWrap = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = FolkUi.Muted } };
        private static GUIStyle SliderLabel => _sliderLabel ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label) { fontSize = 20, alignment = TextAnchor.MiddleLeft }, FolkUi.BoldFont);
        private static GUIStyle Header => _header ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = (int)UiLayout.IntroHeaderFont, wordWrap = false, normal = { textColor = FolkUi.SonDark } }, FolkUi.DisplayFont);
        private static GUIStyle IntroBody => _introBody ??= new GUIStyle(FolkUi.Skin.label) { fontSize = (int)UiLayout.IntroBodyFont, wordWrap = true };
        private static GUIStyle HeaderBold => FolkUi.Big;
        private static GUIStyle? _epigraph, _epigraphBy;
        /// <summary>Câu Kiều viết thư pháp, mực nâu đậm.</summary>
        private static GUIStyle Epigraph => _epigraph ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = (int)UiLayout.IntroEpigraphFont, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = new Color32(59, 48, 42, 255) } }, FolkUi.DisplayFont);
        private static GUIStyle EpigraphBy => _epigraphBy ??= new GUIStyle(FolkUi.Skin.label)
            { fontSize = 15, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = FolkUi.Muted } };

        // ---------------- Giới thiệu: lịch sử và cách chơi ----------------

        private void DrawIntro()
        {
            var p = UiLayout.Intro(Gui.Width, Gui.Height);
            FolkUi.Backdrop(alpha: 0f, cornerSize: 0f);
            if (!p.Compact)
            {
                FolkUi.Decor(Gui.R(p.DecorDao), "dao_vase");
                FolkUi.Decor(Gui.R(p.DecorMai), "mai_pot");
            }
            if (FolkUi.Back(Gui.R(p.Back), "Về menu"))
            {
                PlayerPrefs.SetInt(KeyIntroSeen, 1);
                PlayerPrefs.Save();
                Go(Page.Menu);
                return;
            }
            FolkUi.Banner(Gui.R(p.Banner), "Giới thiệu", 40);
            if (!p.Compact)
            {
                GUI.Label(Gui.R(p.Epigraph1), UiLayout.IntroEpigraph[0], Epigraph);
                GUI.Label(Gui.R(p.Epigraph2), UiLayout.IntroEpigraph[1], Epigraph);
                GUI.Label(Gui.R(p.EpigraphBy), UiLayout.IntroEpigraphBy, EpigraphBy);
            }
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            if (GUI.Toggle(Gui.R(p.TabCoTuong), _introGame == UiLayout.Game.CoTuong, "Cờ tướng", FolkUi.Toggle)) SetIntro(UiLayout.Game.CoTuong);
            if (GUI.Toggle(Gui.R(p.TabTamCuc), _introGame == UiLayout.Game.TamCuc, "Tam cúc", FolkUi.Toggle)) SetIntro(UiLayout.Game.TamCuc);
            GameArt.Draw(Gui.R(p.Art), _introGame);

            var view = Gui.R(p.View);
            var (blocks, height) = UiLayout.IntroContent(_introGame, p.View.W);
            _introScroll = GUI.BeginScrollView(view, _introScroll, new Rect(0, 0, view.width - UiLayout.ScrollBarW, height));
            foreach (var b in blocks) GUI.Label(Gui.R(b.Box), b.Text, b.Header ? Header : IntroBody);
            GUI.EndScrollView();
        }

        private void SetIntro(UiLayout.Game g)
        {
            if (_introGame == g) return;
            _introGame = g;
            _introScroll = Vector2.zero;
            AudioDirector.Instance.Play(SoundCue.UiClick);
        }

        // ---------------- Menu (chia theo bộ môn) ----------------

        private void DrawMenu()
        {
            var p = UiLayout.Menu(Gui.Width, Gui.Height);
            FolkUi.Backdrop(Gui.R(p.Drum), 0.4f, 0.12f, 210f);
            FolkUi.DisplayText(Gui.R(p.Title), "Dân Gian", (int)p.TitleFont, FolkUi.Than);
            if (!p.Compact)
            {
                FolkUi.Divider(Gui.R(p.Divider));
                GUI.Label(Gui.R(p.Subtitle), UiLayout.MenuSubtitle, Subtitle);
            }
            GameCard(p.CoTuong, UiLayout.Game.CoTuong);
            GameCard(p.TamCuc, UiLayout.Game.TamCuc);
            if (GUI.Button(Gui.R(p.Collection), "Bộ sưu tập", FolkUi.Secondary)) Go(Page.Collection);
            if (GUI.Button(Gui.R(p.Settings), "Cài đặt", FolkUi.Secondary)) Go(Page.Settings);
            if (GUI.Button(Gui.R(p.Intro), "Giới thiệu", FolkUi.Secondary)) Go(Page.Intro);
            DrawResourceWarning();
        }

        private void GameCard(UiLayout.GameCard c, UiLayout.Game game)
        {
            GUI.Box(Gui.R(c.Card), GUIContent.none);
            GameArt.Draw(Gui.R(c.Art), game);
            FolkUi.DisplayText(Gui.R(c.Name), UiLayout.GameName(game), (int)UiLayout.GameNameFont, FolkUi.Than);
            GUI.Label(Gui.R(c.Tagline), UiLayout.GameTagline(game), Tagline);
            bool play = GUI.Button(Gui.R(c.Play), "Vào chơi");
            // Bấm vào bất cứ đâu trên thẻ cũng mở màn của trò (vùng trong suốt, vẽ sau cùng nên nằm trên).
            if (GUI.Button(Gui.R(c.Card), GUIContent.none, CardHit) || play) OpenGamePage(game);
        }

        // ---------------- Màn của một trò: chọn chế độ ----------------

        private void DrawGame()
        {
            var p = UiLayout.GameScreen(Gui.Width, Gui.Height, _game);
            FolkUi.Backdrop();
            if (FolkUi.Back(Gui.R(p.Back), "Về menu")) { Go(Page.Menu); return; }
            FolkUi.Banner(Gui.R(p.Banner), UiLayout.GameName(_game), 40);
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            GameArt.Draw(Gui.R(p.Art), _game);
            GUI.Label(Gui.R(p.Text), UiLayout.GameText(_game), Body);
            var modes = UiLayout.Modes(_game);
            for (int i = 0; i < modes.Count; i++)
            {
                if (GUI.Button(Gui.R(p.ModeButtons[i]), modes[i].Name, BigButton))
                {
                    StartMode(modes[i].Key);
                    return;
                }
                GUI.Label(Gui.R(p.ModeNotes[i]), modes[i].Note, Note);
            }
            if (GUI.Button(Gui.R(p.Skins), UiLayout.SkinsButton(_game), FolkUi.Secondary)) Go(Page.Collection);
        }

        // ---------------- Cài đặt ----------------

        private void DrawSettings()
        {
            var p = UiLayout.Settings(Gui.Width, Gui.Height, LevelNames.Length);
            FolkUi.Backdrop(alpha: 0f, cornerSize: 0f);
            // Câu đối treo hai bên (vế trên "Thiên tăng tuế nguyệt..." bên phải), cành đào, cành mai vắt lên đầu câu đối.
            FolkUi.Decor(Gui.R(p.DecorCoupletLeft), "couplet_left");
            FolkUi.Decor(Gui.R(p.DecorCoupletRight), "couplet_right");
            FolkUi.Decor(Gui.R(p.DecorDao), "dao_branch");
            FolkUi.Decor(Gui.R(p.DecorMai), "mai_branch");
            if (FolkUi.Back(Gui.R(p.Back)))
            {
                PlayerPrefs.Save();
                Go(Page.Menu);
                return;
            }
            FolkUi.Banner(Gui.R(p.Banner), "Cài đặt", 40);
            GUI.Box(Gui.R(p.Panel), GUIContent.none);

            GUI.Label(Gui.R(p.BotHeader), UiLayout.SettingsBotHeader, HeaderBold);
            for (int i = 0; i < LevelNames.Length; i++)
            {
                bool on = GUI.Toggle(Gui.R(p.BotLevels[i]), _level == i, LevelNames[i], _level == i ? FolkUi.Skin.button : FolkUi.Toggle);
                if (on && _level != i)
                {
                    _level = i;
                    PlayerPrefs.SetInt(KeyLevel, i);
                    AudioDirector.Instance.Play(SoundCue.UiClick);
                }
            }
            FolkUi.Divider(Divider(p.BotBar, p.MusicLabel, p.BotBar));

            var audio = AudioDirector.Instance;
            GUI.Label(Gui.R(p.MusicLabel), "Nhạc nền", SliderLabel);
            audio.MusicVolume = FolkUi.Slider(Gui.R(p.Music), audio.MusicVolume);
            GUI.Label(Gui.R(p.SfxLabel), "Tiếng hiệu ứng", SliderLabel);
            audio.SfxVolume = FolkUi.Slider(Gui.R(p.Sfx), audio.SfxVolume);
            FolkUi.Divider(Divider(p.SfxLabel, p.BoardHeader, p.BotBar));

            GUI.Label(Gui.R(p.BoardHeader), UiLayout.SettingsViewHeader, HeaderBold);
            // Bản 3D: góc nhìn bàn Tam cúc. Bản 2D (phát hành): bật / tắt đồng hồ ván cờ tướng.
            string key = Product.Use3D ? TamCucController.KeyFlat : CoTuongController.KeyClock;
            int current = Product.Use3D ? PlayerPrefs.GetInt(key, 0) : 1 - PlayerPrefs.GetInt(key, 1);
            var names = UiLayout.SettingsViewNames;
            for (int i = 0; i < p.Views.Length; i++)
            {
                bool selected = current == i;
                if (GUI.Button(Gui.R(p.Views[i]), names[i], selected ? FolkUi.Skin.button : FolkUi.Toggle) && !selected)
                {
                    PlayerPrefs.SetInt(key, Product.Use3D ? i : 1 - i);
                    AudioDirector.Instance.Play(SoundCue.UiClick);
                }
            }
        }

        /// <summary>Đường chỉ có hình thoi son nằm giữa khoảng trống giữa hai hàng.</summary>
        private static Rect Divider(Box above, Box below, Box row)
        {
            float y = (above.Bottom + below.Y) / 2, h = row.W * 28f / 420f; // ảnh đường chỉ 420 x 28
            return new Rect(row.X, y - h / 2, row.W, h);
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

        private static GUIStyle WithColor(GUIStyle s, Color c) => FolkUi.Variant(s, c);
    }
}
