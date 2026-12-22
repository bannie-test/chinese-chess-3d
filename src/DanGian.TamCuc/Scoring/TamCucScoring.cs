using System;
using System.Collections.Generic;
using System.Linq;

namespace DanGian.TamCuc.Scoring
{
    public enum ScoreReason
    {
        /// <summary>Chênh lệch số lượt thắng.</summary>
        Tricks,
        /// <summary>Phạt móm.</summary>
        Mom,
        /// <summary>Chưng thành công: nhà trả cho người chưng.</summary>
        Chung,
        /// <summary>Chưng bị đè: người chưng đền cho người đè.</summary>
        ChungBeaten,
    }

    /// <summary>Một khoản chuyển điểm: ai trả ai, bao nhiêu, vì sao (để UI hiện "sổ điểm" cuối ván).</summary>
    public sealed class ScoreTransfer
    {
        public int From { get; }
        public int To { get; }
        public int Amount { get; }
        public ScoreReason Reason { get; }

        public ScoreTransfer(int from, int to, int amount, ScoreReason reason)
        {
            From = from;
            To = to;
            Amount = amount;
            Reason = reason;
        }

        public override string ToString() => "Ghế " + From + " → ghế " + To + ": " + Amount + " (" + Reason + ")";
    }

    /// <summary>Bảng điểm một ván: tổng từng ghế và danh sách khoản chuyển. Tổng 4 ghế luôn bằng 0.</summary>
    public sealed class TamCucScoreSheet
    {
        public IReadOnlyList<ScoreTransfer> Transfers { get; }
        public IReadOnlyList<int> Totals { get; }

        public TamCucScoreSheet(IReadOnlyList<ScoreTransfer> transfers)
        {
            Transfers = transfers;
            var totals = new int[RuleSet.PlayerCount];
            foreach (var t in transfers)
            {
                totals[t.From] -= t.Amount;
                totals[t.To] += t.Amount;
            }
            Totals = totals;
        }

        /// <summary>Điểm của một ghế theo từng lý do (lượt, móm, chưng...).</summary>
        public int TotalFor(int seat, ScoreReason reason) =>
            Transfers.Where(t => t.Reason == reason).Sum(t => t.To == seat ? t.Amount : t.From == seat ? -t.Amount : 0);
    }

    /// <summary>Tính điểm cuối ván Tam cúc theo <see cref="TamCucScoreTable"/>.</summary>
    public static class TamCucScoring
    {
        public static TamCucScoreSheet Score(TamCucResult result, RuleSet rules, TamCucScoreTable? table = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            var tricks = new int[RuleSet.PlayerCount];
            foreach (var s in result.Seats) tricks[s.Seat] = s.TricksWon;
            var chung = result.Chung;
            return Score(tricks, chung?.CallerSeat ?? -1, chung?.Combo.Type ?? ComboType.Single, chung?.Combo.Strength ?? 0,
                result.LastTrickWinner, rules, table);
        }

        public static TamCucScoreSheet Score(IReadOnlyList<int> tricks, int chungCaller, ComboType chungType, int chungStrength,
            int lastWinner, RuleSet rules, TamCucScoreTable? table = null)
        {
            table ??= TamCucScoreTable.Standard;
            var transfers = new List<ScoreTransfer>();
            int n = RuleSet.PlayerCount;

            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    int diff = (tricks[i] - tricks[j]) * table.PointsPerTrickDifference;
                    if (diff > 0) transfers.Add(new ScoreTransfer(j, i, diff, ScoreReason.Tricks));
                    else if (diff < 0) transfers.Add(new ScoreTransfer(i, j, -diff, ScoreReason.Tricks));
                }

            if (table.MomPenalty > 0)
                for (int m = 0; m < n; m++)
                {
                    if (tricks[m] >= rules.MinTricksToAvoidMom) continue;
                    for (int o = 0; o < n; o++)
                        if (o != m && tricks[o] >= rules.MinTricksToAvoidMom)
                            transfers.Add(new ScoreTransfer(m, o, table.MomPenalty, ScoreReason.Mom));
                }

            if (chungCaller >= 0)
            {
                int value = table.ChungValue(chungType, chungStrength, rules) * table.ChungUnit;
                if (value > 0)
                {
                    if (lastWinner == chungCaller)
                    {
                        for (int o = 0; o < n; o++)
                            if (o != chungCaller) transfers.Add(new ScoreTransfer(o, chungCaller, value, ScoreReason.Chung));
                    }
                    else
                    {
                        transfers.Add(new ScoreTransfer(chungCaller, lastWinner, value * table.ChungBeatenMultiplier, ScoreReason.ChungBeaten));
                    }
                }
            }
            return new TamCucScoreSheet(transfers);
        }

        /// <summary>
        /// Điểm của một ghế, tính trực tiếp không cấp phát (cho bot đánh thử hàng nghìn ván).
        /// Luôn bằng <c>Score(...).Totals[seat]</c> (có test đối chiếu).
        /// </summary>
        public static int TotalFor(int seat, IReadOnlyList<int> tricks, int chungCaller, ComboType chungType, int chungStrength,
            int lastWinner, RuleSet rules, TamCucScoreTable table)
        {
            int n = RuleSet.PlayerCount;
            int sumTricks = 0, mom = 0;
            for (int i = 0; i < n; i++)
            {
                sumTricks += tricks[i];
                if (tricks[i] < rules.MinTricksToAvoidMom) mom++;
            }
            int total = (n * tricks[seat] - sumTricks) * table.PointsPerTrickDifference;
            if (tricks[seat] < rules.MinTricksToAvoidMom) total -= (n - mom) * table.MomPenalty;
            else total += mom * table.MomPenalty;

            if (chungCaller >= 0)
            {
                int value = table.ChungValue(chungType, chungStrength, rules) * table.ChungUnit;
                if (lastWinner == chungCaller) total += seat == chungCaller ? (n - 1) * value : -value;
                else if (seat == chungCaller) total -= value * table.ChungBeatenMultiplier;
                else if (seat == lastWinner) total += value * table.ChungBeatenMultiplier;
            }
            return total;
        }
    }
}
