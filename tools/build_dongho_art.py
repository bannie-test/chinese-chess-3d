#!/usr/bin/env python3
"""Sinh bộ ảnh giao diện và nét mặt nhân vật theo lối tranh Đông Hồ (bản thiết kế đã duyệt 23/12).

Cách dùng:  python3 -I tools/build_dongho_art.py
Cần: Node + Playwright (Chromium) để vẽ SVG ra PNG (tools/render_svg.js), Pillow, phông trong Resources/DanGian/Fonts.

Ra (PNG lưu đuôi .bytes, đọc bằng TextAsset + Texture2D.LoadImage):
- Resources/DanGian/UI/: giấy điệp lát gạch, khung tranh, nút (chàm, giấy, vàng hoè, son, mờ, khoá), thanh trượt,
  đồng tiền làm núm, thanh cuộn, đường chỉ, biểu tượng trở lại / đóng, con dấu son, ô thoại và đuôi ô thoại,
  cành đào, cành mai, đôi câu đối Cài đặt, bình đào, chậu mai.
- Resources/DanGian/TamCuc/Bua/bua_<khoá>: mười hai lá bùa (176 x 690, cùng tỉ lệ lá Tam cúc), Nút Chưng: UI/icon_chung.
- Resources/DanGian/TamCuc/Folk/face_<0..6>: bảy nét mặt (FolkMood) chỉ bằng nét mực, nền trong suốt, dán lên đầu nhân vật.

Cỡ ảnh nút / khung giữ như bộ cũ (nút 128x56 viền 14, khung 128x128 viền 32) vì viền 9 mảnh của IMGUI tính bằng
điểm ảnh của ảnh: đổi cỡ ảnh là đổi độ dày viền trên màn.
"""
import base64
import os
import random
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from dongho_svg import *  # noqa: E402,F401,F403
from dongho_svg import _petal_flower  # noqa: E402

ROOT = os.path.join(HERE, "..")
RES = os.path.join(ROOT, "unity", "Assets", "DanGian", "Resources", "DanGian")
UI = os.path.join(RES, "UI")
FOLK = os.path.join(RES, "TamCuc", "Folk")
FONTS = os.path.join(RES, "Fonts")
BUA = os.path.join(RES, "TamCuc", "Bua")

# Mười hai lá bùa (BuaCatalog): khoá ảnh, tên, độ hiếm (0 thường, 1 hiếm, 2 quý), hình khắc ở đầu lá.
BUA_CARDS = [  # độ hiếm phải khớp BuaCatalog (test BuaArtMatchesCatalog)
    ("no_than", "Nỏ Thần", 0, "no"), ("ngua_o", "Ngựa Ô", 0, "ngua"), ("tien_loc", "Tiền Lộc", 0, "tien"),
    ("ho_menh", "Bùa Hộ Mệnh", 0, "tui"), ("ganh_hang", "Gánh Hàng Rong", 0, "ganh"), ("trong_dong", "Trống Đồng", 0, "trong"),
    ("thanh_giong", "Gậy Thánh Gióng", 1, "gay"), ("guom_ho", "Gươm Hồ Gươm", 1, "guom"), ("an_chung", "Ấn Chưng", 1, "an"),
    ("tho_dia", "Ông Địa", 1, "dia"), ("son_tinh", "Sơn Tinh", 2, "nui"), ("chu_dong_tu", "Chử Đồng Tử", 2, "thuyen"),
]

EXPR = ["vui", "cuoi", "dac_y", "ngac_nhien", "cau_co", "suy_nghi", "buon"]  # thứ tự = enum FolkMood

COUPLETS = {
    # Câu đối Tết dân gian; vế trên ("Thiên tăng...") treo bên phải, vế dưới bên trái.
    "couplet_left": "Xuân mãn càn khôn phúc mãn môn",
    "couplet_right": "Thiên tăng tuế nguyệt nhân tăng thọ",
}


def font_css():
    def ff(name, file, weight):
        data = base64.b64encode(open(os.path.join(FONTS, file), "rb").read()).decode()
        return f'@font-face{{font-family:"{name}";font-weight:{weight};src:url(data:font/ttf;base64,{data})}}'
    return "<style>" + ff("Charmonman", "Charmonman-Bold.ttf", 700) + ff("Taviraj", "Taviraj-Bold.ttf", 700) + "</style>"


