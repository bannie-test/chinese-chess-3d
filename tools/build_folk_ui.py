#!/usr/bin/env python3
"""Sinh bộ đồ hoạ giao diện phong cách dân gian Việt Nam (tranh Đông Hồ, trống đồng Đông Sơn).

Cách dùng:  python3 -I tools/build_folk_ui.py [thư_mục_ra]
Mặc định ghi vào unity/Assets/DanGian/Resources/DanGian/UI/.

Bảng màu lấy theo màu khoáng của tranh Đông Hồ: giấy điệp, đỏ son, chàm, vàng hoè, lục, đen than.
Mọi hình vẽ bằng code (tự tạo, dùng tự do), có hạt giống cố định nên chạy lại ra đúng ảnh cũ.
"""
import math
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

PAPER = (243, 230, 198)
PAPER_DARK = (226, 205, 160)
SON = (201, 63, 39)
SON_DARK = (150, 40, 26)
CHAM = (44, 71, 97)
HOE = (235, 174, 52)
LUC = (76, 138, 98)
THAN = (33, 27, 24)
DONG = (150, 102, 52)  # đồng thau

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "DanGian", "Resources", "DanGian", "UI")


def save(im, name):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name.rsplit(".", 1)[0] + ".bytes")  # không để dấu chấm thừa: Resources.Load không nạp được tên kiểu x.png.bytes
    if name.endswith(".jpg"):
        im.convert("RGB").save(path, "JPEG", quality=88, optimize=True)
    else:
        im.save(path, "PNG", optimize=True)
    print(name, im.size, os.path.getsize(path) // 1024, "KB")


def paper(size=512, seed=1):
    """Giấy điệp: nền ngà, thớ giấy dó và hạt vỏ sò lấp lánh; nối liền khi lát gạch."""
    rnd = random.Random(seed)
    im = Image.new("RGB", (size, size), PAPER)
    d = ImageDraw.Draw(im)
    for _ in range(1400):  # thớ giấy
        x, y = rnd.random() * size, rnd.random() * size
        a = rnd.random() * math.pi
        l = 6 + rnd.random() * 26
        c = tuple(int(v * (0.93 + rnd.random() * 0.05)) for v in PAPER)
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                d.line((x + ox, y + oy, x + ox + math.cos(a) * l, y + oy + math.sin(a) * l), fill=c, width=1)
    im = im.filter(ImageFilter.GaussianBlur(0.6))
    d = ImageDraw.Draw(im)
    for _ in range(900):  # hạt điệp
        x, y = rnd.randrange(size), rnd.randrange(size)
        r = rnd.choice((0.6, 0.8, 1.2))
        c = (255, 252, 240) if rnd.random() < 0.7 else (232, 222, 200)
        d.ellipse((x - r, y - r, x + r, y + r), fill=c)
    return im


def star_points(cx, cy, r_out, r_in, n, rot=-math.pi / 2):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = rot + i * math.pi / n
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def bird(d, cx, cy, ang, s, col):
    """Chim Lạc cách điệu: thân thoi, mỏ dài, mào và đuôi xoè, bay ngược chiều kim đồng hồ."""
    def rot(px, py):
        ca, sa = math.cos(ang), math.sin(ang)
        return (cx + px * ca - py * sa, cy + px * sa + py * ca)
    body = [(-1.0, 0), (-0.4, -0.22), (0.5, -0.16), (0.9, 0), (0.5, 0.16), (-0.4, 0.22)]
    d.polygon([rot(x * s, y * s) for x, y in body], fill=col)
    d.line([rot(0.85 * s, 0), rot(1.75 * s, 0.08 * s)], fill=col, width=max(2, int(s * 0.07)))      # mỏ
    d.line([rot(0.6 * s, -0.1 * s), rot(0.3 * s, -0.55 * s)], fill=col, width=max(2, int(s * 0.06)))  # mào
    for k in (-0.35, 0, 0.35):  # đuôi
        d.line([rot(-0.9 * s, 0), rot(-1.6 * s, k * s)], fill=col, width=max(2, int(s * 0.07)))
    d.polygon([rot(-0.1 * s, 0.15 * s), rot(0.35 * s, 0.15 * s), rot(-0.3 * s, 0.75 * s)], fill=col)    # cánh


def drum(size=1024):
    """Mặt trống đồng: ngôi sao 14 cánh, vành chấm, vòng tròn tiếp tuyến, răng lược, đàn chim Lạc."""
    S = size * 2
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = S / 2
    col = (255, 255, 255, 255)  # vẽ trắng, tô màu lúc dùng

    def ring(r, w):
        d.ellipse((c - r, c - r, c + r, c + r), outline=col, width=w)

    d.polygon(star_points(c, c, S * 0.13, S * 0.045, 14), fill=col)
    ring(S * 0.15, 6)
    # vành chấm
    for i in range(48):
        a = i * 2 * math.pi / 48
        x, y = c + math.cos(a) * S * 0.165, c + math.sin(a) * S * 0.165
        d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=col)
    ring(S * 0.18, 6)
    # vòng tròn có chấm giữa, nối bằng tiếp tuyến
    n, r = 26, S * 0.205
    prev = None
    for i in range(n + 1):
        a = i * 2 * math.pi / n
        x, y = c + math.cos(a) * r, c + math.sin(a) * r
        if i < n:
            d.ellipse((x - 20, y - 20, x + 20, y + 20), outline=col, width=5)
            d.ellipse((x - 6, y - 6, x + 6, y + 6), fill=col)
        if prev:
            d.line((prev[0], prev[1] + 20, x, y - 20), fill=col, width=4)
        prev = (x, y)
    ring(S * 0.232, 6)
    # răng lược
    for i in range(120):
        a = i * 2 * math.pi / 120
        r0, r1 = S * 0.236, S * 0.258
        d.line((c + math.cos(a) * r0, c + math.sin(a) * r0, c + math.cos(a) * r1, c + math.sin(a) * r1), fill=col, width=4)
    ring(S * 0.262, 6)
    # đàn chim Lạc
    for i in range(10):
        a = i * 2 * math.pi / 10
        x, y = c + math.cos(a) * S * 0.32, c + math.sin(a) * S * 0.32
        bird(d, x, y, a + math.pi / 2, S * 0.045, col)
    ring(S * 0.38, 6)
    # chữ S nối nhau (sóng nước)
    for i in range(36):
        a0 = i * 2 * math.pi / 36
        pts = []
        for k in range(9):
            t = k / 8
            a = a0 + t * 2 * math.pi / 36
            rr = S * (0.405 + 0.012 * math.sin(t * 2 * math.pi))
            pts.append((c + math.cos(a) * rr, c + math.sin(a) * rr))
        d.line(pts, fill=col, width=5)
    ring(S * 0.43, 6)
    for i in range(72):
        a = i * 2 * math.pi / 72
        x, y = c + math.cos(a) * S * 0.445, c + math.sin(a) * S * 0.445
        d.ellipse((x - 6, y - 6, x + 6, y + 6), fill=col)
    ring(S * 0.46, 8)
    ring(S * 0.485, 10)
    return im.resize((size, size), Image.LANCZOS)


