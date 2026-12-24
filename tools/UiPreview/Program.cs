// Xuất danh sách lệnh vẽ của từng màn (theo đúng ô UiLayout tính ra) cho nhiều cỡ màn.
// Cách dùng: dotnet run --project tools/UiPreview -- <ra.json>
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using DanGian.Cosmetics;
using DanGian.Presentation;

var screens = new (int W, int H, string Name)[]
{
    (1105, 532, "editor-1105x532"), (1920, 1080, "16x9-1920x1080"), (2400, 1080, "phone-2400x1080"), (2048, 1536, "tablet-2048x1536"),
};
var pages = new List<object>();
foreach (var (sw, sh, sname) in screens)
{
    var (w, h) = UiLayout.Canvas(sw, sh);
    var ops = new List<object>();
    object Op(string op, Box b, string text = "", float font = 18, string extra = "") =>
        new { op, x = b.X, y = b.Y, w = b.W, h = b.H, text, font, extra };

    void Grid(Box view, UiLayout.GridKind kind, bool locked)
    {
        var items = kind == UiLayout.GridKind.Cards
            ? TamCucCardSkins.All.Select(s => (s.Key, new UiLayout.GridItem(s.Group, s.Name))).ToList()
            : CoTuongSkins.All.Select(s => (s.Key, new UiLayout.GridItem(s.Group, s.Name))).ToList();
        var g = UiLayout.SkinGrid(view.W, kind, items.Select(i => i.Item2).ToList(), view.H);
        ops.Add(Op("scroll_begin", view, "", 0, g.ContentHeight.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        foreach (var (t, b) in g.Headers) ops.Add(Op("header", b, t, 22));
        foreach (var t in g.Tiles)
        {
            bool on = t.Index == 1;
            if (on) ops.Add(Op("cham_box", t.Bounds));
            ops.Add(Op(kind == UiLayout.GridKind.Cards ? "cover" : "thumb", t.Image, "", 0, kind == UiLayout.GridKind.Cards ? t.Index.ToString() : items[t.Index].Key));
            ops.Add(Op(on ? "caption_on" : "caption", t.Caption, items[t.Index].Item2.Name, UiLayout.CaptionFont));
            ops.Add(Op(on ? "button_on" : locked ? "button_off" : "button", t.Button, on ? "Đang dùng" : "Chọn", UiLayout.TileButtonFont));
        }
        ops.Add(Op("scroll_end", view));
    }

    void Page(string name)
    {
        pages.Add(new { screen = sname, page = name, w, h, ops = ops.ToList() });
        ops.Clear();
    }

    string pieceKey = CoTuongSkins.Find(CoTuongSkins.DefaultId)!.Key, cardKey = TamCucCardSkins.Find(TamCucCardSkins.DefaultId)!.Key;
    string ArtKey(UiLayout.Game g) => g == UiLayout.Game.CoTuong ? "cotuong:" + pieceKey : "tamcuc:" + cardKey;

    void Back(Box b, string t = "Trở lại") => ops.Add(Op("back", b, t, 18));
    string BoxText(Box b) => string.Join(",", new[] { b.X, b.Y, b.W, b.H }.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    void Banner(Box b, string t, float size) => ops.Add(Op("banner", b, t, size, BoxText(UiLayout.TitleSeal(b, t, size))));
    void Decor(Box b, string name) => ops.Add(Op("decor", b, "", 0, name));

    var m = UiLayout.Menu(w, h);
    ops.Add(Op("backdrop_drum", m.Drum, "", 0, "0.4"));
    ops.Add(Op("display", m.Title, "Dân Gian", UiLayout.MenuTitleFont));
    ops.Add(Op("divider", m.Divider));
    ops.Add(Op("subtitle", m.Subtitle, UiLayout.MenuSubtitle, 17));
    foreach (var (card, g) in new[] { (m.CoTuong, UiLayout.Game.CoTuong), (m.TamCuc, UiLayout.Game.TamCuc) })
    {
        ops.Add(Op("frame", card.Card));
        ops.Add(Op("art", card.Art, "", 0, ArtKey(g)));
        ops.Add(Op("display", card.Name, UiLayout.GameName(g), UiLayout.GameNameFont));
        ops.Add(Op("tagline", card.Tagline, UiLayout.GameTagline(g), 17));
        ops.Add(Op("button", card.Play, "Vào chơi", 20));
    }
    ops.Add(Op("ghost", m.Collection, "Bộ sưu tập")); ops.Add(Op("ghost", m.Settings, "Cài đặt"));
    ops.Add(Op("ghost", m.Intro, "Giới thiệu"));
    ops.Add(Op("muted_center", m.Footer, "Sức bot: Cao thủ  ·  đổi trong Cài đặt", 15));
    Page("menu");

    foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
    {
        var gp = UiLayout.GameScreen(w, h, g);
        ops.Add(Op("backdrop", new Box(0, 0, w, h)));
        Back(gp.Back, "Về menu");
        Banner(gp.Banner, UiLayout.GameName(g), 40);
        ops.Add(Op("frame", gp.Panel));
        ops.Add(Op("art", gp.Art, "", 0, ArtKey(g)));
        ops.Add(Op("muted_center", gp.Footer, "Sức bot: Cao thủ · đổi trong Cài đặt", 15));
        ops.Add(Op("label", gp.Text, UiLayout.GameText(g), 18));
        var modes = UiLayout.Modes(g);
        for (int i = 0; i < modes.Count; i++)
        {
            ops.Add(Op("button", gp.ModeButtons[i], modes[i].Name, 22));
            ops.Add(Op("note", gp.ModeNotes[i], modes[i].Note, 16));
        }
        ops.Add(Op("ghost", gp.Skins, g == UiLayout.Game.CoTuong ? "Đổi bộ quân" : "Đổi bộ bài"));
        Page(g == UiLayout.Game.CoTuong ? "game-cotuong" : "game-tamcuc");
    }

    var s = UiLayout.Settings(w, h, 4);
    ops.Add(Op("backdrop_plain", new Box(0, 0, w, h)));
    Decor(s.DecorCoupletLeft, "couplet_left"); Decor(s.DecorCoupletRight, "couplet_right");
    Decor(s.DecorDao, "dao_branch"); Decor(s.DecorMai, "mai_branch");
    Back(s.Back);
    Banner(s.Banner, "Cài đặt", 40);
    ops.Add(Op("frame", s.Panel));
    ops.Add(Op("big", s.BotHeader, UiLayout.SettingsBotHeader, 22));
    string[] lv = { "Dễ", "Vừa", "Khó", "Cao thủ" };
    for (int i = 0; i < 4; i++) ops.Add(Op(i == 2 ? "button" : "toggle_off", s.BotLevels[i], lv[i]));
    ops.Add(Op("divider", new Box(s.BotBar.X, (s.BotBar.Bottom + s.MusicLabel.Y) / 2 - s.BotBar.W / 30, s.BotBar.W, s.BotBar.W / 15)));
    ops.Add(Op("big", s.MusicLabel, "Nhạc nền", 20)); ops.Add(Op("slider", s.Music, "", 0, "0.7"));
    ops.Add(Op("big", s.SfxLabel, "Tiếng hiệu ứng", 20)); ops.Add(Op("slider", s.Sfx, "", 0, "0.85"));
    ops.Add(Op("divider", new Box(s.BotBar.X, (s.SfxLabel.Bottom + s.BoardHeader.Y) / 2 - s.BotBar.W / 30, s.BotBar.W, s.BotBar.W / 15)));
    ops.Add(Op("big", s.BoardHeader, UiLayout.SettingsViewHeader, 22));
    for (int i = 0; i < s.Views.Length; i++) ops.Add(Op(i == 0 ? "button" : "toggle_off", s.Views[i], UiLayout.SettingsViewNames[i]));
    Page("settings");

    foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
    {
        var it = UiLayout.Intro(w, h);
        ops.Add(Op("backdrop_plain", new Box(0, 0, w, h)));
        Decor(it.DecorDao, "dao_vase"); Decor(it.DecorMai, "mai_pot");
        Back(it.Back, "Về menu");
        Banner(it.Banner, "Giới thiệu", 40);
        ops.Add(Op("epigraph", it.Epigraph1, UiLayout.IntroEpigraph[0], UiLayout.IntroEpigraphFont));
        ops.Add(Op("epigraph", it.Epigraph2, UiLayout.IntroEpigraph[1], UiLayout.IntroEpigraphFont));
        ops.Add(Op("muted_center", it.EpigraphBy, UiLayout.IntroEpigraphBy, 15));
        ops.Add(Op("frame", it.Panel));
        ops.Add(Op(g == UiLayout.Game.CoTuong ? "button" : "toggle_off", it.TabCoTuong, "Cờ tướng"));
        ops.Add(Op(g == UiLayout.Game.TamCuc ? "button" : "toggle_off", it.TabTamCuc, "Tam cúc"));
        ops.Add(Op("art", it.Art, "", 0, ArtKey(g)));
        var (blocks, height) = UiLayout.IntroContent(g, it.View.W);
        ops.Add(Op("scroll_begin", it.View, "", 0, height.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        foreach (var bl in blocks)
            ops.Add(bl.Header ? Op("section", bl.Box, bl.Text, UiLayout.IntroHeaderFont) : Op("label", bl.Box, bl.Text, UiLayout.IntroBodyFont));
        ops.Add(Op("scroll_end", it.View));
        Page(g == UiLayout.Game.CoTuong ? "intro-cotuong" : "intro-tamcuc");
    }

    foreach (var kind in new[] { UiLayout.GridKind.Cards, UiLayout.GridKind.Pieces })
    {
        var c = UiLayout.Collection(w, h);
        ops.Add(Op("backdrop", new Box(0, 0, w, h)));
        Back(c.Back);
        Banner(c.Banner, "Bộ sưu tập", 36);
        ops.Add(Op("frame", c.Panel));
        ops.Add(Op(kind == UiLayout.GridKind.Cards ? "button" : "toggle_off", c.TabCards, "Bài Tam cúc"));
        ops.Add(Op(kind == UiLayout.GridKind.Pieces ? "button" : "toggle_off", c.TabPieces, "Cờ tướng"));
        Grid(c.View, kind, false);
        Page(kind == UiLayout.GridKind.Cards ? "collection-cards" : "collection-pieces");
    }

    var r = UiLayout.Ready(w, h, 3);
    ops.Add(Op("table", new Box(0, 0, w, h)));
    ops.Add(Op("shade", new Box(0, 0, w, h)));
    ops.Add(Op("frame", r.Panel));
    Back(r.Leave, "Rời bàn");
    ops.Add(Op("big", r.Title, "Sẵn sàng ván bài · chọn bộ bài", 22));
    ops.Add(Op("big_right", r.Timer, "Còn 42 giây", 22));
    ops.Add(Op("bar", r.Bar, "", 0, "0.7"));
    Grid(r.View, UiLayout.GridKind.Cards, false);
    string[] bots = { "Ông đồ: đã sẵn sàng", "Cô Ba: đang chọn...", "Bà cụ: đã sẵn sàng" };
    for (int i = 0; i < 3; i++) ops.Add(Op("label_mid", r.Bots[i], bots[i], 16));
    ops.Add(Op("button", r.Ready, "Sẵn sàng", 20));
    Page("ready");

    // Bàn cờ 2D: một thế giữa ván (cờ thường) và một thế cờ úp đầu ván, kèm bảng tuỳ chọn và bảng kết quả.
    foreach (var variant in new[] { "classic", "coup", "menu", "result" })
    {
        var t = UiLayout.CoTuongTable(w, h);
        float ps = UiLayout.PieceSize(t.Board);
        Box At(int sq, float k = 1f) { var (x, y) = UiLayout.BoardPoint(t.Board, sq % 9, sq / 9); return new Box(x - ps * k / 2, y - ps * k / 2, ps * k, ps * k); }
        ops.Add(Op("backdrop_plain", new Box(0, 0, w, h)));
        ops.Add(Op("board2d", t.Board, "", 0, pieceKey));
        DanGian.CoTuong.ICoTuongMatch g;
        if (variant == "coup") g = new DanGian.CoTuong.CoUpGame(3);
        else
        {
            var cg = new DanGian.CoTuong.CoTuongGame(mode: DanGian.Core.MatchMode.Solo);
            foreach (var mv in new[] { "h2e2", "h9g7", "h0g2", "i9h9", "b2b6", "b9c7", "b6e6", "a9a8" }) cg.MakeMove(mv);
            g = cg;
        }
        int sel = variant == "classic" ? DanGian.CoTuong.Square.ParseIccs("e2") : -1;
        if (variant != "coup")
        {
            ops.Add(Op("mark", At(DanGian.CoTuong.Square.ParseIccs("a9"), 0.55f), "", 0, "mark_ring:cham"));
            ops.Add(Op("mark", At(DanGian.CoTuong.Square.ParseIccs("a8"), 1.35f), "", 0, "mark_glow:hoe"));
        }
        for (int sq = 0; sq < 90; sq++)
        {
            var sp = g.See(sq);
            if (sp.IsNone || sq == sel) continue;
            ops.Add(Op("piece", At(sq), "", 0, PieceCode(sp)));
        }
        if (sel >= 0)
        {
            foreach (var mv in g.LegalMoves.Where(m => m.From == sel))
                ops.Add(g.See(mv.To).IsNone ? Op("mark", At(mv.To, 0.32f), "", 0, "mark_dot:luc") : Op("mark", At(mv.To, 1.08f), "", 0, "mark_ring:son"));
            ops.Add(Op("piece_lifted", At(sel, 1.1f), "", 0, PieceCode(g.See(sel))));
        }
        foreach (var (card, name, red, clock, move) in new[] { (t.Opponent, "Máy · Cao thủ", false, "9:41", ""), (t.Me, "Bạn", true, "9:12", "nước 0:47") })
        {
            ops.Add(Op(red ? "plate_on" : "plate", card.Card));
            ops.Add(Op("mark", card.Dot, "", 0, red ? "mark_dot:son" : "mark_dot:than"));
            ops.Add(Op("big", card.Name, name, UiLayout.PlayerCardFont));
            ops.Add(Op("clock", card.Clock, clock, UiLayout.ClockFont, red ? "cham" : "muted"));
            if (move.Length > 0) ops.Add(Op("note", card.MoveClock, move, UiLayout.MoveClockFont));
            string[] taken = red ? new[] { "b4", "b7", "b7", "b6" } : new[] { "r7" };
            for (int i = 0; i < taken.Length; i++) ops.Add(Op("piece", UiLayout.CapturedSlot(card.Captured, i), "", 0, taken[i]));
        }
        ops.Add(Op("plate", t.Status));
        ops.Add(Op("status", t.Status.Inset(14, 10), "Lượt bạn\n" + (variant == "coup" ? "Cờ úp · 10 phút" : "Cờ tướng · 10 phút"), 18, "cham"));
        ops.Add(Op("ghost", t.Hint, "Gợi ý"));
        ops.Add(Op("ghost", t.Menu, "Tuỳ chọn"));
        if (variant == "menu")
        {
            ops.Add(Op("shade", new Box(0, 0, w, h)));
            ops.Add(Op("frame", t.Sheet));
            ops.Add(Op("section", t.SheetTitle, "Tuỳ chọn ván", 24));
            ops.Add(Op("close", t.SheetClose));
            for (int i = 0; i < t.SheetButtons.Length; i++) ops.Add(Op(i == 3 ? "button" : "ghost", t.SheetButtons[i], UiLayout.CoTuongMenuItems[i]));
        }
        if (variant == "result")
        {
            ops.Add(Op("shade", new Box(0, 0, w, h)));
            ops.Add(Op("frame", t.Result));
            ops.Add(Op("display", t.ResultTitle, "Bạn thắng!", 40));
            ops.Add(Op("muted_center", t.ResultReason, "Chiếu bí Tướng máy.", 18));
            ops.Add(Op("button", t.ResultAgain, "Ván mới", 20));
            ops.Add(Op("ghost", t.ResultLeave, "Về menu", 20));
        }
        Page("ingame-cotuong-" + variant);
    }

    // Chiếu Tam cúc 2D giữa ván: Ông đồ dẫn đôi Xe đen, Cô Ba chặn đôi Xe đỏ, Bà cụ úp, tới lượt mình (đang chọn đôi Sĩ đỏ).
    foreach (var variant in new[] { "classic", "run", "menu" })
    {
        bool run = variant == "run";
        var th = UiLayout.TamCucHud(w, h);
        var t = UiLayout.TamCucTable(w, h);
        string C(int col, int row) => cardKey + ":" + col + ":" + row;
        string back = cardKey + ":7:0";
        ops.Add(Op("table2d", new Box(0, 0, w, h), "", 0, t.Trick.X + "," + t.Trick.Y + "," + t.Trick.W + "," + (t.Hand.Bottom - t.Trick.Y)));
        // ghế máy
        int[] face = { 0, 2, 3, 5 };
        string[] seatName = { "Bạn", "Ông đồ", "Cô Ba", "Bà cụ" };
        int[] won = { 0, 0, 1, 0 };
        for (int s2 = 0; s2 < 4; s2++)
        {
            var st = t.Seats[s2];
            ops.Add(Op("plate", st.Plate));
            if (s2 != 0) ops.Add(Op("face", st.Face, "", 0, face[s2].ToString()));
            ops.Add(s2 == 0 ? Op("clock", st.Name, seatName[s2], UiLayout.SeatNameFont, "cham") : Op("big", st.Name, seatName[s2], UiLayout.SeatNameFont));
            ops.Add(Op("note", st.Count, "ăn " + won[s2], UiLayout.SeatCountFont));
            if (s2 != 0) for (int i = 0; i < 5; i++) ops.Add(Op("tcard", UiLayout.TamCucBackSlot(t, s2, i, 5), "", 0, back));
            if (won[s2] > 0) for (int i = 0; i < 4; i++) ops.Add(Op("tcard_h", UiLayout.TamCucPileSlot(t, s2, i), "", 0, back));
        }
        // giữa chiếu
        var plays = new[] { ("Ông đồ", new[] { C(3, 1), C(3, 1) }), ("Cô Ba", new[] { C(3, 0), C(3, 0) }), ("Bà cụ", new[] { back, back }) };
        for (int pl = 0; pl < plays.Length; pl++)
        {
            for (int i = 0; i < 2; i++)
            {
                var (card, group) = UiLayout.TamCucTrickSlot(t, 2, pl, i);
                ops.Add(Op("tcard", card, "", 0, plays[pl].Item2[i]));
                if (i == 0)
                {
                    var lb = UiLayout.TamCucTrickLabel(group, plays[pl].Item1);
                    ops.Add(Op("plate", lb));
                    ops.Add(Op("muted_center", lb, plays[pl].Item1, UiLayout.TrickLabelFont));
                }
            }
        }
        // tay bài: 7 lá, đôi Sĩ đỏ đang chọn
        var hand = new[] { C(0, 1), C(1, 0), C(1, 0), C(2, 1), C(4, 0), C(5, 0), C(6, 1) };
        for (int i = 0; i < hand.Length; i++)
            ops.Add(Op("tcard", UiLayout.TamCucHandSlot(t, i, hand.Length, i == 1 || i == 2), "", 0, hand[i]));
        // thanh trên
        ops.Add(Op("plate", th.Bar));
        ops.Add(Op(variant == "menu" ? "button" : "ghost", th.Menu, "Menu"));
        ops.Add(Op("status", th.Status, run ? "Phủ quan · 120/150 điểm · ván 3/3 · mạng 3\nLượt bạn: ra 2 lá (chặn hoặc úp)" : "Lượt bạn: ra 2 lá (chặn hoặc úp)", run ? 16 : 19, "cham"));
        ops.Add(Op("score", th.Score, "Lượt ăn   Bạn 0   Ông đồ 0   Cô Ba 1   Bà cụ 0", 16));
        ops.Add(Op("message", t.Message, run ? "Lệ làng: Lá Tốt đỏ được tính như Tốt đen khi so bài trong cả chặng này." : "Cô Ba ăn lượt 1 (Tướng đỏ).", 17));
        // nút
        ops.Add(Op("plate", t.Actions));
        ops.Add(Op("gold", t.Play, "Đánh →"));
        ops.Add(Op("ghost", t.Hide, "← Úp"));
        ops.Add(Op("ghost", t.Clear, "Bỏ chọn"));
        ops.Add(Op("muted_center", t.Hint, UiLayout.TamCucActionHint, UiLayout.ActionHintFont));
        ops.Add(Op("call", t.Chung, "Chưng!", 22));
        if (run)
            for (int i = 0; i < 3; i++) ops.Add(Op("bua", UiLayout.TamCucBuaSlot(t, i), new[] { "Bùa Táo quân", "Bùa Thần tài", "Bùa Ông Địa" }[i]));
        if (variant != "menu")
        {
            var avoid = new List<Box> { new Box(0, 0, w, th.Bar.Bottom + 6), t.HandTouch, t.Actions, t.Chung, t.Message };
            for (int s2 = 1; s2 < 4; s2++) avoid.Add(t.Seats[s2].Plate);
            var f = t.Seats[2].Face;
            var bb = UiLayout.PlaceBubble(w, h, f.X + f.W / 2, f.Bottom, "Cao hơn một bậc!", false, avoid);
            ops.Add(Op("bubble", bb.Box, "Cao hơn một bậc!", UiLayout.BubbleFont,
                string.Join(",", new[] { bb.BaseX, bb.BaseY, bb.TipX, bb.TipY }.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture)))));
        }
        else
        {
            ops.Add(Op("frame", th.Sheet));
            var inner = th.Sheet.Inset(UiLayout.FramePadX, UiLayout.FramePadY);
            ops.Add(Op("big", new Box(inner.X, inner.Y, 200, 48), "Tuỳ chọn", 22));
            ops.Add(Op("close", new Box(inner.Right - 48, inner.Y, 48, 48)));
            ops.Add(Op("button", new Box(inner.X, inner.Y + 56, inner.W, 46), "Gợi ý nước bài"));
            Back(new Box(inner.X, inner.Bottom - 48, 160, 48), "Về menu");
        }
        Page(variant == "classic" ? "ingame-tamcuc" : "ingame-tamcuc-" + variant);
    }
}
static string PieceCode(DanGian.CoTuong.SeenPiece p) =>
    (p.Side == DanGian.CoTuong.Side.Red ? "r" : "b") + (p.Hidden ? "?" : ((int)p.Type).ToString());

System.IO.File.WriteAllText(args.Length > 0 ? args[0] : "ui_preview.json",
    JsonSerializer.Serialize(pages, new JsonSerializerOptions { WriteIndented = false }));
System.Console.WriteLine(pages.Count + " màn");