def svg(w, h, body, fonts=False):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">'
            f'<defs>{DEFS}{PAPER_TILE}{font_css() if fonts else ""}</defs>{body}</svg>')


# Giấy điệp lát gạch: cùng bộ lọc với bản duyệt nhưng nhiễu "stitch" để mép ảnh nối liền khi lát.
PAPER_TILE = DEFS[DEFS.index('<filter id="diep"'):DEFS.index("</filter>", DEFS.index('<filter id="diep"')) + 9] \
    .replace('id="diep"', 'id="diep_tile"').replace("<feTurbulence ", '<feTurbulence stitchTiles="stitch" ')


def button(fill, stroke=DEN, width=2.6, w=128, h=56):
    """Nút ván in: mảng màu phẳng in lệch xuống phải, viền mực rung (khớp wood_button của bản duyệt)."""
    return svg(w, h, f'<rect x="4.5" y="4.5" width="{w-9}" height="{h-9}" rx="6" fill="{fill}" filter="url(#loang)"/>'
                     f'<rect x="3" y="3" width="{w-9}" height="{h-9}" rx="6" fill="none" stroke="{stroke}" stroke-width="{width}" filter="url(#khac)"/>')


def frame_tex(s=128):
    g = 6
    body = [f'<rect x="{g}" y="{g}" width="{s-2*g}" height="{s-2*g}" fill="{DIEP2}"/>',
            f'<g filter="url(#khac)" fill="none" stroke="{DEN}">',
            f'<rect x="{g}" y="{g}" width="{s-2*g}" height="{s-2*g}" stroke-width="4"/>',
            f'<rect x="{g+8}" y="{g+8}" width="{s-2*g-16}" height="{s-2*g-16}" stroke-width="1.6"/>']
    for cx, cy in [(g, g), (s - g, g), (g, s - g), (s - g, s - g)]:
        body.append(f'<rect x="{cx-5.5}" y="{cy-5.5}" width="11" height="11" fill="{SON}" stroke-width="2.2"/>')
    body.append("</g>")
    return svg(s, s, "".join(body))


def track(fill_only=False):
    if fill_only:
        return svg(64, 16, f'<rect x="3" y="5" width="58" height="6" fill="{LUC}" filter="url(#loang)"/>')
    return svg(64, 16, f'<rect x="2" y="2" width="60" height="12" rx="2" fill="#E3D6B8" stroke="{DEN}" stroke-width="2" filter="url(#khac)"/>')


def scroll(thumb):
    if thumb:
        return svg(16, 64, f'<rect x="3" y="3" width="10" height="58" rx="5" fill="#9C8E78" stroke="{DEN}" stroke-width="1.6" filter="url(#khac)"/>')
    return svg(16, 64, f'<rect x="4" y="2" width="8" height="60" rx="4" fill="#E3D6B8" stroke="#9C8E78" stroke-width="1.2" filter="url(#khac)"/>')


def icon(kind):
    if kind == "back":
        d = "M40 16 L22 32 L40 48"
    else:
        d = "M18 18 L46 46 M46 18 L18 46"
    return svg(64, 64, f'<path d="{d}" fill="none" stroke="{DEN}" stroke-width="6" stroke-linecap="round" stroke-linejoin="round" filter="url(#khac)"/>')


def bubble_tex(call):
    fill = SON if call else DIEP2
    return svg(96, 64, f'<rect x="4" y="4" width="88" height="56" rx="22" fill="{fill}" stroke="{DEN}" stroke-width="2.6" filter="url(#khac)"/>')


def tail_tex(call):
    """Đuôi ô thoại hướng xuống: phần trên tô cùng màu ô để che nét viền chỗ nối, hai cạnh có nét mực."""
    fill = SON if call else DIEP2
    return svg(40, 48, f'<g filter="url(#khac)"><path d="M6 0 L20 45 L34 0 Z" fill="{fill}"/>'
                       f'<path d="M6 7 L20 45 L34 7" fill="none" stroke="{DEN}" stroke-width="2.4" stroke-linejoin="round"/></g>')


def dao_branch():
    # Cành đào vắt từ mép trái (giống góc trên trái của bản duyệt màn Cài đặt).
    return svg(480, 300, f'<g transform="translate(14 20) scale(1.25)">{dao_branch_tl(1)}</g>')


def mai_branch():
    return svg(480, 300, f'<g transform="translate(-14 20) scale(1.25) translate(-724 0)">{mai_branch_tr(2)}</g>')


