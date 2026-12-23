"""Kiểm mọi ký tự trong chuỗi giao diện đều có trong cả ba phông game (Alegreya Medium/Bold, Alegreya SC Bold).

Phông thiếu ký tự thì Unity vẽ ô trống hoặc rơi về phông hệ thống (lỗi từng gặp với dấu ✓, error log #23).
Quét các chuỗi "..." trong mã Unity và trong src/DanGian.Presentation (UiLayout: nội dung Giới thiệu, nhãn nút).
Cách dùng: python3 -I tools/check_glyphs.py   (mã thoát khác 0 nếu thiếu)
"""
import glob
import os
import re
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
FONTS = ["Alegreya-Medium", "Alegreya-Bold", "AlegreyaSC-Bold"]
SOURCES = ["unity/Assets/DanGian/Scripts/**/*.cs", "src/DanGian.Presentation/*.cs", "src/DanGian.Cosmetics/*.cs"]
STRING = re.compile(r'"((?:[^"\\\n]|\\.)*)"')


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
    sys.exit(1 if missing else 0)


if __name__ == "__main__":
    main()
