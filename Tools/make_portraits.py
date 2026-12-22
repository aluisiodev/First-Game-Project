"""
Draws the portraits (pixel art) of the people who join the notebook call.
Draws at 80x60 and scales up 2x (160x120), without libraries: only zlib and struct.

Usage: python Tools/make_portraits.py
Output: Assets/AIBox/Textures/Portraits/<name>.png and <name>_talk.png (open mouth)
"""
import os
import struct
import zlib

W, H, SCALE = 80, 60, 2
FOLDER = os.path.join(os.path.dirname(__file__), "..", "Assets", "AIBox", "Textures", "Portraits")


def hex_color(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


class Canvas:
    def __init__(self, background):
        self.p = [[hex_color(background)] * W for _ in range(H)]

    def px(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.p[y][x] = hex_color(c) if isinstance(c, str) else c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c)

    def ellipse(self, cx, cy, rx, ry, c, only=None):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    if only is None or only(x, y):
                        self.px(x, y, c)

    def dither(self, x0, y0, x1, y1, c, phase=0):
        """Checkered shadow (dither), in the spirit of the game's palette."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if (x + y + phase) % 2 == 0:
                    self.px(x, y, c)

    def save(self, path):
        rows = b""
        for y in range(H * SCALE):
            row = bytearray([0])
            for x in range(W * SCALE):
                row += bytes(self.p[y // SCALE][x // SCALE])
            rows += bytes(row)

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n"
        png += chunk(b"IHDR", struct.pack(">IIBBBBB", W * SCALE, H * SCALE, 8, 2, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(rows, 9))
        png += chunk(b"IEND", b"")
        with open(path, "wb") as f:
            f.write(png)


def face(t, skin, shadow, cx=40, cy=29, rx=11, ry=13):
    """Neck, ears and face, with shadow on the left side and under the chin."""
    t.rect(cx - 4, cy + 9, cx + 4, cy + 18, shadow)
    t.ellipse(cx - rx, cy + 1, 2, 3, shadow)
    t.ellipse(cx + rx, cy + 1, 2, 3, skin)
    t.ellipse(cx, cy, rx, ry, skin)
    t.ellipse(cx, cy, rx, ry, shadow, only=lambda x, y: x < cx - rx + 3 or y > cy + ry - 3)


def eyes(t, cx, cy, iris, lashes="#1a1414", spread=5, closed=False):
    for side in (-1, 1):
        x = cx + side * spread
        if closed:
            t.rect(x - 2, cy, x + 1, cy, lashes)
            continue
        t.rect(x - 2, cy - 1, x + 1, cy, "#f2ece2")
        t.rect(x - 1 if side < 0 else x - 1, cy - 1, x, cy, iris)
        t.px(x - 1 if side < 0 else x, cy - 1, "#0b0808")
        t.rect(x - 2, cy - 2, x + 1, cy - 2, lashes)


def mouth(t, cx, y, color, open_mouth, width=3):
    if open_mouth:
        t.rect(cx - width + 1, y, cx + width - 1, y + 2, "#3a1210")
        t.rect(cx - width + 2, y + 2, cx + width - 2, y + 2, "#b04a4a")
        t.rect(cx - width + 1, y - 1, cx + width - 1, y - 1, color)
    else:
        t.rect(cx - width, y, cx + width, y, color)
        t.px(cx - width - 1, y - 1, color)


def kezia(talking):
    # Bright room with a plant and a picture; blue blouse; long brown hair with bangs; earrings.
    t = Canvas("#c9b8a6")
    t.rect(0, 0, 79, 4, "#b5a290")
    t.rect(58, 8, 74, 22, "#6f8b9b")                 # picture on the wall
    t.rect(60, 10, 72, 20, "#a9c4cf")
    t.rect(61, 15, 71, 20, "#7aa37a")
    for i, (x, y) in enumerate([(8, 30), (12, 26), (5, 25), (10, 21), (14, 31), (6, 34)]):
        t.ellipse(x, y, 4, 2, "#4f7a3a" if i % 2 else "#3d6330")   # plant leaves
    t.rect(6, 38, 14, 59, "#8a5a3a")                 # pot
    hair, hair_shade = "#4a2c1c", "#2f1b11"
    t.ellipse(40, 30, 16, 20, hair)                # back hair, down to the shoulders
    t.rect(24, 30, 56, 52, hair)
    t.dither(24, 34, 30, 52, hair_shade)
    t.ellipse(40, 62, 24, 12, "#3f6fb0")             # blouse
    t.dither(16, 52, 40, 59, "#2f5690", 1)
    t.rect(36, 47, 44, 50, "#d9a184")                # neckline
    face(t, "#e7b493", "#cf977a")
    t.ellipse(40, 18, 13, 7, hair)                 # bangs
    t.rect(28, 18, 52, 21, hair)
    t.dither(28, 14, 52, 21, hair_shade)
    t.rect(27, 20, 29, 40, hair)                   # strands in front of the ears
    t.rect(51, 20, 53, 40, hair)
    t.px(28, 33, "#e8c35a"); t.px(52, 33, "#e8c35a")  # earrings
    t.rect(33, 24, 36, 24, hair_shade); t.rect(44, 24, 47, 24, hair_shade)  # eyebrows
    eyes(t, 40, 27, "#5a3a22", spread=5)
    t.rect(40, 29, 40, 31, "#cf977a"); t.px(41, 32, "#cf977a")      # nose
    t.px(32, 31, "#e9a08f"); t.px(48, 31, "#e9a08f")              # cheeks
    mouth(t, 40, 35, "#b5555a", talking)
    return t


def federico(talking):
    # Dark dev bedroom: poster, purple LED light; green hoodie; curly hair; glasses and headset.
    t = Canvas("#2b2436")
    t.dither(0, 0, 79, 59, "#352c45")
    t.rect(4, 6, 18, 26, "#1b1824")                  # poster
    t.rect(6, 8, 16, 18, "#c8402e")
    t.rect(6, 20, 16, 24, "#e8b04a")
    t.rect(0, 0, 79, 1, "#8c5adb")                   # LED strip
    t.rect(62, 30, 79, 59, "#1b1824")                # gaming chair
    t.rect(64, 32, 77, 59, "#c8402e")
    t.ellipse(40, 63, 25, 13, "#3d6b45")             # hoodie
    t.dither(15, 52, 38, 59, "#2c5034", 1)
    t.rect(33, 50, 35, 59, "#d8d2c4"); t.rect(45, 50, 47, 59, "#d8d2c4")  # hood strings
    face(t, "#8a5a3c", "#70472e")
    hair, hair_shade = "#16110e", "#2a211b"
    t.ellipse(40, 17, 15, 9, hair)                    # curly hair
    for x in range(26, 55, 3):
        t.ellipse(x, 12 + (x % 2), 2, 2, hair)
    t.dither(27, 10, 53, 20, hair_shade)
    t.rect(26, 17, 28, 26, hair); t.rect(52, 17, 54, 26, hair)
    t.rect(32, 23, 36, 23, hair); t.rect(44, 23, 48, 23, hair)  # eyebrows
    eyes(t, 40, 27, "#2a1a10", spread=5)
    t.rect(31, 24, 38, 29, "#0e0e12"); t.rect(42, 24, 49, 29, "#0e0e12")  # glasses
    t.rect(32, 25, 37, 28, "#9fb3c7"); t.rect(43, 25, 48, 28, "#9fb3c7")
    t.rect(39, 25, 41, 25, "#0e0e12")
    eyes(t, 40, 27, "#2a1a10", spread=5)
    t.rect(40, 30, 41, 32, "#70472e")                # nose
    t.rect(36, 37, 44, 38, hair_shade)                     # goatee
    mouth(t, 40, 35, "#5a2f22", talking, width=4)
    t.rect(25, 15, 26, 33, "#222222")                   # headset
    t.rect(26, 12, 54, 13, "#222222")
    t.rect(54, 15, 55, 33, "#222222")
    t.rect(23, 26, 27, 34, "#3a3a44"); t.rect(53, 26, 57, 34, "#3a3a44")
    t.rect(28, 33, 34, 34, "#222222"); t.px(35, 34, "#c8402e")  # microphone
    return t


def ivo(talking):
    # Office: shelf with binders; dress shirt and tie; bald with gray sides; mustache.
    t = Canvas("#5b4a3c")
    for y in (8, 22, 36):
        t.rect(0, y + 11, 79, y + 12, "#3e3127")     # shelves
        for i, x in enumerate(range(2, 78, 5)):
            if (x // 5 + y) % 4 == 0:
                continue
            color = ["#7a2f2a", "#2f4a6b", "#8a7a4a", "#3d5a3a"][(i + y) % 4]
            t.rect(x, y + 2 + (i % 2), x + 3, y + 10, color)
    t.ellipse(40, 62, 26, 13, "#e9e6df")             # shirt
    t.dither(14, 52, 34, 59, "#c9c4b8", 1)
    t.rect(38, 48, 42, 59, "#8a1f22")                # tie
    t.rect(39, 48, 41, 50, "#5e1416")
    t.rect(34, 47, 37, 50, "#ffffff"); t.rect(43, 47, 46, 50, "#ffffff")  # collar
    face(t, "#d9a07c", "#bf8563", rx=12, ry=13)
    t.ellipse(40, 19, 12, 6, "#d9a07c")              # high forehead (bald)
    t.rect(27, 21, 29, 32, "#9a958c"); t.rect(51, 21, 53, 32, "#9a958c")  # gray sides
    t.dither(27, 21, 29, 32, "#c9c4b8")
    t.dither(51, 21, 53, 32, "#c9c4b8")
    t.rect(33, 20, 37, 20, "#bf8563")                # forehead wrinkle
    t.rect(32, 24, 36, 24, "#6b665f"); t.rect(44, 24, 48, 24, "#6b665f")  # eyebrows
    eyes(t, 40, 27, "#3a4a5a", spread=5)
    t.rect(33, 29, 35, 29, "#bf8563"); t.rect(45, 29, 47, 29, "#bf8563")  # bags under the eyes
    t.rect(40, 29, 41, 32, "#bf8563")
    t.rect(35, 33, 45, 34, "#7d776c")                # mustache
    t.px(34, 34, "#7d776c"); t.px(46, 34, "#7d776c")
    mouth(t, 40, 36, "#8a4a3a", talking, width=3)
    return t


if __name__ == "__main__":
    os.makedirs(FOLDER, exist_ok=True)
    for name, f in (("kezia", kezia), ("federico", federico), ("ivo", ivo)):
        f(False).save(os.path.join(FOLDER, name + ".png"))
        f(True).save(os.path.join(FOLDER, name + "_talk.png"))
        print("ok", name)