def couplet_tex(text):
    words = text.split()
    # Chữ dài (nguyệt, Thiên...) co lại để nằm trong dải giấy, chừa 12 px mỗi bên viền.
    from PIL import ImageFont
    f = ImageFont.truetype(os.path.join(FONTS, "Charmonman-Bold.ttf"), 100)
    sizes = [min(43, 100 * (122 - 24) / f.getlength(wd)) for wd in words]
    return svg(150, 800, couplet(14, 16, 122, words, 43, 770, sizes=sizes), fonts=True)


def vase_dao():
    random.seed(4)
    s = [branch([(110, 560), (96, 470), (60, 380), (40, 320), (30, 280)], 6),
         branch([(118, 560), (140, 450), (150, 360), (160, 300), (186, 250)], 6),
         branch([(146, 420), (176, 400), (194, 372)], 3.5),
         branch([(80, 430), (56, 412), (34, 414)], 3)]
    for x, y, a in [(60, 360, 200), (150, 330, -30), (96, 470, 170), (170, 280, -60)]:
        s.append(leaf(x, y, 22, a))
    for x, y, r in [(30, 276, 18), (64, 330, 16), (40, 406, 15), (186, 246, 19), (160, 300, 16), (194, 370, 15),
                    (132, 396, 14), (108, 250, 16), (82, 456, 13)]:
        s.append(dao_flower(x, y, r, random.randint(0, 70)))
    s.append(f'''<g filter="url(#khac)">
<path d="M70 552 C 54 600, 62 652, 86 690 L 140 690 C 164 652, 172 600, 156 552 Z" fill="{DIEP2}" stroke="{DEN}" stroke-width="2.6"/>
<rect x="64" y="542" width="98" height="14" rx="3" fill="{DIEP2}" stroke="{DEN}" stroke-width="2.4"/>
<path d="M68 590 C 96 600, 130 600, 158 590 M 74 664 C 100 672, 126 672, 152 664" fill="none" stroke="{CHAM}" stroke-width="3"/>
<path d="M72 628 q 10 -12 20 0 t 20 0 t 20 0 t 20 0 t 12 0 M 74 642 q 10 -12 20 0 t 20 0 t 20 0 t 20 0 t 10 0" fill="none" stroke="{CHAM}" stroke-width="2.2"/></g>''')
    # vùng vẽ gốc: x 8..216, y 226..694 → ảnh 340 x 880 (tỉ lệ 0.39)
    return svg(340, 880, f'<g transform="translate(-6 -340) scale(1.6)">{"".join(s)}</g>')


def pot_mai():
    random.seed(8)
    s = [branch([(1000, 580), (1004, 500), (990, 440), (976, 380), (1000, 330), (1024, 280), (1010, 230)], 8),
         branch([(992, 450), (956, 430), (930, 400)], 4),
         branch([(1004, 340), (1044, 320), (1066, 290)], 4),
         branch([(1016, 262), (1046, 244), (1070, 222)], 3.5)]
    for x, y, a in [(950, 420, 200), (1050, 312, -30), (1000, 250, -100), (990, 480, 160)]:
        s.append(leaf(x, y, 20, a))
    for x, y, r in [(928, 396, 16), (958, 436, 13), (1068, 286, 16), (1040, 330, 13), (1072, 218, 15), (1010, 228, 16),
                    (986, 300, 13), (1020, 400, 13), (1000, 270, 12)]:
        s.append(mai_flower(x, y, r, random.randint(0, 70)))
    s.append(f'''<g filter="url(#khac)"><path d="M940 590 L 1060 590 L 1046 684 L 954 684 Z" fill="{SON}" stroke="{DEN}" stroke-width="2.6"/>
<rect x="932" y="578" width="136" height="16" rx="3" fill="{SON_DARK}" stroke="{DEN}" stroke-width="2.4"/>
<path d="M970 618 L 1030 618 M 976 652 L 1024 652" stroke="{HOE}" stroke-width="2.6"/><circle cx="1000" cy="636" r="7" fill="{HOE}" stroke="{DEN}" stroke-width="1.8"/></g>''')
    return svg(340, 880, f'<g transform="translate(-1430 -300) scale(1.6)">{"".join(s)}</g>')


