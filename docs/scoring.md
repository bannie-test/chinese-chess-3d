# Bảng điểm và xếp hạng

Điểm chỉ là điểm trong game, **không bao giờ quy đổi ra tiền**.
Mọi con số dưới đây nằm trong `TamCucScoreTable` và `RatingConfig`, đổi được mà không cần sửa code.

## Tam cúc: điểm cuối ván (tổng bằng 0)

Người lỗ trả điểm cho người lãi, nên tổng điểm 4 người luôn bằng 0, giống chơi thật ngoài đời.
`TamCucScoring.Score(result, rules)` trả về `TamCucScoreSheet` gồm:
- `Totals`: tổng điểm từng ghế;
- `Transfers`: sổ điểm "ai trả ai, bao nhiêu, vì sao", để UI hiển thị cuối ván.

### 1. Điểm lượt
Với mỗi cặp người chơi, người thắng ít lượt hơn trả cho người thắng nhiều hơn **phần chênh lệch số lượt** × `PointsPerTrickDifference` (mặc định 1).
Khi cả ván đánh lẻ (8 lượt), điểm lượt của mỗi người đúng bằng **4 × (số lượt thắng − mốc hoà vốn 2)**.

### 2. Móm
Người thắng 0 lượt trả `MomPenalty` (mặc định **2**) cho **mỗi** người không bị móm.

### 3. Chưng
Mức chưng: đôi càng yếu, mức càng cao.

| Bộ chưng | Mức |
|---|---|
| Đôi Xe đỏ | 1 |
| Đôi Xe đen | 2 |
| Đôi Pháo đỏ / đen | 3 / 4 |
| Đôi Mã đỏ / đen | 5 / 6 |
| Đôi Tốt đỏ | 7 |
| **Đôi Tốt đen** | **8** |
| Xe–Pháo–Mã đỏ / đen | 4 / 5 |

- **Chưng thắng:** mỗi người trong 3 nhà trả mức chưng cho người chưng (người chưng nhận 3 × mức).
- **Bị đè:** người chưng đền cho người đè mức chưng × `ChungBeatenMultiplier` (mặc định **3**), đúng bằng số họ lẽ ra nhận được.

### Ví dụ
Ghế 0 thắng cả 7 lượt, lượt chót chưng đôi Tốt đen và không ai đè:

| | Ghế 0 | Ghế 1 | Ghế 2 | Ghế 3 |
|---|---|---|---|---|
| Lượt (4×7 − 7) | +21 | −7 | −7 | −7 |
| Móm (3 người × 2) | +6 | −2 | −2 | −2 |
| Chưng (3 × 8) | +24 | −8 | −8 | −8 |
| **Tổng** | **+51** | **−17** | **−17** | **−17** |

Bot Tam cúc dùng chính bảng điểm này để đánh giá nước đi (`TamCucBotUtility`), nên đổi bảng điểm thì bot tự chơi theo cách tính mới.

## Xếp hạng (Elo)

Chỉ trận `MatchMode.Ranked` mới cộng trừ điểm xếp hạng (`Elo.ShouldRate`). Đồ trang trí, gợi ý nước đi hay bất cứ thứ gì mua được đều không ảnh hưởng.

| Tham số | Mặc định |
|---|---|
| Điểm khởi đầu | 1200 |
| Hệ số K giai đoạn định hạng (20 trận đầu) | 40 |
| Hệ số K sau đó | 20 |
| Điểm tối thiểu | 100 |

- **Cờ tướng:** Elo 1 đấu 1. `CoTuongGame.ScoreFor(side)` cho 1 nếu thắng, 0,5 nếu hoà, 0 nếu thua.
- **Tam cúc:** tách thành 6 cặp. Trong mỗi cặp, ai có tổng điểm ván cao hơn coi như thắng cặp đó, bằng điểm coi như hoà.
  Hệ số K chia cho 3, để một ván 4 người không dao động gấp 3 lần một ván cờ.

Nên giữ hai bảng xếp hạng **riêng** cho từng game.

## Chưa làm
- Cộng dồn điểm qua nhiều ván trong một "chiếu" (phiên chơi), bảng xếp hạng theo mùa.
- Xử lý bỏ trận hoặc mất kết nối giữa ván (ví dụ: xử thua và giao bot đánh thay cho xong ván).
