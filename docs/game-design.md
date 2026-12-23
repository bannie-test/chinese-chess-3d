# Tài liệu thiết kế game (GDD) — Dân Gian 3D

Tài liệu sống: cập nhật sau mỗi bước. Mục "Nhật ký lỗi và bài học" ghi lại lỗi gặp phải và cách phát hiện sớm hơn lần sau.

## 1. Tầm nhìn

Game mobile 3D về trò chơi dân gian Việt Nam, gồm hai game trên một nền tảng chung:

- **Tam cúc:** giữ nguyên nét vẽ phẳng truyền thống trên lá bài dọc dài. Lá nằm trên khay sơn mài, chiếu cói.
  Chiều sâu đến từ chế độ **Hành trình**: bản đồ nhiều chặng, **lá bùa** đổi luật và **lệ làng**.
- **Cờ tướng:** bàn cờ là một **sa bàn** có sông thật chảy giữa, đặt trên nhiều bản đồ khác nhau.
  Khung cảnh chủ đạo là "hai vị tiên đấu trí": người chơi như vị tiên điều quân trên mô hình chiến trường,
  còn quân lính trên sa bàn chiến đấu thật với hoạt ảnh và hiệu ứng.

Nguyên tắc bất biến: **đồ trang trí không bao giờ ảnh hưởng tới kết quả** (xem `fairness.md`).
Lá bùa và lệ làng chỉ có trong chế độ chơi đơn (Solo); luật chặn ở tầng engine, có test.

## 2. Tam cúc

### 2.1 Vấn đề
Một ván Tam cúc chỉ 8 lá mỗi người, nhiều khi chỉ 4–6 lượt (dẫn đôi, bộ ba thì một lượt ăn nhiều lá),
nên ván **quá nhanh và quá đơn giản** để giữ chân người chơi.

### 2.2 Hành trình (roguelike)
- **Bản đồ** 6 hàng, mỗi hàng 2–3 lựa chọn, chọn 1. Sinh từ seed: cùng seed là cùng bản đồ (chia sẻ thử thách được).
- **Loại chặng:**

  | Loại | Mô tả |
  |---|---|
  | Chiếu thường | Đạt mục tiêu điểm trong tối đa 3 ván |
  | Chiếu lệ làng | Có luật lạ áp cho cả chiếu, mục tiêu +3, thưởng bùa hiếm |
  | Quán nước | Không đánh: chọn bùa, hoặc hồi 1 mạng |
  | Ải cuối (Phủ quan) | Bot mạnh nhất, mục tiêu +4, tối đa 4 ván |

- **Mục tiêu** = 3 + 2 × hàng (lệ làng +3, ải cuối +4). Điểm chặng là điểm ván (zero-sum với 3 bot) cộng điểm từ bùa / lệ.
- **Mạng:** 3. Trượt chặng mất 1 mạng; trượt ải cuối hoặc hết mạng là thua.
- **Túi bùa:** tối đa 5 lá; đầy thì phải bỏ một lá để lấy lá mới.

### 2.3 Lá bùa (12 lá)

| Lá | Độ hiếm | Hiệu ứng |
|---|---|---|
| Nỏ Thần | Thường | Tốt lẻ của bạn ăn được Tướng lẻ |
| Ngựa Ô | Thường | Mã lẻ ăn được Xe lẻ |
| Tiền Lộc | Thường | +1 điểm mỗi lượt thắng |
| Bùa Hộ Mệnh | Thường | Móm không bị phạt |
| Gánh Hàng Rong | Thường | +3 mỗi lượt thắng bằng đôi Tốt, +8 bằng Tứ tử / Ngũ tử |
| Trống Đồng | Thường | +3 mỗi lượt thắng bằng bộ ba |
| Gậy Thánh Gióng | Hiếm | Đôi Tốt chặn được mọi đôi |
| Gươm Hồ Gươm | Hiếm | Bằng sức vẫn chặn được |
| Ấn Chưng | Hiếm | Chưng thành công thưởng gấp đôi |
| Ông Địa | Hiếm | Thắng lượt chót +5 |
| Sơn Tinh | Huyền thoại | Sĩ, Tượng lẻ ăn Tướng; Tượng ăn Sĩ |
| Chử Đồng Tử | Huyền thoại | Thắng ≥ 4 lượt: điểm ván ×2 |