def piece_back(side_color):
    """Mặt lưng quân úp (Cờ úp): đĩa gỗ, vành màu bên, giữa là hoa bốn cánh khắc mực."""
    flower = _petal_flower(80, 80, 30, side_color, side_color, HOE, rot=45, n=4)
    return svg(160, 160, f'''<g filter="url(#khac)"><circle cx="81.5" cy="82.5" r="74" fill="#00000033"/>
<circle cx="80" cy="80" r="74" fill="#C9A06A" stroke="{DEN}" stroke-width="4"/>
<circle cx="80" cy="80" r="64" fill="none" stroke="{side_color}" stroke-width="8"/>
<circle cx="80" cy="80" r="56" fill="#DDB984" stroke="{DEN}" stroke-width="2"/>
<circle cx="80" cy="80" r="46" fill="none" stroke="{NAU}" stroke-width="1.4" stroke-dasharray="4 5"/></g>{flower}''')


def soft_tex(kind):
    """Dấu trên bàn cờ 2D: bóng quân, chấm nước đi, vòng ăn quân, vòng chiếu (vẽ trắng/xám để tô màu trong game)."""
    if kind == "shadow":
        body = ('<defs><radialGradient id="g"><stop offset="0.55" stop-color="#000" stop-opacity="0.55"/>'
                '<stop offset="1" stop-color="#000" stop-opacity="0"/></radialGradient></defs><circle cx="64" cy="64" r="64" fill="url(#g)"/>')
    elif kind == "glow":
        body = ('<defs><radialGradient id="g"><stop offset="0.5" stop-color="#fff" stop-opacity="0"/><stop offset="0.72" stop-color="#fff" stop-opacity="0.95"/>'
                '<stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><circle cx="64" cy="64" r="64" fill="url(#g)"/>')
    elif kind == "dot":
        body = '<g filter="url(#khac)"><circle cx="64" cy="64" r="40" fill="#fff" stroke="#000" stroke-opacity="0.5" stroke-width="6"/></g>'
    else:  # ring
        body = '<g filter="url(#khac)"><circle cx="64" cy="64" r="56" fill="none" stroke="#fff" stroke-width="10"/></g>'
    return svg(128, 128, body)


