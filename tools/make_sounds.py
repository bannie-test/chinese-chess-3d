#!/usr/bin/env python3
"""Tổng hợp tiếng quân cờ gỗ, trống và chiêng cho Cờ tướng (cần numpy). Chạy: python3 tools/make_sounds.py
Mọi âm thanh được dựng từ các dao động tắt dần và nhiễu, không lấy mẫu từ trò chơi nào khác."""
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "audio")
rng = np.random.default_rng(7)


def blank(sec):
    return np.zeros(int(SR * sec))


def add(buf, sound, at=0.0, gain=1.0):
    i = int(at * SR)
    n = min(len(sound), len(buf) - i)
    buf[i:i + n] += sound[:n] * gain


def modes(sec, parts):
    """parts: (tần số, độ to, thời gian tắt)"""
    t = np.arange(int(SR * sec)) / SR
    return sum(a * np.sin(2 * np.pi * f * t + 0.3) * np.exp(-t / d) for f, a, d in parts)


def noise(sec, low, high, decay):
    n = int(SR * sec)
    spec = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / SR)
    spec *= 1 / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4)
    x = np.fft.irfft(spec, n)
    return x / np.abs(x).max() * np.exp(-np.arange(n) / SR / decay)


def wood(pitch=1.0, body=1.0, bright=1.0):
    """Quân gỗ dằn xuống bàn gỗ: tiếng chạm, thân quân, mặt bàn."""
    x = modes(0.3, [(560 * pitch, .9, .026), (1130 * pitch, .6 * bright, .016), (1890 * pitch, .38 * bright, .010),
                    (3150 * pitch, .2 * bright, .006), (212 * pitch, .8 * body, .048), (118 * pitch, .75 * body, .065)])
    add(x, noise(.03, 900, 6500, .0035), 0, .7 * bright)
    return x


def drum(pitch=1.0, sec=.7):
    t = np.arange(int(SR * sec)) / SR
    f = 88 * pitch * (1 + .7 * np.exp(-t / .03))
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .19)
    x += .35 * np.sin(2 * np.pi * np.cumsum(f * 1.6) / SR) * np.exp(-t / .09)
    add(x, noise(.05, 300, 2600, .010), 0, .5)
    return x


def gong(base=310, sec=1.5, decay=.5):
    ratios = [1, 1.48, 1.99, 2.43, 2.91, 3.62, 4.27, 5.4]
    return modes(sec, [(base * r, .5 / (i + 1) ** .7, decay / (1 + i * .3)) for i, r in enumerate(ratios)])


def pluck(freq, sec=.7):
    """Dây gảy kiểu đàn tranh."""
    return modes(sec, [(freq * k * (1 + .0006 * k * k), .8 / k, .32 / k ** .7) for k in range(1, 8)])


def whoosh(sec):
    n = int(SR * sec)
    return noise(sec, 500, 3500, 9) * np.sin(np.linspace(0, np.pi, n)) ** 2


def save(name, x, peak=.9):
    room = np.copy(x)
    for delay, gain in ((.013, .16), (.023, .11), (.037, .07)):  # tiếng dội gần của mặt bàn
        d = int(delay * SR)
        room[d:] += x[:-d] * gain
    room = np.tanh(room / np.abs(room).max() * 1.25)
    room *= peak / np.abs(room).max()
    fade = min(len(room), int(.02 * SR))
    room[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((room * 32767).astype("<i2").tobytes())


# Nhấc quân: chạm nhẹ, cao.
x = blank(.12); add(x, wood(1.7, .15, .8)); save("PiecePick", x, .5)
# Đặt quân: một tiếng "cộp" chắc, nảy rất khẽ.
x = blank(.34); add(x, wood()); add(x, wood(1.12, .3, .6), .052, .2); save("PieceMove", x, .85)
# Ăn quân: vút tới (0,17 giây), hai quân đập nhau, rồi dằn mạnh xuống bàn.
HIT = .17
x = blank(.75); add(x, whoosh(HIT), 0, .22); add(x, wood(1.45, .4, 1.7), HIT, .9); add(x, wood(.86, 1.7, 1.2), HIT + .03, 1.3)
add(x, drum(1.25, .4), HIT + .03, .55); add(x, wood(1.6, .1, .8), HIT + .15, .22); add(x, wood(1.75, .1, .7), HIT + .22, .12); save("PieceCapture", x, .97)
# Quân mình bị ăn: cú đập trầm, đục, kèm hai nốt đi xuống.
x = blank(.95); add(x, whoosh(HIT), 0, .22); add(x, wood(.68, 1.9, .55), HIT, 1.2); add(x, drum(.85, .55), HIT, .9)
add(x, pluck(293.7), HIT + .1, .26); add(x, pluck(220), HIT + .24, .3); save("PieceCaptured", x, .97)
# Chiếu tướng: hai tiếng trống dồn và chiêng; bị chiếu thì trầm và gấp hơn.
x = blank(1.3); add(x, drum(1.3), 0, .8); add(x, drum(1.3), .13, 1); add(x, gong(392, 1.1, .34), .13, .55); save("CheckGiven", x)
x = blank(1.3); [add(x, drum(.95), k * .11, .7 + k * .15) for k in range(3)]; add(x, gong(247, 1.0, .36), .22, .6); save("CheckReceived", x)
# Vào ván: ba tiếng trống khai cuộc.
x = blank(1.2); [add(x, drum(1.1), at, g) for at, g in ((0, .7), (.2, .7), (.4, 1))]; save("GameStart", x, .8)
# Hết ván: ngũ cung đi lên / đi xuống.
x = blank(2.4); [add(x, pluck(f, 1.2), i * .13, .7) for i, f in enumerate((293.7, 349.2, 392, 440, 523.3, 587.3))]
[add(x, drum(1.15), at, .8) for at in (0, .39, .65)]; add(x, gong(392, 1.6, .5), .65, .5); save("GameWin", x)
x = blank(2); [add(x, pluck(f, 1.2), i * .22, .7) for i, f in enumerate((440, 392, 349.2, 293.7))]; add(x, gong(147, 1.3, .5), .66, .6); save("GameLose", x, .8)