**Lệ làng:** Chợ Phiên (cả chiếu: Tốt ăn Tướng), Hội Vật (+2 mỗi lượt, móm −6), Bến Đò (cả chiếu: bằng sức vẫn chặn), Đình Làng (thắng bằng bộ ba +5).

Kiến trúc: mỗi lá bùa là một `RunEffect` (kế thừa `TamCucModifier`), tạo mới mỗi ván, đổi luật qua `Classify`/`Compare`
và cộng điểm qua `ScoreBonus`. Thêm lá mới chỉ cần một dòng trong `BuaCatalog` và một test.

### 2.4 Hình ảnh và âm thanh
- **Lá bài:** dọc, tỉ lệ khoảng 1 : 4, ảnh mặt bài nằm ở `unity/Assets/DanGian/Resources/DanGian/TamCuc/Faces/` (14 file, cắt từ ảnh mẫu).
  Thiếu ảnh thì game tự vẽ mặt tạm. Lưng bài: đỏ son, mắt cáo vàng (thay bằng `Resources/DanGian/TamCuc/back.png`).
- **Khay sơn mài** cho từng người, **mâm** giữa chiếu, **khay bùa** riêng. Bài đã ăn chồng úp cạnh khay.
- **Hoạt ảnh:** chia bài bay từ mâm, ra bài bay vòng cung, lá của nhà khác lật mặt khi bay; lượt xong giữ 1,1 giây rồi gom về người thắng. Lá bùa nháy khi kích hoạt.
- **Địa danh** đổi khung cảnh theo chặng: Sân đình, Chợ phiên, Bến đò, Làng gốm, Phủ quan.
- **Âm thanh:**

  | Sự kiện | Tín hiệu |
  |---|---|
  | Chia bài | `CardDeal` |
  | Chọn lá | `CardPick` |
  | Dẫn bài | `CardPlace` |
  | Chặn được | `CardSlam` |
  | Úp bài | `CardFaceDown` |
  | Ăn lượt / mất lượt | `TrickWon` / `TrickLost` |
  | Gọi chưng | `ChungCall` |
  | Chưng thành công ("ù") / thắng ván | `ChungSuccess` / `DealWin` |
  | Bắt được chưng nhà khác | `ChungCaught` |
  | Bị bắt chưng | `ChungBeaten` |
  | Móm | `Mom` |
  | Bùa kích hoạt | `BuaTrigger` |
  | Qua chặng / trượt chặng | `StageClear` / `StageFail` |

### 2.5 Skin bài, chế độ 2D và vàng

- **21 bộ skin** lấy từ trang thiết kế "Bộ bài Tam Cúc" (canvas): Gốc, 7 dòng tranh Việt Nam, 5 dòng tranh châu Á, 7 dòng phương Tây và Phẳng hiện đại.
  Mỗi bộ có 14 mặt (7 quân × đỏ / xanh) và một mặt lưng.
- **Chế độ 2D:** nút "Xem 2D / Xem 3D" trên bàn. 2D là camera nhìn thẳng xuống một chiếu phẳng màu `#17352f` (giống bàn thử skin),
  ẩn khung cảnh. Cùng các lá, cùng hoạt ảnh, cùng thao tác chạm, nên không có luồng luật riêng. Lựa chọn được nhớ.
  Skin áp dụng cho cả 2D và 3D.
- **Mở khoá (đổi theo yêu cầu mới):** cả 21 bộ **miễn phí và mở sẵn** từ lần chơi đầu. Gốc là bộ mặc định.
  Bảng giá cũ (600 / 900 / 300 vàng) đã bỏ. Hệ thống vàng (nạp tiền, quảng cáo, `CosmeticShop`) vẫn giữ trong lõi và có test,
  để dành cho vật phẩm trả phí sau này, nhưng giao diện không còn hiện ví hay nút mua.
- **Chọn skin đầu ván (pha sẵn sàng):** xem mục 2.6.
- **Ảnh:** `Resources/DanGian/TamCuc/Skins/<bộ>.bytes` (ghép 8 × 2 ô, 176 × 690 px mỗi ô; hàng trên 7 quân đỏ + lưng, hàng dưới 7 quân xanh;
  cột Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt), `mask.bytes` (góc bo chung), `covers.bytes` (ảnh bìa cửa hàng, 7 × 3).
  Chỉ bộ đang dùng nằm trong bộ nhớ (khoảng 10 MB kể cả mipmap).

