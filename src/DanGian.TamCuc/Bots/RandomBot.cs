using DanGian.Core;

namespace DanGian.TamCuc
{
    /// <summary>Bot ngẫu nhiên: dùng để mô phỏng hàng nghìn ván kiểm tra luật, và làm mức "Tập chơi".</summary>
    public static class RandomBot
    {
        public static PlayOption Choose(TamCucGame game, int seat, DeterministicRng rng)
        {
            var options = game.GetLegalPlays(seat);
            if (options.Count == 0) throw new RuleViolationException("Ghế " + seat + " không có nước đi.");
            return options[rng.NextInt(options.Count)];
        }

        public static void PlayTurn(TamCucGame game, DeterministicRng rng)
        {
            int seat = game.ToAct;
            var option = Choose(game, seat, rng);
            game.Play(seat, option.Cards, option.FaceDown, option.CallChung);
        }
    }
}
