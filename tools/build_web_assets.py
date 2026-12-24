#!/usr/bin/env python3
"""Sinh ảnh cho bản web (web/DanGian.Web/wwwroot/art) ở độ phân giải cao, không nén cho nhẹ như bản điện thoại.

Cách dùng:
    python3 -I tools/build_web_assets.py [--cotuong-src DIR] [--tamcuc-src DIR] [--only ui,folk,scene,cotuong,tamcuc]

- ui:      mọi ảnh vẽ bằng SVG của tools/build_dongho_art.py (nút, khung, giấy điệp, biểu tượng, câu đối, cành đào/mai,
           bình hoa, dấu son, ô thoại, nét mặt, lá bùa, quân úp, dấu trên bàn cờ), vẽ lại ở cỡ x3 (PNG không mất dữ liệu).
- folk:    mặt trống đồng, đĩa đồng, hoa sen góc của tools/build_folk_ui.py ở cỡ x2.
- scene:   chiếu hoa và sàn gỗ của tools/build_tamcuc_scene.py ở cỡ x2.
- cotuong: 13 bộ quân + bàn. --cotuong-src là thư mục có <khoá bộ>/ chứa 14 file quân + board (svg, webp, png),
           như tools/build_cotuong_skin.py. Quân 512 điểm ảnh mỗi ô (bản điện thoại 256), bàn 2000 x 2200 (bản điện thoại 1000 x 1100).
           Không có thư mục nguồn thì chép ảnh của bản Unity.
- tamcuc:  21 bộ bài. --tamcuc-src là thư mục tải từ trang thiết kế "Bộ bài Tam Cúc" (project/BanChoi.dc.html + các blob):
           giữ nguyên cỡ ảnh gốc 2112 x 2070 (8 x 2 ô, mỗi ô 264 x 1035, có alpha), không thu nhỏ; WebP chất lượng 95 (không mất dữ liệu thì 100 MB).
           Không có thì chép ảnh của bản Unity (1408 x 1380, ghép mặt nạ góc bo).

Ảnh nào của bản web cũng có cùng tỉ lệ và cùng vị trí ô với bản Unity, nên bố cục (UiLayout) dùng chung.
"""
import argparse
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
ROOT = os.path.abspath(os.path.join(HERE, ".."))
RES = os.path.join(ROOT, "unity", "Assets", "DanGian", "Resources", "DanGian")
OUT = os.path.join(ROOT, "web", "DanGian.Web", "wwwroot", "art")

from PIL import Image  # noqa: E402

UI_SCALE = 3
TAMCUC_IDS = {'goc': 'goc', 'sonmai': 'son_mai', 'dongho': 'dong_ho', 'hangtrong': 'hang_trong', 'kimhoang': 'kim_hoang',
              'langsinh': 'lang_sinh', 'tranhlua': 'tranh_lua', 'tranhkinh': 'tranh_kinh', 'thuymac': 'thuy_mac', 'ukiyoe': 'ukiyoe',
              'minhwa': 'minhwa', 'madhubani': 'madhubani', 'batu': 'ba_tu', 'kinhmau': 'kinh_mau', 'antuong': 'an_tuong',
              'diemhoa': 'diem_hoa', 'artnouveau': 'art_nouveau', 'lapthe': 'lap_the', 'destijl': 'de_stijl', 'popart': 'pop_art',
              'phang': 'phang'}


def out(*parts):
    p = os.path.join(OUT, *parts)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    return p


