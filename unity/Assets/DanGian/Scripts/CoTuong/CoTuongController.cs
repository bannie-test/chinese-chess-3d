#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DanGian.Core;
using DanGian.CoTuong;
using DanGian.CoTuong.Bots;
using UnityEngine;

namespace DanGian.Game
{
    /// <summary>
    /// Bàn cờ tướng chơi thử: người cầm Đỏ, bot cầm Đen. Chạm quân để chọn, chạm ô sáng để đi.
    /// Bot nghĩ trên luồng nền nên không làm đứng game.
    /// </summary>
    public sealed class CoTuongController : MonoBehaviour
    {
        private const Side Human = Side.Red;
        private static readonly Rect PanelRect = new Rect(10, 10, 270, 330);

        private CoTuongGame _game = null!;
        private CoTuongBot _bot = null!;
        private Camera _cam = null!;
        private Transform _piecesRoot = null!;
        private Transform _markersRoot = null!;
        private readonly Dictionary<int, GameObject> _pieces = new Dictionary<int, GameObject>();
        private int _selected = -1;
        private Task<Move>? _botTask;
        private CancellationTokenSource? _botCts;
        private Move? _hint;
        private Task<Move>? _hintTask;
        private bool _topDown;
        private string _status = "";

        // Hiệu ứng trượt quân của nước vừa đi.
        private GameObject? _tweenObj;
        private Vector3 _tweenFrom, _tweenTo;
        private float _tweenT = 1f;

        private void Start()
        {
            _cam = Visuals.EnsureCameraAndLight();
            var app = Visuals.FindAny<AppController>();
            _bot = CoTuongBots.Create(app != null ? app.Level : BotLevel.Medium, (ulong)System.DateTime.Now.Ticks);
            BuildBoard();
            _piecesRoot = new GameObject("Quân").transform;
            _piecesRoot.SetParent(transform, false);
            _markersRoot = new GameObject("Đánh dấu").transform;
            _markersRoot.SetParent(transform, false);
            NewGame();
            UpdateCamera();
        }

        private void OnDestroy() => _botCts?.Cancel();

        public static Vector3 SquareToWorld(int sq) => new Vector3(Square.File(sq) - 4f, 0f, Square.Rank(sq) - 4.5f);

        private static int WorldToSquare(Vector3 p)
        {
            int f = Mathf.RoundToInt(p.x + 4f), r = Mathf.RoundToInt(p.z + 4.5f);
            return Square.OnBoard(f, r) ? Square.Of(f, r) : -1;
        }

        private void NewGame()
        {
            _botCts?.Cancel();
            _botTask = null;
            _hintTask = null;
            _game = new CoTuongGame(mode: MatchMode.Solo);
            _selected = -1;
            _hint = null;
            Sync(null);
        }

        // ---------------- Dựng bàn ----------------

        private void BuildBoard()
        {
            var board = new GameObject("Bàn cờ").transform;
            board.SetParent(transform, false);
            Visuals.Prim(PrimitiveType.Cube, "Mặt bàn", board, new Vector3(0, -0.06f, 0), new Vector3(9.6f, 0.1f, 10.6f), Visuals.Wood);
            Visuals.Prim(PrimitiveType.Cube, "Khung", board, new Vector3(0, -0.12f, 0), new Vector3(10.2f, 0.1f, 11.2f), Visuals.DarkWood);
            const float t = 0.03f, y = 0.0f;
            for (int r = 0; r < 10; r++)
                Visuals.Prim(PrimitiveType.Cube, "Hàng", board, new Vector3(0, y, r - 4.5f), new Vector3(8f + t, 0.01f, t), Visuals.Ink);
            for (int f = 0; f < 9; f++)
            {
                if (f == 0 || f == 8)
                    Visuals.Prim(PrimitiveType.Cube, "Cột", board, new Vector3(f - 4f, y, 0), new Vector3(t, 0.01f, 9f), Visuals.Ink);
                else
                {
                    Visuals.Prim(PrimitiveType.Cube, "Cột", board, new Vector3(f - 4f, y, -2.5f), new Vector3(t, 0.01f, 4f), Visuals.Ink);
                    Visuals.Prim(PrimitiveType.Cube, "Cột", board, new Vector3(f - 4f, y, 2.5f), new Vector3(t, 0.01f, 4f), Visuals.Ink);
                }
            }
            foreach (float cz in new[] { -3.5f, 3.5f })
                foreach (float angle in new[] { 45f, -45f })
                {
                    var d = Visuals.Prim(PrimitiveType.Cube, "Chéo cung", board, new Vector3(0, y, cz), new Vector3(t, 0.01f, 2.83f), Visuals.Ink);
                    d.transform.localRotation = Quaternion.Euler(0, angle, 0);
                }
            Visuals.Label(board, "SỞ HÀ          HÁN GIỚI", new Vector3(0, 0.02f, 0), 0.06f, Visuals.Ink);
        }

