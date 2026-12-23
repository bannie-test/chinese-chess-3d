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


# ---- Bộ giao diện bản 3 (23/12): bớt đỏ, nút phẳng có trạng thái rõ, khung mảnh, cuốn thư thay băng đỏ ----
# Người chơi chê bản 2 "quá nhiều đỏ", nút bật/tắt hai màu dễ nhầm, hover không đổi gì, băng tiêu đề đơn giản.
PANEL = (250, 245, 233)
INK = (46, 40, 36)
CHAM2 = (63, 88, 110)
CHAM2_H = (84, 112, 136)
CHAM2_A = (46, 66, 84)
GOLD = (184, 150, 88)
WOOD = (122, 86, 58)
WOOD_L = (160, 120, 82)


def hoa_thi(d, x, y, r, fill, line, w):
    """Hoa thị bốn cánh (hoạ tiết trang trí cổ)."""
    for k in range(4):
        a = math.pi / 2 * k
        cx, cy = x + math.cos(a) * r * 0.55, y + math.sin(a) * r * 0.55
        d.ellipse((cx - r * 0.5, cy - r * 0.5, cx + r * 0.5, cy + r * 0.5), fill=fill, outline=line, width=w)
    d.ellipse((x - r * 0.28, y - r * 0.28, x + r * 0.28, y + r * 0.28), fill=line)


def frame(size=128):
    """Khung bảng: nền giấy sáng, nét mực ngoài, chỉ vàng trong, góc móc vuông có vòng nhỏ (cắt 9 mảnh, viền 32)."""
    S = size * 4
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, S - 1, S - 1), fill=PANEL + (250,))
    d.rectangle((4, 4, S - 5, S - 5), outline=INK, width=8)
    d.rectangle((26, 26, S - 27, S - 27), outline=GOLD, width=4)
    for cx, cy, fx, fy in ((0, 0, 1, 1), (S, 0, -1, 1), (0, S, 1, -1), (S, S, -1, -1)):
        x0, y0 = cx + fx * 26, cy + fy * 26
        d.line([(x0, y0 + fy * 70), (x0, y0), (x0 + fx * 70, y0)], fill=INK, width=8)
        x1, y1 = cx + fx * 48, cy + fy * 48
        d.arc((x1 - 14, y1 - 14, x1 + 14, y1 + 14), 0, 360, fill=INK, width=6)
        d.ellipse((x1 - 4, y1 - 4, x1 + 4, y1 + 4), fill=INK)
    return im.resize((size, size), Image.LANCZOS)


def button(fill, border, w=128, h=56, alpha=255):
    """Nút phẳng bo góc, viền mảnh, bóng rất nhẹ (cắt 9 mảnh, viền 14)."""
    S = 4
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    r = 12 * S
    d.rounded_rectangle((0, 2 * S, w * S - 1, h * S - 1), r, fill=(0, 0, 0, 40))
    d.rounded_rectangle((0, 0, w * S - 1, h * S - 2 * S), r, fill=fill + (alpha,), outline=border, width=int(1.5 * S))
    return im.resize((w, h), Image.LANCZOS)


def banner(w=720, h=150):
    """Cuốn thư: tấm thư hai đầu cuộn trục gỗ, giữa giấy viền mực và chỉ vàng, hoa thị hai bên. Chữ tiêu đề màu mực."""
    S = 2
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    roll = 34 * S
    top, bot = 18 * S, H - 22 * S

    def edge(inset, bulge):
        pts = []
        for i in range(41):
            x = roll + inset + (W - 2 * roll - 2 * inset) * i / 40
            pts.append((x, top + inset + bulge * math.sin(math.pi * i / 40)))
        for i in range(40, -1, -1):
            x = roll + inset + (W - 2 * roll - 2 * inset) * i / 40
            pts.append((x, bot - inset - bulge * math.sin(math.pi * i / 40)))
        return pts

    outer = edge(0, 6 * S)
    d.polygon(outer, fill=PANEL)
    d.line(outer + [outer[0]], fill=INK, width=3 * S)
    inner = edge(14 * S, 6 * S)
    d.line(inner + [inner[0]], fill=GOLD, width=2 * S)
    for x0 in (4 * S, W - 4 * S - roll):
        d.rounded_rectangle((x0, 4 * S, x0 + roll, H - 6 * S), roll // 2, fill=WOOD, outline=INK, width=3 * S)
        d.line((x0 + roll * 0.32, 14 * S, x0 + roll * 0.32, H - 16 * S), fill=WOOD_L, width=3 * S)
        for y in (4 * S + roll // 2, H - 6 * S - roll // 2):
            d.ellipse((x0 + roll / 2 - 7 * S, y - 7 * S, x0 + roll / 2 + 7 * S, y + 7 * S), fill=GOLD, outline=INK, width=2 * S)
    for x in (roll + 40 * S, W - roll - 40 * S):
        hoa_thi(d, x, H / 2 - 2 * S, 14 * S, GOLD, INK, 2 * S)
    return im.resize((w, h), Image.LANCZOS)


def divider(w=420, h=28):
    """Đường kẻ dưới tên game: chỉ vàng hai bên, hoa thị ở giữa."""
    S = 4
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = w * S / 2
    for sx in (1, -1):
        d.line((c + sx * 26 * S, h * S / 2, c + sx * (w * S / 2 - 4 * S), h * S / 2), fill=GOLD, width=2 * S)
        d.ellipse((c + sx * (w * S / 2 - 8 * S) - 4 * S, h * S / 2 - 4 * S, c + sx * (w * S / 2 - 8 * S) + 4 * S, h * S / 2 + 4 * S), fill=GOLD)
    hoa_thi(d, c, h * S / 2, 12 * S, GOLD, INK, S * 2)
    return im.resize((w, h), Image.LANCZOS)


def icon_back(n=64):
    """Mũi tên trở lại, màu mực (đặt trên nút giấy)."""
    S = 4
    im = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0))
    ImageDraw.Draw(im).line([(40 * S, 14 * S), (22 * S, 32 * S), (40 * S, 50 * S)], fill=INK + (255,), width=6 * S, joint="curve")
    return im.resize((n, n), Image.LANCZOS)


