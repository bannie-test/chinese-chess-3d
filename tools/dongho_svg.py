"""Hoạ tiết kiểu tranh Đông Hồ vẽ bằng SVG: nét ván khắc đen rung nhẹ, mảng màu phẳng in lệch khỏi nét, giấy điệp.

Dùng chung cho tools/build_dongho_art.py (ảnh giao diện, khung cảnh, nét mặt nhân vật). Đây là đúng bộ hoạ tiết
của bản thiết kế đã duyệt (docs/mockups/tet-dong-ho/), để ảnh trong game giống bản duyệt.
Mọi hình đều tự vẽ bằng code (dùng tự do); hạt giống ngẫu nhiên cố định nên chạy lại ra đúng ảnh cũ.
"""
import math, random

# Bảng màu tự nhiên của làng tranh
DIEP = "#EFE4CB"      # giấy điệp
DIEP2 = "#F6EEDB"
SON = "#B8432F"       # đỏ son (sỏi son)
SON_DARK = "#8E2F22"
HOE = "#E2B13C"       # vàng hoè
LUC = "#3E7A4E"       # lục (lá chàm/lá tre)
CHAM = "#2F4566"      # chàm
DAO = "#E7958B"       # hồng đào (son pha điệp)
DAO_LIGHT = "#F4C4B4"
NAU = "#6B4630"       # nâu gỗ
DEN = "#1F1A17"       # đen than lá tre

# Bộ lọc: nét mực ván khắc (rung nhẹ), giấy điệp (lấp lánh vỏ sò + xơ giấy), mảng màu loang.
DEFS = f'''
<filter id="khac" x="-5%" y="-5%" width="110%" height="110%">
  <feTurbulence type="fractalNoise" baseFrequency="0.035" numOctaves="2" seed="7" result="n"/>
  <feDisplacementMap in="SourceGraphic" in2="n" scale="2.6" xChannelSelector="R" yChannelSelector="G"/>
</filter>
<filter id="loang" x="-5%" y="-5%" width="110%" height="110%">
  <feTurbulence type="fractalNoise" baseFrequency="0.045" numOctaves="3" seed="3" result="g"/>
  <feColorMatrix in="g" type="matrix" values="0 0 0 0 0.12  0 0 0 0 0.08  0 0 0 0 0.05  0.55 0 0 0 -0.26" result="m"/>
  <feComposite in="m" in2="SourceGraphic" operator="in" result="mm"/>
  <feTurbulence type="fractalNoise" baseFrequency="0.03" numOctaves="2" seed="11" result="n2"/>
  <feDisplacementMap in="SourceGraphic" in2="n2" scale="2" xChannelSelector="R" yChannelSelector="G" result="d"/>
  <feMerge><feMergeNode in="d"/><feMergeNode in="mm"/></feMerge>
</filter>
<filter id="diep" x="0" y="0" width="100%" height="100%">
  <feTurbulence type="fractalNoise" baseFrequency="0.008 0.014" numOctaves="3" seed="5" result="mot"/>
  <feColorMatrix in="mot" type="matrix" values="0 0 0 0 0.5  0 0 0 0 0.38  0 0 0 0 0.24  0.5 0 0 0 -0.18" result="motc"/>
  <feTurbulence type="fractalNoise" baseFrequency="0.003 0.09" numOctaves="2" seed="2" result="xo"/>
  <feColorMatrix in="xo" type="matrix" values="0 0 0 0 0.45  0 0 0 0 0.36  0 0 0 0 0.25  0.6 0 0 0 -0.26" result="xoc"/>
  <feTurbulence type="fractalNoise" baseFrequency="0.85" numOctaves="1" seed="9" result="sp"/>
  <feColorMatrix in="sp" type="matrix" values="0 0 0 0 1  0 0 0 0 1  0 0 0 0 0.97  14 0 0 0 -9.4" result="spc"/>
  <feComposite in="motc" in2="SourceGraphic" operator="in" result="a"/>
  <feComposite in="xoc" in2="SourceGraphic" operator="in" result="b"/>
  <feComposite in="spc" in2="SourceGraphic" operator="in" result="c"/>
  <feMerge><feMergeNode in="SourceGraphic"/><feMergeNode in="a"/><feMergeNode in="b"/><feMergeNode in="c"/></feMerge>
</filter>
'''

