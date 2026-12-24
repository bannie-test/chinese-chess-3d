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
| Menu | Hai thẻ Cờ tướng, Tam cúc trên nền trống đồng; Bộ sưu tập, Cài đặt (mức bot Dễ / Vừa / Khó / Cao thủ), Giới thiệu (lịch sử, cách chơi) |
| Cờ tướng | Bàn 2D (bản phát hành), hai chế độ: cờ thường và **Cờ úp**. Bạn cầm Đỏ. Chạm quân để nhấc lên, chấm lục là ô đi được, chạm ô để đặt. Đồng hồ 10 phút / 60 giây mỗi nước (tắt được trong Cài đặt). Gợi ý; Tuỳ chọn: đi lại, cầu hoà, xin thua, ván mới, về menu. Bản 3D cũ lưu ở `Scripts/CoTuong/Archive3D` |
| Tam cúc · ván lẻ | Chiếu 2D (bản phát hành): tay bài to ở dưới, ba người máy hàng trên có nét mặt và ô thoại, lá giữa chiếu dựng thẳng. Chạm lá để chọn rồi bấm Đánh / Úp / Chưng hoặc vuốt. Gợi ý, sổ điểm cuối ván, cộng dồn cả buổi |
| Tam cúc · Hành trình | Bản đồ 6 chặng, lá bùa đổi luật, lệ làng, quán nước, ải cuối Phủ quan |
| Âm thanh | Hiệu ứng cho mọi hành động và nhạc nền, tổng hợp bằng code; chỉnh âm lượng ở menu |

Giao diện tạm dùng IMGUI (`OnGUI`), co giãn theo chiều cao màn hình. Khi chốt thiết kế UI thì thay bằng uGUI / UI Toolkit.

## Thay tài sản thật (không cần sửa code)

| Tài sản | Đặt ở |
|---|---|
| Skin bài Tam cúc (21 bộ) | `Assets/DanGian/Resources/DanGian/TamCuc/Skins/<bộ>.bytes`: ghép 8 × 2 ô 176 × 690 px; hàng trên Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt đỏ + lưng, hàng dưới quân xanh. Góc bo chung ở `mask.bytes` |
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

Trước mỗi lần đẩy code, chạy `./tools/check.sh` ở gốc repo:
- test toàn bộ, trong đó có test bố cục giao diện trên 10 cỡ màn;
- biên dịch thử script Unity và Editor với thư viện UnityEngine 2021.3;
- kiểm tên tài nguyên và file `.meta`;
- kiểm số đo phông và đủ ký tự tiếng Việt trong phông;
- vẽ ảnh xem trước giao diện (cả giao diện trong ván) vào `artifacts/ui-preview/`.

Cần Python 3 có Pillow và fontTools (`pip install pillow fonttools`).

Script này **không thay được việc mở Unity**. Sau khi kéo code mới:
1. Mở Unity, chạy menu **Dân Gian > Kiểm tra tài nguyên**. Kết quả phải là "không thiếu gì".
2. Bấm Play. Nếu thiếu ảnh, menu hiện một dải đỏ và Console ghi tên các ảnh thiếu.
3. Nếu Console báo lỗi, gửi lại nội dung lỗi (và ảnh chụp màn) để sửa.

## Skin, giao diện và màn sẵn sàng

- Lần chạy đầu mở màn **Giới thiệu** (lịch sử và cách chơi hai trò), sau đó mở thẳng **Menu** chia theo bộ môn:
  thẻ **Cờ tướng** và thẻ **Tam cúc** trên nền trống đồng, cùng Bộ sưu tập, Cài đặt, Giới thiệu. Bấm một thẻ là vào màn
  của trò để chọn chế độ (Tam cúc: Ván lẻ hoặc Hành trình; Cờ tướng: Cờ tướng hoặc Cờ úp) hoặc xem các bộ quân / bộ bài.
  **Bộ sưu tập chỉ để xem**; chọn bộ dùng cho ván ở màn Sẵn sàng đầu ván.
  Mọi màn phụ có nút Trở lại ở góc trên trái. Muốn xem lại Giới thiệu như lần đầu: xoá PlayerPrefs.
