#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DanGian.Core;
using DanGian.TamCuc;
using DanGian.TamCuc.Bots;
using DanGian.TamCuc.Scoring;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Chiếu Tam cúc chơi thử: bạn ngồi ghế 0 (phía dưới), 3 bot ngồi phải / trên / trái.
    /// Chạm lá để chọn, rồi bấm Đánh / Úp / Chưng. Cuối ván hiện sổ điểm "ai trả ai".
    /// </summary>
    public sealed class TamCucController : MonoBehaviour
    {
        private const int Me = 0;
        private const float TrickPause = 1.3f;
        private const float BotDelay = 0.55f;
        private static readonly Rect PanelRect = new Rect(10, 10, 300, 360);
        private static readonly Vector3[] SeatDir = { new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(-1, 0, 0) };
        private static readonly string[] SeatName = { "Bạn", "Bot phải", "Bot trên", "Bot trái" };


        private sealed class TablePlay
        {
            public int Seat;
            public bool FaceDown;
            public int Count;
            public IReadOnlyList<Card>? Cards;
            public bool Chung;
        }


        private TamCucGame _game = null!;
        private readonly ITamCucBot[] _bots = new ITamCucBot[4];
        private BotLevel _level;
        private Camera _cam = null!;
        private Transform _handRoot = null!, _tableRoot = null!, _seatRoot = null!;
        private readonly Dictionary<GameObject, int> _cardByObject = new Dictionary<GameObject, int>();
        private readonly HashSet<int> _selected = new HashSet<int>();
        private readonly List<TablePlay> _table = new List<TablePlay>();
        private int _nextEvent;
        private float _clearAt = -1f;
        private float _lastActionAt;
        private int _trickWinner = -1;
        private Task<PlayOption>? _botTask;
        private int _botSeat;
        private TamCucScoreSheet? _sheet;
        private readonly int[] _session = new int[4];
        private int _gamesPlayed;
        private string _message = "";
        private IReadOnlyList<PlayOption>? _legal;
        private IReadOnlyList<PlayOption> Legal => _legal ??= _game.GetLegalPlays(Me);
        private ulong _seed = (ulong)System.DateTime.Now.Ticks;

        private void Start()
        {
            _cam = Visuals.EnsureCameraAndLight();
            _cam.transform.position = new Vector3(0, 9.5f, -8.8f);
            _cam.transform.rotation = Quaternion.Euler(54f, 0, 0);
            _cam.fieldOfView = 50f;
            var app = Visuals.FindAny<AppController>();
            _level = app != null ? app.Level : BotLevel.Medium;

            Visuals.Prim(PrimitiveType.Cube, "Chiếu", transform, new Vector3(0, -0.05f, 0), new Vector3(9.5f, 0.1f, 9.5f), Visuals.Mat);
            Visuals.Prim(PrimitiveType.Cube, "Sàn", transform, new Vector3(0, -0.15f, 0), new Vector3(14f, 0.1f, 14f), Visuals.DarkWood);
            _handRoot = Child("Bài trên tay");
            _tableRoot = Child("Bài trên chiếu");
            _seatRoot = Child("Các ghế");
            NewGame();
        }

        private Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        private void NewGame()
        {
            _seed = _seed * 6364136223846793005UL + 1442695040888963407UL;
            int leader = _gamesPlayed % 4;
            _game = TamCucGame.Deal(RuleSet.Standard, _seed, leader, MatchMode.Solo);
            for (int s = 1; s < 4; s++) _bots[s] = TamCucBots.Create(_level, _seed + (ulong)s);
            _nextEvent = 0;
            _table.Clear();
            _selected.Clear();
            _clearAt = -1f;
            _botTask = null;
            _sheet = null;
            _legal = null;
            _message = "";
            _lastActionAt = Time.time;
            ConsumeEvents();
            RebuildAll();
        }

        // ---------------- Vòng lặp ----------------

        private void Update()
        {
            ConsumeEvents();

            if (_clearAt > 0 && Time.time >= _clearAt)
            {
                _clearAt = -1f;
                _table.Clear();
                _trickWinner = -1;
                RebuildAll();
            }
            if (_clearAt > 0 || _game.Phase != GamePhase.Playing) return;

            int toAct = _game.ToAct;
            if (toAct != Me)
            {
                if (_botTask == null && Time.time - _lastActionAt >= BotDelay)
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
                        Play(_botSeat, task.Result);
                    else if (task.Exception != null) Debug.LogException(task.Exception);
                }
                return;
            }

            if (Input.GetMouseButtonDown(0) && !Gui.PointerOver(PanelRect, Input.mousePosition))
            {
                var ray = _cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit) && _cardByObject.TryGetValue(hit.collider.gameObject, out int id))
                {
                    if (!_selected.Remove(id)) _selected.Add(id);
                    RebuildHand();
                }
            }
        }

        private void Play(int seat, PlayOption option)
        {
            _game.Play(seat, option.Cards, option.FaceDown, option.CallChung);
            _lastActionAt = Time.time;
            if (seat == Me) _selected.Clear();
            ConsumeEvents();
        }

        /// <summary>Đọc sự kiện mới (đã che theo góc nhìn ghế 0) để cập nhật hình.</summary>
        private void ConsumeEvents()
        {
            bool changed = false;
            foreach (var e in _game.GetEventsFor(Me, _nextEvent).ToList())
            {
                _nextEvent = e.Sequence + 1;
                changed = true;
                switch (e)
                {
                    case CardsPlayedEvent p:
                        _table.Add(new TablePlay { Seat = p.Seat, FaceDown = p.FaceDown, Count = p.CardCount, Cards = p.Cards, Chung = p.CalledChung });
                        if (p.CalledChung) _message = SeatName[p.Seat] + " gọi CHƯNG " + p.Combo!.DisplayName + "!";
                        break;
                    case TrickWonEvent w:
                        _trickWinner = w.WinnerSeat;
                        _clearAt = Time.time + TrickPause;
                        if (!w.IsLastTrick) _message = SeatName[w.WinnerSeat] + " ăn lượt " + (w.TrickIndex + 1) + " (" + w.WinningCombo.DisplayName + ")";
                        break;
                    case GameEndedEvent end:
                        _sheet = TamCucScoring.Score(end.Result, _game.Rules);
                        for (int s = 0; s < 4; s++) _session[s] += _sheet.Totals[s];
                        _gamesPlayed++;
                        break;
                }
            }
            if (changed)
            {
                _legal = null;
                RebuildAll();
            }
        }

        // ---------------- Dựng hình ----------------

        private void RebuildAll()
        {
            RebuildHand();
            RebuildTable();
            RebuildSeats();
        }

        private static void Clear(Transform root)
        {
            foreach (Transform c in root) Destroy(c.gameObject);
        }

        private GameObject MakeCard(Transform parent, Card? card, Vector3 position, float yaw, bool clickable = false)
        {
            bool faceUp = card.HasValue;
            var go = Visuals.Prim(PrimitiveType.Cube, faceUp ? card!.Value.DisplayName : "Lá úp", parent, position,
                new Vector3(0.7f, 0.04f, 1.0f), faceUp ? Visuals.Paper : new Color(0.2f, 0.35f, 0.25f), keepCollider: clickable);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (faceUp)
            {
                var c = card!.Value;
                var color = c.Color == CardColor.Red ? Visuals.Cinnabar : Visuals.Ink;
                var label = Visuals.Label(go.transform, Card.RankName(c.Rank), new Vector3(0, 0.6f, 0.12f), 0.05f, color);
                label.transform.localScale = new Vector3(1f / 0.7f, 1f, 1f); // bù tỉ lệ ngang của lá bài
                Visuals.Prim(PrimitiveType.Cube, "Viền màu", go.transform, new Vector3(0, 0.55f, -0.33f), new Vector3(0.8f, 0.2f, 0.12f), color);
            }
            return go;
        }

        private void RebuildHand()
        {
            Clear(_handRoot);
            _cardByObject.Clear();
            var hand = _game.GetView(Me).Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                var c = hand[i];
                float x = (i - (hand.Count - 1) / 2f) * 0.85f;
                bool sel = _selected.Contains(c.Id);
                var go = MakeCard(_handRoot, c, new Vector3(x, sel ? 0.25f : 0.05f, sel ? -3.9f : -4.3f), 0f, clickable: true);
                _cardByObject[go] = c.Id;
            }
        }

        private void RebuildTable()
        {
            Clear(_tableRoot);
            foreach (var p in _table)
            {
                var dir = SeatDir[p.Seat];
                var side = new Vector3(dir.z, 0, -dir.x);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                for (int i = 0; i < p.Count; i++)
                {
                    var pos = dir * 1.5f + side * ((i - (p.Count - 1) / 2f) * 0.8f) + Vector3.up * 0.03f;
                    Card? card = !p.FaceDown && p.Cards != null ? p.Cards[i] : (Card?)null;
                    var go = MakeCard(_tableRoot, card, pos, yaw + 180f);
                    if (p.Seat == _trickWinner && !p.FaceDown)
                        Visuals.Prim(PrimitiveType.Cube, "Thắng lượt", go.transform, new Vector3(0, -0.6f, 0), new Vector3(1.12f, 0.5f, 1.08f), new Color(1f, 0.8f, 0.2f));
                }
            }
        }

        private void RebuildSeats()
        {
            Clear(_seatRoot);
            var view = _game.GetView(Me);
            for (int s = 1; s < 4; s++)
            {
                var dir = SeatDir[s];
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                for (int i = 0; i < view.HandCounts[s]; i++)
                    MakeCard(_seatRoot, null, dir * 3.6f + Vector3.up * (0.05f * i), yaw);
                string text = SeatName[s] + (view.ToAct == s && view.Phase == GamePhase.Playing ? "  ◀" : "") +
                              "\n" + view.HandCounts[s] + " lá · " + view.TricksWon[s] + " lượt";
                Visuals.Label(_seatRoot, text, dir * 3.6f + new Vector3(0, 0.4f, -0.9f), 0.04f, Color.white);
            }
        }

        // ---------------- Giao diện ----------------

        private List<Card> SelectedCards() => _game.GetHand(Me).Where(c => _selected.Contains(c.Id)).ToList();

        private PlayOption? FindOption(bool faceDown, bool chung)
        {
            if (_game.Phase != GamePhase.Playing || _game.ToAct != Me || _selected.Count == 0) return null;
            string sig = TamCucHeuristics.Signature(SelectedCards());
            return Legal.FirstOrDefault(o =>
                o.FaceDown == faceDown && o.CallChung == chung && TamCucHeuristics.Signature(o.Cards) == sig);
        }

        private void PlaySelected(bool faceDown, bool chung)
        {
            var option = FindOption(faceDown, chung);
            if (option == null) return;
            // Lựa chọn hợp lệ đã gộp theo mặt bài: ra đúng những lá người chơi đã chọn.
            var exact = new PlayOption(SelectedCards(), option.FaceDown, option.Combo, option.CallChung);
            Play(Me, exact);
        }

        private void OnGUI()
        {
            Gui.Begin();
            GUILayout.BeginArea(PanelRect, GUI.skin.box);
            GUILayout.Label("TAM CÚC · bot " + _level);
            var view = _game.GetView(Me);
            if (_game.Phase == GamePhase.Playing)
            {
                if (_clearAt > 0) GUILayout.Label("...");
                else if (view.ToAct == Me)
                    GUILayout.Label(view.CurrentTrick.Count == 0 ? "Lượt bạn DẪN: chọn một bộ" : "Lượt bạn: ra " + _game.RequiredCount + " lá (chặn hoặc úp)");
                else GUILayout.Label(SeatName[view.ToAct] + " đang nghĩ...");
            }
            GUILayout.Label("Bạn: " + view.TricksWon[Me] + " lượt");
            GUILayout.Label(_message);

            var play = FindOption(false, false);
            var hide = FindOption(true, false);
            var chung = FindOption(false, true);
            GUILayout.BeginHorizontal();
            GUI.enabled = play != null;
            if (GUILayout.Button("Đánh", GUILayout.Height(44))) PlaySelected(false, false);
            GUI.enabled = hide != null;
            if (GUILayout.Button("Úp", GUILayout.Height(44))) PlaySelected(true, false);
            GUI.enabled = chung != null;
            if (GUILayout.Button("Chưng!", GUILayout.Height(44))) PlaySelected(false, true);
            GUILayout.EndHorizontal();

            GUI.enabled = _game.Phase == GamePhase.Playing && _game.ToAct == Me && _clearAt < 0;
            if (GUILayout.Button("Gợi ý", GUILayout.Height(40)))
            {
                var hint = TamCucBots.Hint(_game, Me);
                _selected.Clear();
                foreach (var c in hint.Cards) _selected.Add(c.Id);
                _message = "Gợi ý: " + hint;
                RebuildHand();
            }
            GUI.enabled = true;
            if (GUILayout.Button("Về menu", GUILayout.Height(40)))
            {
                var app = Visuals.FindAny<AppController>();
                if (app != null) app.BackToMenu();
            }
            GUILayout.EndArea();

            if (_sheet != null && _clearAt < 0) DrawScoreSheet(_sheet);
        }

        private void DrawScoreSheet(TamCucScoreSheet sheet)
        {
            float w = 520f, h = 460f;
            float cx = Screen.width / Gui.Scale / 2f, cy = Screen.height / Gui.Scale / 2f;
            GUILayout.BeginArea(new Rect(cx - w / 2, cy - h / 2, w, h), GUI.skin.box);
            GUILayout.Label("KẾT THÚC VÁN " + _gamesPlayed);
            var result = _game.Result!;
            if (result.Chung != null)
                GUILayout.Label(SeatName[result.Chung.CallerSeat] + " chưng " + result.Chung.Combo.DisplayName +
                                (result.Chung.Succeeded ? ": THÀNH CÔNG" : ": bị " + SeatName[result.Chung.BeatenBySeat] + " đè"));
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
            GUILayout.Label("  (cộng điểm chênh lệch số lượt giữa từng cặp)");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Ván mới", GUILayout.Height(48))) NewGame();
            GUILayout.EndArea();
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
