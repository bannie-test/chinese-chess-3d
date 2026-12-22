using System.Collections.Generic;

namespace DanGian.TamCuc
{
    /// <summary>Ngữ cảnh truyền vào modifier khi kiểm tra / so sánh một lượt ra bài.</summary>
    public sealed class PlayContext
    {
        public int Seat { get; }
        public int TrickIndex { get; }
        public bool IsLead { get; }

        public PlayContext(int seat, int trickIndex, bool isLead)
        {
            Seat = seat;
            TrickIndex = trickIndex;
            IsLead = isLead;
        }
    }

    /// <summary>Ngữ cảnh khi một lượt (trick) kết thúc.</summary>
    public sealed class TrickWonContext
    {
        public int WinnerSeat { get; }
        public int TrickIndex { get; }
        public Combo WinningCombo { get; }
        public IReadOnlyList<Card> CapturedCards { get; }

        public TrickWonContext(int winnerSeat, int trickIndex, Combo winningCombo, IReadOnlyList<Card> capturedCards)
        {
            WinnerSeat = winnerSeat;
            TrickIndex = trickIndex;
            WinningCombo = winningCombo;
            CapturedCards = capturedCards;
        }
    }

    /// <summary>
    /// Modifier ("lá Bùa / Ấn ký") cho chế độ chơi đơn roguelike. Mỗi hook nhận kết quả của luật gốc
    /// (và của các modifier trước đó) rồi trả về kết quả mới; mặc định giữ nguyên.
    /// Chỉ dùng được khi <see cref="DanGian.Core.MatchMode.Solo"/>; game sẽ từ chối modifier ở trận có người thật.
    /// Modifier có thể giữ trạng thái, nên tạo instance mới cho mỗi ván.
    /// </summary>
    public abstract class TamCucModifier
    {
        /// <summary>Mã định danh ổn định, dùng để lưu tiến trình và đồng bộ.</summary>
        public abstract string Id { get; }

        /// <summary>Đổi cách nhận diện bộ bài. Trả null nghĩa là không hợp lệ.</summary>
        public virtual Combo? Classify(IReadOnlyList<Card> cards, Combo? current, PlayContext context) => current;

        /// <summary>
        /// Đổi kết quả so sánh. Giá trị &gt; 0: <paramref name="challenger"/> chặn được <paramref name="best"/>;
        /// null: hai bộ không so sánh được.
        /// </summary>
        public virtual int? Compare(Combo challenger, Combo best, int? current, PlayContext context) => current;

        /// <summary>Gọi sau khi một lượt có người thắng (tính điểm roguelike, kích hoạt hiệu ứng...).</summary>
        public virtual void OnTrickWon(TrickWonContext context) { }
    }
}
