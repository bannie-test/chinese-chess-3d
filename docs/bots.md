# Bot AI

Cả hai game có 4 mức bot (`BotLevel`): Dễ, Vừa, Khó, Cao thủ. Bot là code C# thuần, tất định theo seed,
nên chạy được trên luồng nền trong Unity (`Task.Run`) hoặc trên server.

## Tam cúc

| Mức | Cách chơi | Thời gian / nước (máy chủ) |
|---|---|---|
| Dễ | Heuristic, 45% đi ngẫu nhiên | < 1 ms |
| Vừa | Heuristic: dẫn bộ nhiều lá / lá đầu bảng, chặn rẻ nhất, úp lá rác, để dành đôi chưng | < 1 ms |
| Khó | Monte Carlo 150 mẫu | ≈ 6 ms |
| Cao thủ | Monte Carlo 800 mẫu | ≈ 30 ms |

**Bot không nhìn trộm bài.** Bot chỉ nhận `TamCucBotInput`, gồm góc nhìn của ghế mình, các sự kiện đã che và các nước hợp lệ.
Bot không bao giờ nhận đối tượng `TamCucGame`, nên về cấu trúc không thể biết bài thật của người khác.

**Monte Carlo cho trò chơi ẩn thông tin.** Mỗi lượt, bot làm như sau:
1. Chia ngẫu nhiên các lá *chưa thấy* cho đối thủ, đúng số lá mỗi người đang cầm.
2. Đánh thử từng ứng viên đến hết ván bằng heuristic có nhiễu, dùng bộ mô phỏng gọn nhẹ `TamCucSimulator`.
3. Lặp lại N lần rồi chọn ứng viên có điểm trung bình cao nhất. Các ứng viên dùng chung seed trong mỗi lần đoán, nên được so sánh công bằng.

Điểm của một kết cục do `TamCucBotUtility` tính: số lượt thắng so với mốc hoà vốn, phạt khi bị móm, cộng hoặc trừ khi chưng.
**Khi có bảng điểm chính thức, chỉnh các trọng số trong lớp này** để bot chơi đúng theo cách tính điểm đó.

Sức mạnh đo được (điểm trung bình mỗi ván, 200 ván):

| Trận | Bot | Đối thủ |
|---|---|---|
| Heuristic đấu 3 Random | +2,15 | −2,11 |
| Monte Carlo 80 mẫu đấu 3 Heuristic | +0,27 | −1,13 |
| Monte Carlo 300 mẫu đấu 3 Heuristic | +0,43 | −1,14 |
| Heuristic đấu 3 Heuristic (mốc so sánh) | −0,72 | −0,74 |

Lưu ý: bộ mô phỏng chạy theo luật gốc. Ở chế độ roguelike có lá Bùa, bot vẫn chỉ đi nước hợp lệ (lấy từ engine thật),
nhưng chưa tính tới tác dụng của Bùa khi đánh giá.

## Cờ tướng

| Mức | Cấu hình | Ghi chú |
|---|---|---|
| Dễ | độ sâu 1, quiescence 1, nhiễu 150 | thỉnh thoảng hớ quân |
| Vừa | độ sâu 3, nhiễu 25 | chiếu bí bot ngẫu nhiên trong khoảng 20–60 nửa nước |
| Khó | độ sâu ≤ 6, tối đa 1,5 giây | độ sâu 6 từ khai cuộc ≈ 0,7 giây |
| Cao thủ | độ sâu ≤ 12, tối đa 4 giây, TT 2^18 | |

Kỹ thuật dùng: negamax alpha-beta, iterative deepening, quiescence (chỉ xét nước ăn quân), bảng chuyển vị Zobrist,
sắp xếp nước (nước từ TT, MVV-LVA, killer, history), gia hạn khi bị chiếu. Hàm lượng giá gồm giá trị quân và thưởng vị trí
(Tốt qua sông, Mã vào giữa, Pháo đầu). Bot nhận lịch sử thế cờ của ván:
- lặp lại thế cờ bằng một nước chiếu bị coi là **thua** (chiếu dai);
- lặp lại không chiếu được coi là hoà.

Hỗ trợ `CancellationToken` và giới hạn thời gian, nên UI có thể cho bot "nghĩ" mà không làm đứng game.

## Gợi ý nước đi

`TamCucBots.Hint(...)` và `CoTuongBots.Hint(...)` dùng bot mức Khó, nhưng **chỉ chạy được ở chế độ chơi đơn** (`MatchMode.Solo`).
Ở trận có người thật, hai hàm này ném lỗi.

## Ví dụ

```csharp
// Tam cúc: 1 người + 3 bot
var game = TamCucGame.Deal(RuleSet.Standard, seed, mode: MatchMode.Solo);
var bots = new[] { null, TamCucBots.Create(BotLevel.Hard, 1), TamCucBots.Create(BotLevel.Medium, 2), TamCucBots.Create(BotLevel.Easy, 3) };
while (game.Phase == GamePhase.Playing && game.ToAct != 0) TamCucBots.PlayTurn(game, bots[game.ToAct]!);

// Cờ tướng: cho bot nghĩ trên luồng nền
var bot = CoTuongBots.Create(BotLevel.Hard);
var move = await Task.Run(() => bot.ChooseMove(xq, cancellationToken));
xq.MakeMove(move);
```