## 3. Cờ tướng

### 3.1 Bản đồ (đã có bản dựng tạm)
- Bàn cờ là sa bàn hai bờ đất; giữa hàng 4 và 5 là **dòng sông thật** (mặt nước dao động, bọt và lá trôi, bờ đá, lau sậy).
  Khoảng cách hai hàng sát sông được nới thêm để sông đủ rộng (`BattleMaps.RiverGap`).
- **Bàn cờ tiên:** đỉnh núi mây, hai vị tiên khổng lồ ngồi hai đầu sa bàn.
- **Sông Bạch Đằng:** cửa sông, cọc gỗ giữa dòng, nước chảy xiết.
- **Đồng lúa làng quê:** ruộng lúa, kênh nhỏ, luỹ tre.

### 3.2 Quân cờ và chiến đấu (lộ trình)
- Model 3D thật đặt ở `Resources/DanGian/CoTuong/Pieces/<loại>_<bên>` (ví dụ `chariot_red`); có thì dùng, không thì dùng quân tạm.
- Đã có: quân nhảy vòng cung, qua sông bay cao hơn kèm nước bắn, quân bị ăn bị đánh văng ra và biến mất.
- Sắp làm: hoạt ảnh đánh theo từng loại quân (Xe lao, Mã phi, Pháo bắn qua ngòi, Tốt đâm giáo), trúng đòn, ngã;
  camera cận cảnh khi ăn quân lớn; hiệu ứng khói bụi, tia lửa, nước.

### 2.6 Pha sẵn sàng: chọn skin đầu ván rồi khoá
- Đầu mỗi trận có **tối đa 60 giây** để chọn skin; skin chọn là đổi ngay trên bàn để xem trước.
- Ai bấm **Sẵn sàng** thì không đổi được nữa. **Cả bàn sẵn sàng là vào ván ngay**, không chờ hết giờ; hết giờ thì vào ván với skin đang chọn.
- Từ lúc vào ván, skin **khoá đến hết ván**: trong ván không còn nút đổi skin, chỉ còn bộ sưu tập ở menu chính (chọn mặc định cho ván sau).
- Một trận là: một ván cờ tướng; một ván lẻ Tam cúc (bài đã chia, nằm dưới màn sẵn sàng); cả một Hành trình (chọn một lần trước khi ra bản đồ).
- Bot sẵn sàng sau 1,2 đến 3,5 giây. Khi có chơi mạng, server giữ đồng hồ và trạng thái sẵn sàng.
- Lõi: `SkinPickPhase` (Cosmetics, không phụ thuộc engine, 4 test). Unity: `MatchReady` + `SkinPanel`.

### 2.7 Giao diện bàn Tam cúc (tập trung vào sàn bài)
- Bỏ bảng lớn bên trái. Chỉ còn **thanh trên mỏng**:
  - nút Menu;
  - trạng thái lượt (Hành trình thêm điểm chặng, ván, mạng);
  - số lượt đã ăn của bốn nhà.
- **Chạm** một lá để chọn hoặc bỏ chọn. Khi đã chọn lá và đến lượt mình, **thanh hành động** hiện ngay trên tay bài: "← Úp", "Bỏ chọn", "Đánh →".
- **Vuốt ngang** trên bàn: **phải = đánh**, **trái = úp** những lá đang chọn.
  - Vuốt bắt đầu từ một lá chưa chọn thì lá đó được chọn trước.
  - Ngưỡng vuốt là 70 điểm giao diện, và chiều ngang phải trội hơn chiều dọc.
- **Nút CHƯNG riêng** ở bên phải, chỉ hiện khi tay bài có bộ chưng được.
  - Đã chọn đúng bộ thì bấm là chưng.
  - Chưa chọn thì nút chọn sẵn bộ chưng, bấm lần nữa để xác nhận (tránh chưng nhầm).
- **Menu ẩn** gồm: gợi ý, đổi 2D/3D, âm lượng, danh sách lá bùa, về menu.
- **Lời nhắn** (ai ăn lượt, ai chưng, lệ làng) hiện khoảng 4,5 giây dưới thanh trên.
- Chạm vào vùng giao diện không chọn xuyên xuống bài: vùng giao diện được ghi lại mỗi khung hình.

