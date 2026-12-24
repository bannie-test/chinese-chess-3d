using System.Collections.Generic;
using System.Linq;
using DanGian.Core;
using DanGian.CoTuong;
using DanGian.Presentation;
using DanGian.TamCuc;
using DanGian.TamCuc.Bots;
using Xunit;

namespace DanGian.Tests
{
    public class PresentationTests
    {
        private static Move M(string iccs) => Move.Parse(iccs);

        [Fact]
        public void ChessCues_MoveCaptureCheckRiver()
        {
            var start = Position.Initial();
            Assert.Equal(new[] { SoundCue.PieceMove }, CoTuongCues.ForMove(start, M("h2e2"), Side.Red, GameStatus.Ongoing));

            // Tốt đỏ ở e4 (hàng cuối sân nhà) tiến lên e5: sang sông.
            var p = Position.FromFen("3k5/9/9/9/9/4P4/9/9/9/3K5 w - - 0 1");
            var cues = CoTuongCues.ForMove(p, M("e4e5"), Side.Red, GameStatus.Ongoing);
            Assert.Contains(SoundCue.CrossRiver, cues);
            Assert.True(CoTuongCues.CrossesRiver(Side.Red, M("e4e5")));
            Assert.False(CoTuongCues.CrossesRiver(Side.Red, M("e5e6")));

            // Xe đỏ ăn xe đen và chiếu
            var q = Position.FromFen("3k5/9/9/3r5/9/9/9/9/9/3RK4 w - - 0 1");
            var capture = CoTuongCues.ForMove(q, M("d0d6"), Side.Red, GameStatus.Ongoing);
            Assert.Equal(SoundCue.PieceCapture, capture[0]);
            Assert.Contains(SoundCue.CheckGiven, capture);
            // Cùng nước đi, nhìn từ phía Đen
            var seen = CoTuongCues.ForMove(q, M("d0d6"), Side.Black, GameStatus.Ongoing);
            Assert.Equal(SoundCue.PieceCaptured, seen[0]);
            Assert.Contains(SoundCue.CheckReceived, seen);
        }

        [Fact]
        public void ChessCues_GameEnd()
        {
            var q = Position.FromFen("3k5/9/9/3r5/9/9/9/9/9/3RK4 w - - 0 1");
            Assert.Contains(SoundCue.GameWin, CoTuongCues.ForMove(q, M("d0d6"), Side.Red, GameStatus.RedWins));
            Assert.Contains(SoundCue.GameLose, CoTuongCues.ForMove(q, M("d0d6"), Side.Black, GameStatus.RedWins));
            Assert.Contains(SoundCue.GameDraw, CoTuongCues.ForMove(q, M("d0d6"), Side.Black, GameStatus.Draw));
        }

