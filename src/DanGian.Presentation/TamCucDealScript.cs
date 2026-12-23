using System;
using System.Collections.Generic;

namespace DanGian.Presentation
{
    /// <summary>
    /// Kịch bản cảnh chia bài Tam cúc (thuần C#, có test): người chia xào bài rồi chia từng lá một, lần lượt theo chiều ghế
    /// tăng dần, bắt đầu từ người dẫn ván (ghế ngồi ngay sau người chia), mỗi người 8 lá. Unity chỉ đọc kịch bản này để
    /// bay lá và phát tiếng: <see cref="SoundCue.CardShuffle"/> lúc xào, <see cref="SoundCue.CardDeal"/> mỗi lá.
    /// </summary>
    public sealed class TamCucDealScript
    {
        public const int Seats = 4, CardsEach = 8;
        /// <summary>Thời gian xào bài (tách đôi cỗ bài rồi đan lại).</summary>
        public const float ShuffleSeconds = 1.1f;
        /// <summary>Khoảng cách giữa hai lá chia.</summary>
        public const float CardInterval = 0.075f;
        /// <summary>Thời gian một lá bay từ cỗ bài tới chỗ người nhận.</summary>
        public const float CardFlight = 0.35f;
        /// <summary>Nghỉ sau lá cuối trước khi nhặt bài lên tay.</summary>
        public const float PickUpPause = 0.35f;

        public readonly struct Step
        {
            /// <summary>Giây tính từ đầu cảnh (lúc bắt đầu xào).</summary>
            public readonly float Time;
            public readonly int Seat;
            /// <summary>Lá thứ mấy của người nhận (0..7), khớp với thứ tự lá trên tay.</summary>
            public readonly int Round;
            public Step(float time, int seat, int round) { Time = time; Seat = seat; Round = round; }
        }

        public int Dealer { get; }
        public IReadOnlyList<Step> Steps { get; }
        /// <summary>Lúc mọi lá đã tới nơi và bài được nhặt lên tay; sau đó mới bắt đầu đánh.</summary>
        public float Duration { get; }

        /// <param name="leader">Người dẫn lượt đầu; người chia là ghế ngồi ngay trước người đó.</param>
        public TamCucDealScript(int leader)
        {
            if (leader < 0 || leader >= Seats) throw new ArgumentOutOfRangeException(nameof(leader));
            Dealer = (leader + Seats - 1) % Seats;
            var steps = new List<Step>(Seats * CardsEach);
            for (int n = 0; n < Seats * CardsEach; n++)
                steps.Add(new Step(ShuffleSeconds + n * CardInterval, (Dealer + 1 + n) % Seats, n / Seats));
            Steps = steps;
            Duration = steps[steps.Count - 1].Time + CardFlight + PickUpPause;
        }
    }
}