def paper(w, h, color=DIEP, extra=""):
    return f'<rect x="0" y="0" width="{w}" height="{h}" fill="{color}" filter="url(#diep)" {extra}/>'

def frame(x, y, w, h, gap=7):
    """Khung tranh: viền đen dày, chỉ mảnh bên trong, góc có nút vuông."""
    s = [f'<g filter="url(#khac)" fill="none" stroke="{DEN}">',
         f'<rect x="{x}" y="{y}" width="{w}" height="{h}" stroke-width="4"/>',
         f'<rect x="{x+gap}" y="{y+gap}" width="{w-2*gap}" height="{h-2*gap}" stroke-width="1.6"/>']
    for cx, cy in [(x, y), (x+w, y), (x, y+h), (x+w, y+h)]:
        s.append(f'<rect x="{cx-7}" y="{cy-7}" width="14" height="14" fill="{SON}" stroke-width="2.4"/>')
    s.append('</g>')
    return "".join(s)

def _petal_flower(cx, cy, r, fill, light, center, rot=0, outline=2.2, n=5):
    """Hoa năm cánh tròn kiểu tranh khắc: mảng màu in lệch khỏi nét, nét đen khép cánh, nhuỵ chấm."""
    col, ink = [], []
    for i in range(n):
        a = math.radians(rot + i * 360 / n - 90)
        px, py = cx + math.cos(a) * r * 0.62, cy + math.sin(a) * r * 0.62
        pr = r * 0.52
        col.append(f'<circle cx="{px+1.6:.1f}" cy="{py+1.2:.1f}" r="{pr:.1f}" fill="{fill}"/>')
        col.append(f'<circle cx="{px+0.4:.1f}" cy="{py-0.4:.1f}" r="{pr*0.45:.1f}" fill="{light}"/>')
        ink.append(f'<circle cx="{px:.1f}" cy="{py:.1f}" r="{pr:.1f}"/>')
        # gân cánh
        ex, ey = cx + math.cos(a) * r * 0.85, cy + math.sin(a) * r * 0.85
        ink.append(f'<path d="M{cx + math.cos(a)*r*0.3:.1f} {cy + math.sin(a)*r*0.3:.1f} L{ex:.1f} {ey:.1f}" stroke-width="{outline*0.5:.1f}"/>')
    stam = []
    for i in range(7):
        a = math.radians(rot + i * 360 / 7)
        stam.append(f'<path d="M{cx:.1f} {cy:.1f} L{cx+math.cos(a)*r*0.42:.1f} {cy+math.sin(a)*r*0.42:.1f}"/>'
                    f'<circle cx="{cx+math.cos(a)*r*0.46:.1f}" cy="{cy+math.sin(a)*r*0.46:.1f}" r="{max(1.1, r*0.06):.1f}" fill="{DEN}" stroke="none"/>')
    return (f'<g filter="url(#loang)">{"".join(col)}<circle cx="{cx+1.2:.1f}" cy="{cy+1:.1f}" r="{r*0.3:.1f}" fill="{center}"/></g>'
            f'<g fill="none" stroke="{DEN}" stroke-width="{outline}" filter="url(#khac)">{"".join(ink)}<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r*0.26:.1f}" fill="none"/>{"".join(stam)}</g>')

