using System.Collections.Generic;
using DanGian.Core;

namespace DanGian.TamCuc.Run
{
    public enum NodeKind
    {
        /// <summary>Chiếu bài thường.</summary>
        Match,
        /// <summary>Chiếu có lệ làng: luật lạ, mục tiêu cao hơn, thưởng bùa hiếm.</summary>
        LawMatch,
        /// <summary>Quán nước: không đánh, chọn một lá bùa hoặc hồi một mạng.</summary>
        Rest,
        /// <summary>Ải cuối: bot mạnh nhất, mục tiêu cao.</summary>
        Boss,
    }

    /// <summary>Địa danh: quyết định khung cảnh (khay, chiếu, nhạc) của chặng.</summary>
    public enum Venue
    {
        SanDinh,
        ChoPhien,
        BenDo,
        LangGom,
        PhuQuan,
    }

    public sealed class MapNode
    {
        public int Row { get; }
        public int Index { get; }
        public NodeKind Kind { get; }
        public Venue Venue { get; }
        public string? LawId { get; }
        public BotLevel BotLevel { get; }

        /// <summary>Điểm hành trình phải đạt (cộng dồn) để qua chặng.</summary>
        public int Target { get; }

        /// <summary>Số ván tối đa của chặng.</summary>
        public int MaxDeals { get; }

        public MapNode(int row, int index, NodeKind kind, Venue venue, string? lawId, BotLevel botLevel, int target, int maxDeals)
        {
            Row = row;
            Index = index;
            Kind = kind;
            Venue = venue;
            LawId = lawId;
            BotLevel = botLevel;
            Target = target;
            MaxDeals = maxDeals;
        }

        public static string VenueName(Venue v)
        {
            switch (v)
            {
                case Venue.SanDinh: return "Sân đình";
                case Venue.ChoPhien: return "Chợ phiên";
                case Venue.BenDo: return "Bến đò";
                case Venue.LangGom: return "Làng gốm";
                default: return "Phủ quan";
            }
        }

        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case NodeKind.Rest: return "Quán nước";
                    case NodeKind.Boss: return "Ải cuối: " + VenueName(Venue);
                    case NodeKind.LawMatch: return VenueName(Venue) + " · " + BuaCatalog.GetLaw(LawId!).Name;
                    default: return VenueName(Venue);
                }
            }
        }
    }

    /// <summary>
    /// Bản đồ hành trình: các hàng chặng từ dưới lên; mỗi hàng có 2–3 lựa chọn, người chơi chọn 1.
    /// Sinh từ seed nên cùng seed luôn ra cùng bản đồ (chia sẻ "hạt giống" thử thách được).
    /// </summary>
    public sealed class RunMap
    {
        public IReadOnlyList<IReadOnlyList<MapNode>> Rows { get; }

        private RunMap(IReadOnlyList<IReadOnlyList<MapNode>> rows) { Rows = rows; }

        public const int DefaultRows = 6;

        public static RunMap Generate(ulong seed, int rowCount = DefaultRows)
        {
            if (rowCount < 2) throw new System.ArgumentOutOfRangeException(nameof(rowCount));
            var rng = new DeterministicRng(seed ^ 0x6D61705F74616D63UL);
            var rows = new List<IReadOnlyList<MapNode>>();
            var venues = new[] { Venue.SanDinh, Venue.ChoPhien, Venue.BenDo, Venue.LangGom };
            for (int r = 0; r < rowCount; r++)
            {
                var row = new List<MapNode>();
                if (r == rowCount - 1)
                {
                    row.Add(new MapNode(r, 0, NodeKind.Boss, Venue.PhuQuan, null, BotLevel.Hard, TargetFor(r, NodeKind.Boss), 4));
                }
                else
                {
                    int width = r == 0 ? 2 : 2 + rng.NextInt(2);
                    for (int i = 0; i < width; i++)
                    {
                        NodeKind kind;
                        if (r == 0) kind = NodeKind.Match; // chặng đầu luôn là chiếu thường để làm quen
                        else
                        {
                            int roll = rng.NextInt(10);
                            kind = roll < 5 ? NodeKind.Match : roll < 8 ? NodeKind.LawMatch : NodeKind.Rest;
                        }
                        // Mỗi hàng có ít nhất một chiếu bài để luôn có đường kiếm bùa.
                        if (i == width - 1 && kind == NodeKind.Rest && row.TrueForAll(n => n.Kind == NodeKind.Rest)) kind = NodeKind.Match;
                        var venue = venues[rng.NextInt(venues.Length)];
                        string? law = kind == NodeKind.LawMatch ? BuaCatalog.Laws[rng.NextInt(BuaCatalog.Laws.Count)].Id : null;
                        var level = r < 2 ? BotLevel.Easy : r < 4 ? BotLevel.Medium : BotLevel.Hard;
                        row.Add(new MapNode(r, i, kind, venue, law, level, TargetFor(r, kind), kind == NodeKind.Rest ? 0 : 3));
                    }
                }
                rows.Add(row);
            }
            return new RunMap(rows);
        }

        /// <summary>Mục tiêu điểm tăng dần theo hàng; lệ làng và ải cuối cao hơn.</summary>
        public static int TargetFor(int row, NodeKind kind)
        {
            // Cân chỉnh bằng mô phỏng (docs/game-design.md, "Nhật ký cân bằng").
            int baseTarget = 3 + row * 2;
            switch (kind)
            {
                case NodeKind.LawMatch: return baseTarget + 3;
                case NodeKind.Boss: return baseTarget + 4;
                case NodeKind.Rest: return 0;
                default: return baseTarget;
            }
        }
    }
}
