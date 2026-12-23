using System.Collections.Generic;
using DanGian.TamCuc;

namespace DanGian.Presentation
{
    /// <summary>
    /// Chọn âm thanh cho sự kiện Tam cúc, theo góc nhìn của một ghế.
    /// Chỉ dùng sự kiện đã che (<see cref="TamCucGame.GetEventsFor"/>), nên không thể lộ bài qua âm thanh.
    /// </summary>
    public sealed class TamCucCueTracker
    {
        private readonly int _viewer;
        private int _chungCaller = -1;

        public TamCucCueTracker(int viewerSeat) { _viewer = viewerSeat; }

        public IReadOnlyList<SoundCue> For(TamCucEvent e)
        {
            var cues = new List<SoundCue>(2);
            switch (e)
            {
                case GameStartedEvent _:
                    _chungCaller = -1;
                    _lastTrick = -1;
                    // Không phát gì: tiếng xào và chia từng lá do cảnh chia bài phát, khớp với lá bay (TamCucDealScript).
                    break;

                case CardsPlayedEvent p:
                    bool lead = IsLead(p);
                    if (p.CalledChung)
                    {
                        _chungCaller = p.Seat;
                        cues.Add(SoundCue.ChungCall);
                    }
                    if (p.FaceDown) cues.Add(SoundCue.CardFaceDown);
                    else if (!lead && p.IsNowWinning) cues.Add(SoundCue.CardSlam);
                    else cues.Add(SoundCue.CardPlace);
                    break;

                case TrickWonEvent w:
                    if (w.IsLastTrick && _chungCaller >= 0)
                    {
                        if (_chungCaller == _viewer)
                            cues.Add(w.WinnerSeat == _viewer ? SoundCue.ChungSuccess : SoundCue.ChungBeaten);
                        else if (w.WinnerSeat == _viewer) cues.Add(SoundCue.ChungCaught);
                        else cues.Add(SoundCue.TrickLost);
                    }
                    else cues.Add(w.WinnerSeat == _viewer ? SoundCue.TrickWon : SoundCue.TrickLost);
                    break;

                case GameEndedEvent end:
                    var me = end.Result.Seats[_viewer];
                    if (me.IsMom) cues.Add(SoundCue.Mom);
                    else cues.Add(IsDealWinner(end.Result) ? SoundCue.DealWin : SoundCue.DealLose);
                    break;
            }
            return cues;
        }

        private int _lastTrick = -1;

        /// <summary>Lá đầu tiên của mỗi lượt là lá dẫn.</summary>
        private bool IsLead(CardsPlayedEvent p)
        {
            bool lead = p.TrickIndex != _lastTrick;
            _lastTrick = p.TrickIndex;
            return lead;
        }

        /// <summary>"Ù": chưng thành công, hoặc thắng nhiều lượt nhất (không chia ngôi với ai).</summary>
        private bool IsDealWinner(TamCucResult result)
        {
            if (result.Chung != null && result.Chung.Succeeded) return result.Chung.CallerSeat == _viewer;
            int mine = result.Seats[_viewer].TricksWon;
            foreach (var s in result.Seats)
                if (s.Seat != _viewer && s.TricksWon >= mine) return false;
            return true;
        }
    }
}
