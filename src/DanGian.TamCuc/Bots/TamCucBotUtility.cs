using System.Collections.Generic;
using DanGian.TamCuc.Scoring;

namespace DanGian.TamCuc.Bots
{
    /// <summary>
    /// Bot đánh giá một kết cục bằng đúng bảng điểm của ván (<see cref="TamCucScoreTable"/>),
    /// nên đổi bảng điểm thì bot tự chơi theo cách tính điểm mới.
    /// </summary>
    public sealed class TamCucBotUtility
    {
        public TamCucScoreTable Table { get; init; } = TamCucScoreTable.Standard;

        public static TamCucBotUtility Default { get; } = new TamCucBotUtility();

        public double Evaluate(int seat, IReadOnlyList<int> tricks, int chungCaller, ComboType chungType, int chungStrength,
            int lastWinner, RuleSet rules) =>
            TamCucScoring.TotalFor(seat, tricks, chungCaller, chungType, chungStrength, lastWinner, rules, Table);

        public double Evaluate(int seat, TamCucResult result, RuleSet rules) =>
            TamCucScoring.Score(result, rules, Table).Totals[seat];
    }
}
