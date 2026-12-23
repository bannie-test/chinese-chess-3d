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

    var m = UiLayout.Menu(w, h);
    ops.Add(Op("backdrop_drum", m.Drum, "", 0, "0.8"));
    ops.Add(Op("display", m.Title, "DÂN GIAN", UiLayout.MenuTitleFont, "son"));
    ops.Add(Op("subtitle", m.Subtitle, UiLayout.MenuSubtitle, 17));
    foreach (var (card, g) in new[] { (m.CoTuong, UiLayout.Game.CoTuong), (m.TamCuc, UiLayout.Game.TamCuc) })
    {
        ops.Add(Op("frame", card.Card));
        ops.Add(Op("art", card.Art, "", 0, ArtKey(g)));
        ops.Add(Op("display", card.Name, UiLayout.GameName(g), UiLayout.GameNameFont, g == UiLayout.Game.CoTuong ? "son" : "cham"));
        ops.Add(Op("tagline", card.Tagline, UiLayout.GameTagline(g), 16));
        ops.Add(Op(g == UiLayout.Game.CoTuong ? "button" : "cham", card.Play, "VÀO CHƠI", 20));
    }
    ops.Add(Op("cham", m.Collection, "Bộ sưu tập skin")); ops.Add(Op("cham", m.Settings, "Cài đặt"));
    ops.Add(Op("cham", m.Intro, "Giới thiệu"));
    ops.Add(Op("caption", m.Footer, "Sức bot: Vừa  ·  đổi trong Cài đặt", 15));
    Page("menu");

    foreach (var g in new[] { UiLayout.Game.CoTuong, UiLayout.Game.TamCuc })
    {
        var gp = UiLayout.GameScreen(w, h, g);
        ops.Add(Op("backdrop", new Box(0, 0, w, h)));
        ops.Add(Op("frame", gp.Panel)); ops.Add(Op("banner", gp.Banner, UiLayout.GameName(g), 40));
        ops.Add(Op("art", gp.Art, "", 0, ArtKey(g)));
        ops.Add(Op("caption", gp.Footer, "Sức bot: Vừa · đổi trong Cài đặt", 14));
        ops.Add(Op("label", gp.Text, UiLayout.GameText(g), 17));
        var modes = UiLayout.Modes(g);
        for (int i = 0; i < modes.Count; i++)
        {
            ops.Add(Op(g == UiLayout.Game.CoTuong ? "button" : "cham", gp.ModeButtons[i], modes[i].Name, 22));
            ops.Add(Op("note", gp.ModeNotes[i], modes[i].Note, 15, g == UiLayout.Game.CoTuong ? "son" : "cham"));
        }
        ops.Add(Op("cham", gp.Skins, g == UiLayout.Game.CoTuong ? "Bộ quân" : "Bộ bài"));
        ops.Add(Op("cham", gp.Back, "Về menu"));
        Page(g == UiLayout.Game.CoTuong ? "game-cotuong" : "game-tamcuc");
    }

    var s = UiLayout.Settings(w, h, 4);
    ops.Add(Op("backdrop", new Box(0, 0, w, h)));
    ops.Add(Op("frame", s.Panel)); ops.Add(Op("banner", s.Banner, "CÀI ĐẶT", 40));
    ops.Add(Op("big", s.BotHeader, "Sức bot", 24));
    string[] lv = { "Dễ", "Vừa", "Khó", "Cao thủ" };
    for (int i = 0; i < 4; i++) ops.Add(Op(i == 1 ? "button_on" : "button", s.BotLevels[i], lv[i]));
    ops.Add(Op("big", s.SoundHeader, "Âm thanh", 24));
    ops.Add(Op("label_mid", s.SfxLabel, "Hiệu ứng")); ops.Add(Op("slider", s.Sfx, "", 0, "0.8"));
    ops.Add(Op("label_mid", s.MusicLabel, "Nhạc nền")); ops.Add(Op("slider", s.Music, "", 0, "0.5"));
    ops.Add(Op("big", s.BoardHeader, "Bàn chơi", 24));
    ops.Add(Op("button", s.TamCucView, "Tam cúc: nhìn 3D")); ops.Add(Op("button", s.CoTuongView, "Cờ tướng: sa bàn chiến trường"));
    ops.Add(Op("button", s.Done, "Xong"));
    Page("settings");

    var it = UiLayout.Intro(w, h);
    ops.Add(Op("backdrop", new Box(0, 0, w, h)));
    ops.Add(Op("frame", it.Panel)); ops.Add(Op("banner", it.Banner, "DÂN GIAN", 48));
    ops.Add(Op("big_center", it.Subtitle, UiLayout.IntroSubtitle, 22));
    ops.Add(Op("drum", it.LeftDrum, "", 0, "son")); ops.Add(Op("title", it.LeftTitle, "Cờ tướng", 28, "son"));
    ops.Add(Op("label", it.LeftText, UiLayout.IntroCoTuong, 17));
    ops.Add(Op("drum", it.RightDrum, "", 0, "cham")); ops.Add(Op("title", it.RightTitle, "Tam cúc", 28, "cham"));
    ops.Add(Op("label", it.RightText, UiLayout.IntroTamCuc, 17));
    ops.Add(Op("label", it.Note, UiLayout.IntroNote, 14));
    ops.Add(Op("button", it.Play, "VÀO CHƠI", 22));
    Page("intro");

    foreach (var kind in new[] { UiLayout.GridKind.Cards, UiLayout.GridKind.Pieces })
    {
        var c = UiLayout.Collection(w, h);
        ops.Add(Op("backdrop", new Box(0, 0, w, h)));
        ops.Add(Op("frame", c.Panel)); ops.Add(Op("banner", c.Banner, "BỘ SƯU TẬP SKIN", 32));
        ops.Add(Op("label", c.Note, UiLayout.CollectionNote, 14));
        ops.Add(Op(kind == UiLayout.GridKind.Cards ? "button_on" : "button", c.TabCards, "Bài Tam cúc"));
        ops.Add(Op(kind == UiLayout.GridKind.Pieces ? "button_on" : "button", c.TabPieces, "Cờ tướng"));
        Grid(c.View, kind, false);
        ops.Add(Op("button", c.Close, "Đóng"));
        Page(kind == UiLayout.GridKind.Cards ? "collection-cards" : "collection-pieces");
    }

    var r = UiLayout.Ready(w, h, 3);
    ops.Add(Op("table", new Box(0, 0, w, h)));
    ops.Add(Op("shade", new Box(0, 0, w, h)));
    ops.Add(Op("frame", r.Panel));
    ops.Add(Op("big", r.Title, "Sẵn sàng · chọn bộ bài cho ván này", 24));
    ops.Add(Op("big_right", r.Timer, "Còn 42 giây", 24));
    ops.Add(Op("bar", r.Bar, "", 0, "0.7"));
    ops.Add(Op("label", r.Note, UiLayout.ReadyNote, 14));
    Grid(r.View, UiLayout.GridKind.Cards, false);
    string[] bots = { "Bot Đông: đã sẵn sàng", "Bot Bắc: đang chọn...", "Bot Tây: đã sẵn sàng" };
    for (int i = 0; i < 3; i++) ops.Add(Op("label_mid", r.Bots[i], bots[i], 15));
    ops.Add(Op("button", r.Ready, "SẴN SÀNG", 18));
    Page("ready");
}
System.IO.File.WriteAllText(args.Length > 0 ? args[0] : "ui_preview.json",
    JsonSerializer.Serialize(pages, new JsonSerializerOptions { WriteIndented = false }));
System.Console.WriteLine(pages.Count + " màn");
