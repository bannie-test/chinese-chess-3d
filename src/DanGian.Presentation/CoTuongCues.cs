using System.Collections.Generic;
using DanGian.CoTuong;

namespace DanGian.Presentation
{
    /// <summary>Chọn âm thanh cho một nước cờ, theo góc nhìn của một bên.</summary>
    public static class CoTuongCues
    {
        /// <param name="before">Thế cờ TRƯỚC khi đi (không bị thay đổi).</param>
        /// <param name="move">Nước đi hợp lệ.</param>
        /// <param name="viewer">Bên đang xem (người chơi).</param>
        /// <param name="status">Trạng thái ván sau nước đi.</param>
        public static IReadOnlyList<SoundCue> ForMove(Position before, Move move, Side viewer, GameStatus status)
        {
            var cues = new List<SoundCue>(3);
            var mover = before[move.From];
            var target = before[move.To];
            bool mine = mover.Side == viewer;

            if (!target.IsNone) cues.Add(mine ? SoundCue.PieceCapture : SoundCue.PieceCaptured);
            else cues.Add(SoundCue.PieceMove);

            if (CrossesRiver(mover.Side, move)) cues.Add(SoundCue.CrossRiver);

            if (status != GameStatus.Ongoing)
            {
                cues.Add(status == GameStatus.Draw ? SoundCue.GameDraw
                    : (status == GameStatus.RedWins) == (viewer == Side.Red) ? SoundCue.GameWin : SoundCue.GameLose);
                return cues;
            }

            var after = before.Clone();
            after.MakeMove(move);
            var opponent = mover.Side == Side.Red ? Side.Black : Side.Red;
            if (after.IsInCheck(opponent)) cues.Add(mine ? SoundCue.CheckGiven : SoundCue.CheckReceived);
            return cues;
        }

        /// <summary>
        /// Âm thanh cho một nước đã đi (cờ thường và cờ úp): lật quân, ăn / bị ăn hoặc đặt quân, qua sông,
        /// rồi kết ván hoặc chiếu. Nước của đối phương ăn quân mình là "bị ăn".
        /// </summary>
        public static IReadOnlyList<SoundCue> ForPlayed(PlayedMove r, Side viewer, GameStatus status)
        {
            var cues = new List<SoundCue>(4);
            bool mine = r.Mover == viewer;
            if (r.Revealed) cues.Add(SoundCue.PieceFlip);
            cues.Add(r.IsCapture ? (mine ? SoundCue.PieceCapture : SoundCue.PieceCaptured) : SoundCue.PieceMove);
            if (CrossesRiver(r.Mover, r.Move)) cues.Add(SoundCue.CrossRiver);
            if (status != GameStatus.Ongoing)
                cues.Add(status == GameStatus.Draw ? SoundCue.GameDraw
                    : (status == GameStatus.RedWins) == (viewer == Side.Red) ? SoundCue.GameWin : SoundCue.GameLose);
            else if (r.GivesCheck) cues.Add(mine ? SoundCue.CheckGiven : SoundCue.CheckReceived);
            return cues;
        }

        /// <summary>Nước đi đưa quân từ phần sân nhà sang phần sân đối phương.</summary>
        public static bool CrossesRiver(Side side, Move move) =>
            Square.OnOwnHalf(side, Square.Rank(move.From)) && !Square.OnOwnHalf(side, Square.Rank(move.To));
    }
}