def bud(cx, cy, r, fill, ang=0):
    a = math.radians(ang)
    tip = (cx + math.cos(a) * r * 1.6, cy + math.sin(a) * r * 1.6)
    return (f'<g filter="url(#khac)"><path d="M{cx-r*0.9:.1f} {cy:.1f} A {r:.1f} {r:.1f} 0 1 0 {cx+r*0.9:.1f} {cy:.1f} Q {cx} {cy-r*0.3:.1f} {tip[0]:.1f} {tip[1]:.1f} Q {cx} {cy-r*0.3:.1f} {cx-r*0.9:.1f} {cy:.1f}Z" '
            f'fill="{fill}" stroke="{DEN}" stroke-width="1.8" transform="rotate({ang+90} {cx} {cy})"/></g>')

def leaf(cx, cy, L, ang, fill=LUC):
    a = math.radians(ang)
    ex, ey = cx + math.cos(a) * L, cy + math.sin(a) * L
    nx, ny = -math.sin(a) * L * 0.28, math.cos(a) * L * 0.28
    mx, my = (cx + ex) / 2, (cy + ey) / 2
    d = f'M{cx:.1f} {cy:.1f} Q {mx+nx:.1f} {my+ny:.1f} {ex:.1f} {ey:.1f} Q {mx-nx:.1f} {my-ny:.1f} {cx:.1f} {cy:.1f}Z'
    return (f'<path d="{d}" fill="{fill}" transform="translate(1.5 1.2)" filter="url(#loang)"/>'
            f'<g filter="url(#khac)" fill="none" stroke="{DEN}"><path d="{d}" stroke-width="2"/>'
            f'<path d="M{cx:.1f} {cy:.1f} L{ex:.1f} {ey:.1f}" stroke-width="1.2"/></g>')

def branch(points, width):
    """Cành: vệt nâu có viền đen hai bên, đốt cành chấm đen."""
    d = "M" + " ".join(f"{x:.1f} {y:.1f}" if i == 0 else f"{x:.1f} {y:.1f}" for i, (x, y) in enumerate(points[:1]))
    for i in range(1, len(points) - 1, 2):
        (qx, qy), (x, y) = points[i], points[i + 1]
        d += f" Q {qx:.1f} {qy:.1f} {x:.1f} {y:.1f}"
    return (f'<g filter="url(#khac)" fill="none" stroke-linecap="round" stroke-linejoin="round">'
            f'<path d="{d}" stroke="{DEN}" stroke-width="{width+4}"/><path d="{d}" stroke="{NAU}" stroke-width="{width}"/>'
            f'<path d="{d}" stroke="#8A6248" stroke-width="{max(1,width*0.25):.1f}" stroke-dasharray="{width*2:.0f} {width*3:.0f}"/></g>')

def dao_flower(cx, cy, r, rot=0):
    return _petal_flower(cx, cy, r, DAO, DAO_LIGHT, SON, rot)

def mai_flower(cx, cy, r, rot=0):
    return _petal_flower(cx, cy, r, HOE, "#F3D98A", "#C46A2A", rot)