def bua_icon(kind, ink, fill, accent):
    """Hình khắc trong khung tròn đầu lá bùa, hệ toạ độ 100 x 100 (tâm 50, 50)."""
    st = f'stroke="{ink}" stroke-width="3.2" stroke-linecap="round" stroke-linejoin="round"'
    if kind == "no":      # nỏ: cánh cung, thân nỏ, mũi tên
        return (f'<path d="M18 40 Q50 14 82 40" fill="none" {st}/><path d="M18 40 L50 52 L82 40" fill="none" stroke="{ink}" stroke-width="1.6"/>'
                f'<rect x="46" y="30" width="8" height="52" rx="2" fill="{fill}" {st}/><path d="M50 16 L50 52 M44 22 L50 12 L56 22" fill="none" {st}/>'
                f'<circle cx="50" cy="66" r="4" fill="{accent}" {st}/>')
    if kind == "ngua":    # đầu ngựa ô nhìn trái, bờm khía
        return (f'<path d="M66 84 L62 60 Q58 50 48 52 L30 60 Q22 62 22 54 L30 38 Q40 22 58 20 L62 12 L66 22 Q80 30 78 52 L80 84 Z" fill="{ink}" {st}/>'
                f'<path d="M64 22 L72 30 M70 34 L78 40 M72 46 L80 52" {st} stroke="{accent}"/><circle cx="46" cy="34" r="3" fill="{accent}"/>')
    if kind == "tien":    # hai đồng tiền lỗ vuông chồng nhau
        out = ""
        for cx, cy in ((40, 58), (60, 42)):
            out += (f'<circle cx="{cx}" cy="{cy}" r="22" fill="{accent}" {st}/><circle cx="{cx}" cy="{cy}" r="16" fill="none" stroke="{ink}" stroke-width="1.4"/>'
                    f'<rect x="{cx-6}" y="{cy-6}" width="12" height="12" fill="{fill}" {st}/>')
        return out
    if kind == "tui":     # túi gấm hộ mệnh thắt dây
        return (f'<path d="M34 40 Q22 82 50 84 Q78 82 66 40 Z" fill="{accent}" {st}/><path d="M36 40 L64 40 L58 28 L42 28 Z" fill="{fill}" {st}/>'
                f'<path d="M40 34 Q50 40 60 34 M50 40 L44 52 M50 40 L56 52" fill="none" {st}/>' + _petal_flower(50, 64, 9, fill, fill, ink, n=4, outline=1.6))
    if kind == "ganh":    # đòn gánh hai thúng
        return (f'<path d="M12 34 Q50 26 88 34" fill="none" {st} stroke-width="4"/>'
                + "".join(f'<path d="M{x} 34 L{x-8} 58 M{x} 34 L{x+8} 58" fill="none" stroke="{ink}" stroke-width="1.8"/>'
                          f'<path d="M{x-14} 58 L{x+14} 58 L{x+10} 78 L{x-10} 78 Z" fill="{accent}" {st}/>'
                          f'<path d="M{x-12} 66 L{x+12} 66" stroke="{ink}" stroke-width="1.4"/>' for x in (24, 76)))
    if kind == "trong":   # mặt trống đồng: vòng tròn, ngôi sao giữa
        rays = "".join(f'<path d="M50 50 L{50 + 15 * __import__("math").cos(a * 3.14159 / 6):.1f} {50 + 15 * __import__("math").sin(a * 3.14159 / 6):.1f}" stroke="{ink}" stroke-width="2.4"/>' for a in range(12))
        return (f'<circle cx="50" cy="50" r="36" fill="{accent}" {st}/><circle cx="50" cy="50" r="28" fill="none" stroke="{ink}" stroke-width="1.6"/>'
                f'<circle cx="50" cy="50" r="21" fill="none" stroke="{ink}" stroke-width="1.6" stroke-dasharray="3 3"/>{rays}<circle cx="50" cy="50" r="5" fill="{ink}"/>')
    if kind == "gay":     # gậy sắt và lửa
        return (f'<path d="M50 50 Q38 30 50 14 Q56 30 66 22 Q70 40 58 50 Z" fill="{accent}" {st}/>'
                f'<rect x="45" y="40" width="10" height="48" rx="3" fill="{ink}" {st} transform="rotate(-18 50 64)"/>')
    if kind == "guom":    # gươm dựng đứng, chuôi có tua
        return (f'<path d="M50 10 L57 22 L57 64 L43 64 L43 22 Z" fill="{fill}" {st}/><path d="M50 18 L50 60" stroke="{ink}" stroke-width="1.4"/>'
                f'<rect x="32" y="64" width="36" height="7" rx="2" fill="{accent}" {st}/><rect x="46" y="71" width="8" height="16" fill="{ink}" {st}/>'
                f'<path d="M50 87 Q44 94 40 92 M50 87 Q56 94 60 92" fill="none" stroke="{accent}" stroke-width="2.6"/>')
    if kind == "an":      # ấn triện: núm, đế vuông, dấu son
        return (f'<path d="M40 22 Q50 10 60 22 L58 36 L42 36 Z" fill="{accent}" {st}/><rect x="28" y="36" width="44" height="14" rx="2" fill="{fill}" {st}/>'
                f'<rect x="30" y="56" width="40" height="30" rx="2" fill="{SON}" {st}/><path d="M38 64 L62 64 M38 71 L62 71 M38 78 L62 78 M50 60 L50 82" stroke="{DIEP2}" stroke-width="2"/>')
    if kind == "dia":     # Ông Địa: mặt tròn cười, bụng to, quạt
        return (f'<circle cx="50" cy="66" r="22" fill="{accent}" {st}/><circle cx="50" cy="34" r="17" fill="{fill}" {st}/>'
                f'<path d="M42 32 q4 -4 8 0 M50 32 q4 -4 8 0" fill="none" stroke="{ink}" stroke-width="2.2"/><path d="M42 40 Q50 48 58 40" fill="none" stroke="{ink}" stroke-width="2.4"/>'
                f'<path d="M72 50 L88 38 Q90 52 80 60 Z" fill="{fill}" {st}/>')
    if kind == "nui":     # ba ngọn núi, mây
        return (f'<path d="M8 82 L32 40 L46 62 L60 26 L92 82 Z" fill="{accent}" {st}/><path d="M60 26 L54 42 L62 38 L66 46" fill="none" stroke="{ink}" stroke-width="2"/>'
                f'<path d="M14 30 q6 -8 14 -2 q6 -8 14 0" fill="none" {st}/>')
    # thuyền nhỏ trên sóng, nón lá
    return (f'<path d="M14 58 L86 58 L74 72 L26 72 Z" fill="{accent}" {st}/><path d="M38 58 L50 36 L62 58" fill="{fill}" {st}/>'
            f'<path d="M50 36 L50 58" stroke="{ink}" stroke-width="2"/>'
            f'<path d="M10 82 q10 -8 20 0 q10 8 20 0 q10 -8 20 0 q10 8 20 0" fill="none" {st}/>')


