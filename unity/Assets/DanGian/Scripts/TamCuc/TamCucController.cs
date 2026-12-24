#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DanGian.Core;
using DanGian.Presentation;
using DanGian.TamCuc;
using DanGian.TamCuc.Bots;
using DanGian.TamCuc.Run;
using DanGian.TamCuc.Scoring;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Chiếu Tam cúc: bạn ngồi ghế 0 (phía dưới), 3 bot ở phải / trên / trái.
    /// Hai chế độ: ván lẻ, và Hành trình (bản đồ nhiều chặng, lá bùa, lệ làng).
    /// Lá bài dọc dài nằm trên khay sơn mài; mọi chuyển động là hoạt ảnh trượt tới vị trí đích.
    /// Hình chỉ dựng từ sự kiện đã che theo ghế 0, nên không lộ bài nhà khác.
    /// </summary>
    public sealed class TamCucController : MonoBehaviour
    {
        private enum Screen { Table, Map, DealReport, Reward, RunEnd }

        private const int Me = 0;
        private const float CardGap = 0.56f;
        private const float BotDelay = 0.5f;
        private const float TopBarH = 64f;
        private static readonly Vector3[] SeatDir = { new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(-1, 0, 0) };
        // Tay bài của mình gần giữa chiếu để lá to, rõ (camera 3D đặt gần); khay của bot chỉ còn ở chế độ 2D.
        private static readonly float[] TrayDist = { 3.1f, 4.4f, 4.4f, 4.4f };
        /// <summary>3D: chỗ ngồi của ba nhân vật (cầm quạt bài trên tay), tính từ tâm chiếu.</summary>
        private static readonly float[] FolkDist = { 0f, 4.3f, 3.9f, 4.3f };
        private static readonly TableFolk.Look[] FolkLook = { TableFolk.Look.OngDo, TableFolk.Look.OngDo, TableFolk.Look.CoGai, TableFolk.Look.BaCu };
        /// <summary>Lá ra giữa chiếu nằm cách tâm chừng này về phía người đánh.</summary>
        private const float TableDist = 1.35f;
        /// <summary>3D: tay bài của mình nghiêng về phía camera để mặt lá to, rõ.</summary>
        private const float HandTilt = 16f;
        // Camera 3D: gần, hơi cao, nhìn chếch xuống. Góc ngang cố định để ba người ngồi luôn lọt khung trên mọi tỉ lệ màn hình;
        // góc dọc suy ra từ đó rồi kẹp lại (màn rất dài thì góc ngang rộng hơn, màn vuông thì hẹp lại).
        private static readonly Vector3 CamPos = new Vector3(0, 5.6f, -7.0f), CamLook = new Vector3(0, 0.85f, -0.5f);
        private const float CamHFov = 84f, CamVFovMin = 55f, CamVFovMax = 72f;
        /// <summary>Tên ghế theo người ngồi (FolkLook): ông đồ bên phải, cô Ba ngồi trên, bà cụ bên trái.</summary>
        private static readonly string[] SeatName = { "Bạn", "Ông đồ", "Cô Ba", "Bà cụ" };

        /// <summary>Đặt trước khi Start: true = chế độ Hành trình.</summary>
        public bool RunMode { get; set; }

        private Screen _screen = Screen.Table;
        private TamCucRun? _run;
        private readonly List<int> _path = new List<int>();
        private DealReport? _report;
        private int _replaceSlot = -1;

        private TamCucGame _game = null!;
        private readonly ITamCucBot[] _bots = new ITamCucBot[4];
        private BotLevel _level;
        private Camera _cam = null!;
        private Transform _envRoot = null!, _cardsRoot = null!, _flatRoot = null!;
        public const string KeyFlat = "dangian.tamcuc_2d";
        // Bàn 2D: màu cói của chiếu hoa (trước đây nỉ xanh thẫm), ô của mỗi người sẫm hơn một chút.
        private static readonly Color FlatFelt = new Color32(206, 184, 136, 255);
        private static readonly Color FlatTray = new Color32(184, 158, 110, 255);
        private bool _flat;
        private MatchReady? _ready;

        // Bàn 2D (bản phát hành): vị trí mọi lá theo UiLayout.TamCucTable (có test). Lá vẫn là CardView, camera nhìn thẳng
        // xuống (orthographic) nên một điểm trên màn đổi thẳng ra một điểm trên chiếu; hoạt ảnh trượt, lật giữ nguyên.
        private const float FlatOrtho = 5.7f;
        private UiLayout.TamCucTablePage? _tp;
        private Vector2 _tpSize;
        private readonly FolkMood[] _mood = new FolkMood[4];

        // Giao diện tập trung vào sàn bài: thanh trên mỏng, hành động hiện khi đã chọn lá, menu ẩn sau nút.
        private bool _menuOpen;
        private readonly List<Rect> _uiRects = new List<Rect>();   // vùng giao diện khung hình trước, để chạm không xuyên xuống bàn
        private Vector2? _pressAt;                                  // toạ độ GUI lúc bắt đầu chạm
        private CardView? _pressCard;
        private float _messageAt = -10f;
        private const float SwipeMin = 70f;
        private Venue? _builtVenue;
        private Venues.Theme _theme = null!;
        private readonly TableFolk?[] _folk = new TableFolk?[4];

        // Cảnh chia bài: cỗ bài úp trước mặt người chia, xào rồi chia từng lá (TamCucDealScript).
        private TamCucDealScript? _deal;
        private float _dealT0 = -1f;
        private int _dealNext;
        private readonly List<CardView> _deck = new List<CardView>();

        // Hình lá bài theo vị trí
        private readonly List<CardView>[] _hand = { new List<CardView>(), new List<CardView>(), new List<CardView>(), new List<CardView>() };
        private readonly List<CardView>[] _pile = { new List<CardView>(), new List<CardView>(), new List<CardView>(), new List<CardView>() };
        private readonly List<(CardView view, int seat, int play, int index, bool faceUp)> _table = new List<(CardView, int, int, int, bool)>();
        private readonly List<CardView> _buaViews = new List<CardView>();
        private readonly Dictionary<string, int> _buaTriggerSeen = new Dictionary<string, int>();
        private int _playsThisTrick;

        // Hàng đợi sự kiện: xử lý lần lượt cho hoạt ảnh và âm thanh không chồng nhau.
        private readonly Queue<TamCucEvent> _queue = new Queue<TamCucEvent>();
        private int _nextEvent;
        private float _busyUntil;
        private float _gatherAt = -1f;
        private int _gatherTo = -1;
        private TamCucCueTracker _cues = new TamCucCueTracker(Me);
        private bool _dealFinished;

        // Lời thoại và nét mặt của ba người máy (TamCucBanter, có test). Mỗi ghế một ô thoại; nét mặt của câu nói
        // giữ đến hết câu, sau đó đổi tuỳ hứng vài giây một lần.
        private TamCucBanter _banter = new TamCucBanter(Me, 1);
        private readonly (string Text, bool Call, float Start, float Until)[] _speech = new (string, bool, float, float)[4];
        private readonly float[] _moodUntil = new float[4], _nextWhim = new float[4];

        private readonly HashSet<int> _selected = new HashSet<int>();
        private IReadOnlyList<PlayOption>? _legal;
        private Task<PlayOption>? _botTask;
        private int _botSeat;
        private Task<PlayOption>? _hintTask;
        private TamCucScoreSheet? _sheet;
        private readonly int[] _session = new int[4];
        private int _gamesPlayed;
        private string _message = "";
        private ulong _seed = (ulong)System.DateTime.Now.Ticks;

        private static AudioDirector Audio => AudioDirector.Instance;

        private void Start()
        {
            _cam = Visuals.EnsureCameraAndLight();
            // Bản phát hành chỉ có 2D (Product.Use3D = false); mã 3D (khung cảnh, người ngồi quanh chiếu) giữ lại để làm tiếp.
            _flat = !Product.Use3D || PlayerPrefs.GetInt(KeyFlat, 0) == 1;
            var app = Visuals.FindAny<AppController>();
            _level = app != null ? app.Level : BotLevel.Medium;
            _envRoot = Child("Khung cảnh");
            _cardsRoot = Child("Bài");
            _flatRoot = Child("Bàn 2D");
            BuildFlatTable();

            if (RunMode)
            {
                _run = new TamCucRun(_seed);
                _screen = Screen.Map;
                BuildVenue(Venue.SanDinh);
                Audio.PlayMusic(MusicTrack.Menu);
                NewReadyPhase(); // Hành trình là một trận: chọn skin một lần ở đầu
            }
            else
            {
                BuildVenue(Venue.SanDinh);
                NewDeal();
            }
        }

        private void NewReadyPhase() =>
            _ready = new MatchReady(SkinGame.TamCuc, RunMode ? "Sẵn sàng lên đường · chọn bộ bài" : "Sẵn sàng ván bài · chọn bộ bài",
                SeatName[1], SeatName[2], SeatName[3]);

        private bool Waiting => _ready != null && !_ready.Started;

        private Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        private void OnDestroy()
        {
            if (AudioDirector.Instance != null) Audio.PlayMusic(MusicTrack.Menu);
            if (_cam != null) _cam.orthographic = false;
        }

        // =====================================================================
        // Chế độ 2D: nhìn thẳng từ trên xuống mặt chiếu phẳng, lá bài vẽ theo skin đang dùng.
        // Cùng một bàn, cùng các lá, chỉ đổi camera và nền, nên luật, hoạt ảnh và chạm bài giữ nguyên.
        // =====================================================================

        /// <summary>Bố cục bàn 2D theo cỡ màn hiện tại (tính lại khi đổi cỡ cửa sổ hay xoay máy).</summary>
        private UiLayout.TamCucTablePage TablePage
        {
            get
            {
                var size = new Vector2(Gui.Width, Gui.Height);
                if (_tp == null || size != _tpSize)
                {
                    _tpSize = size;
                    _tp = UiLayout.TamCucTable(size.x, size.y);
                }
                return _tp;
            }
        }

        /// <summary>Điểm giao diện trên một đơn vị chiếu: camera trực giao phủ cả màn (kể cả ngoài vùng an toàn).</summary>
        private static float PxPerUnit => Gui.Full.height / (2f * FlatOrtho);

        /// <summary>Điểm giao diện (gốc trên trái vùng an toàn) sang điểm trên chiếu, ở độ cao <paramref name="y"/> (lá cao hơn vẽ đè lên).</summary>
        private static Vector3 FlatPos(float gx, float gy, float y)
        {
            var f = Gui.Full; // tâm màn hình (tâm camera) trong toạ độ giao diện
            return new Vector3((gx - f.center.x) / PxPerUnit, y, (f.center.y - gy) / PxPerUnit);
        }

        /// <summary>Đặt lá vào ô <paramref name="b"/> của bố cục: dựng dọc, hoặc nằm ngang (chồng bài đã ăn).</summary>
        private static void FlatPlace(CardView v, Box b, bool faceUp, float y, bool horizontal = false, float delay = 0f, float arc = 0.3f, bool snap = false)
        {
            float len = horizontal ? b.W : b.H;
            v.MoveTo(FlatPos(b.X + b.W / 2, b.Y + b.H / 2, y), Quaternion.Euler(0, horizontal ? 90f : 0f, faceUp ? 0f : 180f),
                len / (CardArt.Length * PxPerUnit), delay, arc);
            if (snap) v.Snap();
        }

        /// <summary>Nền bàn 2D: sàn gỗ phủ kín màn, chiếu hoa vuông dưới vùng giữa và tay bài.</summary>
        private void BuildFlatTable()
        {
            foreach (Transform c in _flatRoot) Destroy(c.gameObject);
            var p = TablePage;
            float u = PxPerUnit, w = Gui.Full.width, h = Gui.Full.height; // sàn phủ cả phần ngoài vùng an toàn
            var floor = new Vector2(w / u + 2f, h / u + 2f);
            Venues.FlatQuad(_flatRoot, "Sàn", new Vector3(0, -0.16f, 0), floor, Color.white, "floor", floor * u / 256f);
            float tx = p.Trick.X, tw = p.Trick.W, ty = p.Trick.Y, th = p.Hand.Bottom - p.Trick.Y;
            float ms = Mathf.Max(tw * 1.25f, th * 1.05f);
            Venues.FlatQuad(_flatRoot, "Chiếu hoa", FlatPos(tx + tw / 2, ty + th / 2, -0.1f), new Vector2(ms / u, ms / u),
                new Color32(255, 250, 240, 255), "mat", Vector2.one);
        }

        private void ApplyViewMode()
        {
            _envRoot.gameObject.SetActive(!_flat);
            _flatRoot.gameObject.SetActive(_flat);
            if (_flat)
            {
                // Vùng cần thấy: x từ -5.6 tới 5.6 (khay bùa nằm trong đó), z từ -4.8 tới 5.4, chừa thanh trên.
                // Camera nhìn thẳng xuống tâm màn; cỡ cố định, mọi vị trí đổi từ bố cục giao diện (FlatPos).
                _cam.orthographic = true;
                _cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _cam.orthographicSize = FlatOrtho;
                _cam.transform.position = new Vector3(0f, 20f, 0f);
                _cam.backgroundColor = FlatFelt;
            }
            else
            {
                _cam.orthographic = false;
                _cam.transform.position = CamPos;
                _cam.transform.LookAt(CamLook);
                float aspect = Mathf.Max(0.5f, _cam.aspect);
                float vfov = 2f * Mathf.Atan(Mathf.Tan(CamHFov * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
                _cam.fieldOfView = Mathf.Clamp(vfov, CamVFovMin, CamVFovMax);
                if (_theme != null) _cam.backgroundColor = _theme.Sky;
            }
        }

        private void ToggleViewMode()
        {
            _flat = !_flat;
            PlayerPrefs.SetInt(KeyFlat, _flat ? 1 : 0);
            Audio.Play(SoundCue.UiClick);
            ApplyViewMode();
            if (_flat) BuildFlatTable();
            if (_deal == null) Layout(); // bài bot: quạt trên tay (3D) hay hàng úp trên khay (2D)
        }

        // =====================================================================
        // Khung cảnh
        // =====================================================================

        private void BuildVenue(Venue venue)
        {
            if (_builtVenue == venue) return;
            _builtVenue = venue;
            if (!Product.Use3D)
            {
                // Bản 2D: không dựng gian nhà, chiếu 3D và nhân vật.
                ApplyViewModeLater();
                return;
            }
            foreach (Transform c in _envRoot) Destroy(c.gameObject);
            _theme = Venues.Build(_envRoot, venue, _cam);
            ApplyViewModeLater();
            // Giữa chiếu để trống (lộ vòng hoa thị của chiếu): lá ra giữa nằm thẳng trên chiếu như chơi thật.
            // Ba người chơi máy ngồi quanh chiếu, cầm bài trên tay; chỉ mình có khay đặt bài.
            var (meCenter, _, meYaw) = SeatFrame(Me);
            Venues.Tray(_envRoot, "Khay " + SeatName[Me], meCenter, new Vector2(CardGap * 8 + 0.4f, CardArt.Length + 0.35f), meYaw, _theme);
            for (int s = 1; s < 4; s++)
                _folk[s] = TableFolk.Build(_envRoot, SeatDir[s] * FolkDist[s] + Vector3.down * 0.08f, -SeatDir[s], FolkLook[s]);
            if (RunMode)
                Venues.Tray(_envRoot, "Khay bùa", BuaSlot(2) + new Vector3(0, -0.02f, 0), new Vector2(CardGap * TamCucRun.MaxBua + 0.3f, CardArt.Length + 0.3f), 0, _theme);
        }

        private void ApplyViewModeLater()
        {
            if (_flatRoot != null) ApplyViewMode();
        }

        private static (Vector3 center, Vector3 side, float yaw) SeatFrame(int seat)
        {
            var dir = SeatDir[seat];
            var side = new Vector3(-dir.z, 0, dir.x);
            float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
            return (dir * TrayDist[seat], side, yaw);
        }

        // Bùa (Hành trình): hàng ngửa ở góc trái phía trước, giữa tay bài của mình và người ngồi bên trái.
        private static Vector3 BuaSlot(int i) => new Vector3(-4.9f + i * 0.52f, 0.03f, -1.9f);

        /// <summary>3D: gốc quạt bài trên tay nhân vật ở ghế <paramref name="seat"/>.</summary>
        private static Vector3 FanPivot(int seat) =>
            SeatDir[seat] * (FolkDist[seat] - TableFolk.HandForward) + Vector3.up * (TableFolk.HandHeight - 0.08f);

        /// <summary>3D: vị trí và hướng lá thứ <paramref name="i"/>/<paramref name="n"/> trong quạt bài, lưng quay ra giữa chiếu.</summary>
        private static (Vector3 pos, Quaternion rot) FanSlot(int seat, int i, int n)
        {
            var dir = SeatDir[seat];
            float lean = TableFolk.FanLean * Mathf.Deg2Rad;
            var up = Vector3.up * Mathf.Cos(lean) + dir * Mathf.Sin(lean);         // dọc lá, ngả về người cầm
            var baseRot = Quaternion.LookRotation(up, dir);                         // mặt lá (+y cục bộ) hướng về người cầm
            float a = n <= 1 ? 0f : (i - (n - 1) / 2f) * (TableFolk.FanSpread / (n - 1));
            var rot = Quaternion.AngleAxis(a, dir) * baseRot;
            float len = CardArt.Length * TableFolk.HeldScale;
            var pos = FanPivot(seat) + rot * Vector3.forward * (len * 0.42f) - dir * (i * 0.006f);
            return (pos, rot);
        }

        /// <summary>3D: tay bài của mình nằm nghiêng về camera; 2D: nằm phẳng.</summary>
        private Quaternion MyHandRot(bool faceUp) =>
            Quaternion.Euler(_flat ? 0f : -HandTilt, SeatFrame(Me).yaw, faceUp ? 0f : 180f);

        /// <summary>Mép xa của tay bài mình (để đặt bảng hành động ngay trên tay bài).</summary>
        private Vector3 HandTopWorld()
        {
            float tilt = _flat ? 0f : HandTilt * Mathf.Deg2Rad;
            return new Vector3(0, 0.03f + CardArt.Length * Mathf.Sin(tilt), -TrayDist[Me] + CardArt.Length / 2f * (1f + Mathf.Cos(tilt)) / 2f + 0.35f);
        }

        // =====================================================================
        // Ván bài
        // =====================================================================

        private void NewDeal()
        {
            _cues = new TamCucCueTracker(Me);
            _banter = new TamCucBanter(Me, (int)(_seed % int.MaxValue) + _gamesPlayed * 7);
            for (int s = 0; s < 4; s++) { _speech[s] = default; _moodUntil[s] = 0f; _nextWhim[s] = 0f; _mood[s] = FolkMood.Vui; }
            if (_run != null)
            {
                _game = _run.StartDeal();
                var node = _run.Current!;
                BuildVenue(node.Venue);
                for (int s = 1; s < 4; s++) _bots[s] = TamCucBots.Create(node.BotLevel, _seed + (ulong)(_run.DealsPlayed * 4 + s));
                _buaTriggerSeen.Clear();
                Audio.PlayMusic(node.Kind == NodeKind.Boss ? MusicTrack.TamCucBoss : MusicTrack.TamCucTable);
                Say(node.LawId != null ? "Lệ làng: " + BuaCatalog.GetLaw(node.LawId).Description : "");
            }
            else
            {
                _seed = _seed * 6364136223846793005UL + 1442695040888963407UL;
                _game = TamCucGame.Deal(RuleSet.Standard, _seed, _gamesPlayed % 4, MatchMode.Solo);
                for (int s = 1; s < 4; s++) _bots[s] = TamCucBots.Create(_level, _seed + (ulong)s);
                Audio.PlayMusic(MusicTrack.TamCucTable);
                Say("");
                NewReadyPhase(); // mỗi ván lẻ là một trận: bài đã chia, chờ cả chiếu sẵn sàng rồi mới đánh
            }
            _nextEvent = 0;
            _queue.Clear();
            _selected.Clear();
            _legal = null;
            _botTask = null;
            _hintTask = null;
            _sheet = null;
            _dealFinished = false;
            _gatherAt = -1f;
            _playsThisTrick = 0;
            _screen = Screen.Table;
            DealCards();
            RebuildBua();
        }

        /// <summary>
        /// Xếp 32 lá thành cỗ bài úp trước mặt người chia (ghế ngồi ngay trước người dẫn lượt đầu). Cảnh xào và chia
        /// chạy trong <see cref="TickDeal"/> khi cả chiếu đã sẵn sàng (ván lẻ) hoặc ngay (Hành trình).
        /// </summary>
        private void DealCards()
        {
            foreach (Transform c in _cardsRoot) Destroy(c.gameObject);
            for (int s = 0; s < 4; s++)
            {
                _hand[s].Clear();
                _pile[s].Clear();
            }
            _table.Clear();
            _deck.Clear();
            foreach (var f in _folk) if (f != null) f.Dealing = false;
            _deal = new TamCucDealScript(_game.ToAct);
            _dealT0 = -1f;
            _dealNext = 0;
            var myHand = _game.GetView(Me).Hand;
            var (deckPos, yaw, deckScale) = DeckSpot();
            int count = _deal.Steps.Count;
            for (int n = 0; n < count; n++)
            {
                var step = _deal.Steps[n];
                // Lá chia trước nằm trên cùng cỗ bài.
                var v = CardView.Create(_cardsRoot, deckPos + Vector3.up * (0.03f + (count - 1 - n) * 0.006f));
                v.MoveTo(v.transform.localPosition, Quaternion.Euler(0, yaw, 180f), deckScale);
                v.Snap();
                if (step.Seat == Me) v.SetCard(myHand[step.Round]);
                _hand[step.Seat].Add(v); // thêm theo vòng chia, nên _hand[s][r] là lá thứ r của ghế s
                _deck.Add(v);
            }
        }

        private (Vector3 pos, float yaw, float scale) DeckSpot()
        {
            if (_flat)
            {
                // 2D: cỗ bài úp giữa chiếu.
                var d = TablePage.Deck;
                return (FlatPos(d.X + d.W / 2, d.Y + d.H / 2, 0f), 0f, d.H / (CardArt.Length * PxPerUnit));
            }
            // Cỗ bài nằm ngang trước mặt người chia, phía trong chỗ bài chia cho chính người đó.
            int dealer = _deal!.Dealer;
            float dist = dealer == Me ? 1.95f : FolkDist[dealer] - 2.3f;
            return (SeatDir[dealer] * dist, SeatFrame(dealer).yaw + 90f, 1f);
        }

        /// <summary>Chỗ lá thứ <paramref name="round"/> rơi xuống khi được chia (úp, chưa nhặt lên tay).</summary>
        private (Vector3 pos, Quaternion rot, float scale) DealTarget(int seat, int round)
        {
            if (_flat)
            {
                // 2D: lá úp rơi thẳng vào chỗ trên tay (mình) hoặc vào hàng lưng bài của ghế máy.
                var p = TablePage;
                var b = seat == Me ? UiLayout.TamCucHandSlot(p, round, 8) : UiLayout.TamCucBackSlot(p, seat, round, 8);
                return (FlatPos(b.X + b.W / 2, b.Y + b.H / 2, 0.03f + round * 0.004f), Quaternion.Euler(0, 0, 180f), b.H / (CardArt.Length * PxPerUnit));
            }
            var (center, side, yaw) = SeatFrame(seat);
            if (seat == Me)
                return (center + side * ((round - 3.5f) * CardGap) + Vector3.up * 0.03f, Quaternion.Euler(0, yaw, 180f), 1f);
            // Bot 3D: một chồng úp nằm ngang trước gối người ngồi, hơi lệch cho giống bài chia tay.
            float jitter = ((round * 37 + seat * 11) % 13 - 6) * 1.2f;
            return (SeatDir[seat] * (FolkDist[seat] - 1.6f) + Vector3.up * (0.03f + round * 0.01f), Quaternion.Euler(0, yaw + 90f + jitter, 180f), 1f);
        }

        /// <summary>Chạy cảnh chia bài; trả về true khi cảnh còn đang chạy (chưa được đánh).</summary>
        private bool TickDeal()
        {
            if (_deal == null) return false;
            if (_dealT0 < 0f)
            {
                _dealT0 = Time.time;
                Audio.Play(SoundCue.CardShuffle);
                if (_folk[_deal.Dealer] is TableFolk dealerFolk) dealerFolk.Dealing = true;
            }
            float t = Time.time - _dealT0;
            var (deckPos, _, _) = DeckSpot();
            // Cỗ nằm ngang: tách đôi theo bề rộng lá (về phía người chia / ra giữa). 2D: cỗ dựng dọc, tách sang hai bên.
            var side = _flat ? Vector3.right * 0.5f : SeatDir[_deal.Dealer];

            if (t < TamCucDealScript.ShuffleSeconds)
            {
                // Xào kiểu đan: tách đôi cỗ bài sang hai bên, thả đan xen từng lá về giữa, rồi gõ cho đều.
                float split = Mathf.Clamp01(t / 0.3f);
                split = 1f - (1f - split) * (1f - split);
                int count = _deck.Count;
                for (int n = 0; n < count; n++)
                {
                    int below = count - 1 - n;
                    float drop = 0.3f + 0.6f * (1f - below / (float)(count - 1));
                    bool back = t >= drop;
                    float half = n % 2 == 0 ? -1f : 1f;
                    var p = deckPos + Vector3.up * (0.03f + below * 0.006f);
                    if (!back) p += side * (half * 0.36f * split) + Vector3.up * (0.05f * split);
                    _deck[n].transform.localPosition = p;
                }
                return true;
            }

            while (_dealNext < _deal.Steps.Count && t >= _deal.Steps[_dealNext].Time)
            {
                var step = _deal.Steps[_dealNext];
                var (pos, rot, scale) = DealTarget(step.Seat, step.Round);
                _deck[_dealNext].MoveTo(pos, rot, scale, 0f, 0.35f);
                Audio.Play(SoundCue.CardDeal);
                _dealNext++;
            }
            if (t < _deal.Duration) return true;

            // Chia xong: mọi người nhặt bài lên tay (mình: lật ngửa, tự sắp theo luật).
            if (_folk[_deal.Dealer] is TableFolk f) f.Dealing = false;
            _deal = null;
            _deck.Clear();
            Audio.Play(SoundCue.CardPick);
            Layout();
            _busyUntil = Mathf.Max(_busyUntil, Time.time + 0.45f);
            return false;
        }

        /// <summary>Đặt đích cho mọi lá theo trạng thái hiện tại.</summary>
        private void Layout()
        {
            if (_flat)
            {
                LayoutFlat();
                return;
            }
            for (int i = 0; i < _buaViews.Count; i++) _buaViews[i].MoveTo(BuaSlot(i), 0f, true);
            if (_deal != null) return; // đang chia: lá do TickDeal điều khiển

            for (int s = 0; s < 4; s++)
            {
                var (center, side, yaw) = SeatFrame(s);
                var list = _hand[s];
                if (s == Me)
                {
                    // Giữ thứ tự theo tay bài đã sắp của luật.
                    var order = _game.GetView(Me).Hand.Select(c => (int)c.Id).ToList();
                    list.Sort((a, b) => order.IndexOf(a.Card!.Value.Id).CompareTo(order.IndexOf(b.Card!.Value.Id)));
                }
                float gap = s == Me ? CardGap : 0.5f;
                bool fan = s != Me && !_flat;
                for (int i = 0; i < list.Count; i++)
                {
                    var v = list[i];
                    if (fan)
                    {
                        var (fp, fr) = FanSlot(s, i, list.Count);
                        v.MoveTo(fp, fr, TableFolk.HeldScale, 0f, 0.15f);
                        continue;
                    }
                    bool sel = s == Me && v.Card.HasValue && _selected.Contains(v.Card.Value.Id);
                    var pos = center + side * ((i - (list.Count - 1) / 2f) * gap) + Vector3.up * 0.03f;
                    if (s == Me && !_flat) pos += Vector3.up * (CardArt.Length / 2f * Mathf.Sin(HandTilt * Mathf.Deg2Rad));
                    if (sel) pos += -SeatDir[s] * 0.5f + Vector3.up * 0.12f;
                    if (s == Me) v.MoveTo(pos, MyHandRot(true), 1f);
                    else v.MoveTo(pos, yaw, false);
                }

                // Bài đã ăn: chồng úp cạnh khay (mình, 2D) hoặc cạnh hông người ngồi (bot, 3D).
                var pileBase = s == Me || _flat
                    ? center + side * ((s == Me ? CardGap * 4 : 2f) + 1.3f)
                    : SeatDir[s] * (FolkDist[s] - 0.6f) - side * 1.5f;
                float pileYaw = s == Me || _flat ? yaw + 90f : yaw;
                for (int i = 0; i < _pile[s].Count; i++)
                    _pile[s][i].MoveTo(pileBase + Vector3.up * (0.02f + i * 0.013f), pileYaw, false, 0f, 0.8f);
            }

            foreach (var t in _table)
            {
                var (_, side, yaw) = SeatFrame(t.seat);
                int count = _table.Count(x => x.play == t.play);
                var pos = SeatDir[t.seat] * TableDist + side * ((t.index - (count - 1) / 2f) * 0.52f) + Vector3.up * (0.03f + t.play * 0.02f);
                t.view.MoveTo(pos, yaw, t.faceUp, 0f, 0.5f);
            }
        }

        /// <summary>Bàn 2D: đặt đích cho mọi lá theo bố cục UiLayout.TamCucTable.</summary>
        private void LayoutFlat()
        {
            var p = TablePage;
            for (int i = 0; i < _buaViews.Count; i++) FlatPlace(_buaViews[i], UiLayout.TamCucBuaSlot(p, i), true, 0.03f);
            if (_deal != null) return; // đang chia: lá do TickDeal điều khiển

            var order = _game.GetView(Me).Hand.Select(c => (int)c.Id).ToList();
            var mine = _hand[Me];
            mine.Sort((a, b) => order.IndexOf(a.Card!.Value.Id).CompareTo(order.IndexOf(b.Card!.Value.Id)));
            for (int i = 0; i < mine.Count; i++)
            {
                bool sel = mine[i].Card.HasValue && _selected.Contains(mine[i].Card!.Value.Id);
                FlatPlace(mine[i], UiLayout.TamCucHandSlot(p, i, mine.Count, sel), true, 0.05f + i * 0.004f, arc: 0.15f);
            }
            for (int s = 1; s < 4; s++)
                for (int i = 0; i < _hand[s].Count; i++)
                    FlatPlace(_hand[s][i], UiLayout.TamCucBackSlot(p, s, i, _hand[s].Count), false, 0.03f + i * 0.004f, arc: 0.15f);
            for (int s = 0; s < 4; s++)
                for (int i = 0; i < _pile[s].Count; i++)
                    FlatPlace(_pile[s][i], UiLayout.TamCucPileSlot(p, s, i), false, 0.02f + i * 0.003f, horizontal: true, arc: 0.8f);

            // Giữa chiếu: mọi nhóm của một lượt có cùng số lá với nhóm dẫn.
            int perPlay = Mathf.Max(1, _table.Count(x => x.play == 0));
            foreach (var t in _table)
            {
                // Lá nằm giữa chiếu về phía người ra: nhìn chỗ là biết lá của ai.
                var card = UiLayout.TamCucTrickSlot(p, perPlay, t.seat, t.index);
                FlatPlace(t.view, card, t.faceUp, 0.1f + t.play * 0.02f + t.index * 0.004f, arc: 0.5f);
            }
        }

        private void RebuildBua()
        {
            foreach (var v in _buaViews) Destroy(v.gameObject);
            _buaViews.Clear();
            if (_run == null) return;
            for (int i = 0; i < _run.Bua.Count; i++)
            {
                var v = CardView.Create(_cardsRoot, BuaSlot(i) + Vector3.up * 2f);
                v.SetBua(BuaCatalog.Get(_run.Bua[i]));
                _buaViews.Add(v);
            }
            Layout();
        }

        // =====================================================================
        // Vòng lặp
        // =====================================================================

        private void Update()
        {
            if (_ready != null)
            {
                if (_ready.Tick()) _busyUntil = Mathf.Max(_busyUntil, Time.time + 0.3f);
                if (!_ready.Started) return; // đang chờ sẵn sàng: cỗ bài nằm úp trước người chia, chưa chia
            }
            if (_flat && new Vector2(Gui.Width, Gui.Height) != _tpSize)
            {
                // Đổi cỡ màn (xoay máy, kéo cửa sổ): tính lại bố cục, dựng lại nền và đặt lại lá.
                _tp = null;
                BuildFlatTable();
                if (_game != null && _deal == null) Layout();
            }
            if (_screen != Screen.Table || _game == null) return;
            if (TickDeal()) return;
            UpdateFolk();

            foreach (var e in _game.GetEventsFor(Me, _nextEvent).ToList())
            {
                _nextEvent = e.Sequence + 1;
                _queue.Enqueue(e);
            }

            if (_gatherAt > 0f && Time.time >= _gatherAt) Gather();
            HandleBuaTap();

            while (_queue.Count > 0 && Time.time >= _busyUntil && _gatherAt < 0f) Process(_queue.Dequeue());

            if (_hintTask != null && _hintTask.IsCompleted)
            {
                if (_hintTask.Status == TaskStatus.RanToCompletion && _game.ToAct == Me)
                {
                    _selected.Clear();
                    foreach (var c in _hintTask.Result.Cards) _selected.Add(c.Id);
                    Say("Gợi ý: " + _hintTask.Result);
                    Layout();
                }
                _hintTask = null;
            }

            bool idle = _queue.Count == 0 && Time.time >= _busyUntil && _gatherAt < 0f;
            if (!idle || _game.Phase != GamePhase.Playing) return;

            int toAct = _game.ToAct;
            if (toAct != Me)
            {
                if (_botTask == null && Time.time - _busyUntil >= BotDelay)
                {
                    var input = TamCucBotInput.From(_game, toAct); // bot chỉ nhận thông tin của ghế mình
                    var bot = _bots[toAct];
                    _botSeat = toAct;
                    _botTask = Task.Run(() => bot.Choose(input));
                }
                else if (_botTask != null && _botTask.IsCompleted)
                {
                    var task = _botTask;
                    _botTask = null;
                    if (task.Status == TaskStatus.RanToCompletion && _game.ToAct == _botSeat)
                        _game.Play(_botSeat, task.Result.Cards, task.Result.FaceDown, task.Result.CallChung);
                    else if (task.Exception != null) Debug.LogException(task.Exception);
                }
                return;
            }

            HandlePointer();
        }

        /// <summary>Ba nhân vật nhìn về người đang đánh; người tới lượt cúi nhìn bài.</summary>
        private void UpdateFolk()
        {
            if (_game == null) return;
            bool playing = _game.Phase == GamePhase.Playing;
            int toAct = playing ? _game.ToAct : -1;
            var focus = toAct >= 0 ? SeatDir[toAct] * 2.6f : Vector3.zero + Vector3.forward * 0.01f;
            for (int s = 1; s < 4; s++)
            {
                // Nét mặt tuỳ hứng lúc không nói gì (2D: vẽ trên thẻ tên; 3D: mặt nhân vật).
                if (Time.time >= _moodUntil[s] && Time.time >= _nextWhim[s])
                {
                    _mood[s] = _banter.IdleMood(s);
                    _folk[s]?.SetMood(_mood[s]);
                    _nextWhim[s] = Time.time + Random.Range(3.5f, 7.5f);
                }
                if (_folk[s] is not TableFolk f) continue;
                f.LookAt(toAct == s ? SeatDir[s] * 0.5f : focus);
                f.SetThinking(toAct == s);
            }
        }

        /// <summary>Một câu thoại: đổi nét mặt người nói, hiện ô thoại (nếu có chữ) trong <see cref="BanterLine.Seconds"/> giây.</summary>
        private void Speak(BanterLine line)
        {
            int s = line.Seat;
            if (s <= 0 || s >= 4) return;
            _folk[s]?.SetMood(line.Mood);
            _mood[s] = line.Mood;
            _moodUntil[s] = Time.time + line.Seconds + 0.6f;
            if (line.HasText) _speech[s] = (line.Text, line.IsCall, Time.time, Time.time + line.Seconds);
        }

        /// <summary>
        /// Ô thoại của ba người máy: bàn 3D cạnh đầu người nói, bàn 2D cạnh khay bài của ghế. Vị trí: UiLayout.PlaceBubble, tránh thanh trên, lời nhắn,
        /// bảng hành động, tay bài và các ô thoại khác. Mờ dần 0,4 giây cuối.
        /// </summary>
        private void DrawBubbles(UiLayout.TamCucHudPage hud)
        {
            if (_cam == null) return;
            float w = Gui.Width, h = Gui.Height;
            var avoid = new List<Box> { new Box(0, 0, w, hud.Bar.Bottom + 6) };
            if (_flat)
            {
                var tp = TablePage;
                avoid.AddRange(new[] { tp.HandTouch, tp.Actions, tp.Chung, tp.Message });
                for (int s = 0; s < 4; s++) avoid.Add(tp.Seats[s].Plate);
            }
            else
            {
                if (_message.Length > 0 && Time.time - _messageAt < 4.5f) avoid.Add(hud.Message);
                float handTop = Gui.ToGui(_cam.WorldToScreenPoint(HandTopWorld())).y - 84f;
                avoid.Add(new Box(w * 0.22f, handTop, w * 0.56f, h - handTop));
            }
            foreach (var r in _uiRects) avoid.Add(new Box(r.x, r.y, r.width, r.height));
            for (int s = 1; s < 4; s++)
            {
                var sp = _speech[s];
                if (sp.Text == null || Time.time >= sp.Until) continue;
                // 3D: cạnh đầu người nói. 2D: dưới nét mặt trên thẻ tên của ghế đó.
                Vector2 g;
                if (_flat)
                {
                    var face = TablePage.Seats[s].Face;
                    g = new Vector2(face.X + face.W / 2, face.Bottom);
                }
                else if (_folk[s] is TableFolk f)
                {
                    var head = _cam.WorldToScreenPoint(f.HeadTop);
                    if (head.z <= 0f) continue;
                    g = Gui.ToGui(head);
                }
                else continue;
                var b = UiLayout.PlaceBubble(w, h, g.x, g.y, sp.Text, sp.Call, avoid);
                float alpha = Mathf.Clamp01((sp.Until - Time.time) / 0.4f) * Mathf.Clamp01((Time.time - sp.Start) / 0.12f);
                FolkUi.Bubble(b, sp.Text, sp.Call, alpha);
                avoid.Add(b.Box);
            }
        }

        /// <summary>
        /// Chạm một lá để chọn / bỏ chọn. Vuốt ngang trên bàn: sang phải để ĐÁNH, sang trái để ÚP
        /// những lá đang chọn (vuốt bắt đầu từ một lá chưa chọn thì lá đó được chọn trước).
        /// </summary>
        private void HandlePointer()
        {
            if (_hintTask != null || _menuOpen) return;
            if (Input.GetMouseButtonDown(0))
            {
                _pressAt = null;
                if (OverUi(Input.mousePosition)) return;
                _pressAt = Gui.ToGui(Input.mousePosition);
                _pressCard = CardUnder(Input.mousePosition);
            }
            if (!Input.GetMouseButtonUp(0) || _pressAt == null) return;
            var delta = Gui.ToGui(Input.mousePosition) - _pressAt.Value;
            _pressAt = null;
            if (Mathf.Abs(delta.x) >= SwipeMin && Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 1.3f)
            {
                if (_pressCard != null && _pressCard.Card.HasValue && !_selected.Contains(_pressCard.Card.Value.Id))
                {
                    _selected.Clear();
                    _selected.Add(_pressCard.Card.Value.Id);
                }
                if (_selected.Count == 0) return;
                bool faceDown = delta.x < 0;
                if (FindOption(faceDown, false) != null) PlaySelected(faceDown, false);
                else
                {
                    Say(faceDown ? "Không úp được những lá này (úp phải đúng số lá cần ra)." : "Bộ này không đánh được lúc này.");
                    Layout();
                }
                return;
            }
            if (_pressCard != null && _pressCard.Card.HasValue && delta.magnitude < SwipeMin)
            {
                int id = _pressCard.Card.Value.Id;
                if (!_selected.Remove(id)) _selected.Add(id);
                Audio.Play(SoundCue.CardPick);
                Layout();
            }
        }

        /// <summary>Chạm một lá bùa (lúc nào cũng được, kể cả khi chưa tới lượt) để xem tên và tác dụng trong lời nhắn.</summary>
        private void HandleBuaTap()
        {
            if (_buaViews.Count == 0 || _menuOpen || !Input.GetMouseButtonDown(0) || OverUi(Input.mousePosition)) return;
            if (!Physics.Raycast(_cam.ScreenPointToRay(Input.mousePosition), out var hit)) return;
            var view = hit.collider.GetComponentInParent<CardView>();
            if (view == null || view.Bua == null || !_buaViews.Contains(view)) return;
            Say(view.Bua.Name + ": " + view.Bua.Description);
            view.Pulse();
            Audio.Play(SoundCue.UiClick);
        }

        private CardView? CardUnder(Vector3 screen)
        {
            var ray = _cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit)) return null;
            var view = hit.collider.GetComponentInParent<CardView>();
            return view != null && view.Card.HasValue && _hand[Me].Contains(view) ? view : null;
        }

        private bool OverUi(Vector3 screen)
        {
            foreach (var r in _uiRects) if (Gui.PointerOver(r, screen)) return true;
            return false;
        }

        private void Say(string text)
        {
            _message = text;
            _messageAt = Time.time;
        }

        private void Process(TamCucEvent e)
        {
            Audio.Play(_cues.For(e));
            foreach (var line in _banter.For(e)) Speak(line);
            switch (e)
            {
                case CardsPlayedEvent p:
                    MoveToTable(p);
                    if (p.CalledChung) Say(SeatName[p.Seat] + " gọi CHƯNG " + p.Combo!.DisplayName + "!");
                    _legal = null;
                    _busyUntil = Time.time + 0.35f;
                    break;
                case TrickWonEvent w:
                    if (!w.IsLastTrick) Say(SeatName[w.WinnerSeat] + " ăn lượt " + (w.TrickIndex + 1) + " (" + w.WinningCombo.DisplayName + ")");
                    _gatherAt = Time.time + 1.1f;
                    _gatherTo = w.WinnerSeat;
                    CheckBuaTriggers();
                    break;
                case GameEndedEvent end:
                    _dealFinished = true;
                    _busyUntil = Time.time + 1.2f;
                    if (_run != null)
                    {
                        int hearts = _run.Hearts;
                        _report = _run.FinishDeal();
                        CheckBuaTriggers();
                        if (_run.Phase == RunPhase.ChoosingReward || _run.Phase == RunPhase.Won) Audio.Play(SoundCue.StageClear, 1.2f);
                        else if (_run.Hearts < hearts || _run.Phase == RunPhase.Lost) Audio.Play(SoundCue.StageFail, 1.2f);
                        Invoke(nameof(ShowReport), 1.6f);
                    }
                    else
                    {
                        _sheet = TamCucScoring.Score(end.Result, _game.Rules);
                        for (int s = 0; s < 4; s++) _session[s] += _sheet.Totals[s];
                        _gamesPlayed++;
                    }
                    break;
            }
        }

        private void ShowReport() => _screen = Screen.DealReport;

        private void MoveToTable(CardsPlayedEvent p)
        {
            var hand = _hand[p.Seat];
            var views = new List<CardView>();
            if (p.Seat == Me && p.Cards != null)
                foreach (var c in p.Cards)
                {
                    var v = hand.First(x => x.Card.HasValue && x.Card.Value.Id == c.Id);
                    hand.Remove(v);
                    views.Add(v);
                }
            else
                for (int i = 0; i < p.CardCount; i++)
                {
                    if (_folk[p.Seat] is TableFolk f && !_flat) f.Reach();
                    var v = hand[hand.Count - 1];
                    hand.RemoveAt(hand.Count - 1);
                    if (p.Cards != null && !p.FaceDown) v.SetCard(p.Cards[i]);
                    views.Add(v);
                }
            for (int i = 0; i < views.Count; i++) _table.Add((views[i], p.Seat, _playsThisTrick, i, !p.FaceDown));
            _playsThisTrick++;
            if (p.Seat == Me) _selected.Clear();
            Layout();
        }

        private void Gather()
        {
            _gatherAt = -1f;
            foreach (var t in _table) _pile[_gatherTo].Add(t.view);
            _table.Clear();
            _playsThisTrick = 0;
            _busyUntil = Time.time + 0.45f;
            Layout();
        }

        private void CheckBuaTriggers()
        {
            if (_run == null) return;
            foreach (var effect in _run.ActiveEffects)
            {
                _buaTriggerSeen.TryGetValue(effect.SourceId, out int seen);
                if (effect.Triggers <= seen) continue;
                _buaTriggerSeen[effect.SourceId] = effect.Triggers;
                int slot = _run.Bua.ToList().IndexOf(effect.SourceId);
                if (slot >= 0 && slot < _buaViews.Count) _buaViews[slot].Pulse();
                Audio.Play(SoundCue.BuaTrigger, 0.3f);
            }
        }

        // =====================================================================
        // Người chơi ra bài
        // =====================================================================

        private IReadOnlyList<PlayOption> Legal => _legal ??= _game.GetLegalPlays(Me);

        private List<Card> SelectedCards() => _game.GetHand(Me).Where(c => _selected.Contains(c.Id)).ToList();

        private bool CanAct => _screen == Screen.Table && _game.Phase == GamePhase.Playing && _game.ToAct == Me &&
                               _queue.Count == 0 && _gatherAt < 0f && Time.time >= _busyUntil && _hintTask == null;

        private PlayOption? FindOption(bool faceDown, bool chung)
        {
            if (!CanAct || _selected.Count == 0) return null;
            string sig = TamCucHeuristics.Signature(SelectedCards());
            return Legal.FirstOrDefault(o => o.FaceDown == faceDown && o.CallChung == chung && TamCucHeuristics.Signature(o.Cards) == sig);
        }

        private void PlaySelected(bool faceDown, bool chung)
        {
            var option = FindOption(faceDown, chung);
            if (option == null) return;
            // Lựa chọn hợp lệ đã gộp theo mặt bài: ra đúng những lá người chơi đã chọn.
            _game.Play(Me, SelectedCards(), option.FaceDown, option.CallChung);
        }

        // =====================================================================
        // Giao diện
        // =====================================================================

        private void OnGUI()
        {
            Gui.Begin();
            if (Event.current.type == EventType.Layout) _uiRects.Clear();
            if (Waiting)
            {
                // Ván lẻ: bài đã chia nằm dưới; Hành trình: chọn bộ bài trước khi ra bản đồ.
                if (_ready!.OnGUI()) BackToMenu();
                return;
            }
            switch (_screen)
            {
                case Screen.Map: DrawMap(); break;
                case Screen.DealReport: DrawDealReport(); break;
                case Screen.Reward: DrawReward(); break;
                case Screen.RunEnd: DrawRunEnd(); break;
                default:
                    DrawTableHud();
                    if (_sheet != null && _dealFinished && Time.time >= _busyUntil) DrawScoreSheet(_sheet);
                    break;
            }
        }

        // ---------------- Sàn bài ----------------

        private void DrawTableHud()
        {
            float w = Gui.Width, h = Gui.Height;
            var view = _game.GetView(Me);

            // Thanh trên: nút menu, trạng thái lượt, số lượt đã ăn. Vị trí tính ở UiLayout.TamCucHud (có test).
            var p = UiLayout.TamCucHud(w, h);
            var bar = Ui(Gui.R(p.Bar));
            GUI.Box(bar, GUIContent.none, FolkUi.Plate);
            if (GUI.Button(Gui.R(p.Menu), "Menu", _menuOpen ? FolkUi.Skin.button : FolkUi.Secondary))
            {
                _menuOpen = !_menuOpen;
                Audio.Play(SoundCue.UiClick);
            }
            string status;
            if (_game.Phase != GamePhase.Playing) status = "Hết ván";
            else if (view.ToAct == Me) status = !CanAct ? "..." : view.CurrentTrick.Count == 0 ? "Lượt bạn dẫn: chọn một bộ" : "Lượt bạn: ra " + _game.RequiredCount + " lá (chặn hoặc úp)";
            else status = SeatName[view.ToAct] + " đang nghĩ...";
            if (_run != null && _run.Current != null)
                status = _run.Current.Title + " · " + _run.StageScore + "/" + _run.Current.Target + " điểm · ván " + (_run.DealsPlayed + 1) + "/" + _run.Current.MaxDeals + " · mạng " + _run.Hearts + "\n" + status;
            _statusBase ??= FolkUi.WithFont(new GUIStyle(FolkUi.Big) { alignment = TextAnchor.MiddleLeft, wordWrap = false }, FolkUi.BoldFont);
            GUI.Label(Gui.R(p.Status), status, FolkUi.Variant(_statusBase, view.ToAct == Me ? FolkUi.Cham : FolkUi.Than, _run != null ? 16 : 19));
            GUI.Label(Gui.R(p.Score),
                "Lượt ăn   " + string.Join("   ", Enumerable.Range(0, 4).Select(s => ShortName(s) + " " + view.TricksWon[s])),
                _scoreStyle ??= new GUIStyle(FolkUi.Small) { fontSize = 16, alignment = TextAnchor.MiddleRight, wordWrap = false });

            if (_flat) DrawTable2D(view);

            // Lời nhắn ngắn (ai ăn lượt, chưng, lệ làng) hiện vài giây: 2D ở cột trái, 3D dưới thanh trên (tối đa 2 dòng).
            if (_flat && _message.Length > 0 && Time.time - _messageAt < 4.5f)
            {
                var box = Gui.R(TablePage.Message);
                float textH = MessageStyle.CalcHeight(new GUIContent(_message), box.width - 36);
                var r = new Rect(box.x, box.y, box.width, Mathf.Min(box.height, textH + 20));
                GUI.Box(r, GUIContent.none, FolkUi.Plate);
                GUI.Label(new Rect(r.x + 18, r.y + 6, r.width - 36, r.height - 12), _message, MessageStyle);
            }
            else if (_message.Length > 0 && Time.time - _messageAt < 4.5f)
            {
                var box = Gui.R(p.Message);
                float textW = MessageStyle.CalcSize(new GUIContent(_message)).x;
                float mw = Mathf.Min(box.width, textW + 44);
                var r = new Rect(box.center.x - mw / 2, box.y, mw, textW + 44 > box.width ? box.height : box.height - UiLayout.LineHeight(17));
                GUI.Box(r, GUIContent.none, FolkUi.Plate);
                GUI.Label(new Rect(r.x + 18, r.y + 6, r.width - 36, r.height - 12), _message, MessageStyle);
            }

            if (_menuOpen) DrawMenuSheet(h);
            else if (_game.Phase == GamePhase.Playing && view.ToAct == Me && CanAct)
            {
                if (_flat) DrawActions2D();
                else DrawActions(w);
            }
            if (!_menuOpen) DrawBubbles(p);
        }

        private static GUIStyle? _messageStyle;
        private static GUIStyle MessageStyle => _messageStyle ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };

        private static string ShortName(int seat) => seat == Me ? "Bạn" : SeatName[seat].Replace("Bot ", "");

        /// <summary>Ghi lại vùng giao diện để chạm vào đó không chọn bài phía dưới.</summary>
        private Rect Ui(Rect r)
        {
            if (Event.current.type == EventType.Layout) _uiRects.Add(r);
            return r;
        }

        private static GUIStyle? _seatName, _seatCount, _chungText;

        /// <summary>
        /// Bàn 2D: thẻ tên bốn ghế (nét mặt người máy, tên, số lượt đã ăn; ghế tới lượt chữ chàm) và tên người ra
        /// dưới mỗi nhóm lá giữa chiếu. Lá bài là CardView vẽ bên dưới giao diện.
        /// </summary>
        private void DrawTable2D(PlayerView view)
        {
            var p = TablePage;
            _seatName ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label) { fontSize = (int)UiLayout.SeatNameFont, alignment = TextAnchor.MiddleLeft, wordWrap = false }, FolkUi.BoldFont);
            _seatCount ??= new GUIStyle(FolkUi.Small) { fontSize = (int)UiLayout.SeatCountFont, alignment = TextAnchor.MiddleRight, wordWrap = false, normal = { textColor = FolkUi.Muted } };
            bool playing = _game.Phase == GamePhase.Playing;
            for (int s = 0; s < 4; s++)
            {
                var st = p.Seats[s];
                GUI.Box(Ui(Gui.R(st.Plate)), GUIContent.none, FolkUi.Plate);
                if (s != Me && TableFolk.FaceTexture(_mood[s]) is Texture2D face)
                    GUI.DrawTexture(Gui.R(st.Face), face, ScaleMode.ScaleToFit);
                var nameStyle = FolkUi.Variant(_seatName, playing && view.ToAct == s ? FolkUi.Cham : FolkUi.Than);
                GUI.Label(Gui.R(st.Name), ShortName(s), nameStyle);
                GUI.Label(Gui.R(st.Count), "ăn " + view.TricksWon[s], _seatCount);
            }
        }

        /// <summary>Bàn 2D: bảng Đánh / Úp / Bỏ chọn ở cột phải, nút Chưng ngay trên (chỉ khi có bộ chưng được).</summary>
        private void DrawActions2D()
        {
            var p = TablePage;
            var play = FindOption(false, false);
            var hide = FindOption(true, false);
            GUI.Box(Ui(Gui.R(p.Actions)), GUIContent.none, FolkUi.Plate);
            GUI.enabled = play != null;
            if (GUI.Button(Gui.R(p.Play), "Đánh →", FolkUi.Gold)) PlaySelected(false, false);
            GUI.enabled = hide != null;
            if (GUI.Button(Gui.R(p.Hide), "← Úp", FolkUi.Secondary)) PlaySelected(true, false);
            GUI.enabled = _selected.Count > 0;
            if (GUI.Button(Gui.R(p.Clear), "Bỏ chọn", FolkUi.Secondary))
            {
                _selected.Clear();
                Layout();
            }
            GUI.enabled = true;
            GUI.Label(Gui.R(p.Hint), UiLayout.TamCucActionHint, FolkUi.Variant(FolkUi.Caption, FolkUi.Muted, (int)UiLayout.ActionHintFont));
            DrawChung(Ui(Gui.R(p.Chung)), p);
        }

        /// <summary>Nút Chưng: bấm khi chưa chọn đúng bộ thì chọn sẵn bộ chưng đầu tiên, bấm lần nữa để chưng.</summary>
        private void DrawChung(Rect cr, UiLayout.TamCucTablePage? layout = null)
        {
            var chungOptions = Legal.Where(o => o.CallChung).ToList();
            if (chungOptions.Count == 0) return;
            bool pressed;
            if (layout != null)
            {
                // 2D: biểu tượng ba lá xoè có hào quang bên trái chữ.
                pressed = GUI.Button(cr, GUIContent.none, FolkUi.Call);
                if (FolkUi.Image("icon_chung") is Texture2D icon) GUI.DrawTexture(Gui.R(layout.ChungIcon), icon, ScaleMode.ScaleToFit);
                _chungText ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
                    { fontSize = (int)UiLayout.ChungFont, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = FolkUi.Call.normal.textColor } }, FolkUi.BoldFont);
                GUI.Label(Gui.R(layout.ChungText), "Chưng!", _chungText);
            }
            else pressed = GUI.Button(cr, "Chưng!", FolkUi.Call);
            if (!pressed) return;
            var chosen = FindOption(false, true);
            if (chosen != null) PlaySelected(false, true);
            else
            {
                _selected.Clear();
                foreach (var c in chungOptions[0].Cards) _selected.Add(c.Id);
                Say("Đã chọn bộ chưng " + chungOptions[0] + ". Bấm Chưng! lần nữa để chưng.");
                Audio.Play(SoundCue.CardPick);
                Layout();
            }
        }

        /// <summary>Hành động hiện ngay trên tay bài khi đã chọn lá; nút Chưng riêng ở bên phải.</summary>
        private void DrawActions(float w)
        {
            // Neo theo mép trên của tay bài trên màn hình, để không che bài.
            var top = _cam.WorldToScreenPoint(HandTopWorld());
            float y = Mathf.Clamp(Gui.ToGui(top).y - 70f, TopBarH + 70f, Gui.Height - 150f);

            var play = FindOption(false, false);
            var hide = FindOption(true, false);
            if (_selected.Count > 0)
            {
                var r = Ui(new Rect(w / 2 - 270, y, 540, 86));
                GUI.Box(r, GUIContent.none, FolkUi.Plate);
                GUI.enabled = hide != null;
                if (GUI.Button(new Rect(r.x + 10, r.y + 8, 170, 46), "← Úp", FolkUi.Secondary)) PlaySelected(true, false);
                GUI.enabled = true;
                if (GUI.Button(new Rect(r.x + 190, r.y + 8, 160, 46), "Bỏ chọn", FolkUi.Secondary))
                {
                    _selected.Clear();
                    Layout();
                }
                GUI.enabled = play != null;
                if (GUI.Button(new Rect(r.x + 360, r.y + 8, 170, 46), "Đánh →", FolkUi.Gold)) PlaySelected(false, false);
                GUI.enabled = true;
                // Gợi ý vuốt nằm trong tấm giấy (trước đây chữ trắng ngay trên chiếu: chiếu màu cói thì không đọc được).
                GUI.Label(new Rect(r.x, r.y + 56, r.width, 24), "vuốt trái để úp · vuốt phải để đánh", FolkUi.Variant(FolkUi.Caption, FolkUi.Muted));
            }

            // Nút Chưng riêng: chỉ hiện khi tay bài có bộ chưng được.
            DrawChung(Ui(new Rect(w - 190, y - 10, 170, 80)));
        }

        /// <summary>Menu ẩn: gợi ý, góc nhìn, lá bùa, âm lượng, về menu.</summary>
        private void DrawMenuSheet(float h)
        {
            var r = Ui(Gui.R(UiLayout.TamCucHud(Gui.Width, h).Sheet));
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Tuỳ chọn", FolkUi.Big, GUILayout.Height(48));
            GUILayout.FlexibleSpace();
            if (FolkUi.Close(GUILayoutUtility.GetRect(48, 48, GUILayout.Width(48), GUILayout.Height(48))))
            {
                _menuOpen = false;
                Audio.Play(SoundCue.UiClick);
            }
            GUILayout.EndHorizontal();
            // Phần giữa cuộn được: khung điện thoại thấp, danh sách bùa dài có thể đẩy nút "Về menu" ra ngoài bảng.
            _sheetScroll = GUILayout.BeginScrollView(_sheetScroll, false, false);
            GUI.enabled = CanAct;
            if (GUILayout.Button(_hintTask == null ? "Gợi ý nước bài" : "Đang nghĩ...", GUILayout.Height(46)))
            {
                var input = TamCucBotInput.From(_game, Me);
                var seed = _seed + (ulong)_nextEvent;
                _hintTask = Task.Run(() => TamCucBots.Create(BotLevel.Hard, seed).Choose(input));
                _menuOpen = false;
            }
            GUI.enabled = true;
            if (Product.Use3D && GUILayout.Button(_flat ? "Xem 3D" : "Xem 2D (nhìn từ trên)", FolkUi.Secondary, GUILayout.Height(46))) ToggleViewMode();
            var audio = AudioDirector.Instance;
            GUILayout.Label("Hiệu ứng", FolkUi.Small);
            audio.SfxVolume = GUILayout.HorizontalSlider(audio.SfxVolume, 0f, 1f);
            GUILayout.Label("Nhạc nền", FolkUi.Small);
            audio.MusicVolume = GUILayout.HorizontalSlider(audio.MusicVolume, 0f, 1f);
            if (_run != null && _run.Bua.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label("Lá bùa", FolkUi.Big);
                foreach (var id in _run.Bua)
                {
                    var b = BuaCatalog.Get(id);
                    GUILayout.Label("• " + b.Name + ": " + b.Description, FolkUi.Small);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Space(6);
            if (FolkUi.Back(GUILayoutUtility.GetRect(172, 48, GUILayout.Width(172), GUILayout.Height(48)), "Về menu")) BackToMenu();
            GUILayout.EndArea();
        }

        private Vector2 _sheetScroll;

        /// <summary>
        /// Nút nhiều dòng (chặng trên bản đồ, lá bùa được thưởng): gãy dòng, chữ nhỏ hơn, đệm mỏng.
        /// Nút thường không gãy dòng (lỗi #43); chiều cao theo UiLayout.MultiButtonH (có test).
        /// </summary>
        private static GUIStyle MultiButton => _multiButton ??= new GUIStyle(FolkUi.Skin.button)
        {
            fontSize = (int)UiLayout.MultiButtonFont, wordWrap = true,
            padding = new RectOffset(12, 12, (int)UiLayout.MultiButtonPadY, (int)UiLayout.MultiButtonPadY),
        };
        private static GUIStyle? _multiButton;
        private static GUIStyle? _small, _statusBase, _scoreStyle;
        private static GUIStyle Small() => _small ??= new GUIStyle(FolkUi.Skin.label) { fontSize = 14, wordWrap = true };

        private Vector2 _popupScroll;
        private string _popupKey = "";

        /// <summary>
        /// Bảng nổi giữa màn (bản đồ Hành trình, thưởng bùa, bảng điểm...). Cỡ mong muốn thu lại cho vừa khung
        /// (UiLayout.Popup, có test: khung điện thoại chỉ cao 540), nội dung cuộn được nếu dài hơn bảng.
        /// </summary>
        private void BeginPopup(float w, float h, [System.Runtime.CompilerServices.CallerMemberName] string key = "")
        {
            if (key != _popupKey) { _popupKey = key; _popupScroll = Vector2.zero; }
            GUILayout.BeginArea(Gui.R(UiLayout.Popup(Gui.Width, Gui.Height, w, h)), GUI.skin.box);
            _popupScroll = GUILayout.BeginScrollView(_popupScroll, false, false);
        }

        private static void EndPopup()
        {
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawMap()
        {
            var run = _run!;
            BeginPopup(640, 620);
            GUILayout.Label("HÀNH TRÌNH TAM CÚC   ·   Mạng " + run.Hearts + "/" + TamCucRun.StartingHearts + "   ·   Tổng điểm " + run.TotalScore);
            GUILayout.Label("Chọn chặng tiếp theo. Đạt đủ điểm trong số ván cho phép để qua chặng và nhận lá bùa; trượt thì mất một mạng.", Small());
            GUILayout.Space(6);
            for (int r = run.Map.Rows.Count - 1; r >= 0; r--)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((r + 1).ToString(), GUILayout.Width(24));
                var row = run.Map.Rows[r];
                for (int i = 0; i < row.Count; i++)
                {
                    var node = row[i];
                    string text = node.Title + "\n" + (node.Kind == NodeKind.Rest ? "nghỉ, chọn bùa" : "mục tiêu " + node.Target + " / " + node.MaxDeals + " ván");
                    bool current = r == run.Row && run.Phase == RunPhase.ChoosingNode;
                    bool chosen = r < _path.Count && _path[r] == i;
                    GUI.enabled = current;
                    GUI.color = chosen ? new Color(1f, 0.85f, 0.4f) : Color.white;
                    if (GUILayout.Button(text, MultiButton, GUILayout.Height(UiLayout.MultiButtonH(2))))
                    {
                        Audio.Play(SoundCue.UiClick);
                        _path.Add(i);
                        run.ChooseNode(i);
                        if (run.Phase == RunPhase.ChoosingReward) _screen = Screen.Reward;
                        else NewDeal();
                    }
                    GUI.color = Color.white;
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Về menu", GUILayout.Height(48))) BackToMenu();
            EndPopup();
        }

        private void DrawDealReport()
        {
            var run = _run!;
            var r = _report!;
            BeginPopup(520, 480);
            GUILayout.Label("KẾT QUẢ VÁN");
            var res = _game.Result!;
            for (int s = 0; s < 4; s++)
                GUILayout.Label(SeatName[s] + ": " + res.Seats[s].TricksWon + " lượt" + (res.Seats[s].IsMom ? " (MÓM)" : "") + "   " + Signed(r.Sheet.Totals[s]));
            if (res.Chung != null)
                GUILayout.Label(SeatName[res.Chung.CallerSeat] + " chưng " + res.Chung.Combo.DisplayName +
                                (res.Chung.Succeeded ? ": thành công" : ": bị " + SeatName[res.Chung.BeatenBySeat] + " bắt"));
            GUILayout.Space(6);
            GUILayout.Label("Điểm ván của bạn: " + Signed(r.BaseScore));
            foreach (var b in r.Bonuses) GUILayout.Label("   " + b.SourceName + ": " + Signed(b.Points));
            GUILayout.Label("Cộng vào chặng: " + Signed(r.Total) + "   →   " + run.StageScore + " / " + run.Current!.Target);
            GUILayout.FlexibleSpace();
            string next = run.Phase == RunPhase.InStage ? "Ván tiếp" : run.Phase == RunPhase.ChoosingReward ? "QUA CHẶNG! Chọn lá bùa"
                        : run.Phase == RunPhase.Won ? "HOÀN THÀNH HÀNH TRÌNH!" : run.Phase == RunPhase.Lost ? "Hết mạng..." : "Trượt chặng, mất một mạng. Đi tiếp";
            if (GUILayout.Button(next, GUILayout.Height(50)))
            {
                Audio.Play(SoundCue.UiClick);
                switch (run.Phase)
                {
                    case RunPhase.InStage: NewDeal(); break;
                    case RunPhase.ChoosingReward: _replaceSlot = -1; _screen = Screen.Reward; break;
                    case RunPhase.Won:
                    case RunPhase.Lost: _screen = Screen.RunEnd; break;
                    default: _screen = Screen.Map; Audio.PlayMusic(MusicTrack.Menu); break;
                }
            }
            EndPopup();
        }

        private void DrawReward()
        {
            var run = _run!;
            BeginPopup(620, 520);
            GUILayout.Label(run.Current!.Kind == NodeKind.Rest ? "QUÁN NƯỚC: nghỉ chân, chọn một lá bùa" : "PHẦN THƯỞNG: chọn một lá bùa");
            bool full = run.Bua.Count >= TamCucRun.MaxBua;
            if (full)
            {
                GUILayout.Label("Túi bùa đã đầy (" + TamCucRun.MaxBua + " lá). Chọn lá muốn bỏ:", Small());
                _replaceSlot = GUILayout.SelectionGrid(_replaceSlot, run.Bua.Select(id => BuaCatalog.Get(id).Name).ToArray(), 3);
            }
            GUILayout.Space(8);
            for (int i = 0; i < run.RewardOffer.Count; i++)
            {
                var b = run.RewardOffer[i];
                GUI.color = Color.Lerp(Color.white, CardArt.BuaColor(b.Rarity), 0.6f);
                GUI.enabled = !full || _replaceSlot >= 0;
                string rarity = b.Rarity == BuaRarity.Legendary ? "Huyền thoại" : b.Rarity == BuaRarity.Rare ? "Hiếm" : "Thường";
                if (GUILayout.Button(b.Name + "  (" + rarity + ")\n" + b.Description, MultiButton, GUILayout.MinHeight(UiLayout.MultiButtonH(2))))
                {
                    Audio.Play(SoundCue.BuaTrigger);
                    run.ChooseReward(i, full ? _replaceSlot : -1);
                    AfterReward();
                }
            }
            GUI.color = Color.white;
            GUI.enabled = true;
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (run.CanHealInsteadOfReward && GUILayout.Button("Hồi một mạng thay vì lấy bùa", GUILayout.Height(44)))
            {
                run.SkipReward(heal: true);
                AfterReward();
            }
            if (GUILayout.Button("Bỏ qua", GUILayout.Height(44)))
            {
                run.SkipReward();
                AfterReward();
            }
            GUILayout.EndHorizontal();
            EndPopup();
        }

        private void AfterReward()
        {
            RebuildBua();
            _screen = _run!.Phase == RunPhase.Won ? Screen.RunEnd : Screen.Map;
            Audio.PlayMusic(MusicTrack.Menu);
        }

        private void DrawRunEnd()
        {
            var run = _run!;
            BeginPopup(480, 300);
            GUILayout.Label(run.Phase == RunPhase.Won ? "THẮNG HÀNH TRÌNH! Quan phủ cũng phải chịu." : "HÀNH TRÌNH KẾT THÚC");
            GUILayout.Label("Tổng điểm: " + run.TotalScore + "   ·   Đi được " + run.Row + "/" + run.Map.Rows.Count + " chặng");
            GUILayout.Label("Lá bùa: " + string.Join(", ", run.Bua.Select(id => BuaCatalog.Get(id).Name)), Small());
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Hành trình mới", GUILayout.Height(48)))
            {
                _seed = _seed * 6364136223846793005UL + 1442695040888963407UL;
                _run = new TamCucRun(_seed);
                _path.Clear();
                RebuildBua();
                _screen = Screen.Map;
                NewReadyPhase();
            }
            if (GUILayout.Button("Về menu", GUILayout.Height(48))) BackToMenu();
            EndPopup();
        }

        private void DrawScoreSheet(TamCucScoreSheet sheet)
        {
            BeginPopup(520, 460);
            GUILayout.Label("KẾT THÚC VÁN " + _gamesPlayed);
            var result = _game.Result!;
            if (result.Chung != null)
                GUILayout.Label(SeatName[result.Chung.CallerSeat] + " chưng " + result.Chung.Combo.DisplayName +
                                (result.Chung.Succeeded ? ": THÀNH CÔNG" : ": bị " + SeatName[result.Chung.BeatenBySeat] + " bắt"));
            for (int s = 0; s < 4; s++)
            {
                var r = result.Seats[s];
                GUILayout.Label(SeatName[s] + ": " + r.TricksWon + " lượt" + (r.IsMom ? " (MÓM)" : "") +
                                "   điểm ván " + Signed(sheet.Totals[s]) + "   cả buổi " + Signed(_session[s]));
            }
            GUILayout.Space(6);
            GUILayout.Label("Sổ điểm:");
            foreach (var t in sheet.Transfers.Where(t => t.Reason != ScoreReason.Tricks).Take(8))
                GUILayout.Label("  " + SeatName[t.From] + " → " + SeatName[t.To] + ": " + t.Amount + " (" + ReasonText(t.Reason) + ")");
            GUILayout.Label("  (cộng điểm chênh lệch số lượt giữa từng cặp)", Small());
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Ván mới", GUILayout.Height(48))) NewDeal();
            EndPopup();
        }

        private void BackToMenu()
        {
            var app = Visuals.FindAny<AppController>();
            if (app != null) app.BackToMenu();
        }

        private static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

        private static string ReasonText(ScoreReason r)
        {
            switch (r)
            {
                case ScoreReason.Mom: return "móm";
                case ScoreReason.Chung: return "chưng";
                case ScoreReason.ChungBeaten: return "đền chưng";
                default: return "lượt";
            }
        }
    }
}
