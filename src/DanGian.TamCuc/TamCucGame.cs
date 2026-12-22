using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.Core;

namespace DanGian.TamCuc
{
    /// <summary>Một lựa chọn ra bài hợp lệ (dùng cho UI gợi ý và bot).</summary>
    public sealed class PlayOption
    {
        public IReadOnlyList<Card> Cards { get; }
        public bool FaceDown { get; }

        /// <summary>Bộ bài nếu ra ngửa; null nếu là úp bài.</summary>
        public Combo? Combo { get; }

        /// <summary>Gọi chưng với lượt ra này (chỉ khi dẫn lượt chót bằng bộ đủ điều kiện).</summary>
        public bool CallChung { get; }

        public PlayOption(IReadOnlyList<Card> cards, bool faceDown, Combo? combo, bool callChung = false)
        {
            Cards = cards;
            FaceDown = faceDown;
            Combo = combo;
            CallChung = callChung;
        }

        public override string ToString() =>
            FaceDown ? "Úp " + Cards.Count + " lá" : (CallChung ? "Chưng " : "") + Combo!.DisplayName;
    }

    /// <summary>
    /// Trạng thái và luật của một ván Tam cúc 4 người. Đây là nguồn sự thật duy nhất (chạy trên server
    /// khi đấu online). Mọi thao tác sai luật ném <see cref="RuleViolationException"/> và không đổi trạng thái.
    ///
    /// Luồng: người dẫn ra một bộ hợp lệ → lần lượt theo chiều ghế tăng dần, mỗi người ra cùng số lá:
    /// hoặc ngửa một bộ chặn được bộ mạnh nhất hiện tại, hoặc úp bất kỳ. Người giữ bộ mạnh nhất ăn cả
    /// lượt và dẫn lượt sau. Hết bài thì kết thúc.
    /// </summary>
    public sealed class TamCucGame
    {
        private sealed class TrickPlay
        {
            public int Seat;
            public Card[] Cards = new Card[0];
            public bool FaceDown;
            public Combo? Combo;
        }

        private readonly RuleSet _rules;
        private readonly ComboEvaluator _evaluator;
        private readonly IReadOnlyList<TamCucModifier> _modifiers;
        private readonly List<Card>[] _hands = new List<Card>[RuleSet.PlayerCount];
        private readonly List<Card>[] _captured = new List<Card>[RuleSet.PlayerCount];
        private readonly int[] _tricksWon = new int[RuleSet.PlayerCount];
        private readonly List<TrickPlay> _trick = new List<TrickPlay>();
        private readonly List<TamCucEvent> _events = new List<TamCucEvent>();
        private int _winningIndex = -1;
        private int _chungCaller = -1;
        private Combo? _chungCombo;

        public RuleSet Rules => _rules;
        public MatchMode Mode { get; }
        public GamePhase Phase { get; private set; }
        public int TrickIndex { get; private set; }
        public int Leader { get; private set; }
        public int ToAct { get; private set; }
        public TamCucResult? Result { get; private set; }

        /// <summary>Toàn bộ sự kiện chưa che (chỉ dùng ở server / chơi offline).</summary>
        public IReadOnlyList<TamCucEvent> Events => _events;

        /// <summary>Chia bài ngẫu nhiên tất định theo <paramref name="seed"/>.</summary>
        public static TamCucGame Deal(RuleSet rules, ulong seed, int firstLeader = 0,
            MatchMode mode = MatchMode.Casual, IReadOnlyList<TamCucModifier>? modifiers = null)
        {
            var deck = Deck.All.ToList();
            new DeterministicRng(seed).Shuffle(deck);
            var hands = new List<IReadOnlyList<Card>>();
            for (int s = 0; s < RuleSet.PlayerCount; s++)
            {
                hands.Add(deck.Skip(s * RuleSet.CardsPerPlayer).Take(RuleSet.CardsPerPlayer).ToArray());
            }
            return new TamCucGame(rules, hands, firstLeader, mode, modifiers);
        }

