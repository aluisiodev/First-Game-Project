"""
Gera os pôsteres, papéis e post-its do quarto (pixel art), sem bibliotecas: só zlib e struct.
Cada imagem é desenhada pequena e ampliada 2x, como os retratos.

Uso: python Ferramentas/gerar_posteres.py
Saída: Assets/AIBox/Texturas/Posteres/*.png
"""
import os
import struct
import zlib

ESCALA = 2
PASTA = os.path.join(os.path.dirname(__file__), "..", "Assets", "AIBox", "Texturas", "Posteres")

# Fonte 3x5 (só as letras usadas)
FONTE = {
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


def hexcor(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def mistura(a, b, t):
    a, b = hexcor(a), hexcor(b)
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


class Imagem:
    def __init__(self, largura, altura, fundo):
        self.l, self.a = largura, altura
        self.p = [[hexcor(fundo)] * largura for _ in range(altura)]

    def px(self, x, y, c):
        if 0 <= x < self.l and 0 <= y < self.a:
            self.p[y][x] = hexcor(c) if isinstance(c, str) else c

    def ret(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c)

    def circulo(self, cx, cy, r, c):
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                    self.px(x, y, c)

    def texto(self, x, y, s, c):
        for letra in s:
            g = FONTE[letra]
            for j, linha in enumerate(g):
                for i, b in enumerate(linha):
                    if b == "1":
                        self.px(x + i, y + j, c)
            x += 4

    def salvar(self, nome):
        os.makedirs(PASTA, exist_ok=True)
        L, A = self.l * ESCALA, self.a * ESCALA
        linhas = b""
        for y in range(A):
            linha = bytearray([0])
            for x in range(L):
                linha += bytes(self.p[y // ESCALA][x // ESCALA])
            linhas += bytes(linha)

        def bloco(tipo, dados):
            return struct.pack(">I", len(dados)) + tipo + dados + struct.pack(">I", zlib.crc32(tipo + dados) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n"
        png += bloco(b"IHDR", struct.pack(">IIBBBBB", L, A, 8, 2, 0, 0, 0))
        png += bloco(b"IDAT", zlib.compress(linhas, 9))
        png += bloco(b"IEND", b"")
        with open(os.path.join(PASTA, nome + ".png"), "wb") as f:
            f.write(png)


def poster_cidade():
    """Cidade à noite com a lua: azul, prédios recortados, janelas acesas."""
    t = Imagem(48, 68, "#0b1020")
    for y in range(52):
        cor = mistura("#0b1020", "#2a3a6a", y / 52)
        t.ret(0, y, 47, y, cor)
    t.circulo(33, 13, 6, "#d9e2f0")
    t.circulo(35, 12, 5, mistura("#0b1020", "#2a3a6a", 12 / 52))  # lua crescente
    for x, y in ((6, 6), (14, 10), (24, 4), (42, 22), (9, 19), (20, 16)):
        t.px(x, y, "#9fb2d8")
    predios = [(0, 30, 7), (8, 22, 6), (15, 34, 5), (21, 18, 8), (30, 28, 6), (37, 24, 5), (43, 32, 5)]
    for x0, topo, larg in predios:
        t.ret(x0, topo, x0 + larg - 1, 51, "#060912")
        for yy in range(topo + 2, 50, 3):
            for xx in range(x0 + 1, x0 + larg - 1, 2):
                if (xx * 7 + yy * 3) % 5 == 0:
                    t.px(xx, yy, "#e8c46a")
    t.ret(0, 52, 47, 67, "#d8d2c2")
    t.texto(4, 56, "NOITE AZUL", "#1b2440")
    t.ret(4, 63, 43, 63, "#8a8574")
    t.salvar("poster_cidade")


def poster_sinal():
    """Sol listrado sobre uma grade: pôster de show de synth."""
    t = Imagem(48, 68, "#1a0f24")
    for y in range(36):
        t.ret(0, y, 47, y, mistura("#1a0f24", "#4a1f46", y / 36))
    for y in range(12, 34):
        for x in range(10, 38):
            if (x - 24) ** 2 + (y - 26) ** 2 <= 14 * 14 and not (y > 24 and (y - 24) % 3 == 0):
                t.px(x, y, mistura("#f2c14e", "#e0525a", (y - 12) / 22))
    t.ret(0, 34, 47, 51, "#120a1a")
    for y in (35, 37, 40, 44, 49):
        t.ret(0, y, 47, y, "#7a2f7a")
    for i in range(-5, 6):
        for y in range(34, 52):
            x = int(24 + i * 3 + i * (y - 34) * 0.9)
            t.px(x, y, "#7a2f7a")
    t.ret(0, 52, 47, 67, "#0d0a10")
    t.texto(14, 55, "SINAL", "#f2c14e")
    t.texto(16, 62, "2 9 8", "#8a6a9a")
    t.salvar("poster_sinal")


def papel(nome, semente):
    """Folha impressa: cabeçalho, linhas de texto cinzas e uma marca de caneta."""
    t = Imagem(40, 54, "#e8e4d8")
    t.ret(3, 3, 20, 5, "#55524a")
    y = 9
    n = semente
    while y < 48:
        n = (n * 1103515245 + 12345) & 0x7FFFFFFF
        fim = 30 + n % 6
        if n % 7 == 0:
            y += 2
            continue
        t.ret(3, y, fim, y, "#a8a396")
        y += 3
    t.ret(26, 40 + semente % 5, 35, 40 + semente % 5, "#2a4a9a")
    t.salvar(nome)


def postit():
    t = Imagem(16, 16, "#e8d56a")
    t.ret(0, 0, 15, 1, "#d6c254")
    for y in (5, 8, 11):
        t.ret(2, y, 12 - (y % 3), y, "#3a3a8a")
    t.salvar("postit")


if __name__ == "__main__":
    poster_cidade()
    poster_sinal()
    papel("papel_1", 3)
    papel("papel_2", 11)
    postit()
    print("ok:", os.path.abspath(PASTA))
