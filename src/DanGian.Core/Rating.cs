using System;
using System.Collections.Generic;

namespace DanGian.Core
{
    /// <summary>Cấu hình điểm xếp hạng kiểu Elo.</summary>
    public sealed class RatingConfig
    {
        public int InitialRating { get; init; } = 1200;

        /// <summary>Hệ số K trong các trận đầu (điểm dao động mạnh để nhanh về đúng trình độ).</summary>
        public int ProvisionalK { get; init; } = 40;

        public int EstablishedK { get; init; } = 20;

        /// <summary>Số trận được tính là giai đoạn "định hạng".</summary>
        public int ProvisionalGames { get; init; } = 20;

        /// <summary>Điểm tối thiểu, không rơi thấp hơn.</summary>
        public int Floor { get; init; } = 100;

        public static RatingConfig Default { get; } = new RatingConfig();
    }

    public readonly struct PlayerRating
    {
        public int Rating { get; }
        public int GamesPlayed { get; }

        public PlayerRating(int rating, int gamesPlayed)
        {
            Rating = rating;
            GamesPlayed = gamesPlayed;
        }

        public static PlayerRating New(RatingConfig? config = null) => new PlayerRating((config ?? RatingConfig.Default).InitialRating, 0);
        public bool IsProvisional(RatingConfig config) => GamesPlayed < config.ProvisionalGames;
        public override string ToString() => Rating + " (" + GamesPlayed + " trận)";
    }

    /// <summary>
    /// Điểm xếp hạng Elo cho đấu hạng. Chỉ trận <see cref="MatchMode.Ranked"/> mới được cộng trừ:
    /// không phụ thuộc vào vật phẩm, gợi ý hay bất cứ thứ gì mua được.
    /// </summary>
    public static class Elo
    {
        public static bool ShouldRate(MatchMode mode) => mode == MatchMode.Ranked;

        /// <summary>Xác suất kỳ vọng A thắng B.</summary>
        public static double Expected(int ratingA, int ratingB) => 1.0 / (1.0 + Math.Pow(10, (ratingB - ratingA) / 400.0));

        /// <summary>Trận 2 người. <paramref name="scoreA"/>: 1 = A thắng, 0.5 = hoà, 0 = A thua.</summary>
        public static (PlayerRating A, PlayerRating B) UpdateTwoPlayer(PlayerRating a, PlayerRating b, double scoreA, RatingConfig? config = null)
        {
            var updated = UpdateMultiplayer(new[] { a, b }, new[] { scoreA, 1 - scoreA }, config);
            return (updated[0], updated[1]);
        }

        /// <summary>
        /// Trận nhiều người (Tam cúc 4 người): tách thành từng cặp, người có điểm ván cao hơn coi như thắng cặp đó,
        /// bằng điểm coi như hoà. Hệ số K chia cho (số người − 1) để một ván 4 người không dao động gấp 3 lần ván 2 người.
        /// </summary>
        /// <param name="matchScores">Điểm ván của từng người (ví dụ tổng bảng điểm Tam cúc); chỉ dùng để so cao thấp.</param>
        public static PlayerRating[] UpdateMultiplayer(IReadOnlyList<PlayerRating> players, IReadOnlyList<double> matchScores, RatingConfig? config = null)
        {
            config ??= RatingConfig.Default;
            int n = players.Count;
            if (n < 2 || matchScores.Count != n) throw new ArgumentException("Cần ít nhất 2 người và đủ điểm cho từng người.");
            var result = new PlayerRating[n];
            for (int i = 0; i < n; i++)
            {
                double delta = 0;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    double actual = matchScores[i] > matchScores[j] ? 1 : matchScores[i] < matchScores[j] ? 0 : 0.5;
                    delta += actual - Expected(players[i].Rating, players[j].Rating);
                }
                int k = players[i].IsProvisional(config) ? config.ProvisionalK : config.EstablishedK;
                int change = (int)Math.Round(k * delta / (n - 1), MidpointRounding.AwayFromZero);
                result[i] = new PlayerRating(Math.Max(config.Floor, players[i].Rating + change), players[i].GamesPlayed + 1);
            }
            return result;
        }
    }
}
