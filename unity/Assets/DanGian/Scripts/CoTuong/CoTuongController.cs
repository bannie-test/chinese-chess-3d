#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DanGian.Core;
using DanGian.CoTuong;
using DanGian.CoTuong.Bots;
using DanGian.Presentation;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Bàn cờ tướng 2D (bản phát hành): ảnh bàn và quân của bộ đang dùng vẽ thẳng lên màn, to gần hết chiều cao.
    /// Hai chế độ: cờ thường (<see cref="CoTuongGame"/>) và Cờ úp (<see cref="CoUpGame"/>), cùng qua <see cref="ICoTuongMatch"/>.
    /// Người cầm Đỏ ở dưới, máy cầm Đen. Chạm quân để nhấc lên (hiện chấm các ô đi được), chạm ô để đặt.
    /// Có đánh dấu nước vừa đi, vòng đỏ quanh Tướng bị chiếu, đồng hồ hai bên, quân đã ăn, Gợi ý;
    /// Đi lại / Cầu hoà / Xin thua / Ván mới / Về menu nằm trong bảng Tuỳ chọn (tránh bấm nhầm).
    /// Bố cục tính ở <see cref="UiLayout.CoTuongTable"/> (có test). Bản 3D cũ lưu ở Archive3D/CoTuong3DController.
    /// </summary>
    public sealed class CoTuongController : MonoBehaviour
    {
        public const string KeyClock = "dangian.cotuong.clock";
        private const Side Human = Side.Red, Bot = Side.Black;
        private const float SlideTime = 0.22f, FadeTime = 0.3f, CheckStampTime = 1.3f;
        private static readonly Color Backdrop = new Color32(214, 204, 182, 255);

        /// <summary>Cờ úp (đặt trước Start, từ AppController).</summary>
        public bool CoUp { get; set; }

        private ICoTuongMatch _match = null!;
        private CoTuongGame? _classic;
        private CoUpGame? _coUp;
        private CoTuongBot? _bot;
        private CoUpBot? _coUpBot;
        private BotLevel _level;
        private ulong _seed = (ulong)System.DateTime.Now.Ticks;

        private Task<Move>? _botTask, _hintTask;
        private CancellationTokenSource? _botCts;
        private int _selected = -1;
        private Move? _hint;
        private readonly List<PlayedMove> _played = new List<PlayedMove>();
        private TurnClock? _clock;
        private int _lastTickSecond = -1;
        private MatchReady? _ready;

        private bool _menuOpen, _confirmResign;
        private string _toast = "";
        private float _toastAt = -10f, _checkAt = -10f, _moveAt = -10f;
        private bool _resultShown;

        private void Start()
        {
            var cam = Visuals.EnsureCameraAndLight();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            var app = Visuals.FindAny<AppController>();
            _level = app != null ? app.Level : BotLevel.Medium;
            NewGame();
            AudioDirector.Instance.PlayMusic(MusicTrack.CoTuongBattle);
        }

        private void OnDestroy() => _botCts?.Cancel();

        private void NewGame()
        {
            _botCts?.Cancel();
            _botTask = null;
            _hintTask = null;
            _seed++;
            if (CoUp)
            {
                _coUp = new CoUpGame(_seed, MatchMode.Solo);
                _classic = null;
                _coUpBot = new CoUpBot(_level, _seed);
                _match = _coUp;
            }
            else
            {
                _classic = new CoTuongGame(mode: MatchMode.Solo);
                _coUp = null;
                _bot = CoTuongBots.Create(_level, _seed);
                _match = _classic;
            }
            _selected = -1;
            _hint = null;
            _played.Clear();
            _menuOpen = _confirmResign = _resultShown = false;
            _clock = PlayerPrefs.GetInt(KeyClock, 1) == 1 ? new TurnClock() : null;
            _lastTickSecond = -1;
            // Đầu ván: tối đa 60 giây chọn bộ quân, cả hai bên sẵn sàng là đi luôn; sau đó khoá đến hết ván.
            _ready = new MatchReady(SkinGame.CoTuong, CoUp ? "Sẵn sàng ván cờ úp · chọn bộ quân" : "Sẵn sàng ván cờ · chọn bộ quân", "Máy");
        }

        private string ModeLine => (CoUp ? "Cờ úp" : "Cờ tướng") + (_clock != null ? " · 10 phút" : " · không tính giờ");

        // ---------------- Vòng lặp ----------------

        private void Update()
        {
            if (_ready != null)
            {
                _ready.Tick();
                if (!_ready.Started) return;
            }

            if (_hintTask != null && _hintTask.IsCompleted)
            {
                if (_hintTask.Status == TaskStatus.RanToCompletion && _match.SideToMove == Human) _hint = _hintTask.Result;
                _hintTask = null;
            }

            if (_match.Status != GameStatus.Ongoing) return;

            if (_clock != null)
            {
                _clock.Running = true;
                if (_clock.Tick(Time.deltaTime))
                {
                    _match.Timeout(_clock.Flagged == 0 ? Side.Red : Side.Black);
                    AudioDirector.Instance.Play(_clock.Flagged == 0 ? SoundCue.GameLose : SoundCue.GameWin);
                    return;
                }
                // Tích tắc mỗi giây trong 10 giây cuối của lượt mình.
                if (_clock.IsLow && _match.SideToMove == Human)
                {
                    int sec = Mathf.CeilToInt(_clock.ActiveLeft);
                    if (sec != _lastTickSecond) { _lastTickSecond = sec; AudioDirector.Instance.Play(SoundCue.ClockTick); }
                }
            }

            if (_match.SideToMove == Bot && Time.time - _moveAt > SlideTime + 0.15f)
            {
                if (_botTask == null)
                {
                    _botCts = new CancellationTokenSource();
                    var ct = _botCts.Token;
                    if (_classic != null)
                    {
                        var pos = _classic.Position;
                        var history = _classic.RecentPositionHashes;
                        var bot = _bot!;
                        _botTask = Task.Run(() => bot.Think(pos, history, ct).BestMove);
                    }
                    else
                    {
                        var (b, hr, hb) = CoUpBot.InputFrom(_coUp!);
                        var bot = _coUpBot!;
                        _botTask = Task.Run(() => bot.Choose(b, hr, hb, ct));
                    }
                }
                else if (_botTask.IsCompleted)
                {
                    var task = _botTask;
                    _botTask = null;
                    if (task.Status == TaskStatus.RanToCompletion && !_botCts!.IsCancellationRequested && _match.SideToMove == Bot)
                        Apply(task.Result);
                    else if (task.Exception != null) Debug.LogException(task.Exception);
                }
            }
        }

        private void Apply(Move move)
        {
            var r = _match.Play(move);
            _played.Add(r);
            _moveAt = Time.time;
            _selected = -1;
            _hint = null;
            _clock?.Switch();
            _lastTickSecond = -1;
            var cues = CoTuongCues.ForPlayed(r, Human, _match.Status).ToList();
            AudioDirector.Instance.Play(cues, 0.16f);
            if (r.GivesCheck && _match.Status == GameStatus.Ongoing) _checkAt = Time.time;
            else if (_match.Status == GameStatus.Ongoing && r.Mover == Bot && !r.IsCapture) AudioDirector.Instance.Play(SoundCue.TurnStart, 0.3f);
        }

        // ---------------- Chạm bàn cờ ----------------

        private void OnBoardTap(int sq)
        {
            if (sq < 0 || _match.Status != GameStatus.Ongoing || _match.SideToMove != Human || _hintTask != null) return;
            var seen = _match.See(sq);
            if (_selected >= 0)
            {
                var move = _match.LegalMoves.FirstOrDefault(m => m.From == _selected && m.To == sq);
                if (move.From == _selected && move.To == sq) { Apply(move); return; }
                if (seen.IsNone || seen.Side != Human)
                {
                    // Cầm quân mà chạm ô không đi được: báo nhẹ, vẫn giữ quân trên tay.
                    AudioDirector.Instance.Play(SoundCue.InvalidMove);
                    if (_match.IsInCheck) Toast("Đang bị chiếu: phải đỡ chiếu trước.");
                    return;
                }
            }
            if (!seen.IsNone && seen.Side == Human && sq != _selected)
            {
                _selected = sq;
                AudioDirector.Instance.Play(SoundCue.PiecePick);
                if (!_match.LegalMoves.Any(m => m.From == sq)) Toast("Quân này chưa đi được.");
            }
            else _selected = -1;
        }

        private void Toast(string text)
        {
            _toast = text;
            _toastAt = Time.time;
        }

        // ---------------- Tuỳ chọn ván ----------------

        private void Undo()
        {
            _botCts?.Cancel();
            _botTask = null;
            if (_played.Count == 0) { Toast("Chưa có nước nào để đi lại."); return; }
            // Lùi đến khi tới lượt mình: thường là hai nửa nước (nước máy và nước mình).
            do
            {
                _match.Undo();
                _played.RemoveAt(_played.Count - 1);
            } while (_played.Count > 0 && _match.SideToMove != Human);
            if (_match.SideToMove != Human) { NewGame(); return; }
            _clock?.GiveTurn(0);
            _selected = -1;
            _hint = null;
            _resultShown = false;
            AudioDirector.Instance.Play(SoundCue.PieceMove);
        }

        private void OfferDraw()
        {
            int adv = _classic != null
                ? (_classic.SideToMove == Bot ? 1 : -1) * Evaluator.Evaluate(_classic.Position)
                : CoUpBot.Material(_coUp!, Bot);
            if (DrawOffer.BotAccepts(adv, _match.Ply))
            {
                _match.AgreeDraw();
                AudioDirector.Instance.Play(SoundCue.GameDraw);
            }
            else Toast(_match.Ply < DrawOffer.MinPlies ? "Máy chưa nhận hoà: ván còn sớm." : "Máy không nhận hoà.");
        }

        // ---------------- Vẽ ----------------

        private void OnGUI()
        {
            Gui.Begin();
            if (_ready != null && !_ready.Started)
            {
                if (_ready.OnGUI()) LeaveToMenu();
                return;
            }
            float w = Gui.Width, h = Gui.Height;
            var p = UiLayout.CoTuongTable(w, h);
            FolkUi.Backdrop(alpha: 0f, cornerSize: 0f);

            var e = Event.current;
            bool overlay = _menuOpen || (_match.Status != GameStatus.Ongoing && _resultShown);
            if (!overlay && e.type == EventType.MouseDown && e.button == 0)
            {
                int sq = UiLayout.BoardSquareAt(p.Board, e.mousePosition.x, e.mousePosition.y);
                if (sq >= 0) { OnBoardTap(sq); e.Use(); }
                else if (Gui.R(p.Board).Contains(e.mousePosition)) { _selected = -1; e.Use(); }
            }

            DrawBoard(p.Board);
            DrawCard(p.Opponent, "Máy · " + LevelName(_level), Bot);
            DrawCard(p.Me, "Bạn", Human);
            DrawStatus(p);

            GUI.enabled = !overlay && _match.Status == GameStatus.Ongoing && _match.SideToMove == Human && _hintTask == null;
            if (GUI.Button(Gui.R(p.Hint), _hintTask == null ? "Gợi ý" : "Đang nghĩ...", FolkUi.Secondary)) StartHint();
            GUI.enabled = !overlay;
            if (GUI.Button(Gui.R(p.Menu), "Tuỳ chọn", FolkUi.Secondary)) { _menuOpen = true; _confirmResign = false; AudioDirector.Instance.Play(SoundCue.UiClick); }
            GUI.enabled = true;

            if (_toast.Length > 0 && Time.time - _toastAt < 2.6f)
            {
                var st = ToastStyle;
                float tw = Mathf.Min(p.Board.W - 40, st.CalcSize(new GUIContent(_toast)).x + 48);
                var r = new Rect(p.Board.X + p.Board.W / 2 - tw / 2, p.Board.Y + p.Board.H / 2 - 28, tw, 56);
                GUI.Box(r, GUIContent.none, FolkUi.Plate);
                GUI.Label(r, _toast, st);
            }

            if (_menuOpen) DrawMenu(p);
            else if (_match.Status != GameStatus.Ongoing)
            {
                if (!_resultShown && Time.time - _moveAt > 0.9f) _resultShown = true;
                if (_resultShown) DrawResult(p);
            }
        }

        private void StartHint()
        {
            if (_classic != null)
            {
                var g = _classic;
                _hintTask = Task.Run(() => CoTuongBots.Hint(g));
            }
            else
            {
                var (b, hr, hb) = CoUpBot.InputFrom(_coUp!);
                _hintTask = Task.Run(() => new CoUpBot(BotLevel.Hard, 7).Choose(b, hr, hb));
            }
        }

        private void DrawBoard(Box board)
        {
            var br = Gui.R(board);
            var shadow = FolkUi.Image("mark_shadow");
            if (shadow != null) GUI.DrawTexture(new Rect(br.x - 18, br.y - 10, br.width + 36, br.height + 34), shadow, ScaleMode.StretchToFill);
            var tex = PieceSkins.Board;
            if (tex != null) GUI.DrawTexture(br, tex, ScaleMode.StretchToFill);
            else GUI.Box(br, GUIContent.none);

            float size = UiLayout.PieceSize(board);
            Rect At(int sq, float scale = 1f)
            {
                var (x, y) = UiLayout.BoardPoint(board, Square.File(sq), Square.Rank(sq));
                float s = size * scale;
                return new Rect(x - s / 2, y - s / 2, s, s);
            }
            void Mark(string name, int sq, float scale, Color c)
            {
                var t = FolkUi.Image(name);
                if (t == null) return;
                var old = GUI.color;
                GUI.color = c;
                GUI.DrawTexture(At(sq, scale), t);
                GUI.color = old;
            }

            // Nước vừa đi: vòng mờ ở ô đi, vòng rõ ở ô đến.
            var last = _played.Count > 0 ? _played[_played.Count - 1] : (PlayedMove?)null;
            if (last.HasValue)
            {
                Mark("mark_ring", last.Value.Move.From, 0.55f, new Color(FolkUi.Cham.r, FolkUi.Cham.g, FolkUi.Cham.b, 0.55f));
                Mark("mark_glow", last.Value.Move.To, 1.35f, new Color(FolkUi.Hoe.r, FolkUi.Hoe.g, FolkUi.Hoe.b, 0.9f));
            }
            // Tướng bị chiếu: vòng son nhấp nháy.
            if (_match.Status == GameStatus.Ongoing && _match.IsInCheck)
            {
                int g = GeneralSquare(_match.SideToMove);
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 7f);
                if (g >= 0) Mark("mark_glow", g, 1.55f, new Color(FolkUi.Son.r, FolkUi.Son.g, FolkUi.Son.b, pulse));
            }
            if (_hint.HasValue)
            {
                Mark("mark_glow", _hint.Value.From, 1.4f, new Color(FolkUi.Luc.r, FolkUi.Luc.g, FolkUi.Luc.b, 0.9f));
                Mark("mark_ring", _hint.Value.To, 0.8f, new Color(FolkUi.Luc.r, FolkUi.Luc.g, FolkUi.Luc.b, 0.95f));
            }

            // Quân. Quân vừa đi trượt từ ô cũ; quân vừa bị ăn mờ dần dưới quân ăn.
            float slide = Mathf.Clamp01((Time.time - _moveAt) / SlideTime);
            float ease = 1f - (1f - slide) * (1f - slide);
            if (last.HasValue && last.Value.IsCapture && Time.time - _moveAt < FadeTime + SlideTime)
            {
                float a = 1f - Mathf.Clamp01((Time.time - _moveAt - SlideTime * 0.6f) / FadeTime);
                DrawPiece(At(last.Value.Move.To, 1f + (1f - a) * 0.25f), SeenPiece.Of(last.Value.Captured), a);
            }
            for (int sq = 0; sq < Square.Count; sq++)
            {
                var piece = _match.See(sq);
                if (piece.IsNone || sq == _selected) continue;
                if (last.HasValue && slide < 1f && sq == last.Value.Move.To) continue;
                DrawPiece(At(sq), piece, 1f);
            }
            if (last.HasValue && slide < 1f)
            {
                var a = At(last.Value.Move.From);
                var b = At(last.Value.Move.To);
                float lift = Mathf.Sin(ease * Mathf.PI) * 0.12f;
                var r = new Rect(Mathf.Lerp(a.x, b.x, ease), Mathf.Lerp(a.y, b.y, ease), a.width, a.height);
                // Cờ úp: quân úp lật nửa đường.
                var shown = last.Value.Revealed && ease < 0.5f ? new SeenPiece(last.Value.Mover, PieceType.None, true) : SeenPiece.Of(last.Value.Moved);
                DrawPiece(Grow(r, lift), shown, 1f, lifted: true);
            }

            // Ô đi được của quân đang cầm: chấm mực ở ô trống, vòng son ở quân có thể ăn.
            if (_selected >= 0)
            {
                foreach (var m in _match.LegalMoves.Where(x => x.From == _selected))
                {
                    if (_match.See(m.To).IsNone) Mark("mark_dot", m.To, 0.32f, new Color(FolkUi.Luc.r, FolkUi.Luc.g, FolkUi.Luc.b, 0.95f));
                    else Mark("mark_ring", m.To, 1.08f, new Color(FolkUi.Son.r, FolkUi.Son.g, FolkUi.Son.b, 0.95f));
                }
                // Quân đang cầm: nhấc lên (to hơn, bóng xa hơn).
                DrawPiece(Grow(At(_selected), 0.1f), _match.See(_selected), 1f, lifted: true);
            }

            // Dấu "Chiếu!" đóng giữa bàn một lúc.
            float since = Time.time - _checkAt;
            if (since < CheckStampTime && _match.Status == GameStatus.Ongoing)
            {
                float pop = since < 0.12f ? 1.4f - since / 0.12f * 0.4f : 1f;
                float alpha = Mathf.Clamp01((CheckStampTime - since) / 0.3f);
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, alpha);
                float sw = 220 * pop, sh = 96 * pop;
                var r = new Rect(board.X + board.W / 2 - sw / 2, board.Y + board.H / 2 - sh / 2, sw, sh);
                GUI.Box(r, "Chiếu!", CheckStyle(Mathf.RoundToInt(44 * pop)));
                GUI.color = old;
            }
        }

        private static Rect Grow(Rect r, float k) => new Rect(r.x - r.width * k / 2, r.y - r.height * k / 2, r.width * (1 + k), r.height * (1 + k));

        private int GeneralSquare(Side side)
        {
            for (int sq = 0; sq < Square.Count; sq++)
            {
                var s = _match.See(sq);
                if (!s.IsNone && !s.Hidden && s.Side == side && s.Type == PieceType.General) return sq;
            }
            return -1;
        }

        /// <summary>Một quân: bóng đổ, rồi mặt quân của bộ đang dùng (hoặc mặt lưng nếu đang úp).</summary>
        private static void DrawPiece(Rect r, SeenPiece piece, float alpha, bool lifted = false)
        {
            var old = GUI.color;
            var shadow = FolkUi.Image("mark_shadow");
            if (shadow != null)
            {
                GUI.color = new Color(1, 1, 1, alpha * (lifted ? 0.75f : 0.6f));
                float off = r.width * (lifted ? 0.12f : 0.05f);
                GUI.DrawTexture(new Rect(r.x + off * 0.6f, r.y + off, r.width * 1.06f, r.height * 1.06f), shadow);
            }
            GUI.color = new Color(1, 1, 1, alpha);
            if (piece.Hidden)
            {
                var back = FolkUi.Image(piece.Side == Side.Red ? "piece_back_red" : "piece_back_black");
                if (back != null) GUI.DrawTexture(r, back);
            }
            else
            {
                var atlas = PieceSkins.Pieces;
                if (atlas != null) GUI.DrawTextureWithTexCoords(r, atlas, PieceSkins.FaceUv(piece.Type, piece.Side));
                else GUI.Label(r, new Piece(piece.Side, piece.Type).DisplayName.Split(' ')[0], FolkUi.Big);
            }
            GUI.color = old;
        }

        private void DrawCard(UiLayout.PlayerCard c, string name, Side side)
        {
            bool turn = _match.Status == GameStatus.Ongoing && _match.SideToMove == side;
            GUI.Box(Gui.R(c.Card), GUIContent.none, turn ? FolkUi.Skin.box : FolkUi.Plate);
            // Chấm màu bên (Đỏ / Đen) trước tên.
            var dot = FolkUi.Image("mark_dot");
            if (dot != null)
            {
                var old = GUI.color;
                GUI.color = side == Side.Red ? FolkUi.Son : FolkUi.Than;
                GUI.DrawTexture(Gui.R(c.Dot), dot);
                GUI.color = old;
            }
            GUI.Label(Gui.R(c.Name), name, NameStyle);

            if (_clock != null)
            {
                int idx = side == Side.Red ? 0 : 1;
                bool low = turn && _clock.Active == idx && _clock.IsLow;
                var cs = new GUIStyle(ClockStyle) { normal = { textColor = low ? FolkUi.Son : turn ? FolkUi.Cham : FolkUi.Muted } };
                GUI.Label(Gui.R(c.Clock), TurnClock.Format(_clock.MainLeft(idx)), cs);
                if (turn && _clock.Active == idx)
                    GUI.Label(Gui.R(c.MoveClock), "nước " + TurnClock.Format(_clock.MoveLeft), new GUIStyle(MoveStyle) { normal = { textColor = low ? FolkUi.Son : FolkUi.Muted } });
            }
            else GUI.Label(Gui.R(c.Clock), "—", new GUIStyle(ClockStyle) { normal = { textColor = FolkUi.Muted } });

            // Quân bên này đã ăn được.
            int i = 0;
            foreach (var pm in _played)
            {
                if (pm.Mover != side || !pm.IsCapture || i >= 16) continue;
                DrawPiece(Gui.R(UiLayout.CapturedSlot(c.Captured, i++)), SeenPiece.Of(pm.Captured), 1f);
            }
        }

        private void DrawStatus(UiLayout.CoTuongTablePage p)
        {
            string turn;
            Color color = FolkUi.Cham;
            if (_match.Status != GameStatus.Ongoing) { turn = "Hết ván"; color = FolkUi.Than; }
            else if (_match.SideToMove == Human)
            {
                turn = _match.IsInCheck ? "Bạn bị chiếu!" : "Lượt bạn";
                if (_match.IsInCheck) color = FolkUi.Son;
            }
            else turn = "Máy đang nghĩ...";
            var r = Gui.R(p.Status);
            GUI.Box(r, GUIContent.none, FolkUi.Plate);
            GUI.Label(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20), turn + "\n" + ModeLine,
                new GUIStyle(StatusStyle) { normal = { textColor = color } });
        }

        private void DrawMenu(UiLayout.CoTuongTablePage p)
        {
            FolkUi.Shade(0.45f);
            GUI.Box(Gui.R(p.Sheet), GUIContent.none);
            GUI.Label(Gui.R(p.SheetTitle), _confirmResign ? "Xin thua ván này?" : "Tuỳ chọn ván", SheetTitle);
            if (FolkUi.Close(Gui.R(p.SheetClose))) { _menuOpen = false; return; }
            bool ongoing = _match.Status == GameStatus.Ongoing;
            for (int i = 0; i < p.SheetButtons.Length; i++)
            {
                var r = Gui.R(p.SheetButtons[i]);
                if (_confirmResign)
                {
                    // Bước xác nhận: chỉ còn hai nút, tránh bấm nhầm xin thua.
                    if (i == 0 && GUI.Button(r, "Xin thua", FolkUi.Call)) { _match.Resign(Human); AudioDirector.Instance.Play(SoundCue.GameLose); _menuOpen = false; _moveAt = Time.time; }
                    if (i == 1 && GUI.Button(r, "Chơi tiếp", FolkUi.Secondary)) _confirmResign = false;
                    continue;
                }
                string label = UiLayout.CoTuongMenuItems[i];
                switch (i)
                {
                    case 0:
                        GUI.enabled = ongoing && _played.Count > 0;
                        if (GUI.Button(r, label, FolkUi.Secondary)) { Undo(); _menuOpen = false; }
                        break;
                    case 1:
                        GUI.enabled = ongoing;
                        if (GUI.Button(r, label, FolkUi.Secondary)) { OfferDraw(); _menuOpen = false; }
                        break;
                    case 2:
                        GUI.enabled = ongoing;
                        if (GUI.Button(r, label, FolkUi.Secondary)) _confirmResign = true;
                        break;
                    case 3:
                        if (GUI.Button(r, label)) NewGame();
                        break;
                    default:
                        if (GUI.Button(r, label, FolkUi.Secondary)) LeaveToMenu();
                        break;
                }
                GUI.enabled = true;
            }
        }

        private void DrawResult(UiLayout.CoTuongTablePage p)
        {
            FolkUi.Shade(0.35f);
            GUI.Box(Gui.R(p.Result), GUIContent.none);
            var st = _match.Status;
            string title = st == GameStatus.Draw ? "Hoà cờ" : (st == GameStatus.RedWins) == (Human == Side.Red) ? "Bạn thắng!" : "Máy thắng";
            GUI.Label(Gui.R(p.ResultTitle), title, ResultTitle);
            GUI.Label(Gui.R(p.ResultReason), ReasonText(_match.EndReason, st), ResultReason);
            if (GUI.Button(Gui.R(p.ResultAgain), "Ván mới")) NewGame();
            if (GUI.Button(Gui.R(p.ResultLeave), "Về menu", FolkUi.Secondary)) LeaveToMenu();
        }

        private static string ReasonText(EndReason r, GameStatus st)
        {
            bool humanWon = (st == GameStatus.RedWins) == (Human == Side.Red);
            switch (r)
            {
                case EndReason.Checkmate: return humanWon ? "Chiếu bí Tướng máy." : "Tướng bạn bị chiếu bí.";
                case EndReason.NoLegalMoves: return humanWon ? "Máy hết nước đi." : "Bạn hết nước đi.";
                case EndReason.PerpetualCheck: return "Chiếu dai bị xử thua.";
                case EndReason.Repetition: return "Lặp lại thế cờ ba lần.";
                case EndReason.MoveLimit: return "Quá nhiều nước không ăn quân.";
                case EndReason.Resignation: return humanWon ? "Máy xin thua." : "Bạn xin thua.";
                case EndReason.Timeout: return humanWon ? "Máy hết giờ." : "Bạn hết giờ.";
                case EndReason.Agreement: return "Hai bên đồng ý hoà.";
                default: return "";
            }
        }

        private static string LevelName(BotLevel l) => l switch
        {
            BotLevel.Easy => "Dễ",
            BotLevel.Medium => "Vừa",
            BotLevel.Hard => "Khó",
            _ => "Cao thủ",
        };

        private static GUIStyle? _name, _clockSt, _move, _status, _toastSt, _sheetTitle, _resTitle, _resReason;
        private static readonly Dictionary<int, GUIStyle> CheckStyles = new Dictionary<int, GUIStyle>();
        private static GUIStyle NameStyle => _name ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = (int)UiLayout.PlayerCardFont, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = FolkUi.Than } }, FolkUi.BoldFont);
        private static GUIStyle ClockStyle => _clockSt ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = (int)UiLayout.ClockFont, alignment = TextAnchor.MiddleLeft, wordWrap = false }, FolkUi.BoldFont);
        private static GUIStyle MoveStyle => _move ??= new GUIStyle(FolkUi.Skin.label)
            { fontSize = (int)UiLayout.MoveClockFont, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        private static GUIStyle StatusStyle => _status ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = 18, alignment = TextAnchor.MiddleLeft, wordWrap = false }, FolkUi.BoldFont);
        private static GUIStyle ToastStyle => _toastSt ??= new GUIStyle(FolkUi.Skin.label)
            { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = FolkUi.Than } };
        private static GUIStyle SheetTitle => _sheetTitle ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = 24, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = FolkUi.SonDark } }, FolkUi.DisplayFont);
        private static GUIStyle ResultTitle => _resTitle ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = 40, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = FolkUi.Than } }, FolkUi.DisplayFont);
        private static GUIStyle ResultReason => _resReason ??= new GUIStyle(FolkUi.Skin.label)
            { fontSize = 18, alignment = TextAnchor.UpperCenter, wordWrap = true };
        private static GUIStyle CheckStyle(int size)
        {
            if (CheckStyles.TryGetValue(size, out var s)) return s;
            s = new GUIStyle(FolkUi.Call) { fontSize = size };
            s = FolkUi.WithFont(s, FolkUi.DisplayFont);
            return CheckStyles[size] = s;
        }

        private static void LeaveToMenu()
        {
            var app = Visuals.FindAny<AppController>();
            if (app != null) app.BackToMenu();
        }
    }
}
