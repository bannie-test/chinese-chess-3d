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
- **Mở khoá:**

  | Nhóm | Bộ | Giá (vàng) |
  |---|---|---|
  | Mặc định | Gốc | Miễn phí |
  | Tặng | Thủy mặc | Miễn phí |
  | Tranh Việt Nam | Sơn mài, Đông Hồ, Hàng Trống, Kim Hoàng, Làng Sình, Tranh lụa, Tranh kính | 600 |
  | Châu Á | Phù thế hội, Minhwa, Madhubani, Tiểu họa Ba Tư | 900 |
  | Phương Tây | Kính màu Gothic, Ấn tượng, Điểm họa, Art Nouveau, Lập thể, De Stijl, Pop Art | 900 |
  | Hiện đại | Phẳng hiện đại | 300 |

- **Vàng** chỉ có hai nguồn cho người chơi: **nạp tiền** (gói 500 / 1 200 + 200 / 2 600 + 700) và **xem quảng cáo có thưởng**
  (30 vàng mỗi lần, tối đa 8 lần một ngày UTC, cách nhau 30 giây, tức 240 vàng/ngày). Một bộ 600 vàng là khoảng 3 ngày xem quảng cáo.
  Vàng chỉ mua đồ trang trí. Skin là `ViewerOnly`: đối thủ không thấy, luật không đọc.
- **Bản demo:** `DemoBuild.UnlockAllSkins = true` (`unity/Assets/DanGian/Scripts/Common/PlayerProfile.cs`) mở khoá cả 21 bộ
  mà không ghi gì vào danh sách đã mua. Trước khi phát hành, đặt `false`.
- **Còn giả lập:** quảng cáo (cộng vàng ngay) và nạp tiền (biên nhận giả). Khi phát hành:
  gắn SDK quảng cáo và Unity IAP; server giữ số dư, xác minh biên nhận với Apple / Google và xác minh quảng cáo phía máy chủ (SSV).
  `TopUpProcessor` đã chặn cộng trùng một biên nhận; `RewardedAdTracker` đã có trần ngày và khoảng nghỉ.
- **Ảnh:** `Resources/DanGian/TamCuc/Skins/<bộ>.jpg.bytes` (ghép 8 × 2 ô, 176 × 690 px mỗi ô; hàng trên 7 quân đỏ + lưng, hàng dưới 7 quân xanh;
  cột Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt), `mask.png.bytes` (góc bo chung), `covers.jpg.bytes` (ảnh bìa cửa hàng, 7 × 3).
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

### 3.3 Skin quân và bàn (13 bộ)
- Nguồn: trang thiết kế "Cờ tướng Việt Nam" của người dùng: 13 phong cách, mỗi phong cách có 14 quân và một bàn.
- Mỗi bộ là **một vật phẩm** `piece_set.<key>` (nhóm `PieceSet`, phạm vi `CoTuong`, chỉ người xem thấy), gồm cả quân lẫn bàn.
- **Gỗ khắc** là mặc định, **Đông Hồ** miễn phí. Sơn mài giá 600 vàng; 10 bộ châu Á và thế giới giá 900 vàng.
  Bản demo mở khoá hết (dùng chung cờ `DemoBuild.UnlockAllSkins`).
- **Quân:** thân trụ tô màu viền lấy từ ảnh. Mặt quân là đĩa tròn sinh bằng code, UV trỏ vào ô trong tấm ghép 7 x 2.
  Không cần shader trong suốt, chạy được với shader mặc định.
- **Nền:** nút "Nền: sa bàn chiến trường / bàn cờ skin".
  - Bàn cờ skin là ảnh phẳng, cắt làm hai nửa khớp đúng giao điểm.
  - Dải sông trong ảnh hẹp hơn khoảng sông của bàn 3D, nên dải giữa được kéo giãn.
- **Hiện trạng ảnh:**
  - Bộ Gỗ khắc đã có ảnh.
  - 12 bộ còn lại trong trang thiết kế là SVG, chưa nhập. Cửa hàng hiện "Sắp có"/"Sắp mở bán" và không cho dùng.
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
| 12 | Ánh xạ ô ảnh dễ sai (gốc toạ độ UV ở dưới, thứ tự quân trong ảnh khác thứ tự enum) | Dựng lại bằng script Python cùng công thức UV rồi xem ảnh | Mọi phép cắt atlas phải có ảnh kiểm tra dựng từ đúng công thức trong code |

**Quy trình mỗi bước:** viết lõi thuần C# kèm test → mô phỏng nếu có con số cân bằng → biên dịch kiểm tra script Unity
→ cập nhật tài liệu này → commit. Việc chưa kiểm chứng được (chạy trong Editor, trên điện thoại) luôn ghi rõ.

## 8. Tài sản và bản quyền

| Tài sản | Nguồn | Trạng thái |
|---|---|---|
| 13 skin cờ tướng (quân + bàn) | Trang thiết kế "Cờ tướng Việt Nam" của người dùng (claude.ai artifact) | Người dùng cung cấp; chữ Hán và hoa văn là truyền thống, cần xác nhận quyền với ảnh cụ thể trước khi phát hành |
| 21 skin bài Tam cúc | Trang thiết kế "Bộ bài Tam Cúc" của người dùng (claude.ai artifact) | Người dùng cung cấp; bộ Gốc phục dựng từ bản in dân gian nên **cần xác nhận quyền như dòng dưới** |
| Mặt bài Tam cúc (14 ảnh) | Cắt từ ảnh mẫu người dùng cung cấp | **Cần xác nhận quyền sử dụng trước khi phát hành**; mẫu bài là dân gian nhưng bản scan / bản vẽ cụ thể có thể có chủ |
| Âm thanh, nhạc | Tổng hợp bằng code | Tự tạo, dùng tự do |
| Hình khối, bản đồ | Dựng bằng khối cơ bản | Tự tạo, dùng tự do |
