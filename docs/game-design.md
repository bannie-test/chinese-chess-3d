# Tài liệu thiết kế game (GDD) — Dân Gian

Tài liệu sống: cập nhật sau mỗi bước. Mục "Nhật ký lỗi và bài học" ghi lại lỗi gặp phải và cách phát hiện sớm hơn lần sau.

## 1. Tầm nhìn

Game mobile về trò chơi dân gian Việt Nam, gồm hai game trên một nền tảng chung.

**Đổi hướng 24/12: bản phát hành là game 2D.** Người chơi chạy thử bản 3D thấy không ổn, quyết định quay về 2D:
giữ nguyên luật và logic, làm nổi bật đồ hoạ của quân cờ, lá bài và các bộ skin. Mã 3D (bàn cờ khối, gian nhà Tết,
người ngồi quanh chiếu, nét mặt) **giữ lại trong dự án để làm tiếp sau**, nhưng sản phẩm không bật: cờ
`Product.Use3D = false` (`src/DanGian.Presentation/CoTuongTableLayout.cs`). Bàn cờ 3D cũ lưu ở
`Scripts/CoTuong/Archive3D/CoTuong3DController.cs`; Tam cúc luôn mở bàn nhìn từ trên, ẩn nút đổi góc nhìn.
Các mục 2.8, 3c dưới đây mô tả phần 3D đã thiết kế, hiện không có trong bản phát hành.

- **Tam cúc:** giữ nguyên nét vẽ phẳng truyền thống trên lá bài dọc dài. Lá nằm trên chiếu hoa cói, trong gian nhà ngày Tết (mục 3c).
  Chiều sâu đến từ chế độ **Hành trình**: bản đồ nhiều chặng, **lá bùa** đổi luật và **lệ làng**.
- **Cờ tướng:** chỉ có bàn cờ (ảnh theo bộ quân đang dùng) trên nền trơn. Ý tưởng "sa bàn chiến trường" có sông, núi,
  đồng lúa quanh bàn đã bỏ ngày 23/12 vì người chơi thấy rối mắt và xấu; muốn làm lại thì phải có concept đồ hoạ thật trước.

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
- **Khay gỗ** cho mình, ba người chơi máy cầm bài trên tay, **khay bùa** riêng. Bài đã ăn chồng úp cạnh khay hoặc cạnh người ngồi (xem 3c).
- **Hoạt ảnh:** xào và chia từng lá (xem 3c), ra bài bay vòng cung, lá của nhà khác lật mặt khi bay; lượt xong giữ 1,1 giây rồi gom về người thắng. Lá bùa nháy khi kích hoạt.
- **Địa danh** đổi khung cảnh theo chặng: Sân đình, Chợ phiên, Bến đò, Làng gốm, Phủ quan.
- **Âm thanh:**

  | Sự kiện | Tín hiệu |
  |---|---|
  | Xào bài | `CardShuffle` |
  | Chia một lá (32 lần mỗi ván) | `CardDeal` |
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
- **Chế độ 2D:** (bản phát hành chỉ có 2D, xem mục 2.7a) nút "Xem 2D / Xem 3D" trên bàn (chỉ khi bật `Product.Use3D`). 2D là camera nhìn thẳng xuống một chiếu phẳng màu cói `#CEB888`,
  ẩn khung cảnh. Cùng các lá, cùng hoạt ảnh, cùng thao tác chạm, nên không có luồng luật riêng. Lựa chọn được nhớ.
  Skin áp dụng cho cả 2D và 3D.
- **Mở khoá (đổi theo yêu cầu mới):** cả 21 bộ **miễn phí và mở sẵn** từ lần chơi đầu. Gốc là bộ mặc định.
  Bảng giá cũ (600 / 900 / 300 vàng) đã bỏ. Hệ thống vàng (nạp tiền, quảng cáo, `CosmeticShop`) vẫn giữ trong lõi và có test,
  để dành cho vật phẩm trả phí sau này, nhưng giao diện không còn hiện ví hay nút mua.
- **Chọn skin đầu ván (pha sẵn sàng):** xem mục 2.6.
- **Ảnh:** `Resources/DanGian/TamCuc/Skins/<bộ>.bytes` (ghép 8 × 2 ô, 176 × 690 px mỗi ô; hàng trên 7 quân đỏ + lưng, hàng dưới 7 quân xanh;
  cột Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt), `mask.bytes` (góc bo chung), `covers.bytes` (ảnh bìa cửa hàng, 7 × 3).
  Chỉ bộ đang dùng nằm trong bộ nhớ (khoảng 10 MB kể cả mipmap).

### 2.8 Nét mặt và lời thoại của người chơi máy (23/12)
Người chơi muốn ba người ngồi quanh chiếu "biểu cảm tuỳ hứng" và nói vài câu khi ra bài, úp bài, chưng, ù.
- **Mặt** vẽ nét mực kiểu tranh khắc, **không chấm má hồng**. Bảy nét mặt (`FolkMood`, theo đúng thứ tự ảnh `face_0..6`):
  Vui, Cười lớn, Đắc ý, Ngạc nhiên, Cáu, Suy nghĩ, Buồn. Mặt là một `SpriteRenderer` dán trước đầu (shader Sprites/Default
  luôn có trong bản build của built-in pipeline; không cần vật liệu trong suốt). Cười lớn thì đầu rung nhẹ.
- Lúc không nói, nét mặt **đổi tuỳ hứng** 3,5–7,5 giây một lần, nghiêng theo thế bài: ăn nhiều lượt thì hay cười, chưa ăn
  lượt nào thì hay suy nghĩ, buồn (`TamCucBanter.IdleMood`).
