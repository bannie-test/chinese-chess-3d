using System;
using System.Collections.Generic;
using System.Linq;
using DanGian.TamCuc.Scoring;

namespace DanGian.TamCuc.Run
{
    public enum BuaRarity { Common, Rare, Legendary }

    /// <summary>Thông tin cuối một ván để lá bùa / lệ làng cộng trừ điểm hành trình.</summary>
    public sealed class DealScoreContext
    {
        public int PlayerSeat { get; }
        public TamCucResult Result { get; }
        public TamCucScoreSheet Sheet { get; }

        public DealScoreContext(int playerSeat, TamCucResult result, TamCucScoreSheet sheet)
        {
            PlayerSeat = playerSeat;
            Result = result;
            Sheet = sheet;
        }

        public SeatResult Player => Result.Seats[PlayerSeat];
    }

    /// <summary>Một khoản điểm hành trình được cộng / trừ, kèm lý do để hiện cho người chơi.</summary>
    public sealed class RunBonus
    {
        public string SourceId { get; }
        public string SourceName { get; }
        public int Points { get; }

        public RunBonus(string sourceId, string sourceName, int points)
        {
            SourceId = sourceId;
            SourceName = sourceName;
            Points = points;
        }

        public override string ToString() => SourceName + " " + (Points >= 0 ? "+" : "") + Points;
    }

    /// <summary>
    /// Hiệu ứng của một lá bùa hoặc một lệ làng trong MỘT ván. Kế thừa <see cref="TamCucModifier"/> để đổi luật
    /// (chỉ có hiệu lực ở chế độ Solo), và có thể cộng / trừ điểm hành trình khi ván kết thúc.
    /// Mỗi ván tạo instance mới nên được phép giữ trạng thái (đếm lượt, combo đã thắng...).
    /// </summary>
    public abstract class RunEffect : TamCucModifier
    {
        /// <summary>Ghế được hưởng hiệu ứng; -1 = mọi ghế (lệ làng).</summary>
        public int Owner { get; }

        protected RunEffect(int owner) { Owner = owner; }

        protected bool Applies(int seat) => Owner < 0 || Owner == seat;

        /// <summary>Id của lá bùa / lệ làng đã tạo ra hiệu ứng này (khác <see cref="TamCucModifier.Id"/> là id kỹ thuật).</summary>
        public string SourceId { get; internal set; } = "";

        /// <summary>
        /// Số lần hiệu ứng thực sự quyết định kết quả trong ván (để UI nháy lá bùa và phát âm thanh).
        /// Chỉ đếm trong <see cref="TamCucModifier.OnTrickWon"/> / <see cref="ScoreBonus"/>: Compare được gọi rất nhiều lần
        /// khi liệt kê nước hợp lệ nên không dùng để đếm.
        /// </summary>
        public int Triggers { get; protected set; }

        /// <summary>Điểm hành trình cộng thêm cho người chơi khi ván kết thúc (mặc định 0).</summary>
        public virtual int ScoreBonus(DealScoreContext context) => 0;
    }

    /// <summary>Định nghĩa một lá bùa: dữ liệu hiển thị + cách tạo hiệu ứng cho từng ván.</summary>
    public sealed class BuaDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public BuaRarity Rarity { get; }
        private readonly Func<int, RunEffect> _create;

        public BuaDefinition(string id, string name, string description, BuaRarity rarity, Func<int, RunEffect> create)
        {
            Id = id;
            Name = name;
            Description = description;
            Rarity = rarity;
            _create = create;
        }

        public RunEffect Create(int ownerSeat)
        {
            var e = _create(ownerSeat);
            e.SourceId = Id;
            return e;
        }