        /// <summary>Tạo ván với bài chia sẵn (thế bài, giải đố, test).</summary>
        public TamCucGame(RuleSet rules, IReadOnlyList<IReadOnlyList<Card>> hands, int firstLeader = 0,
            MatchMode mode = MatchMode.Casual, IReadOnlyList<TamCucModifier>? modifiers = null)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _modifiers = modifiers?.ToArray() ?? Array.Empty<TamCucModifier>();
            if (_modifiers.Count > 0 && !mode.AllowsRuleModifiers())
                throw new RuleViolationException("Chế độ " + mode + " không cho phép modifier: trận có người thật phải chạy luật gốc.");
            if (hands == null || hands.Count != RuleSet.PlayerCount)
                throw new ArgumentException("Cần đúng " + RuleSet.PlayerCount + " tay bài.", nameof(hands));
            if (firstLeader < 0 || firstLeader >= RuleSet.PlayerCount)
                throw new ArgumentOutOfRangeException(nameof(firstLeader));

            var seen = new HashSet<int>();
            for (int s = 0; s < RuleSet.PlayerCount; s++)
            {
                if (hands[s].Count != RuleSet.CardsPerPlayer)
                    throw new ArgumentException("Mỗi tay phải có " + RuleSet.CardsPerPlayer + " lá.", nameof(hands));
                foreach (var c in hands[s])
                {
                    if (Deck.Get(c.Id) != c || !c.SameFace(Deck.Get(c.Id)) || !seen.Add(c.Id))
                        throw new ArgumentException("Lá bài trùng hoặc không thuộc bộ bài: " + c, nameof(hands));
                }
                _hands[s] = hands[s].ToList();
                _captured[s] = new List<Card>();
            }

            Mode = mode;
            _evaluator = new ComboEvaluator(rules, _modifiers);
            Leader = ToAct = firstLeader;
            Phase = GamePhase.Playing;
            Emit(seq => new GameStartedEvent(seq, firstLeader, mode, rules.Name));
        }

        public IReadOnlyList<Card> GetHand(int seat) => _hands[CheckSeat(seat)].AsReadOnly();

        /// <summary>Số lá phải ra trong lượt hiện tại; 0 nếu đang chờ người dẫn.</summary>
        public int RequiredCount => _trick.Count == 0 ? 0 : _trick[0].Cards.Length;

        /// <summary>
        /// Ra bài. <paramref name="faceDown"/> = true để úp (chỉ khi theo, không được khi dẫn).
        /// Ra ngửa khi theo thì bắt buộc phải chặn được bộ mạnh nhất hiện tại.
        /// <paramref name="callChung"/> = true để gọi chưng khi dẫn lượt chót (xem <see cref="IsChungEligible"/>).
        /// </summary>
        public void Play(int seat, IReadOnlyList<Card> cards, bool faceDown = false, bool callChung = false)
        {
            CheckSeat(seat);
            if (Phase != GamePhase.Playing) throw new RuleViolationException("Ván đã kết thúc.");
            if (seat != ToAct) throw new RuleViolationException("Chưa đến lượt ghế " + seat + " (đang chờ ghế " + ToAct + ").");
            if (cards == null || cards.Count == 0) throw new RuleViolationException("Phải ra ít nhất 1 lá.");
            var played = cards.ToArray();
            if (played.Select(c => c.Id).Distinct().Count() != played.Length) throw new RuleViolationException("Lá bài bị trùng.");
            var hand = _hands[seat];
            foreach (var c in played)
            {
                if (!hand.Contains(c)) throw new RuleViolationException("Không có lá " + c + " trên tay.");
            }

            bool isLead = _trick.Count == 0;
            var ctx = new PlayContext(seat, TrickIndex, isLead);
            Combo? combo = null;
            bool nowWinning;

            if (isLead)
            {
                if (faceDown) throw new RuleViolationException("Người dẫn không được úp bài.");
                combo = _evaluator.Classify(played, ctx) ?? throw new RuleViolationException("Không phải bộ hợp lệ.");
                if (callChung)
                {
                    if (!_rules.EnableChung) throw new RuleViolationException("Luật hiện tại không có chưng.");
                    if (played.Length != hand.Count) throw new RuleViolationException("Chỉ được chưng ở lượt chót.");
                    if (!IsChungEligible(combo)) throw new RuleViolationException(combo.DisplayName + " không đủ điều kiện chưng.");
                }
                nowWinning = true;
            }
            else
            {
                if (callChung) throw new RuleViolationException("Chỉ người dẫn mới được gọi chưng.");
                if (played.Length != RequiredCount)
                    throw new RuleViolationException("Phải ra đúng " + RequiredCount + " lá.");
                var best = _trick[_winningIndex].Combo!;
                if (faceDown)
                {
                    if (_rules.MustBeatIfPossible && HasBeatingOption(seat, best))
                        throw new RuleViolationException("Luật bắt buộc chặn khi có bộ chặn được.");
                    nowWinning = false;
                }
                else
                {
                    combo = _evaluator.Classify(played, ctx);
                    if (combo == null || !_evaluator.Beats(combo, best, ctx))
                        throw new RuleViolationException("Bộ này không chặn được " + best.DisplayName + "; hãy úp bài.");
                    nowWinning = true;
                }
            }

            foreach (var c in played) hand.Remove(c);
            if (callChung)
            {
                _chungCaller = seat;
                _chungCombo = combo;
            }
            _trick.Add(new TrickPlay { Seat = seat, Cards = played, FaceDown = faceDown, Combo = combo });
            if (nowWinning) _winningIndex = _trick.Count - 1;
            Emit(seq => new CardsPlayedEvent(seq, seat, TrickIndex, faceDown, played.Length, played, combo, nowWinning, callChung));

            if (_trick.Count == RuleSet.PlayerCount) ResolveTrick();
            else ToAct = (ToAct + 1) % RuleSet.PlayerCount;
        }

