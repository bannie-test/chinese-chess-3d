using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.TamCuc.Scoring;

namespace DanGian.TamCuc.Run
{
    public enum RunPhase
    {
        /// <summary>Đang chọn chặng tiếp theo trên bản đồ.</summary>
        ChoosingNode,
        /// <summary>Đang đánh các ván của một chặng.</summary>
        InStage,
        /// <summary>Đang chọn phần thưởng (lá bùa).</summary>
        ChoosingReward,
        Won,
        Lost,
    }

    /// <summary>Báo cáo điểm một ván trong hành trình.</summary>
    public sealed class DealReport
    {
        public TamCucScoreSheet Sheet { get; }
        public int BaseScore { get; }
        public IReadOnlyList<RunBonus> Bonuses { get; }
        public int Total => BaseScore + Bonuses.Sum(b => b.Points);

        /// <summary>Id các lá bùa đã kích hoạt trong ván (để UI nháy).</summary>
        public IReadOnlyList<string> Triggered { get; }

        public DealReport(TamCucScoreSheet sheet, int baseScore, IReadOnlyList<RunBonus> bonuses, IReadOnlyList<string> triggered)
        {
            Sheet = sheet;
            BaseScore = baseScore;
            Bonuses = bonuses;
            Triggered = triggered;
        }
    }

    /// <summary>
    /// Một lượt chơi "Hành trình" (roguelike) Tam cúc: đi qua bản đồ, mỗi chặng đánh tối đa vài ván để đạt
    /// mục tiêu điểm, thắng thì được chọn lá bùa. Hết mạng là thua. Toàn bộ là chế độ chơi đơn (Solo):
    /// bùa và lệ làng không bao giờ xuất hiện ở trận có người thật.
    /// Trạng thái xác định hoàn toàn bởi seed + chuỗi lựa chọn, nên lưu / tải chỉ cần hai thứ đó.
    /// </summary>
    public sealed class TamCucRun
    {
        public const int PlayerSeat = 0;
        public const int MaxBua = 5;
        public const int StartingHearts = 3;
        public const int RewardChoices = 3;

        private readonly DeterministicRng _rng;
        private readonly List<string> _bua = new List<string>();
        private TamCucGame? _deal;
        private List<RunEffect> _dealEffects = new List<RunEffect>();
        private ulong _dealCounter;

        public ulong Seed { get; }
        public RuleSet Rules { get; }
        public RunMap Map { get; }
        public RunPhase Phase { get; private set; } = RunPhase.ChoosingNode;
        public int Hearts { get; private set; } = StartingHearts;

        /// <summary>Hàng tiếp theo phải chọn (sau khi qua chặng thì tăng).</summary>
        public int Row { get; private set; }
        public MapNode? Current { get; private set; }
        public int StageScore { get; private set; }
        public int DealsPlayed { get; private set; }
        public int TotalScore { get; private set; }
        public IReadOnlyList<string> Bua => _bua;
        public IReadOnlyList<BuaDefinition> RewardOffer { get; private set; } = Array.Empty<BuaDefinition>();

        /// <summary>Phần thưởng ở quán nước có kèm lựa chọn hồi mạng.</summary>
        public bool CanHealInsteadOfReward => Current?.Kind == NodeKind.Rest && Hearts < StartingHearts;

        public TamCucRun(ulong seed, RuleSet? rules = null, int rows = RunMap.DefaultRows)
        {
            Seed = seed;
            Rules = rules ?? RuleSet.Standard;
            Map = RunMap.Generate(seed, rows);
            _rng = new DeterministicRng(seed ^ 0x72756E5F62756131UL);
        }

        public IReadOnlyList<MapNode> Choices => Phase == RunPhase.ChoosingNode ? Map.Rows[Row] : Array.Empty<MapNode>();

        public void ChooseNode(int index)
        {
            Require(RunPhase.ChoosingNode);
            if (index < 0 || index >= Map.Rows[Row].Count) throw new ArgumentOutOfRangeException(nameof(index));
            Current = Map.Rows[Row][index];
            StageScore = 0;
            DealsPlayed = 0;
            if (Current.Kind == NodeKind.Rest) OfferReward(BuaRarity.Common);
            else Phase = RunPhase.InStage;
        }

        /// <summary>Chia ván mới cho chặng hiện tại, kèm bùa của người chơi và lệ làng (nếu có).</summary>
        public TamCucGame StartDeal()
        {
            Require(RunPhase.InStage);
            if (_deal != null && _deal.Phase != GamePhase.Finished) throw new RuleViolationException("Ván trước chưa kết thúc.");
            _dealEffects = _bua.Select(id => BuaCatalog.Get(id).Create(PlayerSeat)).ToList();
            if (Current!.LawId != null) _dealEffects.Add(BuaCatalog.GetLaw(Current.LawId).Create());
            ulong dealSeed = Seed * 0x9E3779B97F4A7C15UL + ++_dealCounter;
            int leader = (int)(_dealCounter % 4);
            _deal = TamCucGame.Deal(Rules, dealSeed, leader, MatchMode.Solo, _dealEffects.Cast<TamCucModifier>().ToList());
            return _deal;
        }

