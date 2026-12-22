using System.Collections.Generic;
using System.Linq;

namespace DanGian.TamCuc.Bots
{
    /// <summary>
    /// Mọi thứ bot được phép biết khi ra quyết định: góc nhìn của ghế mình, lịch sử sự kiện đã che,
    /// và các nước hợp lệ. Bot KHÔNG nhận đối tượng <see cref="TamCucGame"/>, nên về cấu trúc
    /// không thể nhìn trộm bài người khác: bot chơi công bằng như người.
    /// </summary>
    public sealed class TamCucBotInput
    {
        public RuleSet Rules { get; }
        public int Seat { get; }
        public PlayerView View { get; }
        public IReadOnlyList<TamCucEvent> Events { get; }
        public IReadOnlyList<PlayOption> LegalPlays { get; }

        public TamCucBotInput(RuleSet rules, int seat, PlayerView view, IReadOnlyList<TamCucEvent> events, IReadOnlyList<PlayOption> legalPlays)
        {
            Rules = rules;
            Seat = seat;
            View = view;
            Events = events;
            LegalPlays = legalPlays;
        }

        public static TamCucBotInput From(TamCucGame game, int seat) =>
            new TamCucBotInput(game.Rules, seat, game.GetView(seat), game.GetEventsFor(seat).ToList(), game.GetLegalPlays(seat));

        public bool IsLeading => View.CurrentTrick.Count == 0;

        /// <summary>Các lá ghế này chưa từng thấy: nằm trên tay người khác hoặc đã bị họ úp.</summary>
        public List<Card> UnseenCards()
        {
            var seen = new HashSet<int>(View.Hand.Select(c => (int)c.Id));
            foreach (var e in Events.OfType<CardsPlayedEvent>())
                if (e.Cards != null)
                    foreach (var c in e.Cards) seen.Add(c.Id);
            return Deck.All.Where(c => !seen.Contains(c.Id)).ToList();
        }
    }

    /// <summary>Bot Tam cúc: chọn một nước trong <see cref="TamCucBotInput.LegalPlays"/>.</summary>
    public interface ITamCucBot
    {
        PlayOption Choose(TamCucBotInput input);
    }
}
