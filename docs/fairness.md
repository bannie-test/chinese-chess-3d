# Bán đồ đẹp mà không phá công bằng

Mục tiêu: bán được skin, animation, huy hiệu, biểu cảm… nhưng người nạp tiền **không có bất kỳ lợi thế nào**
về luật, thông tin hay thời gian. Các nguyên tắc dưới đây được ép bằng code và test, không chỉ là quy ước.

## 1. Luật và đồ trang trí là hai thế giới tách rời
- `DanGian.TamCuc`, `DanGian.CoTuong`, `DanGian.Core` **không tham chiếu** `DanGian.Cosmetics`, và ngược lại.
  Test `FairnessArchitectureTests` sẽ fail nếu có ai nối hai bên với nhau.
- Lõi luật chỉ phát `Events`. Lớp hiển thị (Unity) tự tra `Loadout` để biết chạy animation nào.
  Luồng phụ thuộc một chiều: **hiển thị → luật**.

## 2. Vật phẩm không có chỉ số
- `CosmeticItem` chỉ có id, loại, game, độ hiếm, tên, asset và thời lượng animation.
  Test `CosmeticItem_HasOnlyPresentationFields` chặn việc thêm trường kiểu "AttackBonus".

## 3. Không được làm đối thủ khó nhìn hơn
- Bộ quân, bàn cờ, mặt bài, mặt lưng bài, chiếu là loại **ViewerOnly**: mỗi người tự chọn cách mình nhìn bàn chơi.
  Skin của bạn không bao giờ bị ép lên màn hình đối thủ, nên không ai bị bất lợi vì một bộ quân khó đọc.
  `Loadout.PublicSnapshot` chỉ gửi đi các loại công khai (huy hiệu, khung avatar, danh hiệu, emote, animation).
  Gợi ý cho client: thêm tuỳ chọn "hiện skin của đối thủ" và để mặc định là tắt.

## 4. Không lấy thời gian của đối thủ
- `CosmeticPolicy` giới hạn animation công khai ≤ 2 giây (riêng animation chiến thắng ≤ 5 giây).
- Animation chạy song song, đồng hồ do server quản lý và **không trừ thời gian khi đang chạy animation của người khác**.
  Người xem luôn có thể bấm bỏ qua.
- `EmoteThrottle` giới hạn số emote mỗi 10 giây để tránh spam làm phân tâm.

## 5. Luật biến thể chỉ ở chế độ chơi đơn
- Modifier (lá Bùa roguelike) chỉ được dùng khi `MatchMode.Solo`. `TamCucGame` từ chối modifier ở `Casual` / `Ranked`.
- Hồi nước cờ tướng (`Undo`) chỉ cho phép khi chơi đơn.

## 6. Không lộ thông tin ẩn
- Server chỉ gửi `GetView(seat)` và `GetEventsFor(seat)` cho client: lá úp của người khác luôn là `null`.
- Bài chia bằng `DeterministicRng` ngay trên server. Seed được lưu để phát lại và điều tra khiếu nại.

## Danh mục hàng hoá gợi ý

| Loại | Ví dụ | Hiển thị |
|---|---|---|
| Bộ quân cờ | Nhà Trần, Tây Sơn, Rối nước | ViewerOnly |
| Mặt / lưng bài | Đông Hồ, Hàng Trống, sơn mài | ViewerOnly |
| Animation ăn quân / ra bộ | "Sát Thát", "Cọc Bạch Đằng" | Public (≤ 2 giây) |
| Animation chiến thắng | Rước kiệu, múa lân | Public (≤ 5 giây) |
| Huy hiệu / danh hiệu / khung avatar | Hội làng 2027, Trạng cờ mùa 1 | Public |
| Emote | Uống trà, phe phẩy quạt | Public (có giới hạn tần suất) |
