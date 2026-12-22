# Luật Tam cúc đang cài đặt

Luật Tam cúc khác nhau theo vùng. Bảng dưới đây ghi lại **giả định hiện tại** trong code. Mọi điểm còn
tranh cãi là một tuỳ chọn trong `RuleSet`. Cần xác nhận với người chơi thật trước khi phát hành.

## Cố định

| Hạng mục | Giá trị |
|---|---|
| Bộ bài | 32 lá, mỗi màu: 1 Tướng, 2 Sĩ, 2 Tượng, 2 Xe, 2 Pháo, 2 Mã, 5 Tốt |
| Người chơi | 4, mỗi người 8 lá, chia hết bài |
| Bậc | Tướng > Sĩ > Tượng > Xe > Pháo > Mã > Tốt; cùng bậc thì đỏ > đen |
| Hai lá cùng mặt | Không chặn nhau (người ra trước giữ lượt) |
| Lượt chơi | Theo chiều ghế tăng dần, mỗi người ra đúng số lá của người dẫn |
| Chặn | Ra ngửa một bộ cùng kiểu và mạnh hơn bộ đang thắng; không thì úp bất kỳ |
| Thắng lượt | Người giữ bộ mạnh nhất ăn hết số lá của lượt và dẫn lượt sau |

## Bộ hợp lệ

| Bộ | Điều kiện | So sánh |
|---|---|---|
| Lẻ | 1 lá | bậc, rồi màu |
| Đôi | 2 lá cùng mặt | bậc, rồi màu |
| Đôi Tướng | Tướng đỏ + Tướng đen | mạnh nhất trong các đôi |
| Tướng – Sĩ – Tượng | cùng màu | đỏ > đen |
| Xe – Pháo – Mã | cùng màu | đỏ > đen |
| Ba / Tứ / Ngũ Tốt | 3/4/5 Tốt cùng màu | đỏ > đen, chỉ so với bộ cùng số lá |

## Tuỳ chọn trong `RuleSet` (CẦN XÁC NHẬN)

| Tuỳ chọn | Mặc định | Câu hỏi cần trả lời |
|---|---|---|
| `AllowGeneralPair` | true | Tướng ông + Tướng bà có tính là đôi không? |
| `TrioUpperBeatsLower` | true | Tướng–Sĩ–Tượng có chặn được Xe–Pháo–Mã, hay là hai kiểu riêng? |
| `AllowSoldiers3/4/5` | true | Ba Tốt có hợp lệ không? Tứ tử, Ngũ tử có được ra như một bộ thường không? |
| `MustBeatIfPossible` | false | Có bắt buộc chặn khi có bài chặn được không? |
| `MinCapturedCardsToSurvive` | 3 | Phải ăn tối thiểu bao nhiêu lá (hay bao nhiêu lượt) để không bị "treo"? |
| `EnableChung` | true | Chưng hoạt động thế nào: ai được chưng, khi nào, được gì nếu đúng / mất gì nếu sai? |

## Chưa cài

- Tính điểm / thưởng phạt cuối ván (để lớp chế độ chơi quyết định; không bao giờ là tiền thật).
- Chia bài cho 2 hoặc 3 người.
- Các luật đặc biệt cho lượt cuối (nếu có) ngoài việc ghi nhận người thắng lượt cuối.