        // ---------------- Đồng bộ hình với trạng thái ván ----------------

        private void Sync(Move? lastMove)
        {
            foreach (var go in _pieces.Values) Destroy(go);
            _pieces.Clear();
            var pos = _game.Position;
            for (int sq = 0; sq < Square.Count; sq++)
            {
                var p = pos[sq];
                if (p.IsNone) continue;
                _pieces[sq] = MakePiece(p, SquareToWorld(sq));
            }
            if (lastMove.HasValue && _pieces.TryGetValue(lastMove.Value.To, out var moved))
            {
                _tweenObj = moved;
                _tweenFrom = SquareToWorld(lastMove.Value.From) + Vector3.up * 0.12f;
                _tweenTo = SquareToWorld(lastMove.Value.To) + Vector3.up * 0.12f;
                _tweenT = 0f;
            }
            RefreshMarkers(lastMove);
            UpdateStatus();
        }

        private GameObject MakePiece(Piece p, Vector3 at)
        {
            var go = Visuals.Prim(PrimitiveType.Cylinder, p.DisplayName, _piecesRoot, at + Vector3.up * 0.12f, new Vector3(0.82f, 0.1f, 0.82f), Visuals.Paper);
            Visuals.Prim(PrimitiveType.Cylinder, "Viền", go.transform, new Vector3(0, -0.2f, 0), new Vector3(1.06f, 0.6f, 1.06f),
                p.Side == Side.Red ? Visuals.Cinnabar : Visuals.Ink);
            string name = p.DisplayName.Split(' ')[0];
            Visuals.Label(go.transform, name, new Vector3(0, 1.05f, 0), 0.045f, p.Side == Side.Red ? Visuals.Cinnabar : Visuals.Ink);
            return go;
        }

        private void RefreshMarkers(Move? lastMove)
        {
            foreach (Transform c in _markersRoot) Destroy(c.gameObject);
            void Marker(int sq, Color color, float size) =>
                Visuals.Prim(PrimitiveType.Cylinder, "Ô", _markersRoot, SquareToWorld(sq) + Vector3.up * 0.02f, new Vector3(size, 0.01f, size), color);

            if (lastMove.HasValue)
            {
                Marker(lastMove.Value.From, new Color(0.3f, 0.5f, 0.9f), 0.35f);
            }
            if (_selected >= 0)
                foreach (var m in _game.LegalMovesFrom(_selected))
                    Marker(m.To, new Color(0.2f, 0.75f, 0.3f), _game.Position[m.To].IsNone ? 0.3f : 1.0f);
            if (_hint.HasValue)
            {
                Marker(_hint.Value.From, new Color(1f, 0.8f, 0.1f), 0.95f);
                Marker(_hint.Value.To, new Color(1f, 0.8f, 0.1f), 0.5f);
            }
        }

        private void UpdateStatus()
        {
            switch (_game.Status)
            {
                case GameStatus.RedWins: _status = "Bạn thắng! (" + ReasonText(_game.EndReason) + ")"; break;
                case GameStatus.BlackWins: _status = "Bot thắng. (" + ReasonText(_game.EndReason) + ")"; break;
                case GameStatus.Draw: _status = "Hoà. (" + ReasonText(_game.EndReason) + ")"; break;
                default:
                    _status = (_game.SideToMove == Human ? "Lượt bạn (Đỏ)" : "Bot đang nghĩ...") + (_game.IsInCheck ? " — CHIẾU TƯỚNG!" : "");
                    break;
            }
        }

        private static string ReasonText(EndReason r)
        {
            switch (r)
            {
                case EndReason.Checkmate: return "chiếu bí";
                case EndReason.NoLegalMoves: return "hết nước đi";
                case EndReason.PerpetualCheck: return "chiếu dai";
                case EndReason.Repetition: return "lặp nước";
                case EndReason.MoveLimit: return "quá số nước";
                case EndReason.Resignation: return "xin thua";
                default: return r.ToString();
            }
        }

        // ---------------- Vòng lặp ----------------