- Phông chữ ở `Assets/DanGian/Resources/DanGian/Fonts/` (Taviraj cho chữ thường và nút, Charmonman thư pháp cho tiêu đề; giấy phép OFL đi kèm).
  **Nếu chữ hiện sai ký tự** ("Vd menu" thay cho "Về menu"): kéo code mới (phông đã có `.meta` mới), rồi trong Unity chuột phải
  thư mục `Fonts` chọn **Reimport**. Nếu vẫn sai: đóng Unity, xoá thư mục `Library` của project, mở lại.
- **Điện thoại:** máy có màn nhỏ (theo dpi) dùng khung giao diện gọn 960 x 540 nên chữ và nút to hơn; giao diện tránh tai thỏ
  (vùng an toàn), chỉ chơi màn ngang. Thử trong Editor bằng cửa sổ **Simulator** (Window > General > Device Simulator)
  chọn một điện thoại: cửa sổ Game thường không có dpi điện thoại nên vẫn hiện khung lớn.
- Giao diện kiểu tranh Đông Hồ lấy ảnh ở `Assets/DanGian/Resources/DanGian/UI/` (giấy điệp, nút khắc gỗ, khung, con dấu,
  câu đối, cành đào/mai, ô thoại). Sinh lại bằng `python3 -I tools/build_dongho_art.py` (cần Node + Playwright);
  trống đồng, hoa sen góc, đĩa nền, lớp tối vẫn ở `python3 -I tools/build_folk_ui.py`.
- Nét mặt bảy kiểu của người chơi máy ở `Assets/DanGian/Resources/DanGian/TamCuc/Folk/face_0..6` (cũng do `build_dongho_art.py` sinh).
- Khung cảnh bàn Tam cúc (chiếu hoa, sàn, câu đối) ở `Assets/DanGian/Resources/DanGian/TamCuc/Scene/`,
  sinh bằng `python3 -I tools/build_tamcuc_scene.py`.
- **Skin:**
  - Mọi skin (21 bộ bài, 13 bộ cờ) miễn phí và mở sẵn.
  - Đầu mỗi ván có màn **Sẵn sàng**: tối đa 60 giây chọn skin. Cả bàn sẵn sàng là vào ván ngay; vào ván rồi thì skin khoá.
- **Tam cúc:**
  - Chạm để chọn lá.
  - Thanh hành động hiện trên tay bài khi đã chọn lá: Úp / Bỏ chọn / Đánh.
  - Vuốt phải để đánh, vuốt trái để úp.
  - Nút **CHƯNG!** riêng ở bên phải.
  - Nút **Menu** trên cùng mở bảng: gợi ý, âm lượng, lá bùa, về menu; nút × để đóng. (Nút đổi 2D/3D chỉ hiện khi bật `Product.Use3D`.)
- **Cờ tướng:**
  - Ảnh ở `Assets/DanGian/Resources/DanGian/CoTuong/Skins/<bộ>/`: `pieces.bytes` (PNG, 7 x 2 ô 256 px), `board.bytes` (JPG, 1000 x 1100), `thumb.bytes` (PNG).
    Tên file chỉ được có một dấu chấm: `Resources.Load` không nạp được tên kiểu `pieces.png.bytes`.
  - Cả 13 bộ đã có ảnh. Để nhập lại hoặc thêm một bộ, chạy:
    `python3 -I tools/build_cotuong_skin.py <thư_mục_ảnh> <bộ>`
- Hệ thống vàng (quảng cáo, nạp tiền) vẫn có trong lõi nhưng đang ẩn, vì chưa có gì để bán.
- Xoá dữ liệu thử: menu Edit > Clear All PlayerPrefs.
