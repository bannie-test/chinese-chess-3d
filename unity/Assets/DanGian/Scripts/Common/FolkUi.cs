#nullable enable
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Giao diện phong cách dân gian, bản 3 (23/12, sau góp ý "quá nhiều đỏ, trông như AI làm, nút bật/tắt dễ nhầm"):
    /// nền giấy, chữ mực, nút chính màu chàm dịu, nút phụ giấy viền mực, đỏ son chỉ còn là điểm nhấn;
    /// khung nét mảnh có chỉ vàng; tiêu đề đặt trên cuốn thư; mặt trống đồng đứng yên làm nền menu.
    /// Ảnh sinh bằng tools/build_folk_ui.py, ở Resources/DanGian/UI/; phông ở Resources/DanGian/Fonts/.
    /// Thiếu ảnh thì rơi về giao diện mặc định của Unity, game vẫn chạy (và ResourceCheck báo đỏ).
    ///
    /// Trạng thái nút: thường / di chuột (nền sáng hơn, chữ đổi màu) / bấm (nền sẫm).
    /// Bật-tắt (<see cref="Toggle"/>): đang chọn là nút chàm chữ giấy; không chọn là nút giấy mờ, chữ nhạt.
    /// </summary>
    public static class FolkUi
    {
        private const string Folder = "DanGian/UI/";

        public static readonly Color Paper = new Color32(244, 236, 218, 255);
        public static readonly Color Panel = new Color32(250, 245, 233, 255);
        public static readonly Color Than = new Color32(46, 40, 36, 255);
        public static readonly Color Cham = new Color32(63, 88, 110, 255);
        /// <summary>Đỏ son dịu: chỉ dùng làm điểm nhấn (bên Đỏ của cờ tướng, cảnh báo).</summary>
        public static readonly Color Son = new Color32(168, 84, 62, 255);
        public static readonly Color Hoe = new Color32(184, 150, 88, 255);
        /// <summary>Màu chữ nút chính khi di chuột qua.</summary>
        public static readonly Color HoeLight = new Color32(244, 216, 154, 255);
        public static readonly Color Luc = new Color32(96, 124, 92, 255);
        public static readonly Color Muted = new Color32(130, 120, 108, 255);
        public static readonly Color Dong = new Color32(150, 102, 52, 255);
        public static readonly Color DongDark = new Color32(110, 70, 34, 255);

        /// <summary>
        /// Phông (Resources/DanGian/Fonts, giấy phép SIL OFL, đủ dấu tiếng Việt): Alegreya Medium cho chữ thường,
        /// Alegreya Bold cho nút và tiêu đề mục, Alegreya SC Bold cho tên game, tên trò, tiêu đề màn.
        /// Cùng ba phông này đo chữ trong UiLayout (FontMetrics.cs) và vẽ ảnh xem trước.
        /// </summary>
        public static string[] FontNames => DanGian.Presentation.UiLayout.FontFiles;
        public static Font? BodyFont { get { Load(); return _body; } }
        public static Font? BoldFont { get { Load(); return _bold; } }
        public static Font? DisplayFont { get { Load(); return _display; } }
        private static Font? _body, _bold, _display;

        private static GUISkin? _skin;
        private static bool _loaded;
        private static Texture2D? _paper, _drum, _disc, _frame, _banner, _corner, _shade, _divider, _iconBack, _iconClose;
        private static Texture2D? _btn, _btnHover, _btnActive, _ghost, _ghostHover, _ghostActive, _unsel, _btnOff, _coin, _track, _scrollTrack, _scrollThumb;
        private static GUIStyle? _title, _secondary, _toggle, _big, _small, _caption, _paperBox, _iconStyle;

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _paper = Tex("paper", true);
            _drum = Tex("drum");
            _disc = Tex("disc");
            _frame = Tex("frame");
            _banner = Tex("banner");
            _divider = Tex("divider");
            _corner = Tex("corner");
            _shade = Tex("shade");
            _btn = Tex("button");
            _btnHover = Tex("button_hover");
            _btnActive = Tex("button_active");
            _ghost = Tex("button_ghost");
            _ghostHover = Tex("button_ghost_hover");
            _ghostActive = Tex("button_ghost_active");
            _unsel = Tex("button_unsel");
            _btnOff = Tex("button_off");
            _iconBack = Tex("icon_back");
            _iconClose = Tex("icon_close");
            _coin = Tex("coin");
            _track = Tex("track");
            _scrollTrack = Tex("scroll_track");
            _scrollThumb = Tex("scroll_thumb");
            _body = Resources.Load<Font>("DanGian/Fonts/" + FontNames[0]);
            _bold = Resources.Load<Font>("DanGian/Fonts/" + FontNames[1]);
            _display = Resources.Load<Font>("DanGian/Fonts/" + FontNames[2]);
        }

        private static Texture2D? Tex(string name, bool repeat = false)
        {
            var a = Resources.Load<TextAsset>(Folder + name);
            if (a == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
            };
            t.LoadImage(a.bytes, true);
            Resources.UnloadAsset(a);
            return t;
        }

        /// <summary>Gán phông cho kiểu chữ; có phông riêng thì bỏ in đậm giả (phông Bold / SC Bold đã đậm sẵn).</summary>
        public static GUIStyle WithFont(GUIStyle st, Font? font)
        {
            if (font == null) return st;
            st.font = font;
            st.fontStyle = FontStyle.Normal;
            return st;
        }

        /// <summary>Skin IMGUI dân gian; chỉ gọi trong OnGUI.</summary>
        public static GUISkin Skin
        {
            get
            {
                if (_skin != null) return _skin;
                Load();
                var s = Object.Instantiate(GUI.skin);
                s.name = "Dân gian";
                if (_frame != null)
                {
                    s.box.normal.background = _frame;
                    s.box.border = new RectOffset(32, 32, 32, 32);
                    s.box.padding = new RectOffset(34, 34, 30, 30); // chừa góc móc vuông của khung
                    s.box.normal.textColor = Than;
                    s.window.normal.background = _frame;
                    s.window.onNormal.background = _frame;
                    s.window.border = s.box.border;
                }
                if (_btn != null)
                {
                    SetButton(s.button, _btn, _btnHover, _btnActive, Panel, HoeLight, Panel);
                    s.button.onNormal.background = _btn;
                    s.button.onHover.background = _btnHover;
                    s.button.onActive.background = _btnActive;
                    s.button.onNormal.textColor = s.button.onActive.textColor = Panel;
                    s.button.onHover.textColor = HoeLight;
                }
                s.label.normal.textColor = Than;
                s.label.wordWrap = true;
                s.toggle.normal.textColor = s.toggle.onNormal.textColor = Than;
                if (_track != null && _coin != null)
                {
                    s.horizontalSlider.normal.background = _track;
                    s.horizontalSlider.border = new RectOffset(6, 6, 6, 6);
                    s.horizontalSlider.fixedHeight = 16;
                    s.horizontalSliderThumb.normal.background = _coin;
                    s.horizontalSliderThumb.hover.background = _coin;
                    s.horizontalSliderThumb.active.background = _coin;
                    s.horizontalSliderThumb.fixedWidth = 30;
                    s.horizontalSliderThumb.fixedHeight = 30;
                    s.horizontalSliderThumb.margin = new RectOffset(0, 0, -7, 0);
                }
                if (_scrollTrack != null && _scrollThumb != null)
                {
                    // Thanh cuộn dọc rộng 16 (UiLayout.ScrollBarW chừa 22) cho dễ kéo bằng ngón tay.
                    s.verticalScrollbar.normal.background = _scrollTrack;
                    s.verticalScrollbar.border = new RectOffset(6, 6, 8, 8);
                    s.verticalScrollbar.fixedWidth = 16;
                    s.verticalScrollbar.margin = new RectOffset(6, 0, 0, 0);
                    s.verticalScrollbarThumb.normal.background = _scrollThumb;
                    s.verticalScrollbarThumb.border = new RectOffset(6, 6, 8, 8);
                    s.verticalScrollbarThumb.fixedWidth = 16;
                }
                foreach (var st in new[] { s.button, s.label, s.box, s.toggle, s.window }) st.fontSize = 18;
                if (_body != null)
                {
                    s.font = _body;
                    foreach (var st in new[] { s.label, s.box, s.toggle, s.window, s.textField }) WithFont(st, _body);
                }
                WithFont(s.button, _bold);
                _skin = s;
                return s;
            }
        }

        private static void SetButton(GUIStyle st, Texture2D normal, Texture2D? hover, Texture2D? active, Color text, Color hoverText, Color activeText)
        {
            st.normal.background = normal;
            st.hover.background = hover ?? normal;
            st.active.background = active ?? normal;
            st.focused.background = normal;
            st.border = new RectOffset(14, 14, 14, 14);
            st.padding = new RectOffset(14, 14, 6, 8);
            st.normal.textColor = st.focused.textColor = text;
            st.hover.textColor = hoverText;
            st.active.textColor = activeText;
            st.fontStyle = FontStyle.Bold;
            st.alignment = TextAnchor.MiddleCenter;
            st.wordWrap = true;
        }

        /// <summary>Nút phụ: giấy viền mực, chữ mực; di chuột thì nền chàm nhạt, chữ chàm.</summary>
        public static GUIStyle Secondary
        {
            get
            {
                if (_secondary != null) return _secondary;
                _secondary = new GUIStyle(Skin.button);
                if (_ghost != null) SetButton(_secondary, _ghost, _ghostHover, _ghostActive, Than, Cham, Cham);
                _secondary.imagePosition = ImagePosition.ImageLeft;
                return WithFont(_secondary, _bold);
            }
        }

        /// <summary>Nút bật-tắt (tab, mức bot): đang chọn = nút chàm; không chọn = nút giấy mờ chữ nhạt, di chuột thì rõ lên.</summary>
        public static GUIStyle Toggle
        {
            get
            {
                if (_toggle != null) return _toggle;
                _toggle = new GUIStyle(Skin.button);
                if (_unsel != null)
                {
                    _toggle.normal.background = _unsel;
                    _toggle.hover.background = _ghostHover ?? _unsel;
                    _toggle.active.background = _ghostActive ?? _unsel;
                    _toggle.normal.textColor = Muted;
                    _toggle.hover.textColor = _toggle.active.textColor = Cham;
                }
                return WithFont(_toggle, _bold);
            }
        }

        /// <summary>Nút đã khoá (màu đất nhạt).</summary>
        public static Texture2D? OffButton { get { Load(); return _btnOff; } }

        public static GUIStyle Title => _title ??= WithFont(new GUIStyle(Skin.label)
        {
            fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Than }, wordWrap = false,
        }, DisplayFont);

        public static GUIStyle Big => _big ??= WithFont(new GUIStyle(Skin.label) { fontSize = 22, fontStyle = FontStyle.Bold }, BoldFont);
        public static GUIStyle Small => _small ??= new GUIStyle(Skin.label) { fontSize = 15 };
        public static GUIStyle Caption => _caption ??= new GUIStyle(Skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };

        /// <summary>
        /// Tấm giấy bo góc viền mực, không có góc móc (thanh trên cùng, lời nhắn, thanh hành động trên bàn bài).
        /// Khung lớn có góc móc chỉ dùng cho bảng; trước đây thanh trên dùng khung lớn nên góc khung đè lên chữ.
        /// </summary>
        public static GUIStyle Plate
        {
            get
            {
                if (_paperBox != null) return _paperBox;
                Load();
                _paperBox = new GUIStyle(Skin.box) { padding = new RectOffset(14, 14, 8, 8) };
                if (_ghost != null)
                {
                    _paperBox.normal.background = _ghost;
                    _paperBox.border = new RectOffset(14, 14, 14, 14);
                }
                return _paperBox;
            }
        }

        /// <summary>Chữ tiêu đề phông Alegreya SC, không đổ bóng.</summary>
        public static void DisplayText(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var st = WithFont(new GUIStyle(Skin.label) { fontSize = size, alignment = align, wordWrap = false, fontStyle = FontStyle.Bold }, DisplayFont);
            st.normal.textColor = color;
            GUI.Label(r, text, st);
        }

        /// <summary>Nút "Trở lại" (mũi tên + chữ) kiểu nút phụ.</summary>
        public static bool Back(Rect r, string text = "Trở lại")
        {
            Load();
            return GUI.Button(r, new GUIContent(" " + text, _iconBack), IconStyle);
        }

        /// <summary>Nút đóng vuông (dấu ×) kiểu nút phụ.</summary>
        public static bool Close(Rect r)
        {
            Load();
            return _iconClose != null ? GUI.Button(r, new GUIContent(_iconClose), IconStyle) : GUI.Button(r, "Đóng", Secondary);
        }

        private static GUIStyle IconStyle => _iconStyle ??= new GUIStyle(Secondary)
        {
            imagePosition = ImagePosition.ImageLeft,
            padding = new RectOffset(10, 14, 8, 8),
        };

        /// <summary>
        /// Nền: giấy lát gạch, mặt trống đồng ĐỨNG YÊN (đĩa đồng nhạt + hoa văn đồng sẫm), hoa sen hai góc dưới.
        /// Trống từng xoay bằng ma trận IMGUI và bị rung nhẹ mỗi khung hình (điểm ảnh bị làm tròn khi xoay),
        /// nên bỏ xoay. <paramref name="drum"/> null: trống phủ cả màn, mờ.
        /// </summary>
        public static void Backdrop(Rect? drum = null, float alpha = 0.18f, float discAlpha = 0f, float cornerSize = 200f)
        {
            Load();
            float w = Screen.width / Gui.Scale, h = Screen.height / Gui.Scale;
            var full = new Rect(0, 0, w, h);
            if (_paper != null) GUI.DrawTextureWithTexCoords(full, _paper, new Rect(0, 0, w / 512f, h / 512f));
            else GUI.Box(full, GUIContent.none);
            if (_drum != null)
            {
                float size = Mathf.Max(w, h) * 1.05f;
                var r = drum ?? new Rect(w / 2 - size / 2, h / 2 - size / 2, size, size);
                var old = GUI.color;
                if (_disc != null && discAlpha > 0f)
                {
                    GUI.color = new Color(Dong.r, Dong.g, Dong.b, discAlpha);
                    GUI.DrawTexture(r, _disc);
                }
                var line = discAlpha > 0f ? DongDark : Dong;
                GUI.color = new Color(line.r, line.g, line.b, alpha);
                GUI.DrawTexture(r, _drum);
                GUI.color = old;
            }
            Corners(w, h, cornerSize);
        }

        public static void Corners(float w, float h, float size = 200f)
        {
            Load();
            if (_corner == null) return;
            GUI.DrawTexture(new Rect(0, h - size, size, size), _corner);
            GUI.DrawTextureWithTexCoords(new Rect(w - size, h - size, size, size), _corner, new Rect(1, 0, -1, 1));
        }

        /// <summary>Cuốn thư (tấm thư hai đầu trục cuộn) có tên màn ở giữa, chữ mực.</summary>
        public static void Banner(Rect r, string text, int fontSize = 40)
        {
            Load();
            if (_banner != null) GUI.DrawTexture(r, _banner);
            var st = new GUIStyle(Title) { fontSize = fontSize };
            GUI.Label(new Rect(r.x, r.y + r.height * 0.12f, r.width, r.height * 0.72f), text, st);
        }

        /// <summary>Đường kẻ chỉ vàng có hoa thị ở giữa.</summary>
        public static void Divider(Rect r)
        {
            Load();
            if (_divider != null) GUI.DrawTexture(r, _divider, ScaleMode.ScaleToFit);
        }

        /// <summary>Màn mờ phủ lên bàn chơi (dưới bảng nổi).</summary>
        public static void Shade(float alpha = 0.55f)
        {
            Load();
            float w = Screen.width / Gui.Scale, h = Screen.height / Gui.Scale;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha / 0.84f);
            GUI.DrawTexture(new Rect(0, 0, w, h), _shade != null ? _shade : Texture2D.blackTexture);
            GUI.color = old;
        }

        /// <summary>Mặt trống đồng nhỏ (biểu tượng), tô màu tuỳ ý.</summary>
        public static void Drum(Rect r, Color color)
        {
            Load();
            if (_drum == null) return;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, _drum);
            GUI.color = old;
        }
    }
}