def icon_close(n=64):
    """Dấu đóng, màu mực."""
    S = 4
    im = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for a, b in (((18, 18), (46, 46)), ((46, 18), (18, 46))):
        d.line([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S)], fill=INK + (255,), width=6 * S)
    return im.resize((n, n), Image.LANCZOS)


def disc(size=512):
    """Mặt đĩa tròn (trắng, đậm dần ra mép) đặt dưới hoa văn trống đồng trên menu, tô màu đồng lúc dùng."""
    m = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(m)
    c = size / 2
    for i in range(int(c), 0, -1):
        t = i / c
        d.ellipse((c - i, c - i, c + i, c + i), fill=int(255 * (0.55 + 0.45 * t ** 3)))
    m = m.filter(ImageFilter.GaussianBlur(1.2))
    im = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    im.putalpha(m)
    return im


# ---- Hoa sen (bản 2, 23/12: bản đầu chỉ là bốn hình bầu dục, người chơi thấy "chưa giống sen") ----
LUC_L = (122, 176, 118)
LUC_D = (48, 98, 70)
PINK_L = (250, 214, 206)
PINK = (236, 150, 160)
PINK_D = (206, 84, 112)


def petal_pts(L, W, bend=0.0, n=40, t0=0.0):
    left, right = [], []
    for i in range(n+1):
        t=t0+(1-t0)*i/n
        if t<=0.42: hw=W/2*math.sin(math.pi/2*t/0.42)**0.75
        else: hw=W/2*((1-t)/0.58)**0.85
        x=bend*t*t*L
        left.append((x-hw, -t*L)); right.append((x+hw, -t*L))
    return left+right[::-1]

def place(pts, ox, oy, ang):
    a=math.radians(ang); c,s=math.cos(a),math.sin(a)
    return [(ox+x*c-y*s, oy+x*s+y*c) for x,y in pts]