### 3.3 Skin quân và bàn (13 bộ)
- Nguồn: trang thiết kế "Cờ tướng Việt Nam" của người dùng: 13 phong cách, mỗi phong cách có 14 quân và một bàn.
- Mỗi bộ là **một vật phẩm** `piece_set.<key>` (nhóm `PieceSet`, phạm vi `CoTuong`, chỉ người xem thấy), gồm cả quân lẫn bàn.
- Cả 13 bộ **miễn phí, mở sẵn**; Gỗ khắc là mặc định. Chọn ở màn sẵn sàng đầu ván (mục 2.6).
- **Quân:** thân trụ tô màu viền lấy từ ảnh. Mặt quân là đĩa tròn sinh bằng code, UV trỏ vào ô trong tấm ghép 7 x 2.
  Không cần shader trong suốt, chạy được với shader mặc định.
- **Nền:** nút "Nền: sa bàn chiến trường / bàn cờ skin".
  - Bàn cờ skin là ảnh phẳng, cắt làm hai nửa khớp đúng giao điểm.
  - Dải sông trong ảnh hẹp hơn khoảng sông của bàn 3D, nên dải giữa được kéo giãn.
- **Hiện trạng ảnh:**
  - **Cả 13 bộ đã có ảnh** (khoảng 1 MB mỗi bộ, tổng khoảng 11 MB).
    - Gỗ khắc lấy từ WebP.
    - 12 bộ còn lại lấy từ SVG (thư mục `project/svg/` của trang thiết kế), vẽ ra PNG bằng `tools/render_svg.js`.
  - Mỗi file được đối chiếu sha256 với danh sách của trang thiết kế trước khi vẽ. Lúc vẽ, Chromium tắt script và chặn mạng.
  - Khi bộ đang dùng thiếu ảnh, game quay về bộ mặc định.
- **Nhập một bộ:** lưu 14 file quân (`general_red`, ..., `soldier_black`) và `board` (png/webp/jpg/svg) vào một thư mục, rồi chạy:
  `python3 -I tools/build_cotuong_skin.py <thư_mục> <key>`

### 3.4 Âm thanh

| Sự kiện | Tín hiệu |
|---|---|
| Đi quân | `PieceMove` |
| Ăn quân / bị ăn quân | `PieceCapture` / `PieceCaptured` |
| Chiếu / bị chiếu | `CheckGiven` / `CheckReceived` |
| Sang sông | `CrossRiver` |
| Thắng / thua / hoà | `GameWin` / `GameLose` / `GameDraw` |
| Nhạc nền | `CoTuongBattle` |

## 3b. Phong cách giao diện: dân gian Việt Nam
- Áp dụng cho giới thiệu, menu, cài đặt, bộ sưu tập skin, màn sẵn sàng, và mọi bảng trong ván (bản đồ Hành trình, kết quả, thưởng bùa).
- **Bảng màu** theo màu khoáng tranh Đông Hồ:
  - giấy điệp `#F3E6C6`;
  - đỏ son `#C93F27`;
  - chàm `#2C4761`;
  - vàng hoè `#EBAE34`;
  - lục `#4C8A62`;
  - đen than `#211B18`.
- **Hoạ tiết:**
  - nền giấy điệp có thớ dó và hạt vỏ sò;
  - **mặt trống đồng Đông Sơn** xoay chậm làm nền (sao 14 cánh, vòng tròn tiếp tuyến, răng lược, chim Lạc, sóng nước);
  - băng đỏ đuôi xẻ cho tiêu đề;
  - khung viền đen than và đỏ son, bốn góc có ô hoa thị;
  - nút đỏ son (hành động chính) và nút chàm (phụ), cùng viền vàng hoè;
  - đồng tiền cổ lỗ vuông làm núm kéo;
  - cành sen ở hai góc dưới.
- Tất cả vẽ bằng code (`tools/build_folk_ui.py`), tự tạo nên dùng tự do, nằm ở `Resources/DanGian/UI/`.
  `FolkUi` dựng skin IMGUI một lần và `Gui.Begin` gắn vào mọi màn. Thiếu ảnh thì rơi về giao diện mặc định.