        private void ResolveTrick()
        {
            var win = _trick[_winningIndex];
            var capturedCards = _trick.SelectMany(p => p.Cards).ToArray();
            _captured[win.Seat].AddRange(capturedCards);
            _tricksWon[win.Seat]++;
            bool last = _hands.All(h => h.Count == 0);
            int trickIndex = TrickIndex;
            Emit(seq => new TrickWonEvent(seq, win.Seat, trickIndex, win.Combo!, capturedCards.Length, last));

            var ctx = new TrickWonContext(win.Seat, trickIndex, win.Combo!, capturedCards);
            foreach (var m in _modifiers) m.OnTrickWon(ctx);

            _trick.Clear();
            _winningIndex = -1;
            TrickIndex++;
            Leader = ToAct = win.Seat;

            if (last) Finish(win.Seat);
        }

        private void Finish(int lastWinner)
        {
            var seats = new List<SeatResult>();
            for (int s = 0; s < RuleSet.PlayerCount; s++)
            {
                seats.Add(new SeatResult(s, _captured[s].Count, _tricksWon[s],
                    _tricksWon[s] < _rules.MinTricksToAvoidMom,
                    _tricksWon[s] - _rules.BreakEvenTricks));
            }
            ChungOutcome? chung = _chungCaller < 0 ? null
                : new ChungOutcome(_chungCaller, _chungCombo!, lastWinner == _chungCaller ? -1 : lastWinner);
            Result = new TamCucResult(seats, lastWinner, chung);
            Phase = GamePhase.Finished;
            var result = Result;
            Emit(seq => new GameEndedEvent(seq, result));
        }

        /// <summary>
        /// Các lựa chọn hợp lệ của một ghế (đã gộp các lựa chọn trùng mặt bài).
        /// Chỉ dựa vào bài trên tay ghế đó và bài ngửa trên chiếu, nên bot dùng hàm này không "nhìn trộm".
        /// </summary>
        public IReadOnlyList<PlayOption> GetLegalPlays(int seat)
        {
            CheckSeat(seat);
            var options = new List<PlayOption>();
            if (Phase != GamePhase.Playing || seat != ToAct) return options;

            var hand = _hands[seat];
            bool isLead = _trick.Count == 0;
            var ctx = new PlayContext(seat, TrickIndex, isLead);
            var seenFaces = new HashSet<string>();

            if (isLead)
            {
                foreach (var subset in Subsets(hand, 1, 5))
                {
                    var combo = _evaluator.Classify(subset, ctx);
                    if (combo != null && seenFaces.Add(FaceSignature(subset, false)))
                    {
                        options.Add(new PlayOption(subset, false, combo));
                        if (_rules.EnableChung && subset.Length == hand.Count && IsChungEligible(combo))
                            options.Add(new PlayOption(subset, false, combo, callChung: true));
                    }
                }
                return options;
            }

            int n = RequiredCount;
            var best = _trick[_winningIndex].Combo!;
            bool anyBeat = false;
            foreach (var subset in Subsets(hand, n, n))
            {
                var combo = _evaluator.Classify(subset, ctx);
                if (combo != null && _evaluator.Beats(combo, best, ctx))
                {
                    anyBeat = true;
                    if (seenFaces.Add(FaceSignature(subset, false))) options.Add(new PlayOption(subset, false, combo));
                }
            }
            if (!(_rules.MustBeatIfPossible && anyBeat))
            {
                foreach (var subset in Subsets(hand, n, n))
                {
                    if (seenFaces.Add(FaceSignature(subset, true))) options.Add(new PlayOption(subset, true, null));
                }
            }
            return options;
        }