        /// <summary>Hiệu ứng đang chạy trong ván hiện tại (để UI theo dõi số lần kích hoạt).</summary>
        public IReadOnlyList<RunEffect> ActiveEffects => _dealEffects;

        /// <summary>Gọi khi ván hiện tại kết thúc: tính điểm, quyết định qua / trượt chặng.</summary>
        public DealReport FinishDeal()
        {
            Require(RunPhase.InStage);
            if (_deal == null || _deal.Phase != GamePhase.Finished || _deal.Result == null)
                throw new RuleViolationException("Ván chưa kết thúc.");
            var sheet = TamCucScoring.Score(_deal.Result, Rules);
            var ctx = new DealScoreContext(PlayerSeat, _deal.Result, sheet);
            var bonuses = new List<RunBonus>();
            foreach (var effect in _dealEffects)
            {
                int pts = effect.ScoreBonus(ctx);
                if (pts != 0) bonuses.Add(new RunBonus(effect.SourceId, NameOf(effect.SourceId), pts));
            }
            var triggered = _dealEffects.Where(e => e.Triggers > 0).Select(e => e.SourceId).ToList();
            var report = new DealReport(sheet, sheet.Totals[PlayerSeat], bonuses, triggered);

            StageScore += report.Total;
            TotalScore += report.Total;
            DealsPlayed++;
            _deal = null;

            if (StageScore >= Current!.Target) ClearStage();
            else if (DealsPlayed >= Current.MaxDeals) FailStage();
            return report;
        }

        /// <summary>Chọn lá bùa thứ <paramref name="index"/> trong phần thưởng. Đủ 5 lá thì phải bỏ một lá (<paramref name="replaceSlot"/>).</summary>
        public void ChooseReward(int index, int replaceSlot = -1)
        {
            Require(RunPhase.ChoosingReward);
            if (index < 0 || index >= RewardOffer.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var pick = RewardOffer[index].Id;
            if (_bua.Count >= MaxBua)
            {
                if (replaceSlot < 0 || replaceSlot >= _bua.Count)
                    throw new RuleViolationException("Đã đủ " + MaxBua + " lá bùa: chọn một lá để bỏ.");
                _bua[replaceSlot] = pick;
            }
            else _bua.Add(pick);
            Advance();
        }

        /// <summary>Bỏ qua phần thưởng; ở quán nước thì có thể hồi một mạng thay vì lấy bùa.</summary>
        public void SkipReward(bool heal = false)
        {
            Require(RunPhase.ChoosingReward);
            if (heal)
            {
                if (!CanHealInsteadOfReward) throw new RuleViolationException("Không hồi mạng được ở đây.");
                Hearts++;
            }
            Advance();
        }

        private void ClearStage()
        {
            if (Current!.Kind == NodeKind.Boss)
            {
                Phase = RunPhase.Won;
                return;
            }
            OfferReward(Current.Kind == NodeKind.LawMatch ? BuaRarity.Rare : BuaRarity.Common);
        }

        private void FailStage()
        {
            Hearts--;
            if (Hearts <= 0 || Current!.Kind == NodeKind.Boss)
            {
                Phase = RunPhase.Lost;
                return;
            }
            Advance();
        }

        private void Advance()
        {
            Row++;
            RewardOffer = Array.Empty<BuaDefinition>();
            Phase = Row >= Map.Rows.Count ? RunPhase.Won : RunPhase.ChoosingNode;
        }

        /// <summary>Chọn ngẫu nhiên (theo seed) các lá bùa chưa có; độ hiếm tối thiểu tăng cơ hội lá hiếm.</summary>
        private void OfferReward(BuaRarity minimum)
        {
            var pool = BuaCatalog.All.Where(b => !_bua.Contains(b.Id)).ToList();
            var weighted = new List<BuaDefinition>();
            foreach (var b in pool)
            {
                int w = b.Rarity == BuaRarity.Common ? (minimum == BuaRarity.Common ? 6 : 2)
                      : b.Rarity == BuaRarity.Rare ? (minimum == BuaRarity.Common ? 3 : 6)
                      : 1;
                for (int i = 0; i < w; i++) weighted.Add(b);
            }
            var offer = new List<BuaDefinition>();
            while (offer.Count < RewardChoices && weighted.Count > 0)
            {
                var pick = weighted[_rng.NextInt(weighted.Count)];
                offer.Add(pick);
                weighted.RemoveAll(b => b.Id == pick.Id);
            }
            RewardOffer = offer;
            Phase = RunPhase.ChoosingReward;
        }

        private static string NameOf(string id)
        {
            var bua = BuaCatalog.All.FirstOrDefault(b => b.Id == id);
            if (bua != null) return bua.Name;
            var law = BuaCatalog.Laws.FirstOrDefault(l => l.Id == id);
            return law != null ? law.Name : id;
        }

        private void Require(RunPhase phase)
        {
            if (Phase != phase) throw new RuleViolationException("Hành trình đang ở bước " + Phase + ", không phải " + phase + ".");
        }
    }
}
