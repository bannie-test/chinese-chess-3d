namespace DanGian.Core
{
    /// <summary>
    /// Sự kiện do lõi luật phát ra (ra bài, ăn quân, chiếu tướng, kết thúc ván...).
    /// Lớp hiển thị (Unity) nghe các sự kiện này để chạy animation/skin của người chơi.
    /// Hướng phụ thuộc chỉ một chiều: hiển thị → luật. Luật không bao giờ biết đến skin.
    /// </summary>
    public interface IGameEvent
    {
        /// <summary>Số thứ tự sự kiện trong ván, tăng dần từ 0.</summary>
        int Sequence { get; }
    }
}