def report(path, im):
    print(os.path.relpath(path, ROOT), im.size, os.path.getsize(path) // 1024, "KB")


def build_ui():
    import build_dongho_art as b
    work = tempfile.mkdtemp(prefix="webui_")
    args, outs = [], []
    for (folder, name), (w, h, text) in b.jobs().items():
        sub = "ui" if folder == b.UI else "folk" if folder == b.FOLK else "bua"
        src = os.path.join(work, name + ".svg")
        png = os.path.join(work, name + ".png")
        open(src, "w", encoding="utf-8").write(text)
        args += [png, str(w * UI_SCALE), str(h * UI_SCALE), src]
        outs.append((png, sub, name))
    subprocess.run(["node", os.path.join(HERE, "render_svg.js")] + args, check=True)
    for png, sub, name in outs:
        im = Image.open(png)
        if name == "paper":
            im = im.convert("RGB")
        path = out(sub, name + ".png")
        im.save(path, "PNG", optimize=True)
        report(path, im)
    shutil.rmtree(work)


def build_folk():
    import build_folk_ui as f
    for name, im in (("drum", f.drum(2048)), ("disc", f.disc(1024)), ("corner", f.corner(640))):
        path = out("ui", name + ".png")
        im.save(path, "PNG", optimize=True)
        report(path, im)


def build_scene():
    import build_tamcuc_scene as s
    for name, im in (("mat", s.mat(2048)), ("floor", s.floor(1024))):
        path = out("scene", name + ".png")
        im.convert("RGB").save(path, "PNG", optimize=True)
        report(path, im)


def build_cotuong_from(src):
    import build_cotuong_skin as c
    c.CELL = 512
    bw, bh = 2000, 2200
    keys = [k for k in sorted(os.listdir(os.path.join(RES, "CoTuong", "Skins"))) if not k.endswith(".meta")]

    for key in keys:
        folder = os.path.join(src, key) if src else None
        dst = out("cotuong", key, "x")
        dst = os.path.dirname(dst)
        if not folder or not os.path.isdir(folder):
            # Không có nguồn: dùng ảnh của bản Unity.
            for n, ext in (("pieces", "png"), ("board", "jpg"), ("thumb", "png")):
                shutil.copyfile(os.path.join(RES, "CoTuong", "Skins", key, n + ".bytes"), os.path.join(dst, n + "." + ext))
            print("cotuong", key, "(chép bản Unity)")
            continue
        atlas = Image.new("RGBA", (c.CELL * 7, c.CELL * 2), (0, 0, 0, 0))
        for row, side in enumerate(c.SIDES):
            for col, t in enumerate(c.TYPES):
                atlas.alpha_composite(c.face(c.load(c.find(folder, t + "_" + side), (1400, 1400))), (col * c.CELL, row * c.CELL))
        p = os.path.join(dst, "pieces.png")
        atlas.save(p, "PNG", optimize=True)
        report(p, atlas)
        board = c.load(c.find(folder, "board"), (bw, bh)).resize((bw, bh), Image.LANCZOS)
        flat = Image.new("RGB", board.size, (40, 30, 20))
        flat.paste(board, mask=board.split()[3])
        p = os.path.join(dst, "board.webp")
        flat.save(p, "WEBP", quality=96, method=6)
        report(p, flat)
        # Ảnh bộ sưu tập: như bản Unity (góc bàn + hai Tướng), cỡ x2.
        thumb = flat.resize((400, 440), Image.LANCZOS).convert("RGBA")
        g_red = atlas.crop((0, 0, c.CELL, c.CELL)).resize((220, 220), Image.LANCZOS)
        g_black = atlas.crop((0, c.CELL, c.CELL, c.CELL * 2)).resize((220, 220), Image.LANCZOS)
        thumb.alpha_composite(g_black, (20, 20))
        thumb.alpha_composite(g_red, (160, 200))
        p = os.path.join(dst, "thumb.png")
        thumb.save(p, "PNG", optimize=True)
        report(p, thumb)


def build_tamcuc(src):
    skins = os.path.join(RES, "TamCuc", "Skins")
    if not src:
        mask = Image.open(os.path.join(skins, "mask.bytes")).getchannel("A")
        for key in TAMCUC_IDS.values():
            im = Image.open(os.path.join(skins, key + ".bytes")).convert("RGBA")
            im.putalpha(mask)
            p = out("tamcuc", key + ".png")
            im.save(p, "PNG", optimize=True)
            report(p, im)
        shutil.copyfile(os.path.join(skins, "covers.bytes"), out("tamcuc", "covers.jpg"))
        return
    html = open(os.path.join(src, "project", "BanChoi.dc.html"), encoding="utf-8").read()
    pairs = re.findall(r'\.k-([a-z]+) \.q\{background-image:url\(/_blob/([0-9a-f]+)\)', html)
    assert len(pairs) == 21, len(pairs)
    for key, blob in pairs:
        im = Image.open(os.path.join(src, blob + ".zip")).convert("RGBA")
        assert im.size[0] % 8 == 0 and im.size[1] % 2 == 0, im.size
        p = out("tamcuc", TAMCUC_IDS[key] + ".webp")
        im.save(p, "WEBP", quality=95, alpha_quality=100, method=6)
        report(p, im)
    cover = Image.open(os.path.join(src, "99fbe9c41fbbba7738643fe68598dc76.zip")).convert("RGBA")
    bg = Image.new("RGBA", cover.size, (23, 53, 47, 255))
    bg.alpha_composite(cover)
    p = out("tamcuc", "covers.webp")
    bg.convert("RGB").save(p, "WEBP", quality=96, method=6)
    report(p, bg)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--cotuong-src")
    ap.add_argument("--tamcuc-src")
    ap.add_argument("--only", default="ui,folk,scene,cotuong,tamcuc")
    a = ap.parse_args()
    parts = a.only.split(",")
    if "ui" in parts: build_ui()
    if "folk" in parts: build_folk()
    if "scene" in parts: build_scene()
    if "cotuong" in parts: build_cotuong_from(a.cotuong_src)
    if "tamcuc" in parts: build_tamcuc(a.tamcuc_src)


if __name__ == "__main__":
    main()
