"""Sinh ảnh cho khung cảnh bàn Tam cúc 3D: chiếu hoa cói, sàn gỗ, đôi câu đối Tết.

Ra: unity/Assets/DanGian/Resources/DanGian/TamCuc/Scene/<tên>.bytes (PNG, đọc bằng TextAsset + LoadImage).
Cách dùng: python3 -I tools/build_tamcuc_scene.py

Ý đồ (docs/game-design.md, mục 3c):
- Chiếu hoa cói (kiểu chiếu Nga Sơn): nền cói vàng rơm dệt sợi ngang, viền dải hoa văn nhuộm màu nâu đỏ và xanh rêu,
  giữa là vòng hoa thị, bốn góc là bông hoa nhỏ. Màu dịu, không đỏ chói.
- Sàn gỗ ván nâu trầm, ít tương phản để không giành mắt với lá bài.
- Câu đối Tết dân gian: "Thịt mỡ dưa hành câu đối đỏ / Cây nêu tràng pháo bánh chưng xanh", viết dọc từng chữ.
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "unity", "Assets", "DanGian", "Resources", "DanGian", "TamCuc", "Scene")
FONT = os.path.join(HERE, "..", "unity", "Assets", "DanGian", "Resources", "DanGian", "Fonts", "Charmonman-Bold.ttf")

STRAW = (216, 192, 140)
STRAW_D = (186, 160, 108)
DYE_RED = (150, 82, 62)
DYE_GREEN = (78, 104, 88)
INK = (52, 40, 32)

COUPLET = (
    ["Thịt", "mỡ", "dưa", "hành", "câu", "đối", "đỏ"],
    ["Cây", "nêu", "tràng", "pháo", "bánh", "chưng", "xanh"],
)


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".bytes")
    img.convert("RGB").save(path, "PNG", optimize=True)
    print("ghi", os.path.relpath(path, os.path.join(HERE, "..")), img.size)


def petal_flower(d, cx, cy, r, petals, fill, center):
    """Bông hoa thị: các cánh tròn quanh nhuỵ."""
    for i in range(petals):
        a = 2 * math.pi * i / petals
        px, py = cx + math.cos(a) * r * 0.55, cy + math.sin(a) * r * 0.55
        pr = r * 0.42
        d.ellipse([px - pr, py - pr, px + pr, py + pr], fill=fill)
    cr = r * 0.28
    d.ellipse([cx - cr, cy - cr, cx + cr, cy + cr], fill=center)


def mat(size=1024):
    rnd = random.Random(7)
    img = Image.new("RGB", (size, size), STRAW)
    d = ImageDraw.Draw(img)
    # Sợi cói ngang: mỗi sợi 4 px, sáng tối xen kẽ chút ít; sợi gai dọc thưa.
    for y in range(0, size, 4):
        k = rnd.uniform(-10, 10) + (6 if (y // 4) % 2 else -6)
        c = tuple(max(0, min(255, int(v + k))) for v in STRAW)
        d.rectangle([0, y, size, y + 3], fill=c)
        d.line([(0, y + 3), (size, y + 3)], fill=STRAW_D)
    for x in range(0, size, 22):
        d.line([(x, 0), (x, size)], fill=tuple(int(v * 0.93) for v in STRAW), width=1)

    # Viền: hai dải nhuộm và một dải răng cưa (hoa văn dệt) ở giữa.
    m, band = 34, 64
    for inset, col, wdt in ((m, DYE_RED, 10), (m + band - 10, DYE_RED, 10)):
        d.rectangle([inset, inset, size - inset, size - inset], outline=col, width=wdt)
    zz = m + 16
    step = 24
    for side in range(4):
        pts = []
        for i in range(0, size - 2 * zz + 1, step):
            t = zz + i
            off = zz + (0 if (i // step) % 2 == 0 else band - 32)
            pts.append((t, off) if side in (0, 2) else (off, t))
        if side == 2:
            pts = [(x, size - y) for x, y in pts]
        if side == 3:
            pts = [(size - x, y) for x, y in pts]
        d.line(pts, fill=DYE_GREEN, width=6, joint="curve")

    # Bốn góc: hoa nhỏ; giữa: vòng tròn kép và hoa thị tám cánh.
    for cx, cy in ((m + band + 60, m + band + 60), (size - m - band - 60, m + band + 60),
                   (m + band + 60, size - m - band - 60), (size - m - band - 60, size - m - band - 60)):
        petal_flower(d, cx, cy, 34, 6, DYE_RED, DYE_GREEN)
    c = size / 2
    for r, col, wdt in ((236, DYE_GREEN, 8), (214, DYE_RED, 5)):
        d.ellipse([c - r, c - r, c + r, c + r], outline=col, width=wdt)
    for i in range(16):
        a = 2 * math.pi * i / 16
        x, y = c + math.cos(a) * 190, c + math.sin(a) * 190
        d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=DYE_GREEN)
    petal_flower(d, c, c, 120, 8, DYE_RED, DYE_GREEN)
    petal_flower(d, c, c, 52, 8, STRAW, DYE_RED)

    # Vân dệt nằm trên hoa văn: kẻ lại sợi ngang mờ cho hoa văn trông như dệt vào chiếu, không phải vẽ lên.
    over = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    od = ImageDraw.Draw(over)
    for y in range(3, size, 4):
        od.line([(0, y), (size, y)], fill=STRAW_D + (70,))
    img = Image.alpha_composite(img.convert("RGBA"), over)
    return img.filter(ImageFilter.SMOOTH)


def floor(size=512):
    """Sàn ván gỗ: 4 tấm dọc, vân gỗ dịu. Lát lặp được theo chiều dọc."""
    rnd = random.Random(3)
    img = Image.new("RGB", (size, size), (110, 82, 60))
    d = ImageDraw.Draw(img)
    plank = size // 4
    for i in range(4):
        k = rnd.randint(-7, 7)
        base = [v + k for v in (112, 84, 61)]
        x0 = i * plank
        d.rectangle([x0, 0, x0 + plank, size], fill=tuple(base))
        for k in range(26):
            x = x0 + rnd.uniform(6, plank - 6)
            amp = rnd.uniform(2, 6)
            col = tuple(int(v * rnd.uniform(0.86, 0.95)) for v in base)
            pts = [(x + amp * math.sin(y / rnd.uniform(40, 90) + k), y) for y in range(0, size + 1, 8)]
            d.line(pts, fill=col, width=1)
        d.line([(x0, 0), (x0, size)], fill=(70, 50, 36), width=3)
    return img.filter(ImageFilter.SMOOTH)


def couplet(words, w=150, h=900):
    """Một vế câu đối: giấy điều (đỏ trầm, ngả nâu), viền vàng nhạt, chữ mực viết dọc."""
    img = Image.new("RGB", (w, h), (166, 84, 62))
    d = ImageDraw.Draw(img)
    rnd = random.Random(len(words[0]))
    for _ in range(900):  # thớ giấy
        x, y = rnd.uniform(0, w), rnd.uniform(0, h)
        d.point((x, y), fill=(150, 74, 54))
    d.rectangle([8, 8, w - 9, h - 9], outline=(206, 170, 104), width=3)
    cell = (h - 40) / len(words)
    for i, word in enumerate(words):
        cy = 20 + cell * (i + 0.5)
        size = 46
        while ImageFont.truetype(FONT, size).getlength(word) > w - 34:
            size -= 2
        fw = ImageFont.truetype(FONT, size)
        tw = fw.getlength(word)
        d.text((w / 2 - tw / 2, cy - size * 0.7), word, font=fw, fill=INK)
    return img


def main():
    save(mat(), "mat")
    save(floor(), "floor")
    save(couplet(COUPLET[0]), "couplet_right")  # vế trên treo bên phải (nhìn từ ngoài vào)
    save(couplet(COUPLET[1]), "couplet_left")


if __name__ == "__main__":
    main()