- **Lời thoại** (`TamCucBanter`, thuần C#, có test `BanterTests`), ghế người chơi không bao giờ nói:

| Lúc | Ví dụ | Nét mặt |
|---|---|---|
| Dẫn bài (theo bộ: đôi, Tướng Sĩ Tượng, Xe Pháo Mã, Tốt...) | "Xe Pháo Mã đây!", "Tứ tử đây!" | Vui / Đắc ý |
| Úp bài (không bao giờ nói tên lá đã úp) | "Thôi, úp vậy…" | Suy nghĩ / Buồn |
| Chặn được | "Đè nhé!", "Cao hơn một bậc!" | Đắc ý / Cười lớn |
| Bị chặn | "Ối, bị đè rồi!", "Khá lắm!" | Ngạc nhiên / Cáu |
| Gọi chưng | **"Chưng!"** (ô thoại son, chữ thư pháp lớn) | Đắc ý; người khác ngạc nhiên |
| Chưng bị bắt | "Hỏng chưng rồi!" / người bắt: "Đè chưng nhé!" | Cáu / Đắc ý |
| Hết ván: ăn nhiều lượt nhất, không hoà | **"Ù!"** | Cười lớn |
| Hết ván: móm / thua | "Móm rồi, khổ thân tôi!" / "Ván sau gỡ!" | Buồn / Cáu |

  "Ù" không phải từ của luật Tam cúc; ở đây chỉ là tiếng reo vui của người thắng (chưng thành, hoặc ăn nhiều lượt nhất).
  Câu thường chỉ nói khi tung xúc xắc qua ngưỡng `chatter` (0,55) để không ồn; tiếng hô (Chưng!, Ù!) và câu móm luôn nói.
  Câu thường hiện 2,6 giây, tiếng hô 3,2 giây, tối đa 26 ký tự để ô thoại một dòng.
- **Ô thoại** chỉ ở bàn 3D, cạnh đầu người nói. Vị trí tính ở `UiLayout.PlaceBubble`: thử trên, trên-phải, trên-trái, phải,
  trái; chọn chỗ ít đè nhất lên thanh trên, lời nhắn, bảng hành động, tay bài, nút Chưng và ô thoại khác; đuôi chỉ về đầu.
  Test `BubbleLayoutTests` chạy trên bốn cỡ màn. Tên ba ghế đổi từ "Bot phải/trên/trái" sang **Ông đồ, Cô Ba, Bà cụ**
  cho khớp nhân vật.

## 3. Cờ tướng

### 3.0 Bàn cờ 2D và Cờ úp (24/12, tham khảo các bàn cờ online Việt Nam như Cờ Tướng ZingPlay)
Bài học lấy từ ZingPlay: **tiết chế hình và tiếng**. Bàn tương phản rõ, tiếng ăn quân gắt hơn tiếng đi thường,
báo chiếu và sắp hết giờ bằng cả màu lẫn tiếng. Không có chơi mạng (chưa có máy chủ); đối thủ là máy.
- **Bàn 2D** (`CoTuongController`, bố cục `UiLayout.CoTuongTable`, có test trên 10 cỡ màn):
  - Ảnh bàn và mặt quân của bộ đang dùng vẽ thẳng lên màn. Bàn cao gần hết màn; ở màn 4:3 bàn nhỏ lại vì hai cột bên
    giữ bề rộng tối thiểu.
  - Cột trái: thẻ máy (trên) và thẻ mình (dưới). Mỗi thẻ có chấm màu bên, tên, đồng hồ cả ván, giờ của nước đang đi,
    và tối đa 16 quân đã ăn được. Cột phải: trạng thái lượt, nút **Gợi ý**, nút **Tuỳ chọn**.
  - **Đi lại, Cầu hoà, Xin thua, Ván mới, Về menu** nằm trong bảng Tuỳ chọn, để tránh bấm nhầm. Xin thua phải xác nhận lần nữa.
  - Chạm quân là **nhấc quân** lên: quân to ra, bóng đổ xa hơn. Ô đi được có chấm lục, quân ăn được có vòng son.
    Chạm ô không đi được thì có tiếng báo. Chạm lệch tới 40% ô vẫn trúng (có test).
  - **Nước vừa đi:** vòng chàm ở ô đi, quầng vàng ở ô đến; quân trượt 0,22 giây; quân bị ăn mờ dần dưới quân ăn.
  - **Chiếu:** dấu "Chiếu!" son đóng giữa bàn, Tướng bị chiếu có quầng son nhấp nháy.
- **Đồng hồ** (`TurnClock`, thuần C#, có test): 10 phút cả ván, 60 giây mỗi nước; hết một trong hai là thua.
  Mười giây cuối chữ đỏ và tích tắc mỗi giây. Có thể tắt trong Cài đặt (mục "Đồng hồ ván cờ tướng" thay chỗ mục góc nhìn 3D).
- **Đi lại:** lùi tới lượt mình (thường hai nửa nước). Chỉ có khi chơi đơn.
- **Cầu hoà** (`DrawOffer`): máy nhận khi thế cân bằng (máy hơn không quá 80) sau 30 nửa nước, hoặc khi máy kém từ 200 trở lên.
- **Cờ úp** (`CoUpBoard`, `CoUpGame`, bot `CoUpBot`; test `CoUpTests`):
  - Hai Tướng ngửa. Mỗi bên 15 quân còn lại úp, xáo ngẫu nhiên trên đúng 15 ô xuất phát của bên đó.
  - Quân úp đi theo loại quân của ô đang đứng (ô Xe đi như Xe...). Đi xong thì lật mặt, từ đó đi theo loại thật.
  - Sĩ và Tượng đã lật được đi khắp bàn (Tượng vẫn bị cản mắt). Quân úp bị ăn thì lộ mặt. Không xét lặp thế cờ;
    120 nửa nước liên tiếp không ăn quân thì hoà.
  - Không ai biết quân úp của mình là gì cho tới khi lật. Bot chỉ thấy bàn công khai: quân úp mang loại của ô
    và giá trị trung bình các quân chưa lật của bên đó, nên không "nhìn trộm" được (có test).
  - Mặt lưng quân úp là đĩa gỗ khắc hoa bốn cánh kiểu Đông Hồ, vành son (Đỏ) hoặc mực (Đen).
- Hai chế độ cùng đi qua giao diện `ICoTuongMatch`. Màn chơi không phân biệt cờ thường hay cờ úp, chỉ bot và gợi ý khác nhau.

### 3.1 Bàn cờ (bỏ bản đồ, 23/12)
- Chỉ còn bàn cờ: ảnh bàn của bộ quân đang dùng, đặt trên tấm đế mỏng, nền trơn màu giấy dó ngả xám `#D6D0C0`.
  Thiếu ảnh thì kẻ vạch mực trên tấm giấy.
- Đã bỏ: ba bản đồ (Bàn cờ tiên, Sông Bạch Đằng, Đồng lúa), sông chảy, nước bắn khi qua sông, nút "Nền" và "Bản đồ",
  tuỳ chọn nền trong Cài đặt. Hình học hàng cờ (khoảng sông giữa hàng 4 và 5) nằm ở `BoardGeometry`.
- Đã bỏ nút **Hồi nước** theo yêu cầu người chơi. Bảng bên trái chỉ còn: Ván mới, Gợi ý, Nhìn từ trên / Góc nhìn 3D, Về menu.

### 3.2 Quân cờ và chiến đấu (lộ trình)
- Model 3D thật đặt ở `Resources/DanGian/CoTuong/Pieces/<loại>_<bên>` (ví dụ `chariot_red`); có thì dùng, không thì dùng quân tạm.
- Đã có: quân nhảy vòng cung (qua sông nảy cao hơn), quân bị ăn bị đánh văng ra và biến mất.
- Sắp làm: hoạt ảnh đánh theo từng loại quân (Xe lao, Mã phi, Pháo bắn qua ngòi, Tốt đâm giáo), trúng đòn, ngã;
  camera cận cảnh khi ăn quân lớn; hiệu ứng khói bụi, tia lửa, nước.

### 2.6 Pha sẵn sàng: chọn skin đầu ván rồi khoá
- Đầu mỗi trận có **tối đa 60 giây** để chọn skin; skin chọn là đổi ngay trên bàn để xem trước.
- Ai bấm **Sẵn sàng** thì không đổi được nữa. **Cả bàn sẵn sàng là vào ván ngay**, không chờ hết giờ; hết giờ thì vào ván với skin đang chọn.
- Từ lúc vào ván, skin **khoá đến hết ván**: trong ván không còn nút đổi skin, chỉ còn bộ sưu tập ở menu chính (chọn mặc định cho ván sau).
- Một trận là: một ván cờ tướng; một ván lẻ Tam cúc (bài đã chia, nằm dưới màn sẵn sàng); cả một Hành trình (chọn một lần trước khi ra bản đồ).
- Bot sẵn sàng sau 1,2 đến 3,5 giây. Khi có chơi mạng, server giữ đồng hồ và trạng thái sẵn sàng.
- Lõi: `SkinPickPhase` (Cosmetics, không phụ thuộc engine, 4 test). Unity: `MatchReady` + `SkinPanel`.

### 2.7a Chiếu Tam cúc 2D (bản phát hành, 24/12)
Mục tiêu: **lá bài và skin là phần chính**. Bố cục tính bằng hàm thuần `UiLayout.TamCucTable` (test `TamCucTable2DFits`
trên 10 cỡ màn); ảnh mẫu ở `docs/ui-preview/ingame-tamcuc_*.jpg`.
- **Tay bài của mình** ở giữa phía dưới: 8 lá xếp hàng, cao khoảng 32% màn (ít nhất 30%, có test). Lá đang chọn nhô lên 12%.
- **Ba người máy ngồi đúng hướng** (sửa 24/12 theo góp ý "cho rõ bài của bên nào"): Bà cụ đầu cột trái, Cô Ba giữa
  phía trên, Ông đồ đầu cột phải. Mỗi ghế có **thẻ tên** (nét mặt mực đổi theo lời thoại và tuỳ hứng, tên, số lượt đã ăn;
  ghế đang tới lượt chữ chàm), lưng bài chồng lên nhau như bài cầm tay, và chồng bài đã ăn nằm ngang. Ô thoại mọc từ nét mặt.
- **Giữa chiếu theo hướng ngồi:** lá của mỗi người nằm về phía người đó: Cô Ba trên, mình dưới, Bà cụ bên trái,
  Ông đồ bên phải (hai nhóm bên nằm ngang giữa). Nhìn chỗ là biết lá của ai, không cần nhãn tên. Lá dựng thẳng để xem rõ tranh.
  Cả bốn người ra cùng số lá nên cỡ lá cố định suốt lượt; mỗi người một lá thì lá cao ít nhất 120 điểm (có test).
  Bản trước xếp bốn nhóm thành hàng theo thứ tự ra, có nhãn tên: lá to hơn nhưng khó nhận ra của ai (lỗi #39).
- **Cột trái:** lời nhắn, hàng **lá bùa** (Hành trình, cao ít nhất 120 điểm), thẻ tên của mình và chồng bài đã ăn.
  **Cột phải:** nút **Chưng** có biểu tượng (ba lá xoè, hào quang vàng) cạnh chữ, bảng Đánh → / ← Úp / Bỏ chọn và dòng nhắc vuốt.
  Hai cột giữ tối thiểu 240 điểm; màn gần vuông (4:3) thì tay bài thôi to thêm.
- **Lá bùa vẽ kiểu Đông Hồ** (`tools/build_dongho_art.py`, `Resources/DanGian/TamCuc/Bua/bua_<khoá>`, cùng tỉ lệ lá Tam cúc):
  hình khắc riêng trong khung tròn (nỏ, ngựa ô, đồng tiền, túi gấm, đòn gánh, mặt trống đồng, gậy lửa, gươm, ấn triện,
  Ông Địa, núi, thuyền), tên viết thư pháp mỗi chữ một dòng, hoa năm cánh đếm độ hiếm, con dấu "BÙA" ở chân lá.
  Màu giấy theo độ hiếm: thường giấy điệp mực chàm, hiếm giấy vàng hoè mực son, quý giấy son chữ vàng.
  Test `BuaArtTests`: lá nào trong `BuaCatalog` cũng có ảnh, và độ hiếm vẽ trong ảnh khớp luật.
  **Chạm một lá bùa** (lúc nào cũng được) để xem tên và tác dụng trong lời nhắn.
- **Không vùng lá nào nằm dưới thẻ hay bảng nút** (giao diện vẽ đè lên lá; có test).
- Cách làm: lá vẫn là `CardView` (trượt, lật, vòng cung giữ nguyên); camera nhìn thẳng xuống, cỡ cố định, và
  `FlatPos` đổi một điểm của bố cục giao diện ra điểm trên chiếu. Đổi cỡ màn thì tính lại bố cục, dựng lại nền và đặt lại lá.
- Nền: sàn gỗ phủ kín màn, chiếu hoa vuông dưới vùng giữa và tay bài. Chia bài: cỗ bài úp giữa chiếu, xào rồi chia thẳng vào tay
  từng người.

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
- **Bàn:** ảnh phẳng của bộ quân, cắt làm hai nửa khớp đúng giao điểm; dải sông trong ảnh hẹp hơn khoảng sông của bàn 3D,
  nên dải giữa được kéo giãn.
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
| Nhấc quân (chạm chọn) | `PiecePick`: tiếng gỗ khẽ, cao |
| Đặt quân | `PieceMove`: "cạch" gỗ gọn |
| Ăn quân / bị ăn quân | `PieceCapture`: hai tiếng gỗ chồng nhau + tiếng trầm + chiêng nhỏ (test: năng lượng 0,15 giây đầu lớn hơn đi thường 1,3 lần) / `PieceCaptured`: trầm hơn, đàn luyến xuống |
| Chiếu / bị chiếu | `CheckGiven` (hai tiếng trống + chiêng) / `CheckReceived` (chiêng trầm) |
| Cờ úp: lật quân | `PieceFlip` |
| Chạm ô không đi được | `InvalidMove` |
| Tới lượt mình | `TurnStart` (chuông nhỏ, chỉ khi nước máy không ăn, không chiếu) |
| Mười giây cuối | `ClockTick` mỗi giây |
| Sang sông | `CrossRiver` |
| Thắng / thua / hoà | `GameWin` / `GameLose` / `GameDraw` |
| Nhạc nền | `CoTuongBattle` |

## 3a. Chơi trên điện thoại (24/12)
Người chơi: "tối ưu cho game trên mobile". Giao diện IMGUI dựng cho khung 1100 x 720 điểm; trên điện thoại 6,5 inch
khung đó làm nút cao 44 điểm chỉ còn khoảng 4,5 mm, chữ thân khoảng 1,9 mm.
- **Khung gọn cho điện thoại:** máy có cạnh ngắn dưới 3,8 inch (theo `Screen.dpi`) dùng khung 960 x 540 điểm
  (`UiLayout.IsPhone`, `PhoneRefHeight`), nên mọi thứ to hơn một phần ba: nút khoảng 6 mm, chữ thân khoảng 2,3 mm trên máy
  2400 x 1080. Không biết dpi (Editor, máy tính) hoặc máy tính bảng thì giữ khung 1100 x 720.
- **Bản gọn của từng màn khi khung thấp hơn 640 điểm** (`UiLayout.CompactHeight`): menu bỏ đường chỉ và dòng phụ, tên game
  nhỏ hơn; Giới thiệu bỏ câu Kiều và hai chậu hoa; màn sẵn sàng đưa tình trạng bot và nút Sẵn sàng thành cột phải;
  bàn Tam cúc thu lưng bài đối thủ (64 xuống 48) và để tay bài bằng 30% chiều cao, nhường chỗ cho lá giữa chiếu.
  Mọi test bố cục chạy thêm tám cỡ điện thoại thật (kèm dpi); test đòi nút ít nhất 4,5 mm, chữ thân ít nhất 1,9 mm.
- **Vùng an toàn:** giao diện nằm trong `Screen.safeArea` (tai thỏ, góc bo, thanh vuốt); nền giấy, sàn gỗ, lớp mờ vẫn phủ kín
  màn (`Gui.Full`). Mọi phép đổi toạ độ màn hình sang giao diện đi qua `Gui.ToGui` / `Gui.ToScreenPx`.
- **Máy:** chỉ màn ngang (xoay hai chiều ngang), 60 khung hình, tắt đa chạm, trong ván màn không tự tắt.
- **Không sinh rác mỗi khung hình:** OnGUI chạy nhiều lần mỗi khung; mọi kiểu chữ đổi màu / cỡ dùng `FolkUi.Variant`
  (tạo một lần rồi dùng lại) thay cho `new GUIStyle(...)` trong lúc vẽ.
- **Chưa kiểm trên máy thật:** chữ IMGUI bị phóng theo `GUI.matrix` có thể hơi mờ ở tỉ lệ lớn; cần xem trên điện thoại.

### Bộ sưu tập chỉ để xem; ảnh đại diện là cờ gỗ
- Bộ sưu tập chỉ xem ảnh và tên các bộ, không có nút chọn (người chơi, 24/12). Chọn bộ cho ván ở màn sẵn sàng đầu ván (mục 2.6).
  Nút ở màn của trò đổi thành "Xem bộ quân" / "Xem bộ bài".
- Ảnh đại diện Cờ tướng (menu, màn của trò) luôn là quân gỗ khắc tiêu chuẩn, không đổi theo bộ đang dùng
  (trước đây đổi theo, người chơi thấy quân rối bóng Indonesia làm ảnh đại diện).
- Bỏ dòng "Sức bot: ... · đổi trong Cài đặt" ở menu và màn của trò; sức bot chỉ còn ở Cài đặt.

## 3d. Bản web (25/12)
Người chơi: "tạo 1 bản web cho game này ... Vì là bản web nên không cần giảm pixel để phù hợp khối lượng giống bản mobile."
- **Cách làm:** Blazor WebAssembly (`web/DanGian.Web`, .NET 10) dùng lại nguyên các thư viện trong `src/` (luật, bot, mỹ phẩm,
  bố cục `UiLayout`, lời thoại, âm thanh theo sự kiện). Không viết lại luật bằng JavaScript, nên web và Unity chơi như nhau.
- **Vẽ giao diện:** mỗi màn đặt phần tử HTML tuyệt đối đúng vào các ô `UiLayout` (cùng hàm có test với bản Unity), trên một
  "sân khấu" cỡ `UiLayout.Canvas` được phóng vừa cửa sổ bằng CSS `transform: scale`. Máy cảm ứng có cạnh ngắn dưới 600 điểm CSS
  dùng khung điện thoại (chữ, nút to hơn). Nút, khung, ô thoại là ảnh 9 mảnh (`border-image`) vẽ lại từ cùng SVG Đông Hồ.
- **Ảnh độ phân giải cao (không thu nhỏ như bản mobile):** giao diện vẽ ở 3 lần cỡ hiển thị; quân cờ ô 512 điểm, bàn cờ
  2000 x 2200; lá Tam cúc giữ nguyên bản gốc 2112 x 2070 mỗi bộ (webp chất lượng 95, nét gần như gốc, nhẹ hơn ba lần bản không nén);
  trống đồng 2048. Tất cả dựng bằng `tools/build_web_assets.py` vào `web/DanGian.Web/wwwroot/art/`.
- **Âm thanh:** `tools/WebAudioGen` sinh sẵn file WAV từ cùng `ProceduralAudio` của bản Unity; trình duyệt phát bằng WebAudio,
  mở khoá âm ở lần chạm đầu (luật trình duyệt). Âm lượng, sức bot, bộ đang dùng lưu trong `localStorage`.
- **Hoạt ảnh:** quân cờ trượt (CSS keyframes theo từng nước), lá bài trượt và lật (CSS transition quanh trục dọc); chia bài,
  xào bài, gom bài chạy theo cùng kịch bản `TamCucDealScript`.
- **Bot:** WebAssembly chạy một luồng, nên bot tính ngay sau khi đã vẽ chữ "đang nghĩ" (không có `Task.Run`). Bản phát hành biên
  dịch AOT: Cao thủ cờ tướng nghĩ đúng giới hạn 4 giây như Unity, các mức khác dưới 1,5 giây; lúc máy nghĩ, trang đứng yên.
- **Kiểm tra:** `tools/check.sh` bước 6 biên dịch bản web, chạy máy chủ thử và `tools/web_smoke.js` bấm qua mọi màn trong Chromium
  ở cỡ máy tính và điện thoại: đi một nước cờ tướng chờ máy đáp, mở Cờ úp, đánh hết một ván Tam cúc bằng Gợi ý tới bảng điểm,
  vào một chặng Hành trình. Có lỗi trong console là trượt.
- **Chạy:** `dotnet run --project web/DanGian.Web` rồi mở địa chỉ in ra. **Phát hành:** `dotnet publish web/DanGian.Web -c Release -o out`,
  chép `out/wwwroot` lên máy chủ tĩnh bất kỳ (đường dẫn tương đối, chạy được trong thư mục con như GitHub Pages). Khoảng 110 MB,
  phần lớn là ảnh; ảnh bộ bài, bộ quân chỉ tải khi cần.
- **Chưa kiểm:** trên điện thoại thật và Safari; âm thanh chỉ kiểm là không lỗi, chưa nghe thử trong trình duyệt.

## 3b. Phong cách giao diện: tranh Đông Hồ (bản 4, 23/12)
Bản 3 vẫn bị chê "AI slop". Bản 4 lấy thẳng ngôn ngữ tranh khắc gỗ Đông Hồ; mẫu duyệt ở `docs/mockups/tet-dong-ho/`
(caidat, gioithieu, banchoi_a/b, bieucam), người chơi duyệt rồi mới áp ("Áp vào game"). Phần dưới ghi những gì thay bản 3;
những ý của bản 3 không bị nhắc lại (không hover, không nhắc skin, bố cục có test) vẫn giữ.
- **Bảng màu tranh Đông Hồ:** giấy điệp `#EFE4CB` (có ánh vỏ điệp), bảng `#F6EEDB`, mực than `#1F1A17`, chàm `#2F4566`,
  son `#B8432F` / son sẫm `#8E2F22`, vàng hoè `#E2B13C`, lục `#3E7A4E`, chữ phụ `#6E6052`. Màu in phẳng, nét viền mực
  dày có răng cưa như bản khắc (bộ lọc SVG `khac`), mảng màu loang nhẹ như in tay (`loang`).
- **Phông:** **Taviraj** (Medium cho chữ thường, Bold cho nút, tiêu đề mục: chân chữ mảnh như chữ in sách cũ) và
  **Charmonman Bold** (thư pháp, cho tên game, tiêu đề màn, câu đối, câu thơ, tiếng hô trong ván). Cả hai SIL OFL, đủ dấu
  tiếng Việt. Dòng chữ cao hơn Alegreya nhiều (Taviraj 1,71 cỡ chữ, Charmonman 1,90): xem lỗi #32.
- **Nút khắc gỗ:** nền giấy hoặc chàm, viền mực răng cưa, bóng đổ lệch như bản in chồng màu. Thêm hai kiểu:
  `FolkUi.Gold` (vàng hoè, chữ mực) cho nút **Đánh →**, `FolkUi.Call` (son, chữ giấy) cho nút **Chưng!**.
  Đệm chữ trong nút lấy từ `UiLayout.ButtonPadX/Y`; test vừa chữ dùng chung số đó.
- **Tiêu đề màn:** không còn cuốn thư. Tên màn viết thư pháp, bên phải đóng **dấu son "Dân Gian"** (ô tính ở
  `UiLayout.TitleSeal`, test kiểm dấu nằm trong băng tiêu đề và không đè chữ).
- **Thanh trượt:** rãnh giấy, phần đã kéo màu lục, núm là **đồng tiền xu lỗ vuông**. Đường chia mục là chỉ mực có hình thoi son.
- **Cài đặt** (theo mẫu `caidat.png`): khung giữa có Sức chơi của bot, Nhạc nền, Tiếng hiệu ứng, Góc nhìn bàn Tam cúc
  (3D ngồi quanh chiếu / 2D nhìn từ trên). Hai bên là **câu đối** "Xuân mãn càn khôn phúc mãn môn" /
  "Thiên tăng tuế nguyệt nhân tăng thọ", trên đầu câu đối vắt **cành đào** (trái) và **cành mai** (phải).
  Chữ câu đối tự co cho vừa dải giấy (chữ dài như "nguyệt").
- **Giới thiệu** (theo mẫu `gioithieu.png`): dưới tiêu đề là hai câu Kiều "Ngày xuân con én đưa thoi, / Thiều quang chín
  chục đã ngoài sáu mươi." (Nguyễn Du), khung nội dung có tiêu đề mục thư pháp màu son sẫm; hai bên là **bình đào** và
  **chậu mai**. Phần trang trí (`decor.*`) được test cho phép nằm ngoài khung nhưng không được đè khung hay nút.
- Ảnh sinh bằng `tools/build_dongho_art.py` (thư viện hoạ tiết `tools/dongho_svg.py`, vẽ SVG rồi chụp bằng Chromium);
  trống đồng, hoa sen góc vẫn từ `tools/build_folk_ui.py`.

### Bản 3 (giữ lại để đối chiếu)
Bản 2 bị người chơi chê: "trông như AI làm", quá nhiều đỏ, nút đỏ và nút chàm cạnh nhau làm không biết nút nào đang chọn,
di chuột không đổi gì, trống đồng nền vừa xoay vừa rung, băng đỏ tiêu đề đơn giản, chú thích skin ở khắp nơi.
Bản 3 sửa theo từng ý:
- **Bảng màu dịu:** nền giấy `#F4ECDA`, bảng `#FAF5E9`, chữ mực `#2E2824`, chàm dịu `#3F586E` cho nút chính,
  chỉ vàng `#B89658`, chữ phụ xám nâu `#82786C`. Đỏ son dịu `#A8543E` chỉ còn là điểm nhấn (chiếu tướng, bên Đỏ).
- **Trạng thái nút** (`FolkUi`): **không có hiệu ứng di chuột** (cập nhật 23/12, người chơi yêu cầu bỏ hết đổi màu chữ và
  làm sáng khi rê chuột). Trạng thái hover luôn giống trạng thái thường; bấm thì nền sẫm hơn một chút, chữ giữ nguyên màu.
  Ảnh `button_hover`, `button_ghost_hover` đã bỏ.
  - Nút chính: chàm, chữ giấy.
  - Nút phụ (`Secondary`): giấy viền mực, chữ mực.
  - Bật/tắt (`Toggle`: tab, mức bot): **đang chọn = nút chàm; không chọn = nút giấy mờ, chữ xám nhạt**. Không còn hai màu
    đậm ngang nhau.
  - Nút "Trở lại" có mũi tên, nút đóng có dấu ×. Mọi màn phụ có nút Trở lại ở góc trên trái; bảng menu trong ván có nút đóng.
- **Khung** nét mực mảnh có chỉ vàng bên trong, góc móc vuông nhỏ (thay khung hoa thị to).
- **Tiêu đề màn** đặt trên **cuốn thư**: tấm thư hai đầu trục gỗ cuộn, giữa giấy có chỉ vàng và hoa thị hai bên, chữ mực
  (thay băng đỏ đuôi xẻ). Tên game trên menu là chữ mực lớn, dưới có đường chỉ vàng với hoa thị ở giữa.
- **Trống đồng đứng yên.** Trước đây trống xoay bằng ma trận IMGUI; mỗi khung hình điểm ảnh bị làm tròn khác nhau nên
  hoa văn rung. Ảnh minh hoạ quạt bài giờ xoay bằng ma trận tính trong toạ độ giao diện, không dùng `RotateAroundPivot`.
- **Không nhắc skin ở đâu:** bỏ mọi dòng chú thích về skin miễn phí / khoá skin. Nút là "Bộ sưu tập", "Xem bộ quân", "Xem bộ bài" (Bộ sưu tập chỉ để xem; chọn bộ ở màn sẵn sàng đầu ván).
  Test `IntroHasNoSkinTalk` chặn chữ "skin" trong phần Giới thiệu.
- **Phông** (`Resources/DanGian/Fonts/`): bản 3 dùng Alegreya; **bản 4 đổi sang Taviraj + Charmonman** (xem trên).
  Bề rộng ký tự và chiều cao dòng sinh từ file phông bằng `tools/font_metrics.py` vào `FontMetrics.cs`; `check.sh` kiểm khớp
  và kiểm mọi ký tự trong chuỗi giao diện đều có trong phông (`tools/check_glyphs.py`).
- **Màn:**
  - Menu: tên game, đường chỉ hoa thị, dòng phụ; **mặt trống đồng to đứng yên** ở giữa; hai thẻ bộ môn (ảnh minh hoạ
    lấy từ bộ quân / bộ bài đang dùng, tên trò, một dòng mô tả, nút Vào chơi); hàng nút Bộ sưu tập, Cài đặt, Giới thiệu.
  - Màn của trò: ảnh minh hoạ, mô tả, các chế độ (Tam cúc là một trò, hai chế độ Ván lẻ và Hành trình), nút đổi bộ.
  - **Giới thiệu** (tự mở ở lần chạy đầu, sau đó mở từ menu): hai tab Cờ tướng / Tam cúc, mỗi tab có mục **Lịch sử** và
    **Cách chơi** cơ bản, chữ cuộn được. Nội dung ở `UiLayout.IntroSections`.
  - Cài đặt: sức bot (bật/tắt), âm lượng, góc nhìn mặc định của Tam cúc.
  - Bộ sưu tập: tab bộ bài / bộ quân, lưới chọn.
  - Trong ván: bảng bên trái của Cờ tướng; thanh trên, lời nhắn, bảng menu của Tam cúc. Thanh trên và lời nhắn dùng
    **tấm giấy bo góc không có góc móc**, nên góc khung không đè chữ nữa; lời nhắn dài thì xuống dòng.
- **Hoa sen** (bản 2) giữ ở hai góc dưới.
- **Bố cục có test** (sau lỗi giao diện vỡ ngày 23/12, xem nhật ký lỗi #19–#22):
  - Vị trí mọi nút, chữ, lưới tính ở `UiLayout` (`src/DanGian.Presentation`, thuần C#), kể cả giao diện trong ván.
    Unity chỉ vẽ đúng các ô đó. Riêng bảng menu và các bảng kết quả của Tam cúc vẫn dùng `GUILayout`.
  - Giao diện thiết kế cho khung tối thiểu **1100 x 720 điểm**, rồi phóng hoặc thu theo màn thật.
  - Test (`UiLayoutTests`) chạy trên 10 cỡ màn, từ cửa sổ Editor 1105 x 532 đến điện thoại 3200 x 1440 và máy tính bảng 4:3. Test kiểm:
    - không phần tử nào tràn màn hay ra ngoài khung;
    - không phần tử nào đè lên góc khung;
    - không có hai phần tử chồng nhau;
    - nút cao ít nhất 44 điểm;
    - chữ ước lượng vừa khung (theo số đo phông thật);
    - hàng skin đầu tiên, kể cả nút "Chọn", hiện trọn mà không phải cuộn;
    - các khối chữ Giới thiệu không chồng nhau và không tràn sang thanh cuộn.
  - **Ảnh xem trước** dựng từ đúng các ô đó, bằng ảnh giao diện thật: `tools/UiPreview` cùng `tools/render_ui_preview.py`.
    Ảnh mẫu nằm ở `docs/ui-preview/`. Đây không phải ảnh chụp từ Unity, nhưng bố cục là bố cục thật.

## 3c. Khung cảnh bàn Tam cúc 3D: gian nhà ngày Tết
- **Chiếu hoa cói** (kiểu chiếu Nga Sơn): nền cói vàng rơm dệt sợi ngang, viền hai dải nhuộm nâu đỏ với dải răng cưa xanh rêu,
  bốn góc có hoa nhỏ, giữa là vòng hoa thị. Giữa chiếu để trống: lá ra giữa nằm thẳng trên chiếu như chơi thật.
- **Sàn ván** nâu trầm, ít tương phản. Chỉ mình có khay gỗ mộc đặt bài; ba người kia cầm bài trên tay.
- **Camera gần, bài to** (23/12): camera ở (0; 5,6; −7) nhìn về (0; 0,85; −0,5). Góc nhìn ngang cố định 84° để ba người
  ngồi luôn lọt khung; góc dọc suy ra theo tỉ lệ màn rồi kẹp trong 55–72°. Tay bài của mình kéo vào gần giữa chiếu
  (cách tâm 3,1 thay vì 3,75) và **nghiêng 16° về phía camera** cho mặt lá to và rõ. Lá ra giữa nằm cách tâm 1,35, để mép
  tay bài nghiêng không che lá mình vừa đánh. So với camera cũ (10,2 cao, cách 9,6, FOV 50), lá trên tay to gần gấp đôi.
- **Ba người chơi máy ngồi quanh chiếu** (`TableFolk`): ngồi xếp bằng, hai tay cầm **quạt bài** trước ngực. Mặt bài quay
  về phía người cầm, người chơi chỉ thấy lưng bài. Ba vai: **ông đồ** (khăn xếp, áo the, râu bạc) bên phải, **cô gái**
  (khăn mỏ quạ, áo tứ thân, yếm) ngồi trên, **bà cụ** (khăn vấn, áo nâu) bên trái.
  - Cử động nhỏ: thở, quay đầu nhìn người đang đánh, cúi nhìn bài khi tới lượt mình, vươn tay khi ra bài, nhịp tay khi chia.
  - Người được phóng ×1,7 cho cân với lá bài (lá trong game to hơn thật nhiều lần để đọc được). Lá trên tay thu còn 0,62.
    Quạt xoè 50°, ngả 15° về người cầm. Người ngồi trên ngồi gần hơn (3,9 so với 4,3) để đầu không lọt vào thanh trên ở màn 20:9.
  - Bài đã ăn của bot chồng úp cạnh hông người ngồi. Bùa (Hành trình) nằm ở góc trái phía trước.
  - Chế độ 2D (nhìn từ trên) không có người; bài bot vẫn nằm úp trên khay như cũ.
  - Dựng bằng khối cơ bản; thay bằng mô hình thật khi có. Bố cục kiểm bằng ảnh chiếu phối cảnh ở 4:3, 16:9 và 20:9
    (`tools/scene_perspective.py` → `docs/scene-check/`; số liệu trong script phải khớp controller).
- **Cảnh chia bài** (`TamCucDealScript`, thuần C#, có test):
  - Người chia là người ngồi ngay trước người dẫn lượt đầu. Cỗ bài nằm úp, ngang trước mặt người đó.
  - **Xào bài** (1,1 giây): tách đôi cỗ bài, thả đan xen từng lá về giữa, gõ cho đều. Âm `CardShuffle`.
  - **Chia từng lá**, 75 ms một lá, vòng theo chiều ghế bắt đầu từ người dẫn, mỗi người 8 lá. Mỗi lá một tiếng `CardDeal` ngắn
    (phẩy giấy rồi chạm chiếu, cao độ lệch ngẫu nhiên). Lá rơi úp thành chồng trước gối mỗi người; lá của mình rơi vào khay.
  - Chia xong mọi người **nhặt bài lên tay** (`CardPick`): bot xoè quạt, bài mình lật ngửa rồi tự sắp theo luật.
  - Cả cảnh dài khoảng 4,1 giây. Ván lẻ thì cảnh chạy sau khi cả chiếu sẵn sàng; trước đó cỗ bài nằm chờ trước người chia.
  - Trước đây lá bay thẳng từ giữa mâm, lẫn dưới màn sẵn sàng, và chỉ có một tiếng `CardDeal` dài cho cả ván.
- **Đồ Tết, đặt ở góc chiếu và quanh chiếu, không chạm vùng bài:**
  - ấm trà men trắng vẽ lam và bốn chén;
  - khay trầu cau ("miếng trầu là đầu câu chuyện");
  - bình gốm cắm cành đào;
  - đèn dầu có ánh lửa vàng ấm;
  - hai cặp bánh chưng gói lá dong, buộc lạt;
  - **góc ông đồ**: đôi câu đối giấy đỏ trải trên sàn, nghiên mực, bút lông (Vũ Đình Liên, "Ông đồ": "Bày mực tàu giấy đỏ").
    Câu đối là câu Tết dân gian **"Thịt mỡ dưa hành câu đối đỏ / Cây nêu tràng pháo bánh chưng xanh"**, viết dọc từng chữ,
    vế trên bên phải.
- Câu đối **trải dưới sàn chứ không treo tường**. Camera nhìn dốc xuống chiếu nên vật treo cao bị thanh trên che mất.
  Phát hiện bằng ảnh chiếu phối cảnh dựng từ đúng vị trí camera, trước khi đưa vào Unity.
- **Địa danh của Hành trình** chỉ đổi phông sau và ánh sáng: Sân đình (vách gỗ, cột gỗ), Chợ phiên (đèn lồng giấy dó màu ngà,
  thúng), Bến đò (sông, đò, bến), Làng gốm (chum), Phủ quan (vách và cột sơn then, hoành phi). Cột không còn sơn đỏ.
- Ảnh sinh bằng `tools/build_tamcuc_scene.py` vào `Resources/DanGian/TamCuc/Scene/`. Đồ vật dựng bằng khối cơ bản,
  thay bằng mô hình thật khi có.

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
| 2 | Cờ tướng: bản đồ, sông thật, nước bắn, quân bị đánh văng | Đã bỏ bản đồ (23/12), giữ quân bị đánh văng |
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
| 24 | Trống đồng nền vừa xoay vừa rung | Người dùng mở Unity | Không xoay ảnh lớn bằng ma trận IMGUI (điểm ảnh làm tròn khác nhau mỗi khung hình). Nền đứng yên; ảnh nhỏ cần xoay thì nhân ma trận trong toạ độ giao diện |
| 25 | Nút chọn và nút không chọn là hai màu đậm ngang nhau (đỏ, chàm), không biết đang chọn gì; di chuột không đổi gì | Người dùng | Bật/tắt dùng một màu đậm cho "đang chọn" và nền mờ chữ nhạt cho "không chọn". Mọi kiểu nút khai báo đủ màu chữ cho hover / active |
| 26 | Thanh trên Tam cúc dùng khung lớn có góc hoa thị: góc đè lên điểm số; lời nhắn tí hon | Người dùng | Thanh mỏng dùng tấm bo góc không có góc trang trí. Giao diện trong ván cũng tính ở `UiLayout` và có test |
| 27 | Câu đối treo tường bị thanh trên che gần hết | Ảnh chiếu phối cảnh từ đúng camera, trước khi đưa vào Unity | Đặt đồ vật 3D thì dựng ảnh chiếu phối cảnh thô để kiểm vùng nhìn thấy, chừa vùng bị giao diện che |
| 28 | Gợi ý vuốt chữ màu giấy nằm trên mặt bàn: đổi sang chiếu màu cói thì không đọc được | Đọc lại mã khi đổi màu bàn | Chữ không đặt thẳng lên cảnh 3D; luôn nằm trên tấm giấy của giao diện |
| 29 | Cảnh chia bài cũ chạy lẫn dưới màn sẵn sàng nên người chơi không thấy; một tiếng chia dài phát một lần, không khớp lá bay | Người dùng | Cảnh có thời gian (chia bài, gom bài) chỉ chạy khi không có lớp phủ che. Tiếng gắn với từng lá, theo kịch bản thuần C# có test, không phát theo sự kiện luật |
| 30 | Nhân vật dựng đúng tỉ lệ người thì bé như búp bê cạnh lá bài; tay bài nghiêng che lá mình vừa đánh; đầu người ngồi trên lọt vào thanh trên ở màn 20:9 | Ảnh chiếu phối cảnh (ba tỉ lệ màn) trước khi đưa vào Unity | Mỗi lần đổi camera hay vật trong cảnh thì dựng lại ảnh chiếu ở 4:3, 16:9 và 20:9, có vẽ khung thanh trên |
| 31 | Hiệu ứng di chuột (đổi màu chữ, nền sáng) gây rối mắt | Người dùng | Không dùng hiệu ứng hover. Trạng thái hover gán bằng trạng thái thường ngay trong `SetButton`, nên kiểu nút mới không thể quên |
| 32 | Đổi phông sang Taviraj/Charmonman làm 81 test bố cục đỏ: dòng chữ cao 1,71–1,90 cỡ chữ (Alegreya 1,37), tiêu đề, phụ đề, chân trang không còn vừa ô | `font_metrics.py` + `UiLayoutTests` ngay khi đổi phông, trước khi mở Unity | Ô chữ tính bằng `UiLayout.LineHeight(cỡ)` theo phông thật, không ghi số cứng. Test vừa chữ dùng đúng đệm nút của `FolkUi` (`UiLayout.ButtonPadX/Y`) thay vì đệm riêng nhỏ hơn |
| 33 | Ảnh trang trí (bình đào, chậu mai) bị cắt mất ngọn; chữ câu đối dài ("nguyệt") tràn ra ngoài dải giấy | Bảng ảnh tổng (contact sheet) và ảnh xem trước giao diện | Sau mỗi lần sinh ảnh thì xem bảng ảnh tổng. Chữ trong hình có khung tự đo bằng phông thật và co cỡ cho vừa, không chọn một cỡ chung |
| 34 | Con dấu son và câu thơ đầu màn Giới thiệu bị test báo "ngoài khung" / "chồng băng tiêu đề" | `UiLayoutTests` | Phần trang trí có tiền tố `decor.`, dấu son thuộc băng tiêu đề: test có luật riêng cho chúng, không tắt kiểm tra chồng chéo cho phần còn lại |
| 35 | Bản 3D chưa đạt sau nhiều vòng sửa (cảnh, người, mặt), người chơi quyết định quay về 2D | Người dùng chạy thử | Trước khi đầu tư đồ hoạ 3D, dựng một bản 2D chơi được và hỏi người chơi trước. Không xoá mã 3D mà tắt bằng cờ `Product.Use3D`, để quay lại được |
| 36 | Thế cờ dựng tay trong test Cờ úp đặt hai Tướng cùng cột mà không có quân chắn, nên bên đi đã bị "lộ mặt tướng" ngay từ đầu | Test `CoUpTests` | Thế cờ dựng tay trong test: đặt hai Tướng khác cột, trừ khi đang thử chính luật lộ mặt tướng |
| 37 | Nút "Bỏ chọn" của bàn Tam cúc 2D ghi cỡ chữ 0 trong danh sách phần tử, nên test bố cục không đo được chữ và cho qua; ở màn 4:3 chữ tràn nút | Cảnh báo của bộ dựng ảnh xem trước | `CheckPage` giờ bắt mọi phần tử có chữ phải ghi cỡ chữ. Bảng nút đổi sang ba nút xếp dọc, rộng hết cột |
| 38 | Chồng bài đã ăn của mình đặt trong thẻ tên, mà thẻ tên (IMGUI) vẽ đè lên lá (3D), nên sẽ che mất chồng bài | Đọc lại mã trước khi chạy | Test mới: không vùng lá nào được chồng lên thẻ, bảng nút, lời nhắn hay thanh trên |
| 39 | Bàn 2D xếp lá giữa chiếu thành hàng theo thứ tự ra, có nhãn tên: người chơi khó nhận ra lá của ai, phải đọc nhãn | Người dùng xem ảnh mẫu | Bài nhiều người: đặt lá về phía người ra, như ngồi chơi thật; vị trí thay cho nhãn. Có test hướng (trái / trên / phải / dưới) |
| 40 | Chữ trong Unity hiện sai ký tự ("Về menu" thành "Vd menu", "Bạn" thành "Cạn", "Đỏ" thành "Đh"). Khi thay phông Alegreya bằng Taviraj / Charmonman, file mới được giữ `.meta` cũ (cùng GUID, `fontNames` vẫn ghi "Alegreya"), nên Unity dùng bảng ký tự cũ đã lưu cho phông mới. Ghép thử chỉ số ký tự Taviraj vào bảng Alegreya ra đúng các chữ sai trong ảnh chụp | Ảnh chụp Unity của người dùng; check.sh chỉ kiểm file phông, không kiểm `.meta` | Ba phông có GUID mới và `fontNames` đúng tên. `check_glyphs.py` giờ kiểm `.meta` của phông: `fontNames` phải khớp tên trong file, GUID không được từng là của file khác trong lịch sử git. **Thay file tài nguyên bằng file khác: tạo `.meta` mới, đừng đổi tên file cũ** |
| 41 | Ảnh xem trước báo "Đang dùng" gãy hai dòng ở nút ô skin trên khung điện thoại, nhưng test lưới không đo chữ trong nút ô. Hoá ra bộ vẽ ảnh dùng đệm nút thường (16) thay cho đệm nút ô (10), trong game chữ vẫn vừa | Cảnh báo của bộ vẽ ảnh xem trước | Bộ vẽ ảnh dùng đúng đệm nút ô. Test lưới đo chữ dài nhất trên nút ô (dư 4 điểm) |
| 42 | Một lần chạy test báo "Passed" dù mã test mới không biên dịch được: lệnh lọc chỉ in dòng tổng kết, mà dòng đó là của bản build cũ | Đọc kỹ đầu ra | Khi lọc đầu ra `dotnet test`, luôn giữ cả dòng `error` |
| 43 | Nút "Về menu" trong Unity gãy hai dòng ("Ve / menu"), dòng dưới bị cắt, mất dấu. IMGUI tự đặt ảnh mũi tên theo cỡ gốc (64, co còn 38) và nút cho gãy dòng, trong khi ảnh xem trước vẽ mũi tên 32 và chữ một dòng, test thì đo chữ như nút thường. Cùng loại: nút chặng Hành trình ghi hai dòng chữ 18 trong nút cao 52 (cần 62); các bảng nổi Hành trình cao tới 620 mà khung điện thoại chỉ 540; bảng Tuỳ chọn Tam cúc có thể đẩy "Về menu" ra ngoài; hai nút cao 36 và 40 | Ảnh chụp Unity của người dùng | Vị trí mũi tên và chữ tính một lần ở `UiLayout.IconButton`; Unity, ảnh xem trước và test cùng dùng (phần tử có cờ `Icon`); nút Trở lại rộng 172. Nút thường không bao giờ gãy dòng; nút nhiều dòng dùng kiểu riêng, chiều cao `MultiButtonH` có test. Bảng nổi thu lại theo khung (`UiLayout.Popup`, có test mọi cỡ màn) và cuộn được; bảng Tuỳ chọn cuộn phần giữa. **Bài học: chỗ nào Unity tự xếp (ảnh trong GUIContent, GUILayout, cỡ đặt cứng) thì test không thấy; đưa vị trí về UiLayout hoặc thêm test cho đúng con số Unity dùng** |
| 44 | Bản web không biên dịch: Razor không đọc được hai biểu thức `@(...)@(...)` liền nhau trong một thuộc tính, và chuỗi C# có dấu `"` trong thuộc tính bọc nháy kép. Thông báo lỗi trỏ vào mã sinh ra, khó lần | Biên dịch | Thử từng mẫu nhỏ để khoanh lỗi; thuộc tính có chuỗi C# bọc nháy đơn, hai biểu thức cách nhau một dấu cách |
| 45 | Tam cúc web: lá bài đè lên ô thoại; lớp mờ của bảng Tuỳ chọn che luôn nút Menu nên không đóng được bằng nút đó; bảng điểm dãn dòng thưa hơn GUILayout nên hai nút cuối bị cắt; nút chặng Hành trình chữ ba dòng trong nút cao hai dòng | Ảnh chụp và kịch bản bấm thử trong Chromium | Lớp bài có ngữ cảnh xếp chồng riêng (`isolation`); lớp mờ bắt đầu dưới thanh trên; bảng nổi chữ 17, dòng 1,3; nút nhiều dòng cao tối thiểu `MultiButtonH(2)` và cao thêm theo chữ |
| 46 | Kịch bản kiểm tra web báo đã vào ván trong khi màn sẵn sàng vẫn còn: chữ "Lượt bạn" của bàn cờ nằm dưới lớp sẵn sàng cũng được đọc thấy | Ảnh chụp lúc kịch bản dừng | Chờ lớp sẵn sàng biến mất hẳn rồi mới kiểm chữ trên bàn. **Bài học: kiểm tra bằng chữ trên trang phải chắc phần tử đó đang hiện, không chỉ có trong trang** |
| 18 | Tài sản SVG nhỏ (dưới khoảng 100 KB) không tải xuống đĩa được qua công cụ đọc tài sản | Lần nhập 11 bộ còn lại | Dùng bản trang thiết kế có thư mục `project/svg/`, đọc bằng `read_file` nhiều đường dẫn một lần: file được lưu thẳng xuống đĩa |
| 12 | Ánh xạ ô ảnh dễ sai (gốc toạ độ UV ở dưới, thứ tự quân trong ảnh khác thứ tự enum) | Dựng lại bằng script Python cùng công thức UV rồi xem ảnh | Mọi phép cắt atlas phải có ảnh kiểm tra dựng từ đúng công thức trong code |

**Quy trình mỗi bước:** viết lõi thuần C# kèm test → mô phỏng nếu có con số cân bằng → **`./tools/check.sh`** → xem ảnh
`artifacts/ui-preview/` nếu có đổi giao diện → cập nhật tài liệu này → commit.

`tools/check.sh` gồm sáu bước, dừng ở lỗi đầu tiên:
1. Chạy toàn bộ test.
2. Biên dịch thử mã Unity và mã Editor; cảnh báo cũng tính là lỗi.
3. Kiểm tên tài nguyên và file `.meta` (cả mã trong `src/`).
4. Kiểm số đo phông khớp file phông, mọi ký tự trong chuỗi giao diện đều có trong phông, và `.meta` của phông đúng tên, GUID riêng.
5. Vẽ ảnh xem trước giao diện (kể cả giao diện trong ván) và báo chữ tràn khung.
6. Bản web: biên dịch, chạy máy chủ thử, bấm qua mọi màn trong Chromium ở cỡ máy tính và điện thoại (bỏ qua bằng `SKIP_WEB=1`).

Việc chưa kiểm chứng được (chạy trong Editor, trên điện thoại, cảnh 3D) luôn ghi rõ. Cảnh 3D (bàn cờ tướng, khung cảnh Tam cúc,
người ngồi cầm bài, cảnh chia bài) chỉ được kiểm bằng biên dịch, test kịch bản chia bài và ảnh chiếu phối cảnh thô, chưa xem trong Unity.

## 8. Tài sản và bản quyền

| Tài sản | Nguồn | Trạng thái |
|---|---|---|
| 13 skin cờ tướng (quân + bàn) | Trang thiết kế "Cờ tướng Việt Nam" của người dùng (claude.ai artifact) | Người dùng cung cấp; chữ Hán và hoa văn là truyền thống, cần xác nhận quyền với ảnh cụ thể trước khi phát hành |
| 21 skin bài Tam cúc | Trang thiết kế "Bộ bài Tam Cúc" của người dùng (claude.ai artifact) | Người dùng cung cấp; bộ Gốc phục dựng từ bản in dân gian nên **cần xác nhận quyền như dòng dưới** |
| Mặt bài Tam cúc (14 ảnh) | Cắt từ ảnh mẫu người dùng cung cấp | **Cần xác nhận quyền sử dụng trước khi phát hành**; mẫu bài là dân gian nhưng bản scan / bản vẽ cụ thể có thể có chủ |
| Đồ hoạ giao diện dân gian (giấy điệp, trống đồng, khung, nút, sen) | Vẽ bằng code (`tools/build_folk_ui.py`) | Tự tạo, dùng tự do; hoạ tiết trống đồng là di sản chung |
| Phông Taviraj (Medium, Bold), Charmonman (Bold) | Google Fonts (github.com/google/fonts), tác giả Cadson Demak | SIL Open Font License 1.1: được nhúng và phân phối kèm game; giữ file `OFL-Taviraj.txt`, `OFL-Charmonman.txt` cạnh phông. Dùng nguyên file gốc, không sửa |
| Hoạ tiết kiểu Đông Hồ (nút, khung, câu đối, cành đào/mai, nét mặt) | Tự vẽ bằng `tools/dongho_svg.py` | Của dự án; chỉ mượn phong cách tranh dân gian, không chép tranh cụ thể nào |
| Ảnh khung cảnh Tam cúc (chiếu, sàn, câu đối) | Tự vẽ bằng code (`tools/build_tamcuc_scene.py`) | Dùng tự do; câu đối là câu dân gian |
| Âm thanh, nhạc | Tổng hợp bằng code | Tự tạo, dùng tự do |
| Hình khối, bản đồ | Dựng bằng khối cơ bản | Tự tạo, dùng tự do |