- **Màn** (chia theo bộ môn, từ 23/12):
  - Giới thiệu: hiện mỗi lần mở game, giới thiệu hai trò và chính sách skin.
  - Menu:
    - Tên game "DÂN GIAN" lớn ở trên.
    - **Mặt trống đồng to ở giữa** (người chơi thích nền này): đĩa màu đồng nhạt, hoa văn đồng sẫm xoay chậm.
    - Hai thẻ bộ môn hai bên trống: **Cờ tướng** và **Tam cúc**, chừa ngôi sao giữa mặt trống. Mỗi thẻ có ảnh minh hoạ
      lấy từ skin đang dùng (hai quân Tướng; quạt ba lá bài), tên trò, một dòng mô tả, nút Vào chơi.
    - Hàng nút phụ: Bộ sưu tập skin, Cài đặt, Giới thiệu.
  - Màn của trò: ảnh minh hoạ, mô tả, các chế độ (mỗi chế độ một nút kèm một dòng giải thích), nút Bộ quân / Bộ bài
    mở thẳng bộ sưu tập của trò đó, nút Về menu. Thoát ván thì quay về màn của trò.
    - **Tam cúc là một trò** với hai chế độ: Ván lẻ và Hành trình (trước đây là hai mục riêng trên menu).
    - Cờ tướng: Chơi với máy.
  - Cài đặt: sức bot (được nhớ), âm lượng, góc nhìn mặc định của Tam cúc, nền cờ tướng.
- **Phông chữ** (`Resources/DanGian/Fonts/`, giấy phép SIL OFL, đủ dấu tiếng Việt):
  - Bevan: nét khắc gỗ to, cho tên game, tên trò, băng tiêu đề.
  - Be Vietnam Pro SemiBold: nút, tiêu đề mục.
  - Be Vietnam Pro Regular: chữ thường.
  - Bảng bề rộng ký tự và chiều cao dòng của ba phông được nhúng vào `UiLayout`, nên test bố cục đo chữ theo phông thật.
- **Hoa sen** (bản 2): hoa nở có cánh nhọn, đậm dần ở đầu cánh, gân cánh, nhị vàng, một nụ, hai lá sen có khía.
  Bản đầu chỉ là bốn hình bầu dục, chưa giống sen.
