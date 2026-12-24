"""Vẽ ảnh xem trước giao diện (menu, màn trò, cài đặt, giới thiệu, bộ sưu tập, sẵn sàng, bảng trong ván) ở nhiều cỡ màn.

Bố cục lấy từ chính UiLayout (src/DanGian.Presentation) qua tools/UiPreview, ảnh lấy từ Resources của game,
cách vẽ mô phỏng IMGUI: khung và nút 9 mảnh, chữ bằng đúng ba phông game dùng (Resources/DanGian/Fonts).
Không thay được việc mở Unity, nhưng bắt được lỗi bố cục, tràn chữ, thiếu ảnh trước khi đẩy code.

Cách dùng:
  dotnet run --project tools/UiPreview -- <thư_mục_tạm>/ui.json
  python3 -I tools/render_ui_preview.py <thư_mục_tạm>/ui.json <thư_mục_ảnh_ra>
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "DanGian", "Resources", "DanGian")
FONTS = {k: os.path.join(ROOT, "Fonts", n + ".ttf") for k, n in
         {"body": "Taviraj-Medium", "bold": "Taviraj-Bold", "display": "Charmonman-Bold"}.items()}
# Chiều cao dòng (hhea: ascender - descender + lineGap) / unitsPerEm, như Unity: Taviraj 1,71; Charmonman 1,90.
LINE = {"body": 1.71, "bold": 1.71, "display": 1.90}

# Bảng màu như FolkUi.cs (kiểu tranh Đông Hồ)
PAPER = (239, 228, 203)
PANEL = (246, 238, 219)
THAN = (31, 26, 23)
CHAM = (47, 69, 102)
SON = (184, 67, 47)
SON_DARK = (142, 47, 34)
LUC = (62, 122, 78)
MUTED = (110, 96, 82)
DONG = (150, 102, 52)
DONG_DARK = (110, 70, 34)


def res(path):
    full = os.path.join(ROOT, path + ".bytes")
    if not os.path.exists(full):
        raise SystemExit("Thiếu tài nguyên: " + full)
    return Image.open(full).convert("RGBA")


UI_NAMES = ["paper", "drum", "disc", "frame", "divider", "corner", "shade", "button", "button_active",
            "button_ghost", "button_ghost_active", "button_unsel", "button_off", "button_gold", "button_son",
            "icon_back", "icon_close", "coin", "track", "track_fill", "scroll_track", "scroll_thumb", "seal",
            "bubble", "bubble_call", "tail", "tail_call",
            "dao_branch", "mai_branch", "dao_vase", "mai_pot", "couplet_left", "couplet_right"]
UI_NAMES += ["piece_back_red", "piece_back_black", "mark_shadow", "mark_glow", "mark_dot", "mark_ring"]
UI = {n: res("UI/" + n) for n in UI_NAMES}
TINT = {"cham": CHAM, "hoe": (226, 177, 60), "son": SON, "luc": LUC, "than": THAN, "muted": MUTED}
_atlas = {}


def piece_img(code, size, key):
    """code: r|b + số PieceType (1..7), hoặc r?/b? cho quân úp. Mặt quân cắt từ tấm ghép 7 x 2 của bộ quân."""
    if code[1] == "?":
        return UI["piece_back_red" if code[0] == "r" else "piece_back_black"].resize((size, size), Image.LANCZOS)
    if key not in _atlas:
        _atlas[key] = res("CoTuong/Skins/" + key + "/pieces")
    a = _atlas[key]
    cw, ch = a.width / 7, a.height / 2
    col, row = int(code[1:]) - 1, 0 if code[0] == "r" else 1
    return a.crop((round(col * cw), round(row * ch), round((col + 1) * cw), round((row + 1) * ch))).resize((size, size), Image.LANCZOS)


def tinted(tex, color, size, alpha=1.0):
    t = tex.resize(size, Image.LANCZOS)
    solid = Image.new("RGBA", t.size, color + (0,))
    solid.putalpha(t.getchannel("A").point(lambda v: int(v * alpha)))
    return solid


BOARD_KEY = [None]
_tc = {}


def tc_cell(key, col, row):
    """Một ô của tấm ghép bài Tam cúc 8 x 2 (hàng trên đỏ + lưng ở cột 8, hàng dưới đen), đã bo góc theo mặt nạ."""
    if key not in _tc:
        _tc[key] = apply_mask(res("TamCuc/Skins/" + key))
    a = _tc[key]
    cw, ch = a.width / 8, a.height / 2
    return a.crop((round(col * cw), round(row * ch), round((col + 1) * cw), round((row + 1) * ch)))
COVERS = res("TamCuc/Skins/covers")
_fonts = {}


def font(size, kind="body"):
    """kind: body | bold | display (True/False cũ = bold/body)."""
    kind = "bold" if kind is True else "body" if kind is False else kind
    key = (round(size), kind)
    if key not in _fonts:
        _fonts[key] = ImageFont.truetype(FONTS[kind], max(6, round(size)))
    return _fonts[key]


def apply_mask(atlas):
    m = res("TamCuc/Skins/mask")
    if m.size == atlas.size:
        atlas.putalpha(m.getchannel("A"))
    return atlas


def draw_art(target, box, extra):
    """Ảnh minh hoạ trò (GameArt.cs): hai quân Tướng, hoặc quạt ba lá bài xoay quanh điểm dưới đáy."""
    game, key = extra.split(":")
    x, y, w, h = box
    if game == "cotuong":
        a = res("CoTuong/Skins/" + key + "/pieces")
        cw, chh = a.width / 7, a.height / 2
        d = min(w * 0.6, h * 0.76)
        for row, (px, py) in ((1, (x + w - d - w * 0.06, y + h * 0.02)), (0, (x + w * 0.06, y + h - d - h * 0.02))):
            cell = a.crop((0, round(row * chh), round(cw), round((row + 1) * chh))).resize((round(d), round(d)))
            target.alpha_composite(cell, (round(px), round(py)))
        return
    a = apply_mask(res("TamCuc/Skins/" + key))
    cw, chh = a.width / 8, a.height / 2
    ch = h * 0.84
    cwid = ch * (cw / chh)
    pivot = (x + w / 2, y + h + ch * 0.12)
    for angle, col, row in ((-20, 3, 0), (20, 5, 1), (0, 0, 0)):
        cell = a.crop((round(col * cw), round(row * chh), round((col + 1) * cw), round((row + 1) * chh))).resize((round(cwid), round(ch)))
        layer = Image.new("RGBA", target.size, (0, 0, 0, 0))
        layer.alpha_composite(cell, (round(x + w / 2 - cwid / 2), round(y + h - ch - h * 0.1)))
        target.alpha_composite(layer.rotate(-angle, resample=Image.BICUBIC, center=pivot))


def nine(dst, tex, box, border):
    """Vẽ ảnh 9 mảnh như GUIStyle.border (trái, phải, trên, dưới) theo pixel ảnh."""
    x, y, w, h = [round(v) for v in box]
    if w <= 0 or h <= 0:
        return
    l, r, t, b = border
    tw, th = tex.size
    l, r = min(l, w // 2), min(r, w // 2)
    t, b = min(t, h // 2), min(b, h // 2)
    xs = [(0, l, 0, l), (l, tw - r, l, w - r), (tw - r, tw, w - r, w)]
    ys = [(0, t, 0, t), (t, th - b, t, h - b), (th - b, th, h - b, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0:
                continue
            part = tex.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.BILINEAR)
            dst.alpha_composite(part, (x + dx0, y + dy0))


def wrap(text, f, width):
    lines, cur = [], ""
    for word in text.split(" "):
        test = word if not cur else cur + " " + word
        if f.getlength(test) <= width or not cur:
            cur = test
        else:
            lines.append(cur)
            cur = word
    lines.append(cur)
    return lines


PROBLEMS = []


def text(dst, box, s, size, color=THAN, bold=False, align="left", valign="top", shadow=None, pad=(0, 0, 0, 0), name=""):
    kind = "bold" if bold is True else "body" if bold is False else bold
    x, y, w, h = box
    x, y, w, h = x + pad[0], y + pad[2], w - pad[0] - pad[1], h - pad[2] - pad[3]
    f = font(size, kind)
    lines = [l for part in s.split("\n") for l in wrap(part, f, w)]
    lh = round(size * LINE[kind])
    total = lh * len(lines)
    if total > h + 1 or any(f.getlength(l) > w + 1 for l in lines):
        PROBLEMS.append(f"chữ không vừa: \"{s[:40]}\" ({len(lines)} dòng, cần {total}px, có {h:.0f}px, rộng {w:.0f}px) {name}")
    d = ImageDraw.Draw(dst)
    ty = y if valign == "top" else y + (h - total) / 2
    for line in lines:
        lw = f.getlength(line)
        tx = x if align == "left" else x + (w - lw) / 2 if align == "center" else x + w - lw
        if shadow:
            d.text((tx + 2, ty + 3), line, font=f, fill=shadow)
        d.text((tx, ty), line, font=f, fill=color)
        ty += lh


def paste_clip(img, layer, box):
    """Dán ảnh có thể lấn ra ngoài màn (trống đồng to hơn chiều cao màn)."""
    x, y = round(box[0]), round(box[1])
    sx, sy = max(0, -x), max(0, -y)
    img.alpha_composite(layer.crop((sx, sy, layer.width, layer.height)), (x + sx, y + sy))


# Kiểu nút như FolkUi: (ảnh nền, màu chữ)
BUTTONS = {
    "button": ("button", PANEL), "ghost": ("button_ghost", THAN), "toggle_off": ("button_unsel", MUTED),
    "button_on": ("button", PANEL), "button_off": ("button_off", MUTED), "gold": ("button_gold", THAN), "call": ("button_son", PANEL),
}


def button(dst, op, kind):
    tex, color = BUTTONS[kind]
    nine(dst, UI[tex], (op["x"], op["y"], op["w"], op["h"]), (14, 14, 14, 14))
    # Đệm như FolkUi.SetButton (UiLayout.ButtonPadX/Y); nút ô skin dùng đệm riêng như SkinPanel.TileButton
    # (UiLayout.TileButtonPadX = 10, trên 6, dưới 10).
    pad = (10, 10, 6, 10) if op.get("extra") == "tile" else (16, 16, 5, 7)
    text(dst, (op["x"], op["y"], op["w"], op["h"]), op["text"], op["font"], color, "bold", "center", "middle",
         pad=pad, name=kind)


def icon_button(dst, op, icon, label):
    x, y, w, h = op["x"], op["y"], op["w"], op["h"]
    nine(dst, UI["button_ghost"], (x, y, w, h), (14, 14, 14, 14))
    s = round(min(h - 16, 32))
    ic = UI[icon].resize((s, s), Image.LANCZOS)
    if not label:
        dst.alpha_composite(ic, (round(x + (w - s) / 2), round(y + (h - s) / 2)))
        return
    f = font(op["font"], "bold")
    tw = s + 6 + f.getlength(label)
    if tw > w - 24:
        PROBLEMS.append(f"chữ không vừa: \"{label}\" trong nút trở lại rộng {w:.0f}")
    x0 = x + (w - tw) / 2
    dst.alpha_composite(ic, (round(x0), round(y + (h - s) / 2)))
    text(dst, (x0 + s + 6, y, w, h), label, op["font"], THAN, "bold", "left", "middle", pad=(0, 0, 6, 6), name="back")


def render(page, out):
    w, h = round(page["w"]), round(page["h"])
    img = Image.new("RGBA", (w, h), PAPER + (255,))
    layer_stack = []
    for op in page["ops"]:
        kind = op["op"]
        box = (op["x"], op["y"], op["w"], op["h"])
        target = layer_stack[-1][0] if layer_stack else img
        if layer_stack:
            ox, oy = layer_stack[-1][1]
            box = (box[0] + ox, box[1] + oy, box[2], box[3])
            op = dict(op, x=box[0], y=box[1])
        if kind == "backdrop":
            for ty in range(0, h, 512):
                for tx in range(0, w, 512):
                    img.alpha_composite(UI["paper"], (tx, ty))
            size = round(max(w, h) * 1.05)
            drum = UI["drum"].resize((size, size))
            tint = Image.new("RGBA", drum.size, DONG + (0,))
            tint.putalpha(drum.getchannel("A").point(lambda a: int(a * 0.18)))
            img.alpha_composite(tint, (w // 2 - size // 2, h // 2 - size // 2)) if size <= max(w, h) * 2 else None
            c = UI["corner"].resize((200, 200))
            img.alpha_composite(c, (0, h - 200))
            img.alpha_composite(c.transpose(Image.FLIP_LEFT_RIGHT), (w - 200, h - 200))
        elif kind == "backdrop_drum":
            for ty in range(0, h, 512):
                for tx in range(0, w, 512):
                    img.alpha_composite(UI["paper"], (tx, ty))
            size = round(box[2])
            disc = UI["disc"].resize((size, size))
            dt = Image.new("RGBA", disc.size, DONG + (0,))
            dt.putalpha(disc.getchannel("A").point(lambda v: int(v * 0.12)))
            paste_clip(img, dt, box)
            drum = UI["drum"].resize((size, size))
            tint = Image.new("RGBA", drum.size, DONG_DARK + (0,))
            a = float(op["extra"])
            tint.putalpha(drum.getchannel("A").point(lambda v: int(v * a)))
            img.alpha_composite(tint, (round(box[0]), round(box[1]))) if box[0] >= 0 and box[1] >= 0 else paste_clip(img, tint, box)
            c = UI["corner"].resize((210, 210), Image.LANCZOS)
            img.alpha_composite(c, (0, h - 210))
            img.alpha_composite(c.transpose(Image.FLIP_LEFT_RIGHT), (w - 210, h - 210))
        elif kind == "display":
            text(target, box, op["text"], op["font"], THAN, "display", "center", "middle", name="display")
        elif kind == "display_left":
            text(target, box, op["text"], op["font"], THAN, "display", "left", "middle", name="display")
        elif kind == "divider":
            d = UI["divider"]
            sc = min(box[2] / d.width, box[3] / d.height)
            d = d.resize((round(d.width * sc), round(d.height * sc)), Image.LANCZOS)
            target.alpha_composite(d, (round(box[0] + (box[2] - d.width) / 2), round(box[1] + (box[3] - d.height) / 2)))
        elif kind == "subtitle":
            text(target, box, op["text"], op["font"], CHAM, "body", "center", "middle", name="subtitle")
        elif kind == "tagline":
            text(target, box, op["text"], op["font"], THAN, "body", "center", "top", name="tagline")
        elif kind == "note":
            text(target, box, op["text"], op["font"], MUTED, "body", "left", "middle", name="note")
        elif kind == "muted_center":
            text(target, box, op["text"], op["font"], MUTED, "body", "center", "middle", name="muted")
        elif kind == "section":
            text(target, box, op["text"], op["font"], SON_DARK, "display", "left", "top", name="section")
        elif kind == "status":
            col = SON if op["extra"] == "son" else CHAM
            text(target, box, op["text"], op["font"], col, "bold", "left", "top" if op["extra"] == "son" else "middle", name="status")
        elif kind == "score":
            text(target, box, op["text"], op["font"], THAN, "body", "right", "middle", name="score")
        elif kind == "plate":
            nine(target, UI["button_ghost"], box, (14, 14, 14, 14))
        elif kind == "message":
            f = font(op["font"])
            mw = min(box[2], f.getlength(op["text"]) + 44)
            one = f.getlength(op["text"]) + 44 <= box[2]
            mh = box[3] - (round(op["font"] * LINE["body"]) if one else 0)
            mb = (box[0] + (box[2] - mw) / 2, box[1], mw, mh)
            nine(target, UI["button_ghost"], mb, (14, 14, 14, 14))
            text(target, (mb[0] + 18, mb[1] + 6, mb[2] - 36, mb[3] - 12), op["text"], op["font"], THAN, "body", "center", "middle", name="message")
        elif kind == "art":
            draw_art(target, box, op["extra"])
        elif kind == "table2d":
            fl = res("TamCuc/Scene/floor").resize((256, 256))
            for yy in range(0, h, 256):
                for xx in range(0, w, 256):
                    img.alpha_composite(fl, (xx, yy))
            tx, ty, tw, tht = [float(v) for v in op["extra"].split(",")]
            m = res("TamCuc/Scene/mat")
            ms = round(max(tw * 1.25, tht * 1.05))
            img.alpha_composite(m.resize((ms, ms), Image.LANCZOS), (round(tx + tw / 2 - ms / 2), round(ty + tht / 2 - ms / 2)))
        elif kind in ("tcard", "tcard_h"):
            key, col, row = op["extra"].split(":")
            cell = tc_cell(key, int(col), int(row))
            bw, bh = round(box[2]), round(box[3])
            if kind == "tcard_h":
                cell = cell.resize((bh, bw), Image.LANCZOS).rotate(90, expand=True)
            else:
                cell = cell.resize((bw, bh), Image.LANCZOS)
            sh = UI["mark_shadow"].resize((round(bw * 1.25), round(bh * 1.04)))
            sh.putalpha(sh.getchannel("A").point(lambda v: int(v * 0.55)))
            target.alpha_composite(sh, (round(box[0] - bw * 0.125 + 2), round(box[1] + 3)))
            target.alpha_composite(cell, (round(box[0]), round(box[1])))
        elif kind == "face":
            fimg = res("TamCuc/Folk/face_" + op["extra"]).resize((round(box[2]), round(box[3])), Image.LANCZOS)
            target.alpha_composite(fimg, (round(box[0]), round(box[1])))
        elif kind == "bua_card":
            bw, bh = round(box[2]), round(box[3])
            sh = UI["mark_shadow"].resize((round(bw * 1.25), round(bh * 1.04)))
            sh.putalpha(sh.getchannel("A").point(lambda v: int(v * 0.55)))
            target.alpha_composite(sh, (round(box[0] - bw * 0.125 + 2), round(box[1] + 3)))
            target.alpha_composite(res("TamCuc/Bua/bua_" + op["extra"]).resize((bw, bh), Image.LANCZOS), (round(box[0]), round(box[1])))
        elif kind == "uiimg":
            target.alpha_composite(res("UI/" + op["extra"]).resize((round(box[2]), round(box[3])), Image.LANCZOS), (round(box[0]), round(box[1])))
        elif kind == "call_text":
            text(target, box, op["text"], op["font"], PANEL, "bold", "left", "middle", name="call_text")
        elif kind == "bua":
            bx = [round(v) for v in box]
            d = ImageDraw.Draw(target)
            d.rounded_rectangle((bx[0], bx[1], bx[0] + bx[2], bx[1] + bx[3]), radius=5, fill=(245, 209, 92, 255), outline=SON, width=3)
            letters = op["text"].replace("Bùa ", "").split(" ")
            text(target, (box[0] + 2, box[1] + 8, box[2] - 4, box[3] - 16), "\n".join(letters), 9, SON, "bold", "center", "middle", name="bua")
        elif kind == "table":
            img.paste(Image.new("RGBA", (w, h), (110, 82, 60, 255)))
            m = res("TamCuc/Scene/mat")
            ms = round(min(w, h) * 1.1)
            img.alpha_composite(m.resize((ms, round(ms * 0.62)), Image.LANCZOS), (round(w / 2 - ms / 2), round(h - ms * 0.62)))
        elif kind == "board2d":
            BOARD_KEY[0] = op["extra"]
            b = res("CoTuong/Skins/" + op["extra"] + "/board").convert("RGBA")
            sh = UI["mark_shadow"].resize((round(box[2] + 36), round(box[3] + 34)))
            img.alpha_composite(sh, (round(box[0] - 18), round(box[1] - 10)))
            img.alpha_composite(b.resize((round(box[2]), round(box[3])), Image.LANCZOS), (round(box[0]), round(box[1])))
        elif kind in ("piece", "piece_lifted"):
            size = round(box[2])
            lifted = kind == "piece_lifted"
            off = size * (0.12 if lifted else 0.05)
            sh = UI["mark_shadow"].resize((round(size * 1.06),) * 2)
            sh.putalpha(sh.getchannel("A").point(lambda v: int(v * (0.75 if lifted else 0.6))))
            target.alpha_composite(sh, (round(box[0] + off * 0.6), round(box[1] + off)))
            target.alpha_composite(piece_img(op["extra"], size, BOARD_KEY[0] or "classic"), (round(box[0]), round(box[1])))
        elif kind == "mark":
            name, col = op["extra"].split(":")
            t = tinted(UI[name], TINT[col], (round(box[2]), round(box[3])), 0.95)
            target.alpha_composite(t, (round(box[0]), round(box[1])))
        elif kind == "plate_on":
            nine(target, UI["frame"], box, (32, 32, 32, 32))
        elif kind == "clock":
            text(target, box, op["text"], op["font"], TINT[op["extra"]], "bold", "left", "middle", name="clock")
        elif kind == "board":
            img.paste(Image.new("RGBA", (w, h), (214, 208, 192, 255)))
            b = res("CoTuong/Skins/" + op["extra"] + "/board")
            bh = round(h * 0.86)
            bw = round(b.width * bh / b.height)
            img.alpha_composite(b.resize((bw, bh), Image.LANCZOS), (round(w / 2 - bw / 2 + 80), round(h / 2 - bh / 2)))
        elif kind == "shade":
            img.alpha_composite(Image.new("RGBA", (w, h), THAN + (int(255 * 0.45),)))
        elif kind == "frame":
            nine(target, UI["frame"], box, (32, 32, 32, 32))
        elif kind == "banner":
            # Tiêu đề thư pháp + dấu son (FolkUi.Banner, ô dấu từ UiLayout.TitleSeal)
            text(target, box, op["text"], op["font"], THAN, "display", "center", "middle", name="banner")
            sx, sy, sw, sh = [float(v) for v in op["extra"].split(",")]
            target.alpha_composite(UI["seal"].resize((round(sw), round(sh)), Image.LANCZOS), (round(sx), round(sy)))
        elif kind == "backdrop_plain":
            for ty in range(0, h, 512):
                for tx in range(0, w, 512):
                    img.alpha_composite(UI["paper"], (tx, ty))
        elif kind == "decor":
            t = UI[op["extra"]]
            sc = min(box[2] / t.width, box[3] / t.height)
            t = t.resize((max(1, round(t.width * sc)), max(1, round(t.height * sc))), Image.LANCZOS)
            target.alpha_composite(t, (round(box[0] + (box[2] - t.width) / 2), round(box[1] + (box[3] - t.height) / 2)))
        elif kind == "epigraph":
            text(target, box, op["text"], op["font"], (59, 48, 42), "display", "center", "middle", name="epigraph")
        elif kind == "dot":
            ImageDraw.Draw(target).ellipse([box[0], box[1], box[0] + box[2], box[1] + box[3]], fill=(200, 60, 60))
        elif kind in ("bubble", "bubble_call"):
            call = kind == "bubble_call"
            bx, by, tx, ty = [float(v) for v in op["extra"].split(",")]
            nine(target, UI[kind], box, (28, 28, 26, 26))
            import math
            length = math.hypot(tx - bx, ty - by) + 2
            tw = min(26, 12 + length * 0.25)
            tail = UI["tail_call" if call else "tail"].resize((max(1, round(tw)), max(1, round(length + 6))), Image.LANCZOS)
            ang = math.degrees(math.atan2(-(tx - bx), ty - by))
            layer = Image.new("RGBA", target.size, (0, 0, 0, 0))
            layer.alpha_composite(tail, (round(bx - tw / 2), round(by - 6)))
            target.alpha_composite(layer.rotate(-ang, resample=Image.BICUBIC, center=(bx, by)))
            text(target, box, op["text"], op["font"], PANEL if call else THAN, "display" if call else "bold", "center", "middle", name=kind)
        elif kind in BUTTONS:
            button(target, op, kind)
        elif kind == "back":
            icon_button(target, op, "icon_back", op["text"])
        elif kind == "close":
            icon_button(target, op, "icon_close", "")
        elif kind == "cham_box":
            nine(target, UI["button"], box, (14, 14, 14, 14))
        elif kind in ("caption", "caption_on"):
            text(target, box, op["text"], op["font"], PANEL if kind == "caption_on" else THAN, False, "center", "top", name="caption")
        elif kind == "label":
            text(target, box, op["text"], op["font"], THAN, False, "left", "top", name="label")
        elif kind == "label_mid":
            text(target, box, op["text"], op["font"], THAN, False, "left", "middle", name="label_mid")
        elif kind in ("big", "header"):
            text(target, box, op["text"], op["font"], THAN, True, "left", "middle", name=kind)
        elif kind == "big_right":
            text(target, box, op["text"], op["font"], THAN, True, "right", "middle", name=kind)
        elif kind == "cover":
            i = int(op["extra"])
            cw, ch = COVERS.width / 7, COVERS.height / 3
            cell = COVERS.crop((round(i % 7 * cw), round(i // 7 * ch), round((i % 7 + 1) * cw), round((i // 7 + 1) * ch)))
            target.alpha_composite(cell.resize((round(box[2]), round(box[3]))), (round(box[0]), round(box[1])))
        elif kind == "thumb":
            t = res("CoTuong/Skins/" + op["extra"] + "/thumb")
            s = min(box[2] / t.width, box[3] / t.height)
            t = t.resize((round(t.width * s), round(t.height * s)))
            target.alpha_composite(t, (round(box[0] + (box[2] - t.width) / 2), round(box[1] + (box[3] - t.height) / 2)))
        elif kind == "slider":
            bar = (box[0] + 8, box[1] + box[3] / 2 - 8, box[2] - 16, 16)
            nine(target, UI["track"], bar, (6, 6, 6, 6))
            v = float(op["extra"])
            fill = UI["track_fill"].resize((max(1, round(bar[2] * v)), 16))
            target.alpha_composite(fill, (round(bar[0]), round(bar[1])))
            cx = bar[0] + v * (bar[2] - 34)
            target.alpha_composite(UI["coin"].resize((34, 34), Image.LANCZOS), (round(cx), round(bar[1] - 9)))
        elif kind == "bar":
            ov = Image.new("RGBA", target.size, (0, 0, 0, 0))
            ImageDraw.Draw(ov).rounded_rectangle([box[0], box[1], box[0] + box[2], box[1] + box[3]], 4, fill=(0, 0, 0, 46))
            target.alpha_composite(ov)
            d = ImageDraw.Draw(target)
            d.rounded_rectangle([box[0], box[1], box[0] + box[2] * float(op["extra"]), box[1] + box[3]], 4, fill=LUC)
        elif kind == "scroll_begin":
            content_h = float(op["extra"])
            layer = Image.new("RGBA", (round(box[2]), round(max(content_h, box[3]))), (0, 0, 0, 0))
            layer_stack.append((layer, (0, 0), box, content_h))
        elif kind == "scroll_end":
            layer, _, vbox, content_h = layer_stack.pop()
            vx, vy, vw, vh = [round(v) for v in vbox]
            img.alpha_composite(layer.crop((0, 0, vw, vh)), (vx, vy))
            d = ImageDraw.Draw(img)
            nine(img, UI["scroll_track"], (vx + vw - 16, vy, 16, vh), (6, 6, 8, 8))
            thumb_h = max(30, vh * min(1, vh / max(content_h, 1)))
            nine(img, UI["scroll_thumb"], (vx + vw - 16, vy, 16, thumb_h), (6, 6, 8, 8))
            if content_h > vh:
                d.text((vx + vw - 150, vy + vh - 18), f"(cuộn: {content_h:.0f} / {vh})", font=font(12), fill=(90, 70, 60))
        else:
            raise SystemExit("lệnh vẽ lạ: " + kind)
    img.convert("RGB").save(out)


def main():
    src, outdir = sys.argv[1], sys.argv[2]
    os.makedirs(outdir, exist_ok=True)
    pages = json.load(open(src, encoding="utf-8"))
    for p in pages:
        before = len(PROBLEMS)
        name = f"{p['page']}_{p['screen']}.png"
        render(p, os.path.join(outdir, name))
        for i in range(before, len(PROBLEMS)):
            PROBLEMS[i] = name + ": " + PROBLEMS[i]
    print(len(pages), "ảnh ->", outdir)
    for pr in PROBLEMS:
        print("CẢNH BÁO", pr)
    sys.exit(1 if PROBLEMS else 0)


if __name__ == "__main__":
    main()