def bua_card(name, rarity, kind):
    """Lá bùa 176 x 690 (cùng tỉ lệ lá Tam cúc): giấy theo độ hiếm, khung kép, hình khắc trong khung tròn,
    tên viết thư pháp từng chữ một dòng, con dấu son ở chân lá. Thường: giấy điệp mực chàm; hiếm: giấy vàng hoè mực son;
    quý: giấy son chữ vàng, viền vàng."""
    from PIL import ImageFont
    W, H = 176, 690
    paper_c, ink, accent, rim = [(DIEP2, CHAM, HOE, CHAM), ("#EFC761", SON_DARK, SON, SON_DARK), (SON, "#F6DE8A", HOE, HOE)][rarity]
    icon_fill = DIEP2 if rarity < 2 else SON_DARK
    words = name.split()
    f = ImageFont.truetype(os.path.join(FONTS, "Charmonman-Bold.ttf"), 100)
    size = min(44, min(100 * 112 / f.getlength(w) for w in words), 300 / (len(words) * 1.25))
    top = 250
    span = 390 - top
    lines = "".join(f'<text x="88" y="{top + span / 2 + (i - (len(words) - 1) / 2) * size * 1.25 + size * 0.35:.1f}" text-anchor="middle" '
                    f'font-family="Charmonman" font-weight="700" font-size="{size:.1f}" fill="{ink}">{w}</text>' for i, w in enumerate(words))
    stars = "".join(_petal_flower(88 + (k - (rarity) / 2) * 22, 452, 7, accent if rarity < 2 else HOE, DIEP2, ink, n=5, outline=1.4) for k in range(rarity + 1))
    body = (f'<rect width="{W}" height="{H}" rx="14" fill="{paper_c}" filter="url(#diep)"/>'
            f'<g filter="url(#khac)" fill="none" stroke="{rim}"><rect x="8" y="8" width="160" height="674" rx="10" stroke-width="4"/>'
            f'<rect x="16" y="16" width="144" height="658" rx="6" stroke-width="1.6"/></g>'
            f'<g filter="url(#khac)"><circle cx="88" cy="128" r="70" fill="{paper_c}" stroke="{rim}" stroke-width="3"/>'
            f'<circle cx="88" cy="128" r="62" fill="none" stroke="{rim}" stroke-width="1.2" stroke-dasharray="5 4"/>'
            f'<g transform="translate(30.5 70.5) scale(1.15)">{bua_icon(kind, ink if rarity < 2 else DEN, icon_fill, accent if rarity < 2 else HOE)}</g></g>'
            f'{lines}<g filter="url(#khac)"><path d="M40 420 L136 420" stroke="{rim}" stroke-width="1.8"/></g>{stars}'
            + seal(58, 540, 60, ["BÙA"])
            + f'<g filter="url(#khac)" fill="none" stroke="{rim}" stroke-width="1.6">'
            + "".join(f'<path d="M{x} {y} q 10 -14 20 0 q 10 14 20 0"/>' for x, y in ((48, 630), (48, 500)))
            + '</g>')
    return svg(W, H, body, fonts=True)


def chung_icon():
    """Biểu tượng nút Chưng: ba lá bài xoè quạt, sau lưng là hào quang vàng (khoe bộ bài)."""
    rays = "".join(f'<path d="M48 52 L{48 + 44 * __import__("math").cos(a):.1f} {52 + 44 * __import__("math").sin(a):.1f}" stroke="{HOE}" stroke-width="5" stroke-linecap="round"/>'
                   for a in [-2.9, -2.45, -2.0, -1.57, -1.14, -0.69, -0.24])
    cards = "".join(f'<g transform="rotate({ang} 48 84)"><rect x="39" y="30" width="18" height="54" rx="3" fill="{DIEP2}" stroke="{DEN}" stroke-width="2.6"/>'
                    f'<circle cx="48" cy="46" r="4.5" fill="{c}" stroke="{DEN}" stroke-width="1.4"/></g>'
                    for ang, c in ((-24, SON), (24, SON), (0, SON)))
    return svg(96, 96, f'<g filter="url(#khac)">{rays}{cards}</g>')


