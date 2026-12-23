# Project Unity: bản chơi thử

Bản chơi thử Cờ tướng và Tam cúc, dựng hoàn toàn bằng khối hình cơ bản (chưa có đồ hoạ).
Mục đích là chơi thử luật, bot và bảng điểm trên máy thật trước khi chốt concept đồ hoạ.

## Mở project

1. Cài **Unity 6000.7.1f1** qua Unity Hub (đúng phiên bản ghi trong `ProjectSettings/ProjectVersion.txt`). Muốn build mobile thì cài thêm module **Android Build Support** và/hoặc **iOS Build Support**.
2. Unity Hub → **Add project from disk** → chọn thư mục `unity/` của repo này.
3. Lần mở đầu tiên Unity sẽ nhập package và tạo các thiết lập còn thiếu, mất vài phút.
4. Bấm **Play** ở bất kỳ scene nào, kể cả scene trống: game tự dựng menu, bàn cờ, chiếu bài bằng code.
5. Trước khi build: menu **Dân Gian → Tạo scene chơi thử** để tạo `Assets/DanGian/Scenes/Main.unity` và đưa vào Build Settings.

## Cách project nối với lõi luật

`Packages/manifest.json` khai báo `"com.dangian.rules": "file:../../src"`: lõi luật trong `src/` được dùng trực tiếp
như một **local package**, không chép code. Sửa luật ở `src/`, chạy `dotnet test`, rồi Unity tự nạp lại.

- Mỗi thư viện luật có một `.asmdef` với `noEngineReferences: true`, nên Unity cũng ép lõi luật không được dùng UnityEngine.
- Code game nằm ở `Assets/DanGian/Scripts` (assembly `DanGian.Game`).
- Các file `.meta` đã được tạo sẵn với GUID cố định. Hãy commit `.meta` mà Unity sinh thêm, để cả nhóm dùng chung GUID.

## Có gì trong bản chơi thử

| Màn | Tính năng |
|---|---|
| Menu | Chọn game, chọn mức bot (Dễ / Vừa / Khó / Cao thủ) |
| Cờ tướng | Bạn cầm Đỏ. Chạm quân để chọn, chạm ô xanh để đi. Bot nghĩ trên luồng nền. Hồi nước, gợi ý, đổi góc nhìn 3D / từ trên xuống |
| Cờ tướng · bản đồ | Bàn cờ trên sa bàn có sông thật; 3 bản đồ (Bàn cờ tiên, Sông Bạch Đằng, Đồng lúa). Qua sông có nước bắn, quân bị ăn bị đánh văng |
| Tam cúc · ván lẻ | Lá bài dọc nằm trên khay sơn mài. Chạm lá để chọn rồi bấm Đánh / Úp / Chưng. Gợi ý, sổ điểm cuối ván, cộng dồn cả buổi |
| Tam cúc · Hành trình | Bản đồ 6 chặng, lá bùa đổi luật, lệ làng, quán nước, ải cuối Phủ quan |
| Âm thanh | Hiệu ứng cho mọi hành động và nhạc nền, tổng hợp bằng code; chỉnh âm lượng ở menu |

Giao diện tạm dùng IMGUI (`OnGUI`), co giãn theo chiều cao màn hình. Khi chốt thiết kế UI thì thay bằng uGUI / UI Toolkit.

## Thay tài sản thật (không cần sửa code)

| Tài sản | Đặt ở |
|---|---|
| Skin bài Tam cúc (21 bộ) | `Assets/DanGian/Resources/DanGian/TamCuc/Skins/<bộ>.jpg.bytes`: ghép 8 × 2 ô 176 × 690 px; hàng trên Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt đỏ + lưng, hàng dưới quân xanh. Góc bo chung ở `mask.png.bytes` |
| Mặt bài dự phòng (khi thiếu skin) | `Assets/DanGian/Resources/DanGian/TamCuc/Faces/<hạng>_<màu>.png` (ví dụ `horse_red.png`) |
| Lưng bài | `Assets/DanGian/Resources/DanGian/TamCuc/back.png` |
| Model quân cờ | `Assets/DanGian/Resources/DanGian/CoTuong/Pieces/<loại>_<bên>` prefab (ví dụ `chariot_red`) |
| Hiệu ứng âm thanh | `Assets/DanGian/Resources/DanGian/Audio/<TínHiệu>` (tên theo enum `SoundCue`, ví dụ `CardSlam`) |
| Nhạc nền | `Assets/DanGian/Resources/DanGian/Music/<Bài>` (tên theo enum `MusicTrack`) |

Xem thêm `docs/game-design.md`.

## Thay đồ hoạ sau này

Mọi hình đều được dựng qua `Visuals` (`Prim`, `Label`) và các hàm `MakePiece` / `MakeCard` trong từng controller.
Khi có model 3D: đổi các hàm này sang `Instantiate(prefab)` theo skin trong `Loadout`. Phần logic game không phải sửa.
Chỗ gắn animation theo skin đã được đánh dấu: sự kiện ăn quân trong `CoTuongController.ApplyMove`,
sự kiện ra bài / thắng lượt / chưng trong `TamCucController.ConsumeEvents`.

## .NET 10 và Unity 6.7

Unity 6.7 vẫn biên dịch script với C# 9 / .NET Standard 2.1, kể cả khi bật scripting backend CoreCLR (thử nghiệm):
runtime CoreCLR là .NET 10 nhưng mức ngôn ngữ cho script chưa đổi. Vì vậy:

- Lõi luật build cả `netstandard2.1` (Unity dùng mã nguồn) và `net10.0` (server, test).
- Script trong `Assets/` viết bằng C# 9. Không dùng cú pháp mới hơn (record struct, file-scoped namespace, `required`…).
- Muốn thử CoreCLR: cài module "Build Support (CoreCLR) (Experimental)" trong Hub rồi chọn ở Player Settings.
  Chỉ áp dụng cho bản build desktop; Android / iOS vẫn dùng IL2CPP.

## Chưa kiểm chứng

Project được dựng và các script được **biên dịch kiểm tra** với thư viện UnityEngine 2021.3, nhưng **chưa được mở trong Unity Editor**.
Lần mở đầu, nếu Console báo lỗi, hãy gửi lại nội dung lỗi để sửa.

## Skin, vàng và bản demo

- Menu chính có nút **Skin bài Tam cúc**; trên bàn có **Skin bài** và **Xem 2D / Xem 3D**.
- `DemoBuild.UnlockAllSkins` trong `Scripts/Common/PlayerProfile.cs` đang là `true` (bản demo mở khoá cả 21 bộ).
  Đặt `false` thì chỉ bộ Gốc và Thủy mặc miễn phí, các bộ khác mua bằng vàng.
- Cờ tướng:
  - Menu có **Skin cờ tướng (quân + bàn)**; trên bàn cờ có **Skin cờ** và **Nền: sa bàn / bàn cờ skin**.
  - Ảnh ở `Assets/DanGian/Resources/DanGian/CoTuong/Skins/<bộ>/`: `pieces.png.bytes` (7 x 2 ô 256 px), `board.jpg.bytes` (1000 x 1100), `thumb.png.bytes`.
  - Hiện chỉ bộ Gỗ khắc có ảnh. Để nhập thêm một bộ, chạy:
    `python3 -I tools/build_cotuong_skin.py <thư_mục_ảnh> <bộ>`
- Xem quảng cáo và nạp vàng hiện **giả lập** (cộng vàng ngay). Chưa gắn SDK quảng cáo hay Unity IAP.
- Xoá dữ liệu thử (vàng, đồ đã mua): menu Edit > Clear All PlayerPrefs.