def petal(d, ox, oy, L, W, ang, bend=0, light=PINK_L, tip=PINK, line=6):
    d.polygon(place(petal_pts(L,W,bend),ox,oy,ang), fill=light)
    # đầu cánh đậm: cánh nhỏ hơn bắt đầu từ 45% chiều dài
    d.polygon(place(petal_pts(L,W,bend,t0=0.58),ox,oy,ang), fill=tip)   # đầu cánh đậm dần
    d.polygon(place(petal_pts(L,W,bend,t0=0.8),ox,oy,ang), fill=PINK_D)
    for k in (-0.18,0,0.18):  # gân cánh
        pts=[(k*W*(1-t)+bend*t*t*L, -t*L*0.85) for t in [i/12 for i in range(1,12)]]
        d.line(place(pts,ox,oy,ang), fill=PINK_D, width=max(2,line//3))
    d.line(place(petal_pts(L,W,bend),ox,oy,ang)+[place(petal_pts(L,W,bend),ox,oy,ang)[0]], fill=THAN, width=line, joint="curve")

def leaf(d, cx, cy, rx, ry, ang, line=6):
    pts=[]
    for i in range(120):
        a=2*math.pi*i/120
        r=1+0.035*math.sin(a*9)
        if abs(((a-math.pi/2+math.pi)%(2*math.pi))-math.pi)<0.12: r=0.15   # khía lá
        x,y=rx*r*math.cos(a), ry*r*math.sin(a)
        pts.append((x,y))
    P=place(pts,cx,cy,ang)
    d.polygon(P, fill=LUC)
    inner=place([(x*0.62,y*0.62) for x,y in pts],cx,cy,ang)
    d.polygon(inner, fill=LUC_L)
    for i in range(0,120,10):
        x,y=pts[i]
        d.line(place([(0,0),(x*0.95,y*0.95)],cx,cy,ang), fill=LUC_D, width=max(2,line//2))
    d.line(P+[P[0]], fill=THAN, width=line, joint="curve")
    d.ellipse((cx-8,cy-6,cx+8,cy+6), fill=HOE, outline=THAN, width=3)

def stem(d, pts, w=14, line=6):
    d.line(pts, fill=THAN, width=w+2*line, joint="curve")
    d.line(pts, fill=LUC_D, width=w, joint="curve")

def corner(size=320):
    """Góc trang trí: hoa sen nở (cánh nhọn đậm dần ở đầu, có gân, nhị vàng), một nụ, hai lá sen có khía,
    nét đen kiểu Đông Hồ. Đặt ở góc dưới trái (góc phải lật gương)."""
    S=size*4; im=Image.new("RGBA",(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
    u=S/1000
    # cuống hoa, cuống nụ
    stem(d,[(170*u,S),(200*u,820*u),(260*u,640*u),(330*u,520*u)], w=int(18*u), line=int(7*u))
    stem(d,[(40*u,S),(60*u,860*u),(90*u,700*u),(120*u,560*u)], w=int(14*u), line=int(7*u))
    # lá sen to, lá nhỏ
    leaf(d, 330*u, 870*u, 300*u, 120*u, -8, line=int(8*u))
    leaf(d, 720*u, 960*u, 160*u, 60*u, 6, line=int(7*u))
    # nụ sen
    ox,oy=120*u,580*u
    petal(d,ox,oy,170*u,70*u,-34,0.08,PINK,PINK_D,int(7*u))
    petal(d,ox+20*u,oy,170*u,70*u,6,-0.08,PINK,PINK_D,int(7*u))
    petal(d,ox+8*u,oy+4*u,210*u,110*u,-12,0,PINK_L,PINK,int(7*u))
    # hoa sen nở
    cx,cy=340*u,540*u
    L=300*u; W=150*u; lw=int(8*u)
    for a,b in ((-70,0.12),(70,-0.12)): petal(d,cx,cy,L*0.85,W*0.9,a,b,PINK,PINK_D,lw)      # cánh sau xoè ngang
    for a,b in ((-40,0.08),(40,-0.08)): petal(d,cx,cy,L*0.98,W,a,b,PINK_L,PINK,lw)
    # nhị vàng
    for k in range(-5,6):
        x=cx+k*14*u; d.line([(x,cy-10*u),(x+k*3*u,cy-70*u)],fill=THAN,width=int(3*u))
        d.ellipse((x+k*3*u-8*u,cy-82*u,x+k*3*u+8*u,cy-66*u),fill=HOE,outline=THAN,width=int(2*u))
    for a,b in ((-16,0.06),(16,-0.06)): petal(d,cx,cy,L*0.92,W*0.95,a,b,PINK_L,PINK,lw)
    petal(d,cx,cy+5*u,L,W*1.05,0,0,PINK_L,PINK,lw)                                            # cánh giữa
    return im.resize((size,size),Image.LANCZOS)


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
    """Con trượt thanh cuộn: chàm dịu."""
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((1, 0, w - 2, h - 1), 6, fill=CHAM2, outline=CHAM2_A, width=2)
    return im


def solid(color, a=255, size=8):
    return Image.new("RGBA", (size, size), color + (a,))


def main():
    save(paper(), "paper.jpg")
    save(drum(), "drum.png")
    save(frame(), "frame.png")
    # Nút chính (chàm dịu): thường / di chuột / bấm. Nút phụ (giấy viền mực). Bật-tắt: đang chọn dùng nút chính,
    # không chọn là nút giấy mờ chữ nhạt (trước đây hai màu đỏ / chàm, dễ nhầm cái nào đang chọn).
    save(button(CHAM2, CHAM2_A), "button.png")
    save(button(CHAM2_H, CHAM2_A), "button_hover.png")
    save(button(CHAM2_A, INK), "button_active.png")
    save(button(PANEL, (120, 110, 100)), "button_ghost.png")
    save(button((232, 236, 236), CHAM2), "button_ghost_hover.png")
    save(button((222, 226, 226), CHAM2_A), "button_ghost_active.png")
    save(button(PAPER, (190, 180, 165), alpha=200), "button_unsel.png")
    save(button((214, 206, 190), (190, 180, 165)), "button_off.png")
    save(banner(), "banner.png")
    save(divider(), "divider.png")
    save(icon_back(), "icon_back.png")
    save(icon_close(), "icon_close.png")
    save(scroll_track(), "scroll_track.png")
    save(scroll_thumb(), "scroll_thumb.png")
    save(corner(), "corner.png")
    save(disc(), "disc.png")
    save(coin(), "coin.png")
    save(track(), "track.png")
    save(solid(THAN, 215), "shade.png")


if __name__ == "__main__":
    main()
