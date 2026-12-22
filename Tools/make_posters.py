"""
Draws the posters, papers and sticky notes of the bedroom (pixel art), without libraries: only zlib and struct.
Each image is drawn small and scaled up 2x, like the portraits.

Usage: python Tools/make_posters.py
Output: Assets/AIBox/Textures/Posters/*.png
"""
import os
import struct
import zlib

SCALE = 2
FOLDER = os.path.join(os.path.dirname(__file__), "..", "Assets", "AIBox", "Textures", "Posters")

# 3x5 font (only the letters in use)
FONT = {
    "A": ["010", "101", "111", "101", "101"],
    "B": ["110", "101", "110", "101", "110"],
    "E": ["111", "100", "110", "100", "111"],
    "G": ["011", "100", "101", "101", "011"],
    "I": ["111", "010", "010", "010", "111"],
    "L": ["100", "100", "100", "100", "111"],
    "N": ["101", "111", "111", "111", "101"],
    "O": ["010", "101", "101", "101", "010"],
    "S": ["011", "100", "010", "001", "110"],
    "T": ["111", "010", "010", "010", "010"],
    "U": ["101", "101", "101", "101", "111"],
    "X": ["101", "101", "010", "101", "101"],
    "Z": ["111", "001", "010", "100", "111"],
    "2": ["110", "001", "010", "100", "111"],
    "9": ["111", "101", "111", "001", "111"],
    "8": ["111", "101", "111", "101", "111"],
    " ": ["000", "000", "000", "000", "000"],
}


def hex_color(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def blend(h, b, t):
    h, b = hex_color(h), hex_color(b)
    return tuple(int(h[i] + (b[i] - h[i]) * t) for i in range(3))


class Picture:
    def __init__(self, width, height, background):
        self.w, self.h = width, height
        self.p = [[hex_color(background)] * width for _ in range(height)]

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.p[y][x] = hex_color(c) if isinstance(c, str) else c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c)

    def circle(self, cx, cy, r, c):
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                    self.px(x, y, c)

    def text(self, x, y, s, c):
        for letter in s:
            g = FONT[letter]
            for j, row in enumerate(g):
                for i, b in enumerate(row):
                    if b == "1":
                        self.px(x + i, y + j, c)
            x += 4

    def save(self, name):
        os.makedirs(FOLDER, exist_ok=True)
        W, H = self.w * SCALE, self.h * SCALE
        rows = b""
        for y in range(H):
            row = bytearray([0])
            for x in range(W):
                row += bytes(self.p[y // SCALE][x // SCALE])
            rows += bytes(row)

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n"
        png += chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 2, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(rows, 9))
        png += chunk(b"IEND", b"")
        with open(os.path.join(FOLDER, name + ".png"), "wb") as f:
            f.write(png)


def poster_city():
    """City at night with the moon: blue, building silhouettes, lit windows."""
    t = Picture(48, 68, "#0b1020")
    for y in range(52):
        color = blend("#0b1020", "#2a3a6a", y / 52)
        t.rect(0, y, 47, y, color)
    t.circle(33, 13, 6, "#d9e2f0")
    t.circle(35, 12, 5, blend("#0b1020", "#2a3a6a", 12 / 52))  # crescent moon
    for x, y in ((6, 6), (14, 10), (24, 4), (42, 22), (9, 19), (20, 16)):
        t.px(x, y, "#9fb2d8")
    buildings = [(0, 30, 7), (8, 22, 6), (15, 34, 5), (21, 18, 8), (30, 28, 6), (37, 24, 5), (43, 32, 5)]
    for x0, top, building_width in buildings:
        t.rect(x0, top, x0 + building_width - 1, 51, "#060912")
        for yy in range(top + 2, 50, 3):
            for xx in range(x0 + 1, x0 + building_width - 1, 2):
                if (xx * 7 + yy * 3) % 5 == 0:
                    t.px(xx, yy, "#e8c46a")
    t.rect(0, 52, 47, 67, "#d8d2c2")
    t.text(4, 56, "NOITE AZUL", "#1b2440")
    t.rect(4, 63, 43, 63, "#8a8574")
    t.save("poster_city")


def poster_signal():
    """Striped sun over a grid: synth concert poster."""
    t = Picture(48, 68, "#1a0f24")
    for y in range(36):
        t.rect(0, y, 47, y, blend("#1a0f24", "#4a1f46", y / 36))
    for y in range(12, 34):
        for x in range(10, 38):
            if (x - 24) ** 2 + (y - 26) ** 2 <= 14 * 14 and not (y > 24 and (y - 24) % 3 == 0):
                t.px(x, y, blend("#f2c14e", "#e0525a", (y - 12) / 22))
    t.rect(0, 34, 47, 51, "#120a1a")
    for y in (35, 37, 40, 44, 49):
        t.rect(0, y, 47, y, "#7a2f7a")
    for i in range(-5, 6):
        for y in range(34, 52):
            x = int(24 + i * 3 + i * (y - 34) * 0.9)
            t.px(x, y, "#7a2f7a")
    t.rect(0, 52, 47, 67, "#0d0a10")
    t.text(14, 55, "SINAL", "#f2c14e")
    t.text(16, 62, "2 9 8", "#8a6a9a")
    t.save("poster_signal")


def paper(name, seed):
    """Printed sheet: header, gray text lines and a pen mark."""
    t = Picture(40, 54, "#e8e4d8")
    t.rect(3, 3, 20, 5, "#55524a")
    y = 9
    n = seed
    while y < 48:
        n = (n * 1103515245 + 12345) & 0x7FFFFFFF
        end = 30 + n % 6
        if n % 7 == 0:
            y += 2
            continue
        t.rect(3, y, end, y, "#a8a396")
        y += 3
    t.rect(26, 40 + seed % 5, 35, 40 + seed % 5, "#2a4a9a")
    t.save(name)


def postit():
    t = Picture(16, 16, "#e8d56a")
    t.rect(0, 0, 15, 1, "#d6c254")
    for y in (5, 8, 11):
        t.rect(2, y, 12 - (y % 3), y, "#3a3a8a")
    t.save("postit")


if __name__ == "__main__":
    poster_city()
    poster_signal()
    paper("paper_1", 3)
    paper("paper_2", 11)
    postit()
    print("ok:", os.path.abspath(FOLDER))