def cloud(d, x, y, s, col, w):
    """Mây cuộn (vân xoắn) kiểu viền tranh: hai vòng xoắn nối nhau."""
    def spiral(cx, cy, r, sign):
        pts = []
        for k in range(40):
            t = k / 39
            a = sign * t * math.pi * 2.2
            rr = r * (1 - t * 0.75)
            pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
        d.line(pts, fill=col, width=w)
    spiral(x, y, s, 1)
    spiral(x + s * 1.6, y, s * 0.8, -1)
    d.arc((x - s, y - s * 1.6, x + s * 2.4, y + s * 0.9), 200, 340, fill=col, width=w)


def frame(size=192, border=56):
    """Khung bảng: nền giấy điệp, viền đen than kép, dải đỏ son, mây cuộn ở bốn góc (cắt 9 mảnh)."""
    S = size * 2
    base = paper(S, seed=7).convert("RGBA")
    d = ImageDraw.Draw(base)
    b = 10
    d.rectangle((0, 0, S - 1, S - 1), outline=THAN, width=b)
    d.rectangle((b + 6, b + 6, S - b - 7, S - b - 7), outline=SON, width=14)
    d.rectangle((b + 26, b + 26, S - b - 27, S - b - 27), outline=THAN, width=4)
    for (cx, cy, fx, fy) in ((0, 0, 1, 1), (S, 0, -1, 1), (0, S, 1, -1), (S, S, -1, -1)):
        x, y = cx + fx * 70, cy + fy * 70
        d.rectangle((x - 22, y - 22, x + 22, y + 22), fill=HOE, outline=THAN, width=4)
        d.polygon(star_points(x, y, 18, 7, 4, rot=math.pi / 4), fill=SON)
    # mây cuộn giữa cạnh trên và dưới (vùng co giãn được thì lặp lại cũng không sao)
    im = base.resize((size, size), Image.LANCZOS)
    # bo góc: nền trong suốt ngoài viền
    return im


def button(w=128, h=64, fill=SON, line=HOE, text_bg=None):
    S = 2
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    r = 16 * S
    d.rounded_rectangle((2, 4, w * S - 3, h * S - 1), r, fill=(0, 0, 0, 90))                   # bóng đổ
    d.rounded_rectangle((0, 0, w * S - 3, h * S - 7), r, fill=fill, outline=THAN, width=3 * S)
    d.rounded_rectangle((7 * S, 6 * S, w * S - 10 * S, h * S - 13 * S), r - 6 * S, outline=line, width=2 * S)
    # ba chấm hoa văn hai đầu
    for x in (14 * S, w * S - 17 * S):
        for k in (-1, 0, 1):
            y = (h * S - 7) / 2 + k * 7 * S
            d.ellipse((x - 2 * S, y - 2 * S, x + 2 * S, y + 2 * S), fill=line)
    return im.resize((w, h), Image.LANCZOS)