def couplet(x, y, w, words, size=30, h=None, color=SON, ink=DEN, sizes=None):
    """Câu đối giấy đỏ treo, chữ thư pháp mực đen, hai đầu trục gỗ. sizes: cỡ riêng từng chữ (chữ dài co lại cho vừa dải giấy)."""
    n = len(words)
    h = h or int(n * size * 1.45 + size)
    s = [f'<g>',
         f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{color}" filter="url(#loang)"/>',
         f'<g filter="url(#khac)"><rect x="{x}" y="{y}" width="{w}" height="{h}" fill="none" stroke="{DEN}" stroke-width="2.6"/>'
         f'<rect x="{x+5}" y="{y+5}" width="{w-10}" height="{h-10}" fill="none" stroke="{HOE}" stroke-width="1.4"/>'
         f'<rect x="{x-8}" y="{y-10}" width="{w+16}" height="11" rx="5" fill="{NAU}" stroke="{DEN}" stroke-width="2"/>'
         f'<rect x="{x-8}" y="{y+h-1}" width="{w+16}" height="11" rx="5" fill="{NAU}" stroke="{DEN}" stroke-width="2"/></g>']
    step = (h - size * 0.6) / n
    for i, wd in enumerate(words):
        s.append(f'<text x="{x+w/2}" y="{y + size*0.55 + step*(i+0.62):.1f}" text-anchor="middle" font-family="Charmonman" font-weight="700" font-size="{(sizes[i] if sizes else size):.1f}" fill="{ink}">{wd}</text>')
    s.append('</g>')
    return "".join(s)

def seal(x, y, s, lines):
    """Con dấu son: ô vuông đỏ, chữ để trắng."""
    out = [f'<g filter="url(#khac)"><rect x="{x}" y="{y}" width="{s}" height="{s}" rx="3" fill="{SON}"/>'
           f'<rect x="{x+3}" y="{y+3}" width="{s-6}" height="{s-6}" rx="2" fill="none" stroke="{DIEP2}" stroke-width="1.6"/></g>']
    fs = s * 0.3
    for i, t in enumerate(lines):
        out.append(f'<text x="{x+s/2}" y="{y + s*0.43 + i*fs*1.15:.1f}" text-anchor="middle" font-family="Taviraj" font-weight="700" font-size="{fs:.1f}" fill="{DIEP2}">{t}</text>')
    return "".join(out)

def coin(cx, cy, r):
    """Đồng tiền xu lỗ vuông: núm thanh trượt."""
    q = r * 0.32
    return (f'<g filter="url(#khac)"><circle cx="{cx+1.5}" cy="{cy+1.2}" r="{r}" fill="{HOE}"/>'
            f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{DEN}" stroke-width="2.4"/>'
            f'<circle cx="{cx}" cy="{cy}" r="{r*0.78:.1f}" fill="none" stroke="{DEN}" stroke-width="1.2"/>'
            f'<rect x="{cx-q:.1f}" y="{cy-q:.1f}" width="{2*q:.1f}" height="{2*q:.1f}" fill="{DIEP}" stroke="{DEN}" stroke-width="2"/></g>')

def cloud(x, y, s=1.0):
    """Mây cuộn (vân mây) nét đen, điểm trang trí góc."""
    d = (f"M{x} {y} q {8*s} {-14*s} {20*s} {-6*s} q {6*s} {-14*s} {20*s} {-6*s} q {12*s} {-6*s} {18*s} {6*s} "
         f"q {-6*s} {10*s} {-16*s} {4*s} q {-2*s} {8*s} {-12*s} {6*s} q {-10*s} {6*s} {-30*s} {2*s}")
    return f'<path d="{d}" fill="{DIEP2}" stroke="{DEN}" stroke-width="2" filter="url(#khac)"/>'

def wood_button(x, y, w, h, label, kind="giay", size=20, icon=""):
    """Nút kiểu ván in: mảng màu phẳng in lệch, viền đen. kind: chinh (vàng hoè), giay (giấy), chon (đang chọn), mo (không chọn)."""
    fill, text, weight = {"chinh": (HOE, DEN, 700), "giay": (DIEP2, DEN, 700), "chon": (CHAM, DIEP2, 700), "mo": ("#E6DABE", "#7B6E5E", 600), "son": (SON, DIEP2, 700)}[kind]
    stroke = "#9C8E78" if kind == "mo" else DEN
    return (f'<g><rect x="{x+2.5}" y="{y+2.5}" width="{w}" height="{h}" rx="6" fill="{fill}" filter="url(#loang)"/>'
            f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="6" fill="none" stroke="{stroke}" stroke-width="{2.6 if kind!="mo" else 1.6}" filter="url(#khac)"/>'
            f'{icon}<text x="{x+w/2 + (8 if icon else 0)}" y="{y+h/2+size*0.36:.1f}" text-anchor="middle" font-family="Taviraj" font-weight="{weight}" font-size="{size}" fill="{text}">{label}</text></g>')

def back_button(x=18, y=16):
    arrow = f'<path d="M{x+34} {y+17} L{x+24} {y+25} L{x+34} {y+33}" fill="none" stroke="{DEN}" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round" filter="url(#khac)"/>'
    return wood_button(x, y, 146, 50, "Trở lại", "giay", 20, arrow)

def rule(x1, x2, y):
    mx = (x1 + x2) / 2
    return (f'<g filter="url(#khac)"><path d="M{x1} {y} L{mx-12} {y} M{mx+12} {y} L{x2} {y}" stroke="{DEN}" stroke-width="1.4"/>'
            f'<rect x="{mx-6}" y="{y-6}" width="12" height="12" fill="{SON}" stroke="{DEN}" stroke-width="1.6" transform="rotate(45 {mx} {y})"/></g>')

def dao_branch_tl(seed=1, sx=1.0, ox=0, oy=0):
    """Cành đào vắt từ góc trên trái."""
    random.seed(seed)
    T = lambda x, y: (ox + x * sx, oy + y)
    s = [branch([T(-20, 40), T(90, 30), T(170, 74), T(250, 118), T(330, 104)], 9),
         branch([T(120, 52), T(150, 100), T(140, 150)], 5),
         branch([T(230, 108), T(250, 60), T(300, 42)], 4),
         branch([T(300, 110), T(320, 150), T(350, 172)], 3.5)]
    for (x, y, ang) in [(70, 38, -60), (196, 92, 120), (286, 110, 70), (140, 120, 200)]:
        s.append(leaf(*T(x, y), 22, ang if sx > 0 else 180 - ang))
    for (x, y, r) in [(52, 30, 19), (100, 50, 16), (150, 130, 17), (176, 66, 20), (226, 100, 15), (262, 52, 18), (306, 40, 14), (336, 100, 17), (352, 170, 15)]:
        s.append(dao_flower(*T(x, y), r, random.randint(0, 70)))
    for (x, y, a) in [(140, 156, 90), (310, 32, -40), (360, 118, 20)]:
        s.append(bud(*T(x, y), 6, DAO, a if sx > 0 else 180 - a))
    return "".join(s)

def mai_branch_tr(seed=2, W=1100, sx=1.0, ox=0, oy=0):
    random.seed(seed)
    T = lambda x, y: (W - ox - x * sx, oy + y)
    s = [branch([T(-20, 34), T(90, 30), T(170, 74), T(250, 112), T(340, 96)], 8),
         branch([T(110, 48), T(130, 100), T(112, 156)], 4.5),
         branch([T(240, 106), T(262, 62), T(306, 46)], 3.5)]
    for (x, y, ang) in [(60, 36, 220), (200, 96, 40), (300, 104, 120), (120, 120, -20)]:
        s.append(leaf(*T(x, y), 20, ang))
    for (x, y, r) in [(48, 26, 17), (98, 54, 15), (124, 124, 16), (164, 66, 18), (220, 100, 14), (262, 54, 16), (310, 42, 13), (340, 96, 15), (112, 158, 13)]:
        s.append(mai_flower(*T(x, y), r, random.randint(0, 70)))
    for (x, y, a) in [(150, 40, 200), (320, 120, 60)]:
        s.append(bud(*T(x, y), 5, HOE, a))
    return "".join(s)


def face(fx, fy, k, expr):
    """Nét mặt kiểu tranh khắc: chỉ mày, mắt, miệng bằng nét mực; không tô má."""
    o=[f'<g fill="none" stroke="{DEN}" stroke-linecap="round">']
    ey, by, my = fy-2*k, fy-12*k, fy+14*k
    for sx in (-1,1):
        ex = fx+sx*12*k
        if expr in ("vui","cuoi"):
            o.append(f'<path d="M{ex-5*k} {ey+1*k} q {5*k} {-6*k} {10*k} 0" stroke-width="2.2"/>')          # mắt cười híp
            o.append(f'<path d="M{ex-6*k} {by} q {6*k} {-4*k} {12*k} 0" stroke-width="1.8"/>')
        elif expr=="dac_y":
            o.append(f'<path d="M{ex-5*k} {ey} L {ex+5*k} {ey}" stroke-width="2.4"/>')                          # mắt lim dim
            lift = -4*k if sx>0 else 0
            o.append(f'<path d="M{ex-6*k} {by+lift+2*k} L {ex+6*k} {by+lift-2*k*sx}" stroke-width="1.8"/>')    # một bên mày nhướn
        elif expr=="ngac_nhien":
            o.append(f'<circle cx="{ex}" cy="{ey}" r="{3.4*k}" fill="{DEN}" stroke="none"/>')
            o.append(f'<path d="M{ex-6*k} {by-4*k} q {6*k} {-6*k} {12*k} 0" stroke-width="1.8"/>')            # mày nhướn cao
        elif expr=="cau_co":
            o.append(f'<circle cx="{ex}" cy="{ey+1*k}" r="{2.6*k}" fill="{DEN}" stroke="none"/>')
            o.append(f'<path d="M{fx+sx*18*k} {by-3*k} L {fx+sx*5*k} {by+3*k}" stroke-width="2.4"/>')          # mày chau xuống giữa
        elif expr=="suy_nghi":
            o.append(f'<circle cx="{ex+3*k}" cy="{ey-1*k}" r="{2.6*k}" fill="{DEN}" stroke="none"/>')          # liếc sang
            o.append(f'<path d="M{ex-6*k} {by+(0 if sx<0 else -3*k)} L {ex+6*k} {by+(0 if sx<0 else -3*k)}" stroke-width="1.8"/>')
        else:  # buồn
            o.append(f'<path d="M{ex-5*k} {ey-1*k} q {5*k} {5*k} {10*k} 0" stroke-width="2.2"/>')
            o.append(f'<path d="M{fx+sx*5*k} {by-3*k} L {fx+sx*17*k} {by+2*k}" stroke-width="1.8"/>')          # mày xếch lên giữa
    if expr=="vui":
        o.append(f'<path d="M{fx-7*k} {my-3*k} q {7*k} {7*k} {14*k} 0" stroke="{SON_DARK}" stroke-width="2.2"/>')
    elif expr=="cuoi":
        o.append(f'<path d="M{fx-9*k} {my-4*k} q {9*k} {14*k} {18*k} 0 Z" fill="{SON_DARK}" stroke="{DEN}" stroke-width="1.8"/>')
    elif expr=="dac_y":
        o.append(f'<path d="M{fx-6*k} {my-1*k} q {7*k} {3*k} {12*k} {-5*k}" stroke="{SON_DARK}" stroke-width="2.2"/>')
    elif expr=="ngac_nhien":
        o.append(f'<ellipse cx="{fx}" cy="{my}" rx="{4*k}" ry="{5.5*k}" fill="{SON_DARK}" stroke="{DEN}" stroke-width="1.6"/>')
    elif expr=="cau_co":
        o.append(f'<path d="M{fx-7*k} {my+3*k} q {7*k} {-6*k} {14*k} 0" stroke="{SON_DARK}" stroke-width="2.2"/>')
    elif expr=="suy_nghi":
        o.append(f'<path d="M{fx-5*k} {my} L {fx+6*k} {my-1*k}" stroke="{SON_DARK}" stroke-width="2.2"/>')
    else:
        o.append(f'<path d="M{fx-7*k} {my+3*k} q {7*k} {-5*k} {14*k} 0" stroke="{SON_DARK}" stroke-width="2"/>')
        o.append(f'<path d="M{fx+14*k} {ey+3*k} q {-2*k} {5*k} 0 {7*k} q {2*k} {-2*k} 0 {-7*k}" fill="#9FC3D9" stroke="{DEN}" stroke-width="1.2"/>')  # giọt nước mắt
    o.append('</g>')
    return "".join(o)

