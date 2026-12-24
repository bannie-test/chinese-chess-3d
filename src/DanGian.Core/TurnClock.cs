using System;

namespace DanGian.Core
{
    /// <summary>
    /// Đồng hồ ván cờ hai bên: mỗi bên có quỹ thời gian cả ván, và mỗi nước có giới hạn riêng (như các bàn cờ online
    /// Việt Nam: 10 phút cả ván, 60 giây một nước). Hết một trong hai là thua vì hết giờ. Thuần C#, có test.
    /// </summary>
    public sealed class TurnClock
    {
        /// <summary>Còn từ ngần này giây trở xuống thì báo sắp hết giờ (đổi màu, tiếng tích tắc).</summary>
        public const float LowSeconds = 10f;

        private readonly float[] _main = new float[2];
        private float _move;

        public float MainSeconds { get; }
        public float PerMoveSeconds { get; }
        /// <summary>Bên đang chạy giờ (0 = Đỏ, 1 = Đen).</summary>
        public int Active { get; private set; }
        public bool Running { get; set; }
        /// <summary>Bên vừa hết giờ, hoặc -1.</summary>
        public int Flagged { get; private set; } = -1;

        public TurnClock(float mainSeconds = 600f, float perMoveSeconds = 60f, int first = 0)
        {
            MainSeconds = mainSeconds;
            PerMoveSeconds = perMoveSeconds;
            _main[0] = _main[1] = mainSeconds;
            _move = perMoveSeconds;
            Active = first;
        }

        public float MainLeft(int side) => Math.Max(0f, _main[side]);
        /// <summary>Giây còn lại của nước đang đi (chỉ có nghĩa với bên đang chạy giờ).</summary>
        public float MoveLeft => Math.Max(0f, _move);
        /// <summary>Thời gian thật sự còn lại của bên đang đi: cái nào hết trước.</summary>
        public float ActiveLeft => Math.Min(MainLeft(Active), MoveLeft);
        public bool IsLow => Running && ActiveLeft <= LowSeconds;

        /// <summary>Trôi thời gian. Trả về true đúng lần bên đang đi hết giờ.</summary>
        public bool Tick(float dt)
        {
            if (!Running || Flagged >= 0 || dt <= 0f) return false;
            _main[Active] -= dt;
            _move -= dt;
            if (_main[Active] > 0f && _move > 0f) return false;
            Flagged = Active;
            Running = false;
            return true;
        }

        /// <summary>Đi xong một nước: chuyển giờ sang bên kia, giờ của nước mới đầy lại.</summary>
        public void Switch()
        {
            Active = 1 - Active;
            _move = PerMoveSeconds;
        }

        /// <summary>Đi lại nước: giao lượt cho <paramref name="side"/>, giờ nước đầy lại (quỹ cả ván không hoàn lại).</summary>
        public void GiveTurn(int side)
        {
            Active = side;
            _move = PerMoveSeconds;
        }

        /// <summary>Dạng "m:ss".</summary>
        public static string Format(float seconds)
        {
            int s = (int)Math.Ceiling(Math.Max(0f, seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
