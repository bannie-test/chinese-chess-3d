# Trò chơi dân gian: Cờ tướng và Tam cúc

Trang web tĩnh, không cần bước build, không phụ thuộc thư viện ngoài. Giao diện tiếng Việt và tiếng Anh, chơi được trên máy tính và điện thoại.

```bash
npm start      # mở http://localhost:8080 (cần Node.js 20 trở lên)
npm test       # kiểm luật và bot của cả hai trò
```

Triển khai: đưa `index.html`, `css/`, `js/`, `assets/` lên bất kỳ máy chủ tĩnh nào (GitHub Pages, Cloudflare Pages...).
Mở thẳng file bằng `file://` thì không chạy, vì trình duyệt chặn ES module.

## Hai trò chơi

- **Cờ tướng:** đấu máy ba mức hoặc hai người một máy; đi lại, gợi ý, biên bản nước đi, tự lưu ván. Có 13 bộ quân và bàn cờ.
  Đủ luật cản chân Mã, mắt Tượng, lộ mặt Tướng, hết nước đi là thua, chiếu dai là thua, lặp ba lần là hoà.
- **Tam cúc:** bốn nhà với ba bot, ba mức; chặn, úp, chưng, móm, cộng điểm cả chiếu. Có 21 bộ bài.
  Bot chỉ nhận phần thông tin mà ghế đó được thấy.

## Cấu trúc

```
js/main.js            trang chính, chuyển màn theo #co-tuong / #tam-cuc
js/ui.js, js/skins.js đồ nghề giao diện, âm thanh; danh mục skin và màu của từng bộ
js/chess/             engine.js (luật), ai.js (máy), worker.js, view.js (giao diện)
js/tamcuc/            engine.js (luật, điểm), ai.js (bot), view.js (giao diện)
assets/               ảnh, âm thanh, phông
tools/make_sounds.py   dựng lại tiếng quân cờ, trống, chiêng (cần Python và numpy)
tests/                kiểm thử bằng node --test
```

`pieces.webp`: 7 cột (Tướng, Sĩ, Tượng, Mã, Xe, Pháo, Tốt), hàng trên Đỏ, hàng dưới Đen.
Ảnh bộ bài: 8 cột (Tướng, Sĩ, Tượng, Xe, Pháo, Mã, Tốt, mặt lưng), hàng trên đỏ, hàng dưới đen.

Hình vẽ lấy từ hai trang thiết kế "Cờ tướng Việt Nam" và "Bộ bài Tam Cúc". Phông Phudu và Be Vietnam Pro theo giấy phép OFL.
Bản cũ (C#, Unity, Blazor) còn trong lịch sử git, trước commit thay thế này.