        /// <summary>
        /// Bộ được dùng để chưng: đôi từ <see cref="RuleSet.ChungMaxPairStrength"/> (mặc định đôi Xe đỏ) trở xuống,
        /// hoặc Xe–Pháo–Mã nếu luật cho phép.
        /// </summary>
        public bool IsChungEligible(Combo combo) =>
            IsChungEligible(_rules, combo.Type, combo.Strength, combo.Type == ComboType.Pair && !combo.Cards[0].SameFace(combo.Cards[1]));

        /// <summary>Kiểm tra điều kiện chưng chỉ dựa trên kiểu bộ và sức mạnh (dùng chung cho bot).</summary>
        public static bool IsChungEligible(RuleSet rules, ComboType type, int strength, bool isGeneralPair)
        {
            if (type == ComboType.Pair) return !isGeneralPair && strength <= rules.ChungMaxPairStrength;
            return type == ComboType.TrioLower && rules.ChungAllowTrioLower;
        }

        private bool HasBeatingOption(int seat, Combo best)
        {
            var ctx = new PlayContext(seat, TrickIndex, false);
            foreach (var subset in Subsets(_hands[seat], best.Count, best.Count))
            {
                var combo = _evaluator.Classify(subset, ctx);
                if (combo != null && _evaluator.Beats(combo, best, ctx)) return true;
            }
            return false;
        }

        /// <summary>Thông tin ghế <paramref name="seat"/> được phép thấy; -1 cho khán giả.</summary>
        public PlayerView GetView(int seat)
        {
            if (seat != -1) CheckSeat(seat);
            return new PlayerView
            {
                Seat = seat,
                Phase = Phase,
                Hand = seat >= 0 ? SortHand(_hands[seat]) : new Card[0],
                HandCounts = _hands.Select(h => h.Count).ToArray(),
                CapturedCounts = _captured.Select(c => c.Count).ToArray(),
                TricksWon = _tricksWon.ToArray(),
                ChungCaller = _chungCaller,
                TrickIndex = TrickIndex,
                Leader = Leader,
                ToAct = ToAct,
                CurrentTrick = _trick.Select(p => new VisiblePlay(p.Seat, p.FaceDown, p.Cards.Length,
                    !p.FaceDown || p.Seat == seat ? p.Cards : null, p.Combo)).ToArray(),
                WinningSeat = _winningIndex >= 0 ? _trick[_winningIndex].Seat : -1,
                Result = Result,
            };
        }

        /// <summary>Sự kiện đã che cho người xem, bắt đầu từ số thứ tự <paramref name="fromSequence"/>.</summary>
        public IEnumerable<TamCucEvent> GetEventsFor(int viewerSeat, int fromSequence = 0)
        {
            for (int i = Math.Max(0, fromSequence); i < _events.Count; i++)
                yield return _events[i].RedactFor(viewerSeat);
        }

        public static IReadOnlyList<Card> SortHand(IEnumerable<Card> cards) =>
            cards.OrderByDescending(c => c.Color).ThenByDescending(c => c.Rank).ThenBy(c => c.Id).ToArray();

        private void Emit(Func<int, TamCucEvent> factory) => _events.Add(factory(_events.Count));

        private static int CheckSeat(int seat)
        {
            if (seat < 0 || seat >= RuleSet.PlayerCount) throw new ArgumentOutOfRangeException(nameof(seat));
            return seat;
        }

        private static string FaceSignature(IReadOnlyList<Card> cards, bool faceDown) =>
            (faceDown ? "D:" : "U:") + string.Join(",", cards.Select(c => c.FaceKey).OrderBy(k => k));

        private static IEnumerable<Card[]> Subsets(List<Card> hand, int minSize, int maxSize)
        {
            int n = hand.Count;
            for (int mask = 1; mask < (1 << n); mask++)
            {
                int size = CountBits(mask);
                if (size < minSize || size > maxSize) continue;
                var subset = new Card[size];
                int k = 0;
                for (int i = 0; i < n; i++) if ((mask & (1 << i)) != 0) subset[k++] = hand[i];
                yield return subset;
            }
        }

        private static int CountBits(int x)
        {
            int c = 0;
            while (x != 0) { x &= x - 1; c++; }
            return c;
        }
    }
}
