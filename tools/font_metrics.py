"""Sinh src/DanGian.Presentation/FontMetrics.cs từ ba file phông trong Resources/DanGian/Fonts.

Bảng gồm bề rộng ký tự ASCII 32..126 (theo cỡ chữ) và hệ số chiều cao dòng (hhea: ascent - descent + lineGap),
để test bố cục trong UiLayout đo chữ đúng như phông game thật vẽ. Đổi phông thì chạy lại script này.

  python3 -I tools/font_metrics.py          # ghi lại file
  python3 -I tools/font_metrics.py --check  # báo lỗi nếu file đang có không khớp phông (tools/check.sh dùng)
"""
import math
import os
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
FONTS = os.path.join(ROOT, "unity", "Assets", "DanGian", "Resources", "DanGian", "Fonts")
OUT = os.path.join(ROOT, "src", "DanGian.Presentation", "FontMetrics.cs")
# Thứ tự khớp FontKind.Body / Bold / Display và FolkUi.FontNames.
FILES = [("Body", "Alegreya-Medium"), ("Bold", "Alegreya-Bold"), ("Display", "AlegreyaSC-Bold")]


def metrics(name):
    f = TTFont(os.path.join(FONTS, name + ".ttf"))
    upm = f["head"].unitsPerEm
    cmap = f.getBestCmap()
    hm = f["hmtx"]
    widths = [hm[cmap[c]][0] / upm for c in range(32, 127)]
    h = f["hhea"]
    line = (h.ascent - h.descent + h.lineGap) / upm
    return widths, math.ceil(line * 100) / 100


def render():
    lines = [
        "// Sinh tự động bởi tools/font_metrics.py từ phông trong Resources/DanGian/Fonts. Đừng sửa tay.",
        "namespace DanGian.Presentation",
        "{",
        "    public static partial class UiLayout",
        "    {",
        "        /// <summary>Tên file phông (không đuôi) theo thứ tự Body, Bold, Display.</summary>",
        "        public static readonly string[] FontFiles = { " + ", ".join('"' + n + '"' for _, n in FILES) + " };",
    ]
    for kind, name in FILES:
        w, line = metrics(name)
        lines.append(f"        private static readonly float[] W{kind} = {{ " + ", ".join(f"{x:.3f}f" for x in w) + " };")
        lines.append(f"        private const float Line{kind} = {line:.2f}f;")
    lines += ["    }", "}", ""]
    return "\n".join(lines)


def main():
    text = render()
    if "--check" in sys.argv:
        cur = open(OUT, encoding="utf-8").read() if os.path.exists(OUT) else ""
        if cur != text:
            sys.exit("FontMetrics.cs không khớp phông hiện có: chạy python3 -I tools/font_metrics.py")
        print("số đo phông: khớp")
        return
    open(OUT, "w", encoding="utf-8").write(text)
    print("đã ghi", OUT)


if __name__ == "__main__":
    main()
