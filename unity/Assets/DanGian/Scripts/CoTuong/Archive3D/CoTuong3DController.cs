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
    /// BẢN 3D, LƯU LẠI ĐỂ THIẾT KẾ (không dùng trong sản phẩm: <see cref="Product.Use3D"/> = false).
    /// Bản phát hành chơi bàn 2D ở <see cref="CoTuongController"/>.
    /// Bàn cờ tướng chơi thử: người cầm Đỏ, bot cầm Đen. Chạm quân để chọn, chạm ô sáng để đi.
    /// Bot nghĩ trên luồng nền nên không làm đứng game. Chỉ có bàn cờ (ảnh theo bộ quân đang dùng) trên nền trơn;
    /// không có Hồi nước (người chơi yêu cầu bỏ). Bảng bên trái tính ở <see cref="UiLayout.CoTuongHud"/>.
    /// </summary>
    public sealed class CoTuong3DController : MonoBehaviour
    {
        private const Side Human = Side.Red;
        /// <summary>Nền trơn quanh bàn cờ: màu giấy dó ngả xám, dịu mắt.</summary>
        private static readonly Color Backdrop = new Color32(214, 208, 192, 255);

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
        private MatchReady? _ready;

        // Hiệu ứng trượt quân của nước vừa đi.
        private GameObject? _tweenObj;
        private Vector3 _tweenFrom, _tweenTo;
        private float _tweenT = 1f;
        private float _tweenArc = 0.4f;

        private void Start()
        {
            _cam = Visuals.EnsureCameraAndLight();
            PlayerProfile.Instance.PieceSkinChanged += OnPieceSkinChanged;
            var app = Visuals.FindAny<AppController>();
            _bot = CoTuongBots.Create(app != null ? app.Level : BotLevel.Medium, (ulong)System.DateTime.Now.Ticks);
            BuildBoard();
            _piecesRoot = new GameObject("Quân").transform;
            _piecesRoot.SetParent(transform, false);
            _markersRoot = new GameObject("Đánh dấu").transform;
            _markersRoot.SetParent(transform, false);
            NewGame();
            UpdateCamera();
            AudioDirector.Instance.PlayMusic(MusicTrack.CoTuongBattle);
        }

        private void OnDestroy()
        {
            _botCts?.Cancel();
            PlayerProfile.Instance.PieceSkinChanged -= OnPieceSkinChanged;
        }

        private void OnPieceSkinChanged()
        {
            BuildBoard();
            Sync(null);
        }

        /// <summary>Toạ độ giao điểm; giữa hàng 4 và 5 có thêm khoảng cho dòng sông.</summary>
        public static Vector3 SquareToWorld(int sq) => new Vector3(Square.File(sq) - 4f, 0f, BoardGeometry.RankZ(Square.Rank(sq)));

        private static int WorldToSquare(Vector3 p)
        {
            int f = Mathf.RoundToInt(p.x + 4f), r = BoardGeometry.ZToRank(p.z);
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
            // Đầu ván: tối đa 60 giây chọn bộ quân, cả hai bên sẵn sàng là đi luôn; sau đó khoá đến hết ván.
            _ready = new MatchReady(SkinGame.CoTuong, "Sẵn sàng ván cờ · chọn bộ quân", "Bot Đen");
        }

        // ---------------- Dựng bàn ----------------

        private Transform? _boardRoot;
        private static readonly Color Ink = new Color32(70, 52, 36, 255);

        /// <summary>Dựng bàn cờ: ảnh bàn của bộ quân đang dùng; thiếu ảnh thì kẻ vạch trên tấm giấy.</summary>
        private void BuildBoard()
        {
            if (_boardRoot != null) Destroy(_boardRoot.gameObject);
            _boardRoot = new GameObject("Bàn cờ").transform;
            _boardRoot.SetParent(transform, false);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Backdrop;
            var board = _boardRoot;
            if (BuildSkinBoard(board)) return;
            float zEdge = BoardGeometry.RankZ(0) - 0.7f;
            Visuals.Prim(PrimitiveType.Cube, "Tấm giấy", board, new Vector3(0, -0.05f, 0), new Vector3(9.4f, 0.1f, -zEdge * 2f), new Color32(236, 222, 190, 255));
            const float t = 0.035f, y = 0.005f;
            for (int r = 0; r < 10; r++)
                Visuals.Prim(PrimitiveType.Cube, "Hàng", board, new Vector3(0, y, BoardGeometry.RankZ(r)), new Vector3(8f + t, 0.01f, t), Ink);
            float z0 = BoardGeometry.RankZ(0), z4 = BoardGeometry.RankZ(4), z5 = BoardGeometry.RankZ(5), z9 = BoardGeometry.RankZ(9);
            for (int f = 0; f < 9; f++)
            {
                Visuals.Prim(PrimitiveType.Cube, "Cột", board, new Vector3(f - 4f, y, (z0 + z4) / 2), new Vector3(t, 0.01f, z4 - z0), Ink);
                Visuals.Prim(PrimitiveType.Cube, "Cột", board, new Vector3(f - 4f, y, (z5 + z9) / 2), new Vector3(t, 0.01f, z9 - z5), Ink);
            }
            Visuals.Prim(PrimitiveType.Cube, "Biên", board, new Vector3(-4f, y, 0), new Vector3(t, 0.01f, z5 - z4), Ink);
            Visuals.Prim(PrimitiveType.Cube, "Biên", board, new Vector3(4f, y, 0), new Vector3(t, 0.01f, z5 - z4), Ink);
            foreach (float cz in new[] { BoardGeometry.RankZ(1), BoardGeometry.RankZ(8) })
                foreach (float angle in new[] { 45f, -45f })
                {
                    var d = Visuals.Prim(PrimitiveType.Cube, "Chéo cung", board, new Vector3(0, y, cz), new Vector3(t, 0.01f, 2.83f), Ink);
                    d.transform.localRotation = Quaternion.Euler(0, angle, 0);
                }
        }

        /// <summary>
        /// Bàn phẳng theo ảnh của bộ quân, đặt trên một tấm đế mỏng (chỉ dày vài li, không có bàn hay cảnh quanh).
        /// Ảnh có dải sông hẹp hơn khoảng sông của bàn 3D
        /// (<see cref="BoardGeometry.RiverGap"/>), nên cắt làm hai nửa khớp đúng giao điểm, giữa kéo giãn dải sông.
        /// </summary>
        private bool BuildSkinBoard(Transform board)
        {
            var tex = PieceSkins.Board;
            if (tex == null) return false;
            const float pxPerUnit = 100f;
            float halfW = PieceSkins.BoardW / pxPerUnit / 2f;                     // 5
            float outer = (PieceSkins.BoardH - 1000f) / pxPerUnit;                // lề ngoài hàng 0 / hàng 9
            float zNear = BoardGeometry.RankZ(0) - outer, zRiver = BoardGeometry.RankZ(4) + 0.5f;
            Visuals.Prim(PrimitiveType.Cube, "Đế", board, new Vector3(0, -0.04f, 0), new Vector3(halfW * 2f + 0.16f, 0.08f, -zNear * 2f + 0.16f), new Color32(120, 92, 66, 255));
            // Nửa dưới (hàng 0-4): ảnh từ đáy đến giữa dải sông; nửa trên đối xứng; giữa là dải sông giãn ra.
            float vMid = 0.5f, vBand = 5f / PieceSkins.BoardH;
            BoardQuad(board, tex, zNear, zRiver, 0f, vMid);
            BoardQuad(board, tex, -zRiver, -zNear, vMid, 1f);
            BoardQuad(board, tex, zRiver, -zRiver, vMid - vBand, vMid + vBand);
            return true;

            void BoardQuad(Transform parent, Texture2D t, float z0, float z1, float v0, float v1)
            {
                var q = Visuals.Prim(PrimitiveType.Quad, "Bàn cờ", parent, new Vector3(0, 0.001f, (z0 + z1) / 2f), new Vector3(halfW * 2f, z1 - z0, 1f), Color.white);
                q.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var m = q.GetComponent<Renderer>().material;
                m.mainTexture = t;
                m.mainTextureOffset = new Vector2(0f, v0);
                m.mainTextureScale = new Vector2(1f, v1 - v0);
            }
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
            // Có model 3D thật thì dùng: Resources/DanGian/CoTuong/Pieces/<loại>_<bên> (ví dụ chariot_red).
            var prefab = Resources.Load<GameObject>("DanGian/CoTuong/Pieces/" + p.Type.ToString().ToLowerInvariant() + "_" + (p.Side == Side.Red ? "red" : "black"));
            if (prefab != null)
            {
                var inst = Instantiate(prefab, _piecesRoot);
                inst.transform.localPosition = at + Vector3.up * 0.12f;
                if (p.Side == Side.Black) inst.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                return inst;
            }
            var atlas = PieceSkins.Pieces;
            if (atlas != null)
            {
                // Quân theo skin: thân trụ màu viền, mặt là đĩa tròn lấy từ tấm ghép.
                var body = Visuals.Prim(PrimitiveType.Cylinder, p.DisplayName, _piecesRoot, at + Vector3.up * 0.12f, new Vector3(0.88f, 0.1f, 0.88f), PieceSkins.Rim(p.Side));
                PieceSkins.AddFace(body.transform, atlas, p.Type, p.Side);
                return body;
            }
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
            if (_ready != null)
            {
                _ready.Tick();
                if (!_ready.Started) return; // chưa vào ván: không cho đi quân, bot chưa nghĩ
            }
            if (_tweenT < 1f && _tweenObj != null)
            {
                _tweenT = Mathf.Min(1f, _tweenT + Time.deltaTime / (_tweenArc > 1f ? 0.45f : 0.25f));
                float e = 1f - (1f - _tweenT) * (1f - _tweenT);
                _tweenObj.transform.localPosition = Vector3.Lerp(_tweenFrom, _tweenTo, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * _tweenArc;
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

            if (_hintTask == null && Input.GetMouseButtonDown(0) && !Gui.PointerOver(Gui.R(UiLayout.CoTuongHud(Gui.Width, Gui.Height).Panel), Input.mousePosition)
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
            if (_selected >= 0) AudioDirector.Instance.Play(SoundCue.UiClick);
            RefreshMarkers(null);
            if (_selected >= 0 && _pieces.TryGetValue(_selected, out var go))
                go.transform.localPosition = SquareToWorld(_selected) + Vector3.up * 0.3f;
        }

        private void ApplyMove(Move move)
        {
            var before = _game.Position; // bản sao
            var captured = before[move.To];
            // Quân bị ăn không biến mất ngay: bị đánh văng ra khi quân tấn công tới nơi.
            if (!captured.IsNone && _pieces.TryGetValue(move.To, out var victim))
            {
                _pieces.Remove(move.To);
                KnockOut.Apply(victim, SquareToWorld(move.From), 0.2f);
            }
            bool crossing = CoTuongCues.CrossesRiver(before[move.From].Side, move); // qua sông: quân nảy cao hơn
            _game.MakeMove(move);
            AudioDirector.Instance.Play(CoTuongCues.ForMove(before, move, Human, _game.Status), 0.18f);
            _selected = -1;
            _hint = null;
            Sync(move);
            _tweenArc = crossing ? 1.4f : 0.4f;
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

        private static GUIStyle? _title, _statusStyle;
        private static GUIStyle TitleStyle => _title ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = 30, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = FolkUi.Than } }, FolkUi.DisplayFont);
        private static GUIStyle StatusStyle => _statusStyle ??= FolkUi.WithFont(new GUIStyle(FolkUi.Skin.label)
            { fontSize = 18, alignment = TextAnchor.UpperLeft, wordWrap = true }, FolkUi.BoldFont);

        private void OnGUI()
        {
            Gui.Begin();
            if (_ready != null && !_ready.Started)
            {
                if (_ready.OnGUI()) LeaveToMenu();
                return;
            }
            var p = UiLayout.CoTuongHud(Gui.Width, Gui.Height);
            GUI.Box(Gui.R(p.Panel), GUIContent.none);
            GUI.Label(Gui.R(p.Title), "Cờ tướng", TitleStyle);
            var st = new GUIStyle(StatusStyle) { normal = { textColor = _game.IsInCheck && _game.Status == GameStatus.Ongoing ? FolkUi.Son : FolkUi.Cham } };
            GUI.Label(Gui.R(p.Status), _status, st);
            if (GUI.Button(Gui.R(p.NewGame), "Ván mới")) NewGame();
            GUI.enabled = _game.Status == GameStatus.Ongoing && _game.SideToMove == Human && _hintTask == null;
            if (GUI.Button(Gui.R(p.Hint), _hintTask == null ? "Gợi ý" : "Đang nghĩ...", FolkUi.Secondary))
            {
                var game = _game;
                _hintTask = Task.Run(() => CoTuongBots.Hint(game));
            }
            GUI.enabled = true;
            if (GUI.Button(Gui.R(p.View), _topDown ? "Góc nhìn 3D" : "Nhìn từ trên", FolkUi.Secondary))
            {
                _topDown = !_topDown;
                UpdateCamera();
            }
            if (FolkUi.Back(Gui.R(p.Back), "Về menu")) LeaveToMenu();
        }

        private static void LeaveToMenu()
        {
            var app = Visuals.FindAny<AppController>();
            if (app != null) app.BackToMenu();
        }
    }
}
