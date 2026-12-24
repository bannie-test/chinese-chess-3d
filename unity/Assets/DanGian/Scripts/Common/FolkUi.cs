#nullable enable
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Giao diện kiểu tranh Đông Hồ (bản 4, 23/12, theo bản thiết kế đã duyệt docs/mockups/tet-dong-ho/):
    /// nền giấy điệp, nét mực ván khắc rung nhẹ, mảng màu phẳng in lệch khỏi nét; màu tự nhiên của làng tranh
    /// (đỏ son, vàng hoè, lục, chàm, hồng đào, đen than). Tiêu đề viết thư pháp (Charmonman) có dấu son bên cạnh;
    /// chữ giao diện Taviraj (chân hình nêm như chữ in sách cũ). Ảnh sinh bằng tools/build_dongho_art.py
    /// (trống đồng, hoa sen góc, lớp mờ: tools/build_folk_ui.py), ở Resources/DanGian/UI/; phông ở Resources/DanGian/Fonts/.
    /// Thiếu ảnh thì rơi về giao diện mặc định của Unity, game vẫn chạy (và ResourceCheck báo đỏ).
    ///
    /// Nút: chàm chữ giấy (nút chính, nút đang chọn), giấy chữ mực (nút phụ), vàng hoè (Đánh), son (Chưng),
    /// giấy mờ chữ nhạt (không chọn). Bấm: nền sẫm hơn. KHÔNG có hiệu ứng di chuột (người chơi không muốn, 23/12).
    /// </summary>
    public static class FolkUi
    {
        private const string Folder = "DanGian/UI/";

        public static readonly Color Paper = new Color32(239, 228, 203, 255);   // giấy điệp
        public static readonly Color Panel = new Color32(246, 238, 219, 255);
        public static readonly Color Than = new Color32(31, 26, 23, 255);       // đen than lá tre
        public static readonly Color Cham = new Color32(47, 69, 102, 255);      // chàm
        /// <summary>Đỏ son: câu đối, dấu, lời hô; không dùng làm nền lớn.</summary>
        public static readonly Color Son = new Color32(184, 67, 47, 255);
        public static readonly Color SonDark = new Color32(142, 47, 34, 255);
        public static readonly Color Hoe = new Color32(226, 177, 60, 255);      // vàng hoè
        public static readonly Color Luc = new Color32(62, 122, 78, 255);       // lục
        public static readonly Color Muted = new Color32(110, 96, 82, 255);
        public static readonly Color Dong = new Color32(150, 102, 52, 255);
        public static readonly Color DongDark = new Color32(110, 70, 34, 255);

        /// <summary>
        /// Phông (Resources/DanGian/Fonts, giấy phép SIL OFL, đủ dấu tiếng Việt): Taviraj Medium cho chữ thường,
        /// Taviraj Bold cho nút và tiêu đề mục, Charmonman Bold (thư pháp) cho tên game, tiêu đề màn, câu đối, lời hô.
        /// Cùng ba phông này đo chữ trong UiLayout (FontMetrics.cs) và vẽ ảnh xem trước.
        /// </summary>
        public static string[] FontNames => DanGian.Presentation.UiLayout.FontFiles;
        public static Font? BodyFont { get { Load(); return _body; } }
        public static Font? BoldFont { get { Load(); return _bold; } }
        public static Font? DisplayFont { get { Load(); return _display; } }
        private static Font? _body, _bold, _display;

        private static GUISkin? _skin;
        private static bool _loaded;
        private static Texture2D? _paper, _drum, _disc, _frame, _corner, _shade, _divider, _iconBack, _iconClose, _seal;
        private static Texture2D? _btn, _btnActive, _ghost, _ghostActive, _unsel, _btnOff, _gold, _goldActive, _son, _sonActive;
        private static Texture2D? _coin, _track, _trackFill, _scrollTrack, _scrollThumb, _bubble, _bubbleCall, _tail, _tailCall;
        private static GUIStyle? _title, _secondary, _toggle, _big, _small, _caption, _paperBox, _iconStyle, _goldStyle, _callStyle;
        private static GUIStyle? _sliderBare, _bubbleText, _bubbleCallText, _bubbleBg, _bubbleCallBg, _displayBase;
        private static GUIStyle BubbleBg(Texture2D bg) => new GUIStyle { normal = { background = bg }, border = new RectOffset(28, 28, 26, 26) };
        private static readonly System.Collections.Generic.Dictionary<string, Texture2D?> Decors = new System.Collections.Generic.Dictionary<string, Texture2D?>();

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _paper = Tex("paper", true);
            _drum = Tex("drum");
            _disc = Tex("disc");
            _frame = Tex("frame");
            _seal = Tex("seal");
            _gold = Tex("button_gold");
            _goldActive = Tex("button_gold_active");
            _son = Tex("button_son");
            _sonActive = Tex("button_son_active");
            _trackFill = Tex("track_fill");
            _bubble = Tex("bubble");
            _bubbleCall = Tex("bubble_call");
            _tail = Tex("tail");
            _tailCall = Tex("tail_call");
            _divider = Tex("divider");
            _corner = Tex("corner");
            _shade = Tex("shade");
            _btn = Tex("button");
            _btnActive = Tex("button_active");
            _ghost = Tex("button_ghost");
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

        private static readonly System.Collections.Generic.Dictionary<(GUIStyle, Color, int, TextAnchor), GUIStyle> Variants =
            new System.Collections.Generic.Dictionary<(GUIStyle, Color, int, TextAnchor), GUIStyle>();

        /// <summary>
        /// Bản sao có màu chữ / cỡ chữ / căn lề khác của một kiểu chữ, tạo một lần rồi dùng lại.
        /// OnGUI chạy nhiều lần mỗi khung hình: tạo GUIStyle mới mỗi lần sinh rác bộ nhớ, trên điện thoại gây giật.
        /// size 0 / align null = giữ như kiểu gốc.
        /// </summary>
        public static GUIStyle Variant(GUIStyle baseStyle, Color color, int size = 0, TextAnchor? align = null)
        {
            var a = align ?? baseStyle.alignment;
            var key = (baseStyle, color, size, a);
            if (Variants.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(baseStyle) { alignment = a };
            if (size > 0) st.fontSize = size;
            st.normal.textColor = color;
            return Variants[key] = st;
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
                    SetButton(s.button, _btn, _btnActive, Panel);
                    s.button.onNormal.background = s.button.onHover.background = _btn;
                    s.button.onActive.background = _btnActive;
                    s.button.onNormal.textColor = s.button.onHover.textColor = s.button.onActive.textColor = Panel;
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
                    s.horizontalSliderThumb.fixedWidth = 34;
                    s.horizontalSliderThumb.fixedHeight = 34;
                    s.horizontalSliderThumb.margin = new RectOffset(0, 0, -9, 0);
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

        /// <summary>Nút: hover giống hệt thường; bấm chỉ sẫm nền, chữ giữ nguyên màu.</summary>
        private static void SetButton(GUIStyle st, Texture2D normal, Texture2D? active, Color text)
        {
            st.normal.background = normal;
            st.hover.background = normal;
            st.active.background = active ?? normal;
            st.focused.background = normal;
            st.border = new RectOffset(14, 14, 14, 14);
            // Đệm khớp UiLayout.ButtonPadX/Y (test bố cục đo chữ theo đúng số này): phông Taviraj dòng cao,
            // nên đệm dọc mỏng để chữ cỡ 18 vừa nút cao 44.
            int px = (int)(UiLayout.ButtonPadX / 2), py = (int)(UiLayout.ButtonPadY / 2);
            st.padding = new RectOffset(px, px, py - 1, py + 1);
            st.normal.textColor = st.focused.textColor = st.hover.textColor = st.active.textColor = text;
            st.fontStyle = FontStyle.Bold;
            st.alignment = TextAnchor.MiddleCenter;
            // Nút luôn một dòng: gãy dòng trong nút cao 44 làm dòng dưới bị cắt mất dấu (lỗi #43).
            // Bố cục đo chữ đủ rộng cho mọi nút (CheckPage).
            st.wordWrap = false;
        }

        /// <summary>Nút phụ: giấy viền mực, chữ mực.</summary>
        public static GUIStyle Secondary
        {
            get
            {
                if (_secondary != null) return _secondary;
                _secondary = new GUIStyle(Skin.button);
                if (_ghost != null) SetButton(_secondary, _ghost, _ghostActive, Than);
                _secondary.imagePosition = ImagePosition.ImageLeft;
                return WithFont(_secondary, _bold);
            }
        }

        /// <summary>Nút bật-tắt (tab, mức bot): đang chọn = nút chàm; không chọn = nút giấy mờ chữ nhạt.</summary>
        public static GUIStyle Toggle
        {
            get
            {
                if (_toggle != null) return _toggle;
                _toggle = new GUIStyle(Skin.button);
                if (_unsel != null)
                {
                    _toggle.normal.background = _toggle.hover.background = _unsel;
                    _toggle.active.background = _ghostActive ?? _unsel;
                    _toggle.normal.textColor = _toggle.hover.textColor = _toggle.active.textColor = Muted;
                }
                return WithFont(_toggle, _bold);
            }
        }

        /// <summary>Nút vàng hoè chữ mực: hành động chính trên bàn bài (Đánh).</summary>
        public static GUIStyle Gold
        {
            get
            {
                if (_goldStyle != null) return _goldStyle;
                _goldStyle = new GUIStyle(Skin.button);
                Load();
                if (_gold != null) SetButton(_goldStyle, _gold, _goldActive, Than);
                return WithFont(_goldStyle, _bold);
            }
        }

        /// <summary>Nút son chữ giấy: lời hô (Chưng!).</summary>
        public static GUIStyle Call
        {
            get
            {
                if (_callStyle != null) return _callStyle;
                _callStyle = new GUIStyle(Skin.button);
                Load();
                if (_son != null) SetButton(_callStyle, _son, _sonActive, Panel);
                return WithFont(_callStyle, _bold);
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

        /// <summary>Chữ tiêu đề thư pháp (Charmonman), không đổ bóng.</summary>
        public static void DisplayText(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            _displayBase ??= WithFont(new GUIStyle(Skin.label) { wordWrap = false }, DisplayFont);
            GUI.Label(r, text, Variant(_displayBase, color, size, align));
        }

        /// <summary>Nút "Trở lại" (mũi tên + chữ) kiểu nút phụ. Vị trí mũi tên và chữ tính ở UiLayout.IconButton.</summary>
        public static bool Back(Rect r, string text = "Trở lại")
        {
            Load();
            return IconButton(r, _iconBack, text);
        }

        /// <summary>Nút đóng vuông (dấu ×) kiểu nút phụ.</summary>
        public static bool Close(Rect r)
        {
            Load();
            return _iconClose != null ? IconButton(r, _iconClose, "") : GUI.Button(r, "Đóng", Secondary);
        }

        /// <summary>
        /// Nền nút phụ, rồi tự vẽ biểu tượng và chữ một dòng vào hai ô của UiLayout.IconButton.
        /// Không đưa ảnh vào GUIContent: IMGUI đặt ảnh theo cỡ gốc và đẩy chữ xuống dòng (lỗi #43).
        /// </summary>
        private static bool IconButton(Rect r, Texture2D? icon, string text)
        {
            bool clicked = GUI.Button(r, GUIContent.none, Secondary);
            var (ib, tb) = UiLayout.IconButton(new Box(r.x, r.y, r.width, r.height), text, IconText.fontSize);
            if (Event.current.type == EventType.Repaint)
            {
                if (icon != null) GUI.DrawTexture(Gui.R(ib), icon, ScaleMode.ScaleToFit);
                if (text.Length > 0) IconText.Draw(Gui.R(new Box(tb.X - 2, tb.Y, tb.W + 8, tb.H)), new GUIContent(text), false, false, false, false);
            }
            return clicked;
        }

        private static GUIStyle IconText => _iconStyle ??= WithFont(new GUIStyle(Skin.label)
        {
            fontSize = 18, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow,
            padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), normal = { textColor = Than },
        }, BoldFont);

        /// <summary>
        /// Nền: giấy lát gạch, mặt trống đồng ĐỨNG YÊN (đĩa đồng nhạt + hoa văn đồng sẫm), hoa sen hai góc dưới.
        /// Trống từng xoay bằng ma trận IMGUI và bị rung nhẹ mỗi khung hình (điểm ảnh bị làm tròn khi xoay),
        /// nên bỏ xoay. <paramref name="drum"/> null: trống phủ cả màn, mờ.
        /// </summary>
        public static void Backdrop(Rect? drum = null, float alpha = 0.18f, float discAlpha = 0f, float cornerSize = 200f)
        {
            Load();
            var full = Gui.Full;
            float w = Gui.Width, h = Gui.Height;
            if (_paper != null) GUI.DrawTextureWithTexCoords(full, _paper, new Rect(0, 0, full.width / 512f, full.height / 512f));
            else GUI.Box(full, GUIContent.none);
            if (_drum != null && alpha > 0f)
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
            if (_corner == null || size <= 0f) return;
            GUI.DrawTexture(new Rect(0, h - size, size, size), _corner);
            GUI.DrawTextureWithTexCoords(new Rect(w - size, h - size, size, size), _corner, new Rect(1, 0, -1, 1));
        }

        /// <summary>
        /// Tiêu đề màn viết thư pháp (Charmonman), dấu son "Dân Gian" ngay sau chữ (ô dấu tính ở UiLayout.TitleSeal).
        /// Thay cho cuốn thư của bản 3.
        /// </summary>
        public static void Banner(Rect r, string text, int fontSize = 40)
        {
            Load();
            GUI.Label(r, text, Variant(Title, Title.normal.textColor, fontSize));
            var seal = UiLayout.TitleSeal(new Box(r.x, r.y, r.width, r.height), text, fontSize);
            if (_seal != null) GUI.DrawTexture(Gui.R(seal), _seal);
        }

        /// <summary>Ảnh giao diện theo tên trong Resources/DanGian/UI (nạp một lần, giữ trong bộ nhớ).</summary>
        public static Texture2D? Image(string name)
        {
            if (!Decors.TryGetValue(name, out var t)) Decors[name] = t = Tex(name);
            return t;
        }

        /// <summary>Tranh trang trí (cành đào, câu đối, bình hoa...) vẽ vừa ô, giữ tỉ lệ.</summary>
        public static void Decor(Rect r, string name)
        {
            if (!Decors.TryGetValue(name, out var t)) Decors[name] = t = Tex(name);
            if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
        }

        /// <summary>
        /// Thanh trượt: rãnh viền mực, phần đã kéo tô lục, núm là đồng tiền lỗ vuông. Ô bấm cao 44 cho dễ chạm,
        /// thanh nằm giữa theo chiều dọc.
        /// </summary>
        public static float Slider(Rect touch, float value)
        {
            Load();
            var bar = new Rect(touch.x + 8, touch.y + touch.height / 2 - 8, touch.width - 16, 16);
            if (_track != null) GUI.DrawTexture(bar, _track);
            if (_trackFill != null && value > 0.001f)
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(value), bar.height), _trackFill, ScaleMode.StretchToFill);
            _sliderBare ??= new GUIStyle(Skin.horizontalSlider) { normal = { background = null }, hover = { background = null }, active = { background = null } };
            return GUI.HorizontalSlider(bar, value, 0f, 1f, _sliderBare, Skin.horizontalSliderThumb);
        }

        /// <summary>
        /// Ô thoại kiểu tranh: giấy viền mực bo tròn, đuôi nhọn chỉ vào người nói. Lời hô (Chưng!, Ù!) trên giấy đỏ,
        /// chữ thư pháp màu giấy. Vị trí tính ở UiLayout.PlaceBubble. <paramref name="alpha"/> để mờ dần khi tắt.
        /// </summary>
        public static void Bubble(UiLayout.SpeechBubble b, string text, bool call, float alpha = 1f)
        {
            Load();
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            var bg = call ? _bubbleCall : _bubble;
            var rect = Gui.R(b.Box);
            if (bg != null)
            {
                var st = call ? _bubbleCallBg ??= BubbleBg(bg) : _bubbleBg ??= BubbleBg(bg);
                if (Event.current.type == EventType.Repaint) st.Draw(rect, false, false, false, false);
            }
            else GUI.Box(rect, GUIContent.none);
            var tail = call ? _tailCall : _tail;
            if (tail != null && b.TailLength > 4f)
            {
                // Ảnh đuôi hướng xuống, chân ở giữa mép trên: xoay quanh chân cho mũi chỉ vào người nói.
                var keep = GUI.matrix;
                float dx = b.TipX - b.BaseX, dy = b.TipY - b.BaseY;
                float ang = Mathf.Atan2(-dx, dy) * Mathf.Rad2Deg;
                var pivot = new Vector2(b.BaseX, b.BaseY);
                GUIUtility.RotateAroundPivot(ang, Gui.ToScreenPx(pivot));
                float len = b.TailLength + 2f, tw = Mathf.Min(26f, 12f + len * 0.25f);
                GUI.DrawTexture(new Rect(b.BaseX - tw / 2, b.BaseY - 6f, tw, len + 6f), tail, ScaleMode.StretchToFill);
                GUI.matrix = keep;
            }
            var style = call
                ? _bubbleCallText ??= WithFont(new GUIStyle(Skin.label) { fontSize = (int)UiLayout.BubbleCallFont, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Panel } }, DisplayFont)
                : _bubbleText ??= WithFont(new GUIStyle(Skin.label) { fontSize = (int)UiLayout.BubbleFont, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Than } }, BoldFont);
            GUI.Label(rect, text, style);
            GUI.color = old;
        }

        /// <summary>Đường chỉ mực có hình thoi son ở giữa.</summary>
        public static void Divider(Rect r)
        {
            Load();
            if (_divider != null) GUI.DrawTexture(r, _divider, ScaleMode.ScaleToFit);
        }

        /// <summary>Màn mờ phủ lên bàn chơi (dưới bảng nổi).</summary>
        public static void Shade(float alpha = 0.55f)
        {
            Load();
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha / 0.84f);
            GUI.DrawTexture(Gui.Full, _shade != null ? _shade : Texture2D.blackTexture);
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
