# Dân Gian 3D: lõi luật

Lõi luật thuần C# cho game mobile **Cờ tướng** và **Tam cúc**, cùng hệ thống **vật phẩm trang trí**
(skin, animation, huy hiệu) được thiết kế để không thể ảnh hưởng tới kết quả ván đấu.

Toàn bộ code không phụ thuộc Unity. Mỗi thư viện build ra hai đích:

- `net10.0`: cho server trọng tài khi đấu online, công cụ và test (cần .NET 10 SDK, ghim trong `global.json`).
- `netstandard2.1` với C# 9: đúng mức mà Unity 6.x biên dịch script, kể cả Unity 6000.7.
  Khi Unity 7 hỗ trợ chính thức .NET 10 / C# 14, chỉ cần nâng `LangVersion` trong `Directory.Build.props`.

## Cấu trúc

```
src/
  DanGian.Core/       RNG tất định (xoshiro256**), MatchMode, BotLevel, Elo xếp hạng, IGameEvent, RuleViolationException
  DanGian.TamCuc/     Bộ bài 32 lá, nhận diện / so sánh bộ, RuleSet cấu hình được, luồng ván 4 người, chưng lượt chót,
                      PlayerView (che bài người khác), sự kiện có che, hook modifier (lá Bùa),
                      Bots/: bot Heuristic và Monte Carlo (4 mức), gợi ý nước đi
                      Scoring/: bảng điểm cuối ván tổng bằng 0 (lượt, móm, chưng) kèm sổ "ai trả ai"
                      Run/: chế độ Hành trình (bản đồ chặng, lá bùa, lệ làng, mạng, phần thưởng)
  DanGian.CoTuong/    Bàn 9x10, sinh nước đúng luật (cản chân Mã, mắt Tượng, ngòi Pháo, lộ mặt tướng),
                      FEN, ICCS, Zobrist, chiếu bí / hết nước, lặp nước, chiếu dai, giới hạn nước, hồi nước (chỉ Solo),
                      Bots/: alpha-beta có iterative deepening, quiescence, bảng chuyển vị (4 mức), gợi ý nước đi
  DanGian.Cosmetics/  Catalog + CosmeticPolicy, Inventory, Loadout, PublicSnapshot, EmoteThrottle
  DanGian.Presentation/  Chọn âm thanh theo sự kiện và âm thanh tổng hợp; chỉ đọc luật, luật không biết lớp này
unity/                Project Unity chơi thử (dùng src/ làm local package), xem unity/README.md
web/DanGian.Web/      Bản web (Blazor WebAssembly) dùng lại src/; ảnh độ phân giải cao trong wwwroot/art/
tests/
  DanGian.Tests/      96 test: perft cờ tướng, ván Tam cúc mô phỏng, sức mạnh bot, lá bùa, hành trình, âm thanh, kiến trúc công bằng
docs/
  tam-cuc-rules.md    Luật Tam cúc chuẩn đã xác nhận và các tuỳ chọn
  fairness.md         Thiết kế "bán đồ đẹp mà không phá công bằng"
  bots.md             Bot AI: các mức, cách hoạt động, số đo sức mạnh
  scoring.md          Bảng điểm Tam cúc và xếp hạng Elo
  game-design.md      Tài liệu thiết kế game: Hành trình, lá bùa, bản đồ cờ tướng, âm thanh, lộ trình, nhật ký lỗi
```

## Chạy test

```bash
dotnet test          # chỉ test
./tools/check.sh     # test + biên dịch thử mã Unity + kiểm tài nguyên + ảnh xem trước giao diện + bấm thử bản web (chạy trước khi đẩy code)
```

## Bản web

```bash
dotnet run --project web/DanGian.Web                        # chạy thử, mở địa chỉ in ra
dotnet publish web/DanGian.Web -c Release -o out            # bản phát hành (AOT), chép out/wwwroot lên máy chủ tĩnh
```

Vẽ lại ảnh: `python3 tools/build_web_assets.py` (cần Node.js + Playwright để vẽ SVG). Sinh lại âm thanh:
`dotnet run --project tools/WebAudioGen -- web/DanGian.Web/wwwroot/audio`. Xem `docs/game-design.md` mục 3d.

## Dùng trong Unity

`src/` là một package Unity (`com.dangian.rules`, có `package.json` và `.asmdef` cho từng thư viện).
Project chơi thử ở `unity/` đã khai báo package này qua đường dẫn local; xem `unity/README.md`.
File build của .NET nằm ở `artifacts/` (ngoài `src/`) để Unity không nạp nhầm.

Lớp hiển thị chỉ đọc `GetView(seat)` / `Position`, gửi thao tác qua `Play(...)` / `MakeMove(...)`,
và nghe `Events` để chạy animation.

## Ví dụ

```csharp
// Tam cúc
var game = TamCucGame.Deal(RuleSet.Standard, seed: 123, firstLeader: 0);
var view = game.GetView(0);                 // chỉ thấy bài mình
var options = game.GetLegalPlays(0);        // gợi ý nước đi hợp lệ
game.Play(0, options[0].Cards, options[0].FaceDown);

// Cờ tướng
var xq = new CoTuongGame();
xq.MakeMove("h2e2");                        // Pháo 2 bình 5
foreach (var e in xq.Events.OfType<MoveMadeEvent>())
    if (e.IsCapture) { /* chạy animation ăn quân theo skin */ }
```
