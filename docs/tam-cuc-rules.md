# Luật Tam cúc đang cài đặt

Luật chuẩn dưới đây **đã được xác nhận**. Mọi điểm khác nhau giữa các vùng là một tuỳ chọn trong `RuleSet`,
nên muốn thêm "luật làng" chỉ cần tạo `RuleSet` mới, không phải sửa code.

## Cơ bản

| Hạng mục | Luật |
|---|---|
| Bộ bài | 32 lá, mỗi màu: 1 Tướng, 2 Sĩ, 2 Tượng, 2 Xe, 2 Pháo, 2 Mã, 5 Tốt |
| Người chơi | 4, mỗi người 8 lá, chia hết bài |
| Bậc | Tướng > Sĩ > Tượng > Xe > Pháo > Mã > Tốt; cùng bậc thì đỏ > đen |
| Hai lá cùng mặt | Không chặn nhau (người ra trước giữ lượt) |
| Lượt chơi | Theo chiều ghế tăng dần, mỗi người ra đúng số lá của người dẫn |
| Chặn | Ra ngửa một bộ cùng kiểu và mạnh hơn bộ đang thắng, hoặc úp bất kỳ |
| Bắt buộc chặn | **Không**: được úp để giấu bài dù có bài chặn được |
| Thắng lượt | Người giữ bộ mạnh nhất ăn hết số lá của lượt và dẫn lượt sau |

## Bộ hợp lệ

| Bộ | Điều kiện | So sánh |
|---|---|---|
| Lẻ | 1 lá | bậc, rồi màu |
| Đôi | 2 lá cùng mặt (cùng bậc, cùng màu) | bậc, rồi màu |
| Tướng – Sĩ – Tượng | cùng màu | mạnh hơn Xe – Pháo – Mã; cùng loại thì đỏ > đen |
| Xe – Pháo – Mã | cùng màu | cùng loại thì đỏ > đen |
| Tứ tử | 4 Tốt cùng màu | đỏ > đen |
| Ngũ tử | 5 Tốt cùng màu | đỏ > đen |

**Không** hợp lệ trong luật chuẩn: đôi Tướng ông + Tướng bà, bộ Ba Tốt.

## Chưng (lượt chót)

- Chỉ **người dẫn lượt chót** được gọi chưng, khi ra hết số bài còn lại.
- Bộ được chưng:
  - **Chưng đôi:** đôi từ **đôi Xe đỏ trở xuống**. Đôi Tốt đen là đôi yếu nhất, nên chưng thắng được thưởng cao nhất.
  - **Chưng ba:** Xe – Pháo – Mã.
- Thắng lượt chót thì người chưng **ăn thưởng**. Bị đè trúng thì người chưng **đền điểm** cho người đè.
- Lõi luật ghi nhận đầy đủ trong `TamCucResult.Chung` (ai chưng, bằng bộ nào, thành công hay bị ai đè).
  Mức thưởng và mức đền cụ thể do lớp tính điểm quyết định.

## Móm và hoà vốn (tính theo số lượt thắng)

| Mốc | Bàn 4 người | Ghi chú |
|---|---|---|
| Bị móm / cháy | thắng **0** lượt | `SeatResult.IsMom` |
| Hoà vốn | thắng **2** lượt | `SeatResult.TricksVsBreakEven` = số lượt thắng − 2 |

Các mốc hoà vốn bạn đưa ra (8 / 3 / 2 cho bàn 2 / 3 / 4 người) được hiểu là **số lượt thắng**, vì đó chính là lúc
người chơi ăn lại đủ số lá được chia: 8 × 2 = 16, 3 × 3 = 9, 2 × 4 = 8.

## Tuỳ chọn trong `RuleSet`

| Tuỳ chọn | Luật chuẩn |
|---|---|
| `AllowGeneralPair` | false |
| `TrioUpperBeatsLower` | true |
| `AllowSoldiers3` | false |
| `AllowSoldiers4` / `AllowSoldiers5` | true |
| `MustBeatIfPossible` | false |
| `MinTricksToAvoidMom` | 1 |
| `BreakEvenTricks` | 2 |
| `EnableChung` | true |
| `ChungMaxPairStrength` | 9 (đôi Xe đỏ) |
| `ChungAllowTrioLower` | true |

## Chưa cài

- Bảng điểm cụ thể: mức thưởng chưng theo từng đôi, mức đền, điểm phạt móm (để lớp chế độ chơi quyết định, không bao giờ là tiền thật).
- Bàn 2 người (16 lá mỗi người) và bàn 3 người (9 lá mỗi người, bỏ bớt 5 lá).