        [Fact]
        public void TamCucCues_FullGame_StartsSilentAndEndsWithResult()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var game = TamCucGame.Deal(RuleSet.Standard, seed, (int)(seed % 4));
                var bots = Enumerable.Range(0, 4).Select(s => TamCucBots.Create(BotLevel.Medium, seed + (ulong)s)).ToArray();
                while (game.Phase == GamePhase.Playing) TamCucBots.PlayTurn(game, bots[game.ToAct]);
                var tracker = new TamCucCueTracker(0);
                var all = game.GetEventsFor(0).Select(e => tracker.For(e)).ToList();
                Assert.Empty(all[0]); // tiếng chia bài do cảnh chia bài phát theo từng lá
                Assert.DoesNotContain(SoundCue.CardDeal, all.SelectMany(c => c));
                var last = all.Last();
                Assert.Contains(last.Single(), new[] { SoundCue.DealWin, SoundCue.DealLose, SoundCue.Mom });
                var flat = all.SelectMany(c => c).ToList();
                int tricks = game.Events.OfType<TrickWonEvent>().Count();
                Assert.Equal(tricks, flat.Count(c => c == SoundCue.TrickWon || c == SoundCue.TrickLost || c == SoundCue.ChungSuccess
                                               || c == SoundCue.ChungBeaten || c == SoundCue.ChungCaught));
                // Mỗi lượt có đúng một lá dẫn, và lá dẫn luôn là "đặt bài", không phải "đập bài".
                Assert.True(flat.Count(c => c == SoundCue.CardPlace) >= tricks);
                bool mom = game.Result!.Seats[0].IsMom;
                Assert.Equal(mom, last.Contains(SoundCue.Mom));
            }
        }

        [Fact]
        public void PlayedMoveCues_CoverFlipCaptureAndCheck()
        {
            var m = M("a3a4");
            var flipCapture = new PlayedMove(m, Side.Red, new Piece(Side.Red, PieceType.Horse), true, new Piece(Side.Black, PieceType.Soldier), true, true);
            Assert.Equal(new[] { SoundCue.PieceFlip, SoundCue.PieceCapture, SoundCue.CheckGiven }, CoTuongCues.ForPlayed(flipCapture, Side.Red, GameStatus.Ongoing));
            Assert.Equal(new[] { SoundCue.PieceFlip, SoundCue.PieceCaptured, SoundCue.CheckReceived }, CoTuongCues.ForPlayed(flipCapture, Side.Black, GameStatus.Ongoing));
            var quiet = new PlayedMove(m, Side.Black, new Piece(Side.Black, PieceType.Chariot), false, Piece.None, false, false);
            Assert.Equal(new[] { SoundCue.PieceMove }, CoTuongCues.ForPlayed(quiet, Side.Red, GameStatus.Ongoing));
            // Kết ván thì báo thắng/thua, không báo chiếu nữa.
            Assert.Equal(new[] { SoundCue.PieceCapture, SoundCue.GameWin },
                CoTuongCues.ForPlayed(new PlayedMove(m, Side.Red, new Piece(Side.Red, PieceType.Chariot), false, new Piece(Side.Black, PieceType.Horse), false, true), Side.Red, GameStatus.RedWins));
        }

        [Fact]
        public void CaptureSoundsHeavierThanAPlainMove()
        {
            // Ăn quân phải "đầm" hơn đi thường: năng lượng 0,15 giây đầu lớn hơn rõ.
            static double Energy(SoundCue c) => ProceduralAudio.Samples(c).Take(ProceduralAudio.Rate * 15 / 100).Sum(x => (double)x * x);
            Assert.True(Energy(SoundCue.PieceCapture) > 1.3 * Energy(SoundCue.PieceMove));
            Assert.True(Energy(SoundCue.PieceMove) > Energy(SoundCue.PiecePick));
        }

        [Fact]
        public void ProceduralAudio_EveryCueIsAudibleAndClean()
        {
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                var s = ProceduralAudio.Samples(cue);
                Assert.True(s.Length > ProceduralAudio.Rate / 20, cue + " quá ngắn");
                Assert.True(s.Length < ProceduralAudio.Rate * 3, cue + " quá dài cho một hiệu ứng");
                Assert.DoesNotContain(s, x => float.IsNaN(x) || float.IsInfinity(x));
                float peak = s.Max(System.Math.Abs);
                Assert.InRange(peak, 0.2f, 0.951f);
            }
        }

        [Fact]
        public void ProceduralMusic_LoopsAndHasEvenLoudness()
        {
            foreach (MusicTrack t in System.Enum.GetValues(typeof(MusicTrack)))
            {
                if (t == MusicTrack.None) continue;
                var s = ProceduralAudio.MusicSamples(t);
                Assert.InRange(s.Length / (float)ProceduralAudio.Rate, 15f, 40f);
                Assert.InRange(s.Max(System.Math.Abs), 0.75f, 0.951f);
                // Điểm nối vòng lặp không tạo bước nhảy lớn hơn bước lớn nhất bên trong bài.
                float maxStep = 0;
                for (int i = 1; i < s.Length; i++) maxStep = System.Math.Max(maxStep, System.Math.Abs(s[i] - s[i - 1]));
                Assert.True(System.Math.Abs(s[s.Length - 1] - s[0]) <= maxStep, t + ": nối vòng lặp bị giật");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void DealScript_DealsEightEachInSeatOrderStartingWithLeader(int leader)
        {
            var d = new TamCucDealScript(leader);
            Assert.Equal((leader + 3) % 4, d.Dealer);
            Assert.Equal(32, d.Steps.Count);
            Assert.Equal(leader, d.Steps[0].Seat);                     // lá đầu tới người dẫn
            Assert.True(d.Steps[0].Time >= TamCucDealScript.ShuffleSeconds); // xào xong mới chia
            for (int i = 0; i < 32; i++)
            {
                Assert.Equal((leader + i) % 4, d.Steps[i].Seat);        // vòng theo chiều ghế tăng dần
                Assert.Equal(i / 4, d.Steps[i].Round);
                if (i > 0) Assert.True(d.Steps[i].Time > d.Steps[i - 1].Time);
            }
            foreach (int seat in Enumerable.Range(0, 4))
                Assert.Equal(Enumerable.Range(0, 8), d.Steps.Where(x => x.Seat == seat).Select(x => x.Round));
            Assert.True(d.Duration > d.Steps[31].Time + TamCucDealScript.CardFlight);
            Assert.InRange(d.Duration, 2.5f, 5f); // đủ thấy cảnh chia, không bắt người chơi chờ lâu
        }

        [Fact]
        public void PresentationLayer_IsNotReferencedByRules()
        {
            foreach (var asm in new[] { typeof(TamCucGame).Assembly, typeof(Position).Assembly, typeof(MatchMode).Assembly })
                Assert.DoesNotContain(asm.GetReferencedAssemblies(), r => r.Name == "DanGian.Presentation");
        }
    }
}