def banner(w=720, h=150):
    """Dải băng đỏ son có đuôi xẻ, viền vàng: đặt tên game lên trên."""
    S = 2
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    tail = 70 * S
    for sx in (1, -1):
        x0 = 0 if sx == 1 else W
        pts = [(x0, 30 * S), (x0 + sx * tail * 1.4, 30 * S), (x0 + sx * tail * 1.4, H - 20 * S), (x0, H - 20 * S), (x0 + sx * 40 * S, (H + 10 * S) / 2)]
        d.polygon(pts, fill=SON_DARK, outline=THAN)
    d.rectangle((tail, 10 * S, W - tail, H - 40 * S), fill=SON, outline=THAN, width=4 * S)
    d.rectangle((tail + 10 * S, 20 * S, W - tail - 10 * S, H - 50 * S), outline=HOE, width=3 * S)
    for i in range(0, W - 2 * tail - 60 * S, 46 * S):  # hàng hoa thị vàng dưới băng
        x = tail + 40 * S + i
        d.polygon(star_points(x, H - 25 * S, 9 * S, 4 * S, 4), fill=HOE)
    return im.resize((w, h), Image.LANCZOS)


def corner(size=220):
    """Góc trang trí: cành sen (lá lục, hoa hồng phấn) nét đen kiểu Đông Hồ, đặt ở góc dưới trái."""
    S = size * 2
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    w = 6
    d.line([(30, S - 10), (120, S - 160), (210, S - 260)], fill=THAN, width=w + 4)
    d.ellipse((150, S - 330, 330, S - 220), fill=LUC, outline=THAN, width=w)                  # lá sen
    d.line([(240, S - 275), (320, S - 300)], fill=THAN, width=3)
    d.line([(240, S - 275), (300, S - 240)], fill=THAN, width=3)
    cx, cy = 110, S - 250
    for k, a in enumerate((-60, -25, 10, 45)):                                                # cánh sen
        r = math.radians(a - 90)
        x, y = cx + math.cos(r) * 46, cy + math.sin(r) * 46
        d.ellipse((x - 32, y - 52, x + 32, y + 52), fill=(227, 154, 138), outline=THAN, width=w)
    d.ellipse((cx - 30, cy - 12, cx + 30, cy + 30), fill=HOE, outline=THAN, width=w)
    d.line([(10, S - 60), (60, S - 120), (40, S - 200)], fill=THAN, width=w)
    d.ellipse((5, S - 260, 85, S - 190), fill=LUC, outline=THAN, width=w)                     # lá nhỏ
    return im.resize((size, size), Image.LANCZOS)


def coin(size=48):
    """Núm kéo: đồng tiền cổ (lỗ vuông)."""
    S = size * 2
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((2, 2, S - 3, S - 3), fill=HOE, outline=THAN, width=6)
    d.ellipse((14, 14, S - 15, S - 15), outline=DONG, width=3)
    q = S * 0.16
    d.rectangle((S / 2 - q, S / 2 - q, S / 2 + q, S / 2 + q), fill=THAN)
    return im.resize((size, size), Image.LANCZOS)


def track(w=64, h=16):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 3, w - 1, h - 4), 4, fill=PAPER_DARK, outline=THAN, width=2)
    return im


def scroll_track(w=16, h=64):
    """Rãnh thanh cuộn dọc: giấy sẫm viền than."""
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((2, 0, w - 3, h - 1), 6, fill=PAPER_DARK, outline=THAN, width=2)
    return im


def scroll_thumb(w=16, h=64):
    """Con trượt thanh cuộn: chàm viền vàng hoè."""
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((1, 0, w - 2, h - 1), 6, fill=CHAM, outline=HOE, width=2)
    return im


def solid(color, a=255, size=8):
    return Image.new("RGBA", (size, size), color + (a,))


def main():
    save(paper(), "paper.jpg")
    save(drum(), "drum.png")
    save(frame(), "frame.png")
    save(button(), "button.png")
    save(button(fill=(219, 86, 60)), "button_hover.png")
    save(button(fill=SON_DARK), "button_active.png")
    save(button(fill=CHAM, line=HOE), "button_cham.png")
    save(button(fill=(150, 136, 110), line=(200, 186, 160)), "button_off.png")
    save(banner(), "banner.png")
    save(scroll_track(), "scroll_track.png")
    save(scroll_thumb(), "scroll_thumb.png")
    save(corner(), "corner.png")
    save(coin(), "coin.png")
    save(track(), "track.png")
    save(solid(THAN, 215), "shade.png")


if __name__ == "__main__":
    main()
