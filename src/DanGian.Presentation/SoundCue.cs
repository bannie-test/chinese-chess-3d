namespace DanGian.Presentation
{
    /// <summary>
    /// Các tín hiệu âm thanh của game. Lớp trình diễn (Unity) ánh xạ mỗi tín hiệu sang file âm thanh;
    /// thiếu file thì dùng âm tổng hợp tạm. Tên enum là tên file trong Resources/DanGian/Audio/.
    /// </summary>
    public enum SoundCue
    {
        // ---- Chung ----
        UiClick,

        // ---- Tam cúc ----
        /// <summary>Chia một lá (cảnh chia bài phát mỗi lá một lần, xem <see cref="TamCucDealScript"/>).</summary>
        CardDeal,
        /// <summary>Xào bài trước khi chia.</summary>
        CardShuffle,
        /// <summary>Chạm chọn một lá trên tay (nhấc lá lên).</summary>
        CardPick,
        /// <summary>Dẫn bài: đặt bài xuống khay.</summary>
        CardPlace,
        /// <summary>Đập bài chặn được bộ đang thắng.</summary>
        CardSlam,
        /// <summary>Úp bài (không chặn).</summary>
        CardFaceDown,
        /// <summary>Mình ăn lượt: gom bài về.</summary>
        TrickWon,
        /// <summary>Nhà khác ăn lượt.</summary>
        TrickLost,
        /// <summary>Ai đó gọi chưng.</summary>
        ChungCall,
        /// <summary>Mình chưng thành công.</summary>
        ChungSuccess,
        /// <summary>Mình đè trúng chưng của nhà khác ("bắt chưng").</summary>
        ChungCaught,
        /// <summary>Mình chưng nhưng bị bắt (bị đè, phải đền).</summary>
        ChungBeaten,
        /// <summary>Thắng ván ("ù"): nhiều lượt nhất, hoặc chưng thành công.</summary>
        DealWin,
        /// <summary>Thua ván.</summary>
        DealLose,
        /// <summary>Bị móm.</summary>
        Mom,
        /// <summary>Lá bùa kích hoạt.</summary>
        BuaTrigger,
        /// <summary>Qua chặng hành trình.</summary>
        StageClear,
        /// <summary>Trượt chặng (mất một mạng).</summary>
        StageFail,

        // ---- Cờ tướng ----
        /// <summary>Nhấc quân lên (chạm chọn quân): tiếng gỗ khẽ, cao.</summary>
        PiecePick,
        /// <summary>Đặt quân xuống ô trống: tiếng "cạch" gỗ sơn mài, gọn.</summary>
        PieceMove,
        /// <summary>Mình ăn quân đối phương.</summary>
        PieceCapture,
        /// <summary>Quân mình bị ăn.</summary>
        PieceCaptured,
        /// <summary>Mình chiếu tướng.</summary>
        CheckGiven,
        /// <summary>Mình bị chiếu.</summary>
        CheckReceived,
        /// <summary>Một quân sang sông lần đầu (vượt qua giữa bàn).</summary>
        CrossRiver,
        /// <summary>Cờ úp: quân úp đi lần đầu và lật mặt.</summary>
        PieceFlip,
        /// <summary>Chạm vào ô không đi được khi đang cầm quân.</summary>
        InvalidMove,
        /// <summary>Tới lượt mình.</summary>
        TurnStart,
        /// <summary>Sắp hết giờ: tích tắc mỗi giây trong 10 giây cuối.</summary>
        ClockTick,
        GameWin,
        GameLose,
        GameDraw,
    }

    /// <summary>Nhạc nền.</summary>
    public enum MusicTrack
    {
        None,
        Menu,
        TamCucTable,
        TamCucBoss,
        CoTuongBattle,
    }
}