        public override string ToString() => Name;
    }

    /// <summary>Lệ làng: luật riêng của một chặng, áp cho cả chiếu.</summary>
    public sealed class LocalLaw
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        private readonly Func<RunEffect> _create;

        public LocalLaw(string id, string name, string description, Func<RunEffect> create)
        {
            Id = id;
            Name = name;
            Description = description;
            _create = create;
        }

        public RunEffect Create()
        {
            var e = _create();
            e.SourceId = Id;
            return e;
        }
    }

    // ===================================================================================
    // Các hiệu ứng có sẵn. Mỗi hiệu ứng nhỏ, độc lập và có test riêng.
    // ===================================================================================

    /// <summary>Lá lẻ hạng <paramref name="low"/> của chủ bùa ăn được lá lẻ hạng <paramref name="high"/>.</summary>
    internal sealed class UnderdogSingle : RunEffect
    {
        private readonly CardRank _low, _high;
        public UnderdogSingle(int owner, CardRank low, CardRank high) : base(owner) { _low = low; _high = high; }
        public override string Id => "effect.underdog." + _low + "." + _high;

        public override int? Compare(Combo challenger, Combo best, int? current, PlayContext context)
        {
            if (Applies(context.Seat) && challenger.Type == ComboType.Single && best.Type == ComboType.Single &&
                challenger.Cards[0].Rank == _low && best.Cards[0].Rank == _high)
                return 1;
            return current;
        }

        public override void OnTrickWon(TrickWonContext context)
        {
            if (Applies(context.WinnerSeat) && context.WinningCombo.Type == ComboType.Single &&
                context.WinningCombo.Cards[0].Rank == _low && context.CapturedCards.Any(c => c.Rank == _high))
                Triggers++;
        }
    }

    /// <summary>Bộ cùng loại và bằng sức: người theo sau vẫn chặn được (mặc định thì không).</summary>
    internal sealed class WinTies : RunEffect
    {
        public WinTies(int owner) : base(owner) { }
        public override string Id => "effect.win_ties";

        public override int? Compare(Combo challenger, Combo best, int? current, PlayContext context)
        {
            return Applies(context.Seat) && current == 0 ? 1 : current;
        }

        public override void OnTrickWon(TrickWonContext context)
        {
            // Thắng mà trên chiếu có lá cùng mặt với bộ thắng: chắc chắn nhờ luật "bằng sức vẫn chặn".
            if (!Applies(context.WinnerSeat)) return;
            var winning = new HashSet<byte>(context.WinningCombo.Cards.Select(c => c.Id));
            var first = context.WinningCombo.Cards[0];
            if (context.CapturedCards.Any(c => !winning.Contains(c.Id) && c.SameFace(first))) Triggers++;
        }
    }

    /// <summary>Đôi Tốt (đỏ hoặc đen) của chủ bùa chặn được mọi đôi.</summary>
    internal sealed class SoldierPairRules : RunEffect
    {
        public SoldierPairRules(int owner) : base(owner) { }
        public override string Id => "effect.soldier_pair";

        public override int? Compare(Combo challenger, Combo best, int? current, PlayContext context)
        {
            if (Applies(context.Seat) && challenger.Type == ComboType.Pair && best.Type == ComboType.Pair &&
                challenger.Cards[0].Rank == CardRank.Soldier && best.Cards[0].Rank != CardRank.Soldier)
                return 1;
            return current;
        }

        public override void OnTrickWon(TrickWonContext context)
        {
            if (Applies(context.WinnerSeat) && context.WinningCombo.Type == ComboType.Pair &&
                context.WinningCombo.Cards[0].Rank == CardRank.Soldier && context.CapturedCards.Any(c => c.Rank != CardRank.Soldier))
                Triggers++;
        }
    }

    /// <summary>Cộng điểm cho mỗi lượt chủ bùa thắng bằng một loại bộ nhất định.</summary>
    internal sealed class ComboBounty : RunEffect
    {
        private readonly Func<Combo, bool> _match;
        private readonly int _points;
        private readonly string _id;
        private int _hits;

        public ComboBounty(int owner, string id, Func<Combo, bool> match, int points) : base(owner)
        {
            _id = id;
            _match = match;
            _points = points;
        }

        public override string Id => _id;

        public override void OnTrickWon(TrickWonContext context)
        {
            if (Applies(context.WinnerSeat) && _match(context.WinningCombo))
            {
                _hits++;
                Triggers++;
            }
        }

        public override int ScoreBonus(DealScoreContext context) => Owner == context.PlayerSeat || Owner < 0 ? _hits * _points : 0;
    }

    /// <summary>Hiệu ứng chỉ tính điểm cuối ván.</summary>
    internal sealed class ScoreOnly : RunEffect
    {
        private readonly string _id;
        private readonly Func<DealScoreContext, int> _bonus;

        public ScoreOnly(int owner, string id, Func<DealScoreContext, int> bonus) : base(owner)
        {
            _id = id;
            _bonus = bonus;
        }

        public override string Id => _id;

        public override int ScoreBonus(DealScoreContext context)
        {
            if (!Applies(context.PlayerSeat)) return 0;
            int b = _bonus(context);
            if (b != 0) Triggers++;
            return b;
        }
    }

    /// <summary>Danh mục lá bùa và lệ làng. Id cố định để lưu tiến trình.</summary>
    public static class BuaCatalog
    {
        private static bool IsSoldierRun(Combo c) => c.Type == ComboType.Soldiers4 || c.Type == ComboType.Soldiers5;
        private static bool IsTrio(Combo c) => c.Type == ComboType.TrioUpper || c.Type == ComboType.TrioLower;

        public static IReadOnlyList<BuaDefinition> All { get; } = new[]
        {
            new BuaDefinition("bua.no_than", "Nỏ Thần",
                "Tốt lẻ của bạn ăn được Tướng lẻ.", BuaRarity.Common,
                o => new UnderdogSingle(o, CardRank.Soldier, CardRank.General)),
            new BuaDefinition("bua.ngua_o", "Ngựa Ô",
                "Mã lẻ của bạn ăn được Xe lẻ.", BuaRarity.Common,
                o => new UnderdogSingle(o, CardRank.Horse, CardRank.Chariot)),
            new BuaDefinition("bua.tien_loc", "Tiền Lộc",
                "+1 điểm cho mỗi lượt bạn thắng.", BuaRarity.Common,
                o => new ScoreOnly(o, "bua.tien_loc", c => c.Player.TricksWon)),
            new BuaDefinition("bua.ho_menh", "Bùa Hộ Mệnh",
                "Bị móm không bị phạt (được hoàn điểm phạt móm).", BuaRarity.Common,
                o => new ScoreOnly(o, "bua.ho_menh", c => c.Player.IsMom ? -c.Sheet.TotalFor(c.PlayerSeat, ScoreReason.Mom) : 0)),
            new BuaDefinition("bua.ganh_hang", "Gánh Hàng Rong",
                "+3 điểm mỗi lượt bạn thắng bằng đôi Tốt, +8 nếu bằng Tứ tử hoặc Ngũ tử.", BuaRarity.Common,
                o => new StackedEffect(o, "bua.ganh_hang",
                    new ComboBounty(o, "bua.ganh_hang.doi", c => c.Type == ComboType.Pair && c.Cards[0].Rank == CardRank.Soldier, 3),
                    new ComboBounty(o, "bua.ganh_hang.tu", IsSoldierRun, 8))),
            new BuaDefinition("bua.trong_dong", "Trống Đồng",
                "+3 điểm mỗi lượt bạn thắng bằng bộ ba.", BuaRarity.Common,
                o => new ComboBounty(o, "bua.trong_dong", IsTrio, 3)),
            new BuaDefinition("bua.thanh_giong", "Gậy Thánh Gióng",
                "Đôi Tốt của bạn chặn được mọi đôi khác.", BuaRarity.Rare,
                o => new SoldierPairRules(o)),
            new BuaDefinition("bua.guom_ho", "Gươm Hồ Gươm",
                "Ra bộ bằng sức với bộ đang thắng vẫn chặn được.", BuaRarity.Rare,
                o => new WinTies(o)),
            new BuaDefinition("bua.an_chung", "Ấn Chưng",
                "Chưng thành công được thưởng gấp đôi.", BuaRarity.Rare,
                o => new ScoreOnly(o, "bua.an_chung", c =>
                    c.Result.Chung != null && c.Result.Chung.Succeeded && c.Result.Chung.CallerSeat == c.PlayerSeat
                        ? c.Sheet.TotalFor(c.PlayerSeat, ScoreReason.Chung) : 0)),
            new BuaDefinition("bua.tho_dia", "Ông Địa",
                "Thắng lượt chót: +5 điểm.", BuaRarity.Rare,
                o => new ScoreOnly(o, "bua.tho_dia", c => c.Result.LastTrickWinner == c.PlayerSeat ? 5 : 0)),
            new BuaDefinition("bua.son_tinh", "Sơn Tinh",
                "Sĩ lẻ và Tượng lẻ của bạn ăn được Tướng lẻ; Tượng lẻ ăn được cả Sĩ lẻ.", BuaRarity.Legendary,
                o => new StackedEffect(o, "bua.son_tinh",
                    new UnderdogSingle(o, CardRank.Advisor, CardRank.General),
                    new UnderdogSingle(o, CardRank.Elephant, CardRank.General),
                    new UnderdogSingle(o, CardRank.Elephant, CardRank.Advisor))),
            new BuaDefinition("bua.chu_dong_tu", "Chử Đồng Tử",
                "Thắng ít nhất 4 lượt: điểm ván của bạn ×2.", BuaRarity.Legendary,
                o => new ScoreOnly(o, "bua.chu_dong_tu", c => c.Player.TricksWon >= 4 ? Math.Max(0, c.Sheet.Totals[c.PlayerSeat]) : 0)),
        };

        public static IReadOnlyList<LocalLaw> Laws { get; } = new[]
        {
            new LocalLaw("le.cho_phien", "Lệ Chợ Phiên", "Cả chiếu: Tốt lẻ ăn được Tướng lẻ.",
                () => new UnderdogSingle(-1, CardRank.Soldier, CardRank.General)),
            new LocalLaw("le.hoi_vat", "Lệ Hội Vật", "Mỗi lượt bạn thắng +2 điểm, nhưng bị móm −6.",
                () => new ScoreOnly(-1, "le.hoi_vat", c => c.Player.IsMom ? -6 : c.Player.TricksWon * 2)),
            new LocalLaw("le.ben_do", "Lệ Bến Đò", "Cả chiếu: bộ bằng sức thì người theo sau chặn được.",
                () => new WinTies(-1)),
            new LocalLaw("le.dinh_lang", "Lệ Đình Làng", "Thắng bằng bộ ba: +5 điểm cho bạn.",
                () => new ComboBounty(-1, "le.dinh_lang", IsTrio, 5)),
        };

        public static BuaDefinition Get(string id) =>
            All.FirstOrDefault(b => b.Id == id) ?? throw new KeyNotFoundException("Không có lá bùa " + id);

        public static LocalLaw GetLaw(string id) =>
            Laws.FirstOrDefault(l => l.Id == id) ?? throw new KeyNotFoundException("Không có lệ làng " + id);
    }

    /// <summary>Gộp nhiều hiệu ứng thành một lá bùa.</summary>
    internal sealed class StackedEffect : RunEffect
    {
        private readonly string _id;
        private readonly RunEffect[] _parts;

        public StackedEffect(int owner, string id, params RunEffect[] parts) : base(owner)
        {
            _id = id;
            _parts = parts;
        }

        public override string Id => _id;

        public override Combo? Classify(IReadOnlyList<Card> cards, Combo? current, PlayContext context)
        {
            foreach (var p in _parts) current = p.Classify(cards, current, context);
            return current;
        }

        public override int? Compare(Combo challenger, Combo best, int? current, PlayContext context)
        {
            foreach (var p in _parts) current = p.Compare(challenger, best, current, context);
            return current;
        }

        public override void OnTrickWon(TrickWonContext context)
        {
            foreach (var p in _parts) p.OnTrickWon(context);
            Triggers = _parts.Sum(p => p.Triggers);
        }

        public override int ScoreBonus(DealScoreContext context) => _parts.Sum(p => p.ScoreBonus(context));
    }
}