        private void Update()
        {
            if (_tweenT < 1f && _tweenObj != null)
            {
                _tweenT = Mathf.Min(1f, _tweenT + Time.deltaTime / 0.25f);
                float e = 1f - (1f - _tweenT) * (1f - _tweenT);
                _tweenObj.transform.localPosition = Vector3.Lerp(_tweenFrom, _tweenTo, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.4f;
            }

            if (_hintTask != null && _hintTask.IsCompleted)
            {
                if (_hintTask.Status == TaskStatus.RanToCompletion && _game.SideToMove == Human) _hint = _hintTask.Result;
                _hintTask = null;
                RefreshMarkers(null);
            }

            if (_game.Status != GameStatus.Ongoing) return;

            if (_game.SideToMove != Human)
            {
                if (_botTask == null)
                {
                    var pos = _game.Position;
                    var history = _game.RecentPositionHashes;
                    _botCts = new CancellationTokenSource();
                    var ct = _botCts.Token;
                    var bot = _bot;
                    _botTask = Task.Run(() => bot.Think(pos, history, ct).BestMove);
                }
                else if (_botTask.IsCompleted)
                {
                    var task = _botTask;
                    _botTask = null;
                    if (task.Status == TaskStatus.RanToCompletion && !_botCts!.IsCancellationRequested) ApplyMove(task.Result);
                }
                return;
            }

            if (Input.GetMouseButtonDown(0) && !Gui.PointerOver(PanelRect, Input.mousePosition)
                && Visuals.PointerOnTable(_cam, Input.mousePosition, out var point))
                OnBoardClick(WorldToSquare(point));
        }

        private void OnBoardClick(int sq)
        {
            if (sq < 0) return;
            var piece = _game.Position[sq];
            if (_selected >= 0)
            {
                var move = _game.LegalMovesFrom(_selected).FirstOrDefault(m => m.To == sq);
                if (move.From == _selected && move.To == sq)
                {
                    ApplyMove(move);
                    return;
                }
            }
            _selected = !piece.IsNone && piece.Side == Human ? sq : -1;
            RefreshMarkers(null);
            if (_selected >= 0 && _pieces.TryGetValue(_selected, out var go))
                go.transform.localPosition = SquareToWorld(_selected) + Vector3.up * 0.3f;
        }

        private void ApplyMove(Move move)
        {
            var captured = _game.Position[move.To];
            _game.MakeMove(move);
            _selected = -1;
            _hint = null;
            Sync(move);
            if (!captured.IsNone) Debug.Log("Ăn " + captured.DisplayName); // chỗ gắn animation ăn quân theo skin
        }

        // ---------------- Camera & giao diện ----------------

        private void UpdateCamera()
        {
            if (_topDown)
            {
                _cam.transform.position = new Vector3(0, 14f, 0);
                _cam.transform.rotation = Quaternion.Euler(90f, 0, 0);
            }
            else
            {
                _cam.transform.position = new Vector3(0, 10.5f, -10.5f);
                _cam.transform.rotation = Quaternion.Euler(50f, 0, 0);
            }
            _cam.fieldOfView = 50f;
        }

        private void OnGUI()
        {
            Gui.Begin();
            GUILayout.BeginArea(PanelRect, GUI.skin.box);
            GUILayout.Label("CỜ TƯỚNG");
            GUILayout.Label(_status);
            if (GUILayout.Button("Ván mới", GUILayout.Height(40))) NewGame();
            GUI.enabled = _game.Status == GameStatus.Ongoing && _game.SideToMove == Human && _game.Ply >= 2 && _hintTask == null;
            if (GUILayout.Button("Hồi nước", GUILayout.Height(40)))
            {
                _game.Undo();
                _game.Undo();
                _selected = -1;
                _hint = null;
                Sync(null);
            }
            GUI.enabled = _game.Status == GameStatus.Ongoing && _game.SideToMove == Human && _hintTask == null;
            if (GUILayout.Button(_hintTask == null ? "Gợi ý" : "Đang nghĩ...", GUILayout.Height(40)))
            {
                var game = _game;
                _hintTask = Task.Run(() => CoTuongBots.Hint(game));
            }
            GUI.enabled = true;
            if (GUILayout.Button(_topDown ? "Góc nhìn 3D" : "Nhìn từ trên", GUILayout.Height(40)))
            {
                _topDown = !_topDown;
                UpdateCamera();
            }
            if (GUILayout.Button("Về menu", GUILayout.Height(40)))
            {
                var app = Visuals.FindAny<AppController>();
                if (app != null) app.BackToMenu();
            }
            GUILayout.EndArea();
        }
    }
}
