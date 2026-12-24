"""Kiểm mọi ký tự trong chuỗi giao diện đều có trong cả ba phông game (Taviraj Medium/Bold, Charmonman Bold).

Phông thiếu ký tự thì Unity vẽ ô trống hoặc rơi về phông hệ thống (lỗi từng gặp với dấu ✓, error log #23).
Quét các chuỗi "..." trong mã Unity và trong src/DanGian.Presentation (UiLayout: nội dung Giới thiệu, nhãn nút).
Kiểm thêm file .meta của từng phông (lỗi #40): tên phông ghi trong fontNames phải đúng tên trong file, và GUID không được
từng thuộc về một file khác trong lịch sử git. Thay file phông mà giữ .meta cũ thì Unity dùng bảng ký tự cũ đã lưu
(chữ hiện sai: "Về menu" thành "Vd menu", "Bạn" thành "Cạn").
Cách dùng: python3 -I tools/check_glyphs.py   (mã thoát khác 0 nếu thiếu)
"""
import glob
import os
import re
import subprocess
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
FONTS = ["Taviraj-Medium", "Taviraj-Bold", "Charmonman-Bold"]
SOURCES = ["unity/Assets/DanGian/Scripts/**/*.cs", "src/DanGian.Presentation/*.cs", "src/DanGian.Cosmetics/*.cs"]
STRING = re.compile(r'"((?:[^"\\\n]|\\.)*)"')


def meta_problems():
    """Lỗi ở .meta của phông: fontNames sai tên, hoặc GUID từng là của một file khác trong lịch sử git."""
    probs = []
    folder = "unity/Assets/DanGian/Resources/DanGian/Fonts"
    for f in FONTS:
        ttf = os.path.join(ROOT, folder, f + ".ttf")
        meta = open(ttf + ".meta", encoding="utf-8").read()
        full = TTFont(ttf)["name"].getDebugName(4)
        m = re.search(r"fontNames:\n  - (.*)", meta)
        if not m or m.group(1).strip() != full:
            probs.append(f"{f}.ttf.meta: fontNames là '{m.group(1) if m else ''}', phải là '{full}'")
        guid = re.search(r"guid: ([0-9a-f]{32})", meta).group(1)
        try:
            log = subprocess.run(["git", "-C", ROOT, "log", "--all", "-p", "-G", guid, "--format=", "--", "*.meta"],
                                 capture_output=True, text=True, timeout=60).stdout
        except (OSError, subprocess.SubprocessError):
            continue
        owners = set(re.findall(r"^\+\+\+ b/(.*)\.meta$", log, re.M)) | set(re.findall(r"^--- a/(.*)\.meta$", log, re.M))
        others = {o for o in owners if os.path.basename(o) != f + ".ttf"}
        if others:
            probs.append(f"{f}.ttf.meta: GUID {guid} từng là của {', '.join(sorted(others))}; tạo GUID mới")
    return probs


def main():
    cmaps = {}
    for f in FONTS:
        cmaps[f] = set(TTFont(os.path.join(ROOT, "unity/Assets/DanGian/Resources/DanGian/Fonts", f + ".ttf")).getBestCmap())
    missing = {}
    files = [p for pat in SOURCES for p in glob.glob(os.path.join(ROOT, pat), recursive=True)]
    for path in files:
        for no, line in enumerate(open(path, encoding="utf-8"), 1):
            stripped = line.strip()
            if stripped.startswith("//") or stripped.startswith("///"):
                continue
            for m in STRING.finditer(line):
                for ch in m.group(1):
                    if ord(ch) < 32:
                        continue
                    for f, cmap in cmaps.items():
                        if ord(ch) not in cmap:
                            missing.setdefault((ch, f), f"{os.path.relpath(path, ROOT)}:{no}")
    for (ch, f), where in sorted(missing.items()):
        print(f"thiếu '{ch}' (U+{ord(ch):04X}) trong {f}, ví dụ ở {where}")
    print(f"đã quét {len(files)} file, {'THIẾU ' + str(len(missing)) + ' ký tự' if missing else 'đủ ký tự'}")
    probs = meta_problems()
    for p in probs:
        print("lỗi phông: " + p)
    print("file .meta của phông: " + ("lỗi " + str(len(probs)) if probs else "đúng tên, GUID riêng"))
    sys.exit(1 if missing or probs else 0)


if __name__ == "__main__":
    main()
