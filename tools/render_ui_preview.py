"""Vẽ ảnh xem trước giao diện (menu, cài đặt, giới thiệu, bộ sưu tập, màn sẵn sàng) ở nhiều cỡ màn.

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
         {"body": "BeVietnamPro-Regular", "bold": "BeVietnamPro-SemiBold", "display": "Bevan-Regular"}.items()}

PAPER = (243, 230, 198)
SON = (201, 63, 39)
CHAM = (44, 71, 97)
HOE = (235, 174, 52)
LUC = (76, 138, 98)
THAN = (33, 27, 24)
DONG = (150, 102, 52)
DONG_DARK = (110, 70, 34)


def res(path):
    full = os.path.join(ROOT, path + ".bytes")
    if not os.path.exists(full):
        raise SystemExit("Thiếu tài nguyên: " + full)
    return Image.open(full).convert("RGBA")


UI = {n: res("UI/" + n) for n in ["paper", "drum", "disc", "frame", "banner", "corner", "shade", "button", "button_cham", "button_off", "coin", "track", "scroll_track", "scroll_thumb"]}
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
    ch = h * 0.9
    cwid = ch * (cw / chh)
    pivot = (x + w / 2, y + h + ch * 0.12)
    for angle, col, row in ((-20, 3, 0), (20, 5, 1), (0, 0, 0)):
        cell = a.crop((round(col * cw), round(row * chh), round((col + 1) * cw), round((row + 1) * chh))).resize((round(cwid), round(ch)))
        layer = Image.new("RGBA", target.size, (0, 0, 0, 0))
        layer.alpha_composite(cell, (round(x + w / 2 - cwid / 2), round(y + h - ch - h * 0.02)))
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
    lines = wrap(s, f, w)
    lh = round(size * (1.607 if kind == "display" else 1.265))  # hhea của phông, như Unity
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


def button(dst, op, tex):
    nine(dst, UI[tex], (op["x"], op["y"], op["w"], op["h"]), (22, 22, 16, 20))
    text(dst, (op["x"], op["y"], op["w"], op["h"]), op["text"], op["font"], PAPER, True, "center", "middle",
         pad=(16, 16, 8, 14) if op["font"] >= 18 else (10, 10, 6, 10), name=op["op"])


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
            drum = UI["drum"].resize((size, size)).rotate(12)
            tint = Image.new("RGBA", drum.size, DONG + (0,))
            tint.putalpha(drum.getchannel("A").point(lambda a: int(a * 0.2)))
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
            dt.putalpha(disc.getchannel("A").point(lambda v: int(v * 0.28)))
            paste_clip(img, dt, box)
            drum = UI["drum"].resize((size, size)).rotate(12)
            tint = Image.new("RGBA", drum.size, DONG_DARK + (0,))
            a = float(op["extra"])
            tint.putalpha(drum.getchannel("A").point(lambda v: int(v * a)))
            img.alpha_composite(tint, (round(box[0]), round(box[1]))) if box[0] >= 0 and box[1] >= 0 else paste_clip(img, tint, box)
            c = UI["corner"].resize((230, 230), Image.LANCZOS)
            img.alpha_composite(c, (0, h - 230))
            img.alpha_composite(c.transpose(Image.FLIP_LEFT_RIGHT), (w - 230, h - 230))
        elif kind == "display":
            col = {"son": SON, "cham": CHAM}.get(op["extra"], SON)
            text(target, box, op["text"], op["font"], col, "display", "center", "middle", shadow=THAN, name="display")
        elif kind == "subtitle":
            text(target, box, op["text"], op["font"], CHAM, "bold", "center", "middle", name="subtitle")
        elif kind == "tagline":
            text(target, box, op["text"], op["font"], THAN, "body", "center", "top", name="tagline")
        elif kind == "note":
            text(target, box, op["text"], op["font"], SON if op["extra"] == "son" else CHAM, "body", "left", "middle", name="note")
        elif kind == "art":
            draw_art(target, box, op["extra"])
        elif kind == "table":
            img.paste(Image.new("RGBA", (w, h), (52, 94, 66, 255)))
        elif kind == "shade":
            img.alpha_composite(Image.new("RGBA", (w, h), THAN + (int(255 * 0.45),)))
        elif kind == "frame":
            nine(target, UI["frame"], box, (48, 48, 48, 48))
        elif kind == "banner":
            target.alpha_composite(UI["banner"].resize((round(box[2]), round(box[3]))), (round(box[0]), round(box[1])))
            inner = (box[0], box[1] + box[3] * 0.04, box[2], box[3] * 0.62)
            text(target, inner, op["text"], op["font"], HOE, "display", "center", "middle", shadow=THAN, name="banner")
        elif kind in ("button", "button_on", "cham", "button_off"):
            button(target, op, {"button": "button", "button_on": "button_cham", "cham": "button_cham", "button_off": "button_off"}[kind])
        elif kind == "cham_box":
            nine(target, UI["button_cham"], box, (22, 22, 16, 20))
        elif kind in ("caption", "caption_on"):
            text(target, box, op["text"], op["font"], PAPER if kind == "caption_on" else THAN, False, "center", "top", name="caption")
        elif kind == "label":
            text(target, box, op["text"], op["font"], THAN, False, "left", "top", name="label")
        elif kind == "label_mid":
            text(target, box, op["text"], op["font"], THAN, False, "left", "middle", name="label_mid")
        elif kind in ("big", "header"):
            text(target, box, op["text"], op["font"], THAN, True, "left", "middle", name=kind)
        elif kind == "big_center":
            text(target, box, op["text"], op["font"], THAN, True, "center", "middle", name=kind)
        elif kind == "big_right":
            text(target, box, op["text"], op["font"], THAN, True, "right", "middle", name=kind)
        elif kind == "title":
            text(target, box, op["text"], op["font"], SON if op["extra"] == "son" else CHAM, "display", "left", "middle", name="title")
        elif kind == "drum":
            d = UI["drum"].resize((round(box[2]), round(box[3])))
            col = SON if op["extra"] == "son" else CHAM
            tint = Image.new("RGBA", d.size, col + (0,))
            tint.putalpha(d.getchannel("A"))
            target.alpha_composite(tint, (round(box[0]), round(box[1])))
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
            cx = bar[0] + v * (bar[2] - 30)
            target.alpha_composite(UI["coin"].resize((30, 30)), (round(cx), round(bar[1] - 7)))
        elif kind == "bar":
            d = ImageDraw.Draw(target)
            d.rounded_rectangle([box[0], box[1], box[0] + box[2], box[1] + box[3]], 4, fill=(0, 0, 0, 46))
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
