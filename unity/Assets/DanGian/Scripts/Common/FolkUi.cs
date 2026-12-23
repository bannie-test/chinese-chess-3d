#nullable enable
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Giao diện phong cách dân gian: giấy điệp, khung viền đen than + đỏ son, nút son viền vàng hoè,
    /// mặt trống đồng làm nền, cành sen ở góc. Ảnh sinh bằng tools/build_folk_ui.py, đặt ở
    /// Resources/DanGian/UI/. Thiếu ảnh thì rơi về giao diện mặc định của Unity, game vẫn chạy.
    /// </summary>
    public static class FolkUi
    {
        private const string Folder = "DanGian/UI/";

        public static readonly Color Paper = new Color32(243, 230, 198, 255);
        public static readonly Color Son = new Color32(201, 63, 39, 255);
        public static readonly Color Cham = new Color32(44, 71, 97, 255);
        public static readonly Color Hoe = new Color32(235, 174, 52, 255);
        public static readonly Color Luc = new Color32(76, 138, 98, 255);
        public static readonly Color Than = new Color32(33, 27, 24, 255);
        public static readonly Color Dong = new Color32(150, 102, 52, 255);
        public static readonly Color DongDark = new Color32(110, 70, 34, 255);

        private static GUISkin? _skin;
        private static bool _loaded;
        private static Texture2D? _paper, _drum, _disc, _frame, _banner, _corner, _shade;
        private static Texture2D? _btn, _btnHover, _btnActive, _btnCham, _btnOff, _coin, _track, _scrollTrack, _scrollThumb;
        private static GUIStyle? _title, _chamButton, _big, _small, _caption, _paperBox;

        /// <summary>
        /// Phông (Resources/DanGian/Fonts, giấy phép SIL OFL, đủ dấu tiếng Việt): Be Vietnam Pro cho chữ thường,
        /// bản SemiBold cho nút và tiêu đề mục, Bevan (nét khắc gỗ) cho tên trò và băng tiêu đề.
        /// Cùng ba phông này đo chữ trong UiLayout.TextWidth và vẽ ảnh xem trước. Thiếu thì dùng phông mặc định.
        /// </summary>
        public static readonly string[] FontNames = { "BeVietnamPro-Regular", "BeVietnamPro-SemiBold", "Bevan-Regular" };
        public static Font? BodyFont { get { Load(); return _body; } }
        public static Font? BoldFont { get { Load(); return _bold; } }
        public static Font? DisplayFont { get { Load(); return _display; } }
        private static Font? _body, _bold, _display;

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _paper = Tex("paper", true);
            _drum = Tex("drum");
            _disc = Tex("disc");
            _frame = Tex("frame");
            _banner = Tex("banner");
            _corner = Tex("corner");
            _shade = Tex("shade");
            _btn = Tex("button");
            _btnHover = Tex("button_hover");
            _btnActive = Tex("button_active");
            _btnCham = Tex("button_cham");
            _btnOff = Tex("button_off");
            _coin = Tex("coin");
            _track = Tex("track");
            _scrollTrack = Tex("scroll_track");
            _scrollThumb = Tex("scroll_thumb");
            _body = Resources.Load<Font>("DanGian/Fonts/" + FontNames[0]);
            _bold = Resources.Load<Font>("DanGian/Fonts/" + FontNames[1]);
            _display = Resources.Load<Font>("DanGian/Fonts/" + FontNames[2]);
        }

        /// <summary>Gán phông cho kiểu chữ; có phông riêng thì bỏ in đậm giả (phông SemiBold/Bevan đã đậm sẵn).</summary>
        public static GUIStyle WithFont(GUIStyle st, Font? font)
        {
            if (font == null) return st;
            st.font = font;
            st.fontStyle = FontStyle.Normal;
            return st;
        }

        /// <summary>Chữ tiêu đề phông Bevan, có bóng đen than lệch 2 điểm.</summary>
        public static void DisplayText(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool shadow = true)
        {
            var st = WithFont(new GUIStyle(Skin.label) { fontSize = size, alignment = align, wordWrap = false, fontStyle = FontStyle.Bold }, DisplayFont);
            if (shadow)
            {
                st.normal.textColor = Than;
                GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), text, st);
            }
            st.normal.textColor = color;
            GUI.Label(r, text, st);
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
                    s.box.border = new RectOffset(48, 48, 48, 48);
                    s.box.padding = new RectOffset(36, 36, 32, 32); // chừa bốn ô hoa thị ở góc khung
                    s.box.normal.textColor = Than;
                    s.window.normal.background = _frame;
                    s.window.onNormal.background = _frame;
                    s.window.border = s.box.border;
                }
                if (_btn != null)
                {
                    SetButton(s.button, _btn, _btnHover, _btnActive);
                    s.button.onNormal.background = _btnCham;
                    s.button.onHover.background = _btnCham;
                    s.button.onActive.background = _btnActive;
                    s.button.onNormal.textColor = s.button.onHover.textColor = Paper;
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

        private static void SetButton(GUIStyle st, Texture2D normal, Texture2D? hover, Texture2D? active)
        {
            st.normal.background = normal;
            st.hover.background = hover ?? normal;
            st.active.background = active ?? normal;
            st.focused.background = normal;
            st.border = new RectOffset(22, 22, 16, 20);
            st.padding = new RectOffset(16, 16, 8, 14);
            st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = Paper;
            st.fontStyle = FontStyle.Bold;
            st.alignment = TextAnchor.MiddleCenter;
            st.wordWrap = true;
        }

        /// <summary>Nút chàm (hành động phụ, nút đang bật).</summary>
        public static GUIStyle ChamButton
        {
            get
            {
                if (_chamButton != null) return _chamButton;
                _chamButton = new GUIStyle(Skin.button);
                if (_btnCham != null) _chamButton.normal.background = _btnCham;
                return _chamButton;
            }
        }

        /// <summary>Nút đã khoá (màu đất).</summary>
        public static Texture2D? OffButton { get { Load(); return _btnOff; } }

        public static GUIStyle Title => _title ??= WithFont(new GUIStyle(Skin.label)
        {
            fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Hoe }, wordWrap = false,
        }, DisplayFont);

        public static GUIStyle Big => _big ??= WithFont(new GUIStyle(Skin.label) { fontSize = 24, fontStyle = FontStyle.Bold }, BoldFont);
        public static GUIStyle Small => _small ??= new GUIStyle(Skin.label) { fontSize = 14 };
        public static GUIStyle Caption => _caption ??= new GUIStyle(Skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };

        /// <summary>Hộp giấy không viền (cho thanh trên cùng, thẻ nhỏ).</summary>
        public static GUIStyle PaperBox
        {
            get
            {
                if (_paperBox != null) return _paperBox;
                Load();
                _paperBox = new GUIStyle(Skin.box);
                _paperBox.padding = new RectOffset(18, 18, 12, 12);
                return _paperBox;
            }
        }

        /// <summary>Phủ cả màn: giấy điệp lát gạch, trống đồng xoay chậm, cành sen hai góc dưới.</summary>
        public static void Backdrop(float spin = 4f) => Backdrop(null, 0.2f, spin);

        /// <summary>
        /// Nền có mặt trống đồng đặt ở <paramref name="drum"/> (null: phủ cả màn, mờ). Menu dùng trống to, rõ, ở giữa
        /// (người chơi thích nền trống đồng): đĩa màu đồng nhạt (<paramref name="discAlpha"/>) rồi hoa văn đồng sẫm xoay chậm,
        /// trông như mặt trống đúc.
        /// </summary>
        public static void Backdrop(Rect? drum, float alpha, float spin = 4f, float cornerSize = 200f, float discAlpha = 0f)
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
                if (_disc != null && discAlpha > 0f)
                {
                    var o = GUI.color;
                    GUI.color = new Color(Dong.r, Dong.g, Dong.b, discAlpha);
                    GUI.DrawTexture(r, _disc);
                    GUI.color = o;
                }
                var line = discAlpha > 0f ? DongDark : Dong;
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(Time.realtimeSinceStartup * spin, r.center * Gui.Scale);
                var old = GUI.color;
                GUI.color = new Color(line.r, line.g, line.b, alpha);
                GUI.DrawTexture(r, _drum);
                GUI.color = old;
                GUI.matrix = m;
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

        /// <summary>Băng đỏ có chữ vàng (tiêu đề màn).</summary>
        public static void Banner(Rect r, string text, int fontSize = 40)
        {
            Load();
            if (_banner != null) GUI.DrawTexture(r, _banner);
            var st = new GUIStyle(Title) { fontSize = fontSize };
            var inner = new Rect(r.x, r.y + r.height * 0.04f, r.width, r.height * 0.62f);
            var shadow = new GUIStyle(st) { normal = { textColor = Than } };
            GUI.Label(new Rect(inner.x + 2, inner.y + 2, inner.width, inner.height), text, shadow);
            GUI.Label(inner, text, st);
        }

        /// <summary>Màn mờ đen than phủ lên bàn chơi (dưới bảng nổi).</summary>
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
        public static void Drum(Rect r, Color color, float spin = 0f)
        {
            Load();
            if (_drum == null) return;
            var m = GUI.matrix;
            if (spin != 0f) GUIUtility.RotateAroundPivot(Time.realtimeSinceStartup * spin, r.center * Gui.Scale);
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, _drum);
            GUI.color = old;
            GUI.matrix = m;
        }
    }
}