def face_tex(expr):
    return svg(256, 256, f'<g transform="translate(128 118) scale(5)">{face(0, 0, 1, expr)}</g>')


def jobs():
    j = {
        (UI, "paper"): (512, 512, svg(512, 512, f'<rect width="512" height="512" fill="{DIEP}" filter="url(#diep_tile)"/>')),
        (UI, "frame"): (128, 128, frame_tex()),
        (UI, "button"): (128, 56, button(CHAM)),
        (UI, "button_active"): (128, 56, button("#22344D")),
        (UI, "button_ghost"): (128, 56, button(DIEP2)),
        (UI, "button_ghost_active"): (128, 56, button("#E2D3B1")),
        (UI, "button_unsel"): (128, 56, button("#E6DABE", "#9C8E78", 1.6)),
        (UI, "button_off"): (128, 56, button("#D6CAB0", "#A89A84", 1.6)),
        (UI, "button_gold"): (128, 56, button(HOE)),
        (UI, "button_gold_active"): (128, 56, button("#C4962A")),
        (UI, "button_son"): (128, 56, button(SON)),
        (UI, "button_son_active"): (128, 56, button(SON_DARK)),
        (UI, "coin"): (48, 48, svg(48, 48, coin(22.5, 22.5, 18))),
        (UI, "track"): (64, 16, track()),
        (UI, "track_fill"): (64, 16, track(True)),
        (UI, "scroll_track"): (16, 64, scroll(False)),
        (UI, "scroll_thumb"): (16, 64, scroll(True)),
        (UI, "divider"): (420, 28, svg(420, 28, rule(6, 414, 14))),
        (UI, "icon_back"): (64, 64, icon("back")),
        (UI, "icon_close"): (64, 64, icon("close")),
        (UI, "seal"): (128, 128, svg(128, 128, seal(6, 6, 116, ["DÂN", "GIAN"]), fonts=True)),
        (UI, "bubble"): (96, 64, bubble_tex(False)),
        (UI, "bubble_call"): (96, 64, bubble_tex(True)),
        (UI, "tail"): (40, 48, tail_tex(False)),
        (UI, "tail_call"): (40, 48, tail_tex(True)),
        (UI, "dao_branch"): (480, 300, dao_branch()),
        (UI, "mai_branch"): (480, 300, mai_branch()),
        (UI, "dao_vase"): (340, 880, vase_dao()),
        (UI, "mai_pot"): (340, 880, pot_mai()),
        (UI, "piece_back_red"): (160, 160, piece_back(SON)),
        (UI, "piece_back_black"): (160, 160, piece_back(DEN)),
        (UI, "mark_shadow"): (128, 128, soft_tex("shadow")),
        (UI, "mark_glow"): (128, 128, soft_tex("glow")),
        (UI, "mark_dot"): (128, 128, soft_tex("dot")),
        (UI, "mark_ring"): (128, 128, soft_tex("ring")),
        (UI, "icon_chung"): (96, 96, chung_icon()),
    }
    for key, name, rarity, kind in BUA_CARDS:
        j[(BUA, "bua_" + key)] = (176, 690, bua_card(name, rarity, kind))
    for k, t in COUPLETS.items():
        j[(UI, k)] = (150, 800, couplet_tex(t))
    for i, e in enumerate(EXPR):
        j[(FOLK, f"face_{i}")] = (256, 256, face_tex(e))
    return j


def main():
    from PIL import Image
    work = tempfile.mkdtemp(prefix="dongho_")
    args, outs = [], []
    for (folder, name), (w, h, text) in jobs().items():
        src = os.path.join(work, name + ".svg")
        png = os.path.join(work, name + ".png")
        open(src, "w", encoding="utf-8").write(text)
        args += [png, str(w), str(h), src]
        outs.append((png, folder, name))
    subprocess.run(["node", os.path.join(HERE, "render_svg.js")] + args, check=True)
    for png, folder, name in outs:
        os.makedirs(folder, exist_ok=True)
        im = Image.open(png)
        if name == "paper":
            im = im.convert("RGB")
        path = os.path.join(folder, name + ".bytes")
        im.save(path, "PNG", optimize=True)
        print(os.path.relpath(path, ROOT), im.size, os.path.getsize(path) // 1024, "KB")
    shutil.rmtree(work)


if __name__ == "__main__":
    main()
