#!/usr/bin/env python3
"""Dựng skin cờ tướng cho Unity từ một thư mục ảnh.

Cách dùng:
    python3 -I tools/build_cotuong_skin.py <thư_mục_ảnh> <key> [thư_mục_Resources_Skins]

Thư mục ảnh cần 14 file quân + 1 file bàn (png, webp, jpg hoặc svg):
    general_red, advisor_red, elephant_red, horse_red, chariot_red, cannon_red, soldier_red,
    general_black, ... soldier_black, board

- Quân: ảnh vuông (mặt quân nhìn thẳng) hoặc ảnh cao hơn rộng (quân vẽ nghiêng, thấy cả thành):
  khi đó lấy phần vuông phía trên làm mặt quân. Mặt được cắt tròn, lưu vào tấm ghép 7 x 2 ô
  (hàng trên đỏ, hàng dưới đen; cột theo PieceType: Tướng, Sĩ, Tượng, Mã, Xe, Pháo, Tốt).
- Bàn: khung 1000 x 1100 như trang thiết kế, giao điểm cột f hàng r ở (100 + 100f, 1000 - 100r).
- SVG được vẽ ra PNG bằng Chromium (Playwright) có sẵn trong máy.

Kết quả: <Resources>/DanGian/CoTuong/Skins/<key>/pieces.png.bytes, board.jpg.bytes, thumb.png.bytes
"""
import os
import sys
import tempfile

from PIL import Image, ImageDraw, ImageFilter

TYPES = ["general", "advisor", "elephant", "horse", "chariot", "cannon", "soldier"]
SIDES = ["red", "black"]
CELL = 256
BOARD_W, BOARD_H = 1000, 1100
EXTS = [".png", ".webp", ".jpg", ".jpeg", ".svg"]


def find(folder, name):
    for ext in EXTS:
        p = os.path.join(folder, name + ext)
        if os.path.isfile(p):
            return p
    raise SystemExit("thiếu file: " + name + " (" + "/".join(EXTS) + ") trong " + folder)


def render_svg(path, size):
    from playwright.sync_api import sync_playwright
    out = tempfile.mktemp(suffix=".png")
    with open(path, encoding="utf-8") as f:
        svg = f.read()
    w, h = size
    html = ("<html><body style='margin:0;background:transparent'>"
            f"<div style='width:{w}px;height:{h}px'>{svg}</div>"
            "<style>svg{width:100%;height:100%;display:block}</style></body></html>")
    with sync_playwright() as pw:
        b = pw.chromium.launch()
        page = b.new_page(viewport={"width": w, "height": h})
        page.set_content(html)
        page.screenshot(path=out, omit_background=True)
        b.close()
    im = Image.open(out).convert("RGBA")
    os.remove(out)
    return im


def load(path, svg_size):
    if path.endswith(".svg"):
        return render_svg(path, svg_size)
    return Image.open(path).convert("RGBA")


def face(im):
    """Lấy mặt quân hình tròn, trả ảnh CELL x CELL có alpha."""
    box = im.split()[3].getbbox() or (0, 0, im.width, im.height)
    x0, y0, x1, y1 = box
    w = x1 - x0
    if (y1 - y0) > w * 1.04:  # quân vẽ nghiêng: mặt là phần vuông phía trên
        y1 = y0 + w
    side = max(x1 - x0, y1 - y0)
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    crop = im.crop((int(cx - side / 2), int(cy - side / 2), int(cx + side / 2), int(cy + side / 2)))
    big = crop.resize((CELL * 2, CELL * 2), Image.LANCZOS)
    mask = Image.new("L", big.size, 0)
    ImageDraw.Draw(mask).ellipse((3, 3, big.width - 4, big.height - 4), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(1.2))
    alpha = Image.composite(big.split()[3], Image.new("L", big.size, 0), mask)
    big.putalpha(alpha)
    return big.resize((CELL, CELL), Image.LANCZOS)


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    src, key = sys.argv[1], sys.argv[2]
    root = sys.argv[3] if len(sys.argv) > 3 else os.path.join(
        os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "DanGian", "Resources", "DanGian", "CoTuong", "Skins")
    out = os.path.join(root, key)
    os.makedirs(out, exist_ok=True)

    atlas = Image.new("RGBA", (CELL * len(TYPES), CELL * len(SIDES)), (0, 0, 0, 0))
    for row, side in enumerate(SIDES):
        for col, t in enumerate(TYPES):
            atlas.alpha_composite(face(load(find(src, t + "_" + side), (800, 800))), (col * CELL, row * CELL))
    atlas.save(os.path.join(out, "pieces.png.bytes"), "PNG", optimize=True)

    board = load(find(src, "board"), (BOARD_W, BOARD_H)).resize((BOARD_W, BOARD_H), Image.LANCZOS)
    flat = Image.new("RGB", board.size, (40, 30, 20))
    flat.paste(board, mask=board.split()[3])
    flat.save(os.path.join(out, "board.jpg.bytes"), "JPEG", quality=86, optimize=True)

    # Ảnh nhỏ cho cửa hàng: góc bàn + Tướng đỏ + Tướng đen.
    thumb = flat.resize((200, 220), Image.LANCZOS).convert("RGBA")
    g_red = atlas.crop((0, 0, CELL, CELL)).resize((110, 110), Image.LANCZOS)
    g_black = atlas.crop((0, CELL, CELL, CELL * 2)).resize((110, 110), Image.LANCZOS)
    thumb.alpha_composite(g_black, (10, 10))
    thumb.alpha_composite(g_red, (80, 100))
    thumb.save(os.path.join(out, "thumb.png.bytes"), "PNG", optimize=True)

    for n in ("pieces.png.bytes", "board.jpg.bytes", "thumb.png.bytes"):
        print(n, os.path.getsize(os.path.join(out, n)) // 1024, "KB")


if __name__ == "__main__":
    main()