- **Bố cục có test** (sau lỗi giao diện vỡ ngày 23/12, xem nhật ký lỗi #19–#22):
  - Vị trí mọi nút, chữ, lưới trên các màn này tính ở `UiLayout` (`src/DanGian.Presentation`, thuần C#). Unity chỉ vẽ đúng các ô đó, không dùng `GUILayout`.
  - Giao diện thiết kế cho khung tối thiểu **1100 x 720 điểm**, rồi phóng hoặc thu theo màn thật. Cửa sổ Game nhỏ trong Editor cũng được thu lại, không tràn.
  - Test (`UiLayoutTests`) chạy trên 10 cỡ màn, từ cửa sổ Editor 1105 x 532 đến điện thoại 3200 x 1440 và máy tính bảng 4:3. Test kiểm:
    - không phần tử nào tràn màn hay ra ngoài khung;
    - không phần tử nào đè lên ô hoa thị ở góc khung;
    - không có hai phần tử chồng nhau;
    - nút cao ít nhất 44 điểm;
    - chữ ước lượng vừa khung;
    - hàng skin đầu tiên, kể cả nút "Chọn", hiện trọn mà không phải cuộn.
  - **Ảnh xem trước** dựng từ đúng các ô đó, bằng ảnh giao diện thật: `tools/UiPreview` cùng `tools/render_ui_preview.py`.
    Ảnh mẫu nằm ở `docs/ui-preview/`. Đây không phải ảnh chụp từ Unity, nhưng bố cục là bố cục thật.

## 4. Âm thanh: kiến trúc

- `DanGian.Presentation` (thuần C#, có test) quyết định **phát gì**: `TamCucCueTracker`, `CoTuongCues`.
  Chỉ đọc sự kiện đã che theo người xem, nên âm thanh không thể lộ bài.
- `ProceduralAudio` sinh âm tạm theo chất liệu Việt: gõ gỗ, trống, chiêng, chuông ngũ cung, tiếng gảy kiểu đàn tranh, luyến kiểu đàn bầu.
  Nhạc nền theo thang ngũ cung, lặp liền mạch.
- **Thay bằng file thật:** đặt AudioClip tên trùng tín hiệu vào `Resources/DanGian/Audio/` (ví dụ `CardSlam.wav`)
  và nhạc vào `Resources/DanGian/Music/` (ví dụ `CoTuongBattle.ogg`). Không cần sửa code.

## 5. Lộ trình các bước

| Bước | Nội dung | Trạng thái |
|---|---|---|
| 1 | Âm thanh hai game, lá bài dọc trên khay, Hành trình Tam cúc (bản đồ, bùa, lệ làng) | Xong (chưa thử trong Editor) |
| 2 | Cờ tướng: bản đồ, sông thật, nước bắn, quân bị đánh văng | Bản đầu xong |
| 3 | Cờ tướng: hoạt ảnh chiến đấu theo loại quân, camera cận cảnh, VFX | Chưa làm |
| 4 | Bản đồ "tiên đấu cờ" hoàn chỉnh: nhân vật tiên có hoạt ảnh tay điều quân | Chưa làm |
| 5 | Thay đồ hoạ thật khi chốt concept: model quân, môi trường, UI | Chờ concept |
| 2d | Mọi skin miễn phí; pha sẵn sàng 60 giây chọn skin rồi khoá; giao diện Tam cúc mới (vuốt, nút Chưng); giao diện dân gian cho giới thiệu, menu, cài đặt | Xong (chưa thử trong Editor) |
| 2c | Cờ tướng: 13 skin quân + bàn trong cửa hàng; bộ Gỗ khắc có ảnh, nền "bàn cờ skin"; 12 bộ chờ nhập ảnh | Xong phần Gỗ khắc (chưa thử trong Editor) |
| 2b | Tam cúc: 21 skin bài, chế độ 2D, cửa hàng vàng (quảng cáo / nạp tiền đang giả lập), cờ demo mở khoá tất cả | Xong (chưa thử trong Editor) |
| 6 | Bot biết tận dụng lá bùa; thêm bùa, lệ làng, sự kiện ngẫu nhiên trên bản đồ | Chưa làm |

## 6. Nhật ký cân bằng

Mô phỏng 200 hành trình, người chơi là bot (chọn đường và bùa máy móc; người thật sẽ tốt hơn):

| Lần | Thay đổi | Bot Vừa thắng | Bot Dễ thắng | Ván / hành trình |
|---|---|---|---|---|
| 1 | Mục tiêu 4 + 3 × hàng, ải cuối +8 / 3 ván | 19/200 (10%) | — | 11,7 |
| 2 | Mục tiêu 3 + 2 × hàng, ải cuối +4 / 4 ván; buff Gánh Hàng Rong | 57/200 (28%) | 40/200 (20%) | 11,8 |

Quan sát: Tiền Lộc và Ông Địa mạnh nhất; Chử Đồng Tử gần như không kích hoạt (cần ≥ 4 lượt), nên xem xét hạ ngưỡng.
Mục tiêu cho người thật: khoảng 35–45% thắng hành trình đầu.

## 7. Nhật ký lỗi và bài học (shift-left)

| # | Lỗi | Phát hiện ở đâu | Bài học, áp dụng từ giờ |
|---|---|---|---|
| 1 | Test giả định ván Tam cúc luôn có 8 lượt; thực tế ít hơn khi dẫn đôi / bộ ba | Test | Không giả định số lượt; đếm từ sự kiện `TrickWonEvent` |
| 2 | Test bùa ra bài sai thứ tự ghế (sau ghế 1 là ghế 2, không phải ghế 0) | Test | Dựng tình huống bằng cách cho ghế ngay trước người kiểm tra dẫn bài |
| 3 | Đếm lá bùa kích hoạt trong `Compare` sẽ đếm sai, vì `Compare` bị gọi rất nhiều lần khi liệt kê nước | Review trước khi chạy | Hook "có hiệu lực" chỉ đếm ở `OnTrickWon` / cuối ván |
| 4 | `UnityEngine.Mathf` không chạy được ngoài Unity, nên không kiểm thử được bộ tổng hợp âm | Chạy thử ngoài Unity | Logic không cần engine phải đặt ở thư viện thuần C# để `dotnet test` được; Unity chỉ bọc mỏng |
| 5 | Mục tiêu điểm Hành trình quá cao (bot thắng 10%) | Mô phỏng | Mọi con số cân bằng phải qua mô phỏng và ghi vào Nhật ký cân bằng |
| 6 | Nút Gợi ý cờ tướng chạy luồng nền đọc ván trong khi người chơi vẫn đi quân được | Review | Khi có tác vụ nền đọc trạng thái, khoá mọi thao tác ghi trạng thái |
| 7 | Gọi `Piece.Kind` thay vì `Piece.Type`; thay chữ tự động tạo `Object.Visuals.FindAny` | Biên dịch kiểm tra | Luôn biên dịch kiểm tra script Unity sau mỗi đợt sửa; tránh thay chữ hàng loạt không có neo |
| 8 | Nhạc lặp bị "bụp" ở điểm nối (đuôi nốt bị cắt, hoạ âm không tròn chu kỳ) | Kiểm tra tín hiệu | Cộng vòng phần tràn về đầu; tần số giữ âm làm tròn theo chu kỳ vòng lặp; có test |
| 9 | Ảnh skin để PNG thì 21 bộ nặng 73 MB | Đo kích thước trước khi commit | Ảnh vẽ không cần trong suốt từng điểm: lưu JPG + một mặt nạ chung (14 MB), ghép lúc nạp; chỉ giữ bộ đang dùng trong RAM |
| 10 | Thêm trường giá / miễn phí vào `CosmeticItem` làm hỏng test "chỉ có trường hiển thị" | Test kiến trúc công bằng | Test này cố ý bắt mọi trường mới; duyệt có chủ đích rồi mới thêm vào danh sách cho phép, kèm lý do |
| 11 | `const bool` cờ demo sinh cảnh báo "mã không bao giờ chạy" (CS0162) | Biên dịch kiểm tra (cảnh báo là lỗi) | Cờ cấu hình bản build dùng `static readonly`, không dùng `const` |
| 13 | Ảnh SVG trong trang thiết kế quá lớn để kéo về hàng loạt (12 bộ, khoảng 7 MB chữ) | Liệt kê loại và kích thước tài sản trước khi tải | Ghi kích thước và định dạng ngay khi nhận tài sản; làm công cụ nhập chung để thả file vào là dựng được |
| 14 | Shader mặc định không trong suốt nên góc ảnh quân tròn sẽ lộ | Xem lại pipeline (built-in) trước khi viết code | Cắt hình bằng lưới (đĩa tròn) thay vì alpha; không phụ thuộc shader nào phải "luôn đưa vào bản build" |
| 15 | Màn sẵn sàng chỉ dựa vào đồng hồ khung hình thì khó kiểm thử | Thiết kế trước khi code | Tách luật thời gian thành lớp thuần (`SkinPickPhase`, nhận giờ làm tham số), test riêng; Unity chỉ vẽ |
| 16 | Chạm vào nút giao diện cũng chọn luôn lá bài phía dưới | Đọc lại luồng chạm khi bỏ bảng cố định | Mọi vùng giao diện ghi vào danh sách mỗi khung hình (`Ui(rect)`), chạm kiểm tra danh sách trước khi bắn tia xuống bàn |
| 17 | Python trong máy không có Playwright (chỉ bản Node có) | Lần đầu vẽ SVG | Vẽ SVG qua `tools/render_svg.js` (Node), tắt script và chặn mạng; đối chiếu sha256 mỗi file trước khi vẽ |
| 19 | Cả giao diện rơi về khung xám mặc định, bộ cờ báo "chưa có ảnh": `Resources.Load` không nạp được file tên kiểu `frame.png.bytes` (hai dấu chấm) | Người dùng mở Unity | Tên tài nguyên chỉ một dấu chấm: `<tên>.bytes`. `tools/check.sh` chặn tên sai. Game kiểm đủ ảnh lúc chạy (`ResourceCheck`): thiếu là báo đỏ trên menu và vào Console. Editor có menu Dân Gian > Kiểm tra tài nguyên |
| 20 | Giao diện tràn khỏi cửa sổ nhỏ: tỉ lệ cũ `max(1, cao/720)` không bao giờ thu nhỏ; bố cục `GUILayout` không có test nào | Người dùng mở Unity | Tỉ lệ = min(cao/720, rộng/1100). Bố cục tính bằng hàm thuần, có test trên 10 cỡ màn |
| 21 | Chữ và nút đè lên ô hoa thị ở góc khung; tên skin đang chọn chữ tối trên nền chàm | Ảnh xem trước | Đệm khung 54 x 50; test riêng cho bốn góc. Chữ trên nền chàm dùng màu giấy |
| 22 | Ô bài Tam cúc cao hơn khung lưới, nút "Chọn" ở hàng đầu bị khuất | Ảnh xem trước | Lưới tự thu ô cho vừa; test "hàng đầu hiện trọn" |
| 23 | Đổi sang phông mới: dòng chữ cao hơn Arial (Be Vietnam Pro 1,27; Bevan 1,61 lần cỡ chữ). Công thức cũ 1,2 sẽ xén chữ hai dòng và chữ Bevan | Đọc bảng hhea của phông trước khi dùng | Chiều cao dòng và bề rộng ký tự lấy từ file phông thật, nhúng vào `UiLayout`. Ảnh xem trước vẽ bằng đúng phông đó |
| 18 | Tài sản SVG nhỏ (dưới khoảng 100 KB) không tải xuống đĩa được qua công cụ đọc tài sản | Lần nhập 11 bộ còn lại | Dùng bản trang thiết kế có thư mục `project/svg/`, đọc bằng `read_file` nhiều đường dẫn một lần: file được lưu thẳng xuống đĩa |
| 12 | Ánh xạ ô ảnh dễ sai (gốc toạ độ UV ở dưới, thứ tự quân trong ảnh khác thứ tự enum) | Dựng lại bằng script Python cùng công thức UV rồi xem ảnh | Mọi phép cắt atlas phải có ảnh kiểm tra dựng từ đúng công thức trong code |

**Quy trình mỗi bước:** viết lõi thuần C# kèm test → mô phỏng nếu có con số cân bằng → **`./tools/check.sh`** → xem ảnh
`artifacts/ui-preview/` nếu có đổi giao diện → cập nhật tài liệu này → commit.

`tools/check.sh` gồm bốn bước, dừng ở lỗi đầu tiên:
1. Chạy toàn bộ test.
2. Biên dịch thử mã Unity và mã Editor; cảnh báo cũng tính là lỗi.
3. Kiểm tên tài nguyên và file `.meta`.
4. Vẽ ảnh xem trước giao diện và báo chữ tràn khung.

Việc chưa kiểm chứng được (chạy trong Editor, trên điện thoại) luôn ghi rõ. Giao diện trong ván (thanh trên Tam cúc, nút cờ tướng)
chưa có trong bộ test bố cục.

## 8. Tài sản và bản quyền

| Tài sản | Nguồn | Trạng thái |
|---|---|---|
| 13 skin cờ tướng (quân + bàn) | Trang thiết kế "Cờ tướng Việt Nam" của người dùng (claude.ai artifact) | Người dùng cung cấp; chữ Hán và hoa văn là truyền thống, cần xác nhận quyền với ảnh cụ thể trước khi phát hành |
| 21 skin bài Tam cúc | Trang thiết kế "Bộ bài Tam Cúc" của người dùng (claude.ai artifact) | Người dùng cung cấp; bộ Gốc phục dựng từ bản in dân gian nên **cần xác nhận quyền như dòng dưới** |
| Mặt bài Tam cúc (14 ảnh) | Cắt từ ảnh mẫu người dùng cung cấp | **Cần xác nhận quyền sử dụng trước khi phát hành**; mẫu bài là dân gian nhưng bản scan / bản vẽ cụ thể có thể có chủ |
| Đồ hoạ giao diện dân gian (giấy điệp, trống đồng, khung, nút, sen) | Vẽ bằng code (`tools/build_folk_ui.py`) | Tự tạo, dùng tự do; hoạ tiết trống đồng là di sản chung |
| Phông Be Vietnam Pro, Bevan | Google Fonts (github.com/google/fonts) | SIL Open Font License 1.1: được nhúng và phân phối kèm game; giữ file `OFL-*.txt` cạnh phông |
| Âm thanh, nhạc | Tổng hợp bằng code | Tự tạo, dùng tự do |
| Hình khối, bản đồ | Dựng bằng khối cơ bản | Tự tạo, dùng tự do |
