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
        ops.Add(Op(g == UiLayout.Game.TamCuc ? "button_hover" : "button", card.Play, "Vào chơi", 20));
    }
    ops.Add(Op("ghost_hover", m.Collection, "Bộ sưu tập")); ops.Add(Op("ghost", m.Settings, "Cài đặt"));
    ops.Add(Op("ghost", m.Intro, "Giới thiệu"));
    ops.Add(Op("muted_center", m.Footer, "Sức bot: Cao thủ  ·  đổi trong Cài đặt", 15));
    Page("menu");

    foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
    {
        var gp = UiLayout.GameScreen(w, h, g);
        ops.Add(Op("backdrop", new Box(0, 0, w, h)));
        Back(gp.Back, "Về menu");
        ops.Add(Op("banner", gp.Banner, UiLayout.GameName(g), 40));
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
    ops.Add(Op("backdrop", new Box(0, 0, w, h)));
    Back(s.Back);
    ops.Add(Op("banner", s.Banner, "Cài đặt", 40));
    ops.Add(Op("frame", s.Panel));
    ops.Add(Op("big", s.BotHeader, "Sức bot", 22));
    string[] lv = { "Dễ", "Vừa", "Khó", "Cao thủ" };
    for (int i = 0; i < 4; i++) ops.Add(Op(i == 3 ? "button" : i == 1 ? "toggle_hover" : "toggle_off", s.BotLevels[i], lv[i]));
    ops.Add(Op("big", s.SoundHeader, "Âm thanh", 22));
    ops.Add(Op("label_mid", s.SfxLabel, "Hiệu ứng")); ops.Add(Op("slider", s.Sfx, "", 0, "0.8"));
    ops.Add(Op("label_mid", s.MusicLabel, "Nhạc nền")); ops.Add(Op("slider", s.Music, "", 0, "0.5"));
    ops.Add(Op("big", s.BoardHeader, "Bàn chơi", 22));
    ops.Add(Op("ghost", s.TamCucView, "Tam cúc: nhìn 3D"));
    Page("settings");

    foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
    {
        var it = UiLayout.Intro(w, h);
        ops.Add(Op("backdrop", new Box(0, 0, w, h)));
        Back(it.Back, "Về menu");
        ops.Add(Op("banner", it.Banner, "Giới thiệu", 40));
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
        ops.Add(Op("banner", c.Banner, "Bộ sưu tập", 36));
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
    string[] bots = { "Bot Đông: đã sẵn sàng", "Bot Bắc: đang chọn...", "Bot Tây: đã sẵn sàng" };
    for (int i = 0; i < 3; i++) ops.Add(Op("label_mid", r.Bots[i], bots[i], 16));
    ops.Add(Op("button", r.Ready, "Sẵn sàng", 20));
    Page("ready");

    var ch = UiLayout.CoTuongHud(w, h);
    ops.Add(Op("board", new Box(0, 0, w, h), "", 0, pieceKey));
    ops.Add(Op("frame", ch.Panel));
    ops.Add(Op("display_left", ch.Title, "Cờ tướng", 30));
    ops.Add(Op("status", ch.Status, "Lượt bạn (Đỏ) — CHIẾU TƯỚNG!", 18, "son"));
    ops.Add(Op("button", ch.NewGame, "Ván mới"));
    ops.Add(Op("ghost", ch.Hint, "Gợi ý"));
    ops.Add(Op("ghost", ch.View, "Nhìn từ trên"));
    Back(ch.Back, "Về menu");
    Page("ingame-cotuong");

    foreach (bool sheet in new[] { false, true })
    {
        var th = UiLayout.TamCucHud(w, h);
        ops.Add(Op("table", new Box(0, 0, w, h)));
        ops.Add(Op("plate", th.Bar));
        ops.Add(Op(sheet ? "button" : "ghost", th.Menu, "Menu"));
        ops.Add(Op("status", th.Status, "Phủ quan · 120/150 điểm · ván 3/3 · mạng 3\nLượt bạn: ra 3 lá (chặn hoặc úp)", 16, "cham"));
        ops.Add(Op("score", th.Score, UiLayout.TamCucScoreSample, 16));
        ops.Add(Op("message", th.Message, "Bot Phải ăn lượt 2 (đôi Xe đỏ).", 17));
        if (sheet)
        {
            ops.Add(Op("frame", th.Sheet));
            var inner = th.Sheet.Inset(UiLayout.FramePadX, UiLayout.FramePadY);
            ops.Add(Op("big", new Box(inner.X, inner.Y, 200, 48), "Tuỳ chọn", 22));
            ops.Add(Op("close", new Box(inner.Right - 48, inner.Y, 48, 48)));
            ops.Add(Op("button", new Box(inner.X, inner.Y + 56, inner.W, 46), "Gợi ý nước bài"));
            ops.Add(Op("ghost", new Box(inner.X, inner.Y + 110, inner.W, 46), "Xem 2D (nhìn từ trên)"));
            Back(new Box(inner.X, inner.Bottom - 48, 160, 48), "Về menu");
        }
        Page(sheet ? "ingame-tamcuc-menu" : "ingame-tamcuc");
    }
}
System.IO.File.WriteAllText(args.Length > 0 ? args[0] : "ui_preview.json",
    JsonSerializer.Serialize(pages, new JsonSerializerOptions { WriteIndented = false }));
System.Console.WriteLine(pages.Count + " màn");
