"""
Gera os retratos (pixel art) das pessoas que entram na chamada do notebook.
Desenha em 80x60 e amplia 2x (160x120), sem bibliotecas: só zlib e struct.

Uso: python Ferramentas/gerar_retratos.py
Saída: Assets/AIBox/Texturas/Retratos/<nome>.png e <nome>_fala.png (boca aberta)
"""
import os
import struct
import zlib

L, A, ESCALA = 80, 60, 2
PASTA = os.path.join(os.path.dirname(__file__), "..", "Assets", "AIBox", "Texturas", "Retratos")


def hexcor(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


class Tela:
    def __init__(self, fundo):
        self.p = [[hexcor(fundo)] * L for _ in range(A)]

    def px(self, x, y, c):
        if 0 <= x < L and 0 <= y < A:
            self.p[y][x] = hexcor(c) if isinstance(c, str) else c

    def ret(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c)

    def elipse(self, cx, cy, rx, ry, c, so=None):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    if so is None or so(x, y):
                        self.px(x, y, c)

    def pontilhado(self, x0, y0, x1, y1, c, fase=0):
        """Sombra em xadrez (dither), no espírito da paleta do jogo."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if (x + y + fase) % 2 == 0:
                    self.px(x, y, c)

    def salvar(self, caminho):
        linhas = b""
        for y in range(A * ESCALA):
            linha = bytearray([0])
            for x in range(L * ESCALA):
                linha += bytes(self.p[y // ESCALA][x // ESCALA])
            linhas += bytes(linha)

        def bloco(tipo, dados):
            return struct.pack(">I", len(dados)) + tipo + dados + struct.pack(">I", zlib.crc32(tipo + dados) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n"
        png += bloco(b"IHDR", struct.pack(">IIBBBBB", L * ESCALA, A * ESCALA, 8, 2, 0, 0, 0))
        png += bloco(b"IDAT", zlib.compress(linhas, 9))
        png += bloco(b"IEND", b"")
        with open(caminho, "wb") as f:
            f.write(png)


def rosto(t, pele, sombra, cx=40, cy=29, rx=11, ry=13):
    """Pescoço, orelhas e rosto, com sombra no lado esquerdo e embaixo do queixo."""
    t.ret(cx - 4, cy + 9, cx + 4, cy + 18, sombra)
    t.elipse(cx - rx, cy + 1, 2, 3, sombra)
    t.elipse(cx + rx, cy + 1, 2, 3, pele)
    t.elipse(cx, cy, rx, ry, pele)
    t.elipse(cx, cy, rx, ry, sombra, so=lambda x, y: x < cx - rx + 3 or y > cy + ry - 3)


def olhos(t, cx, cy, iris, cilios="#1a1414", afastar=5, fechados=False):
    for lado in (-1, 1):
        x = cx + lado * afastar
        if fechados:
            t.ret(x - 2, cy, x + 1, cy, cilios)
            continue
        t.ret(x - 2, cy - 1, x + 1, cy, "#f2ece2")
        t.ret(x - 1 if lado < 0 else x - 1, cy - 1, x, cy, iris)
        t.px(x - 1 if lado < 0 else x, cy - 1, "#0b0808")
        t.ret(x - 2, cy - 2, x + 1, cy - 2, cilios)


def boca(t, cx, y, cor, aberta, largura=3):
    if aberta:
        t.ret(cx - largura + 1, y, cx + largura - 1, y + 2, "#3a1210")
        t.ret(cx - largura + 2, y + 2, cx + largura - 2, y + 2, "#b04a4a")
        t.ret(cx - largura + 1, y - 1, cx + largura - 1, y - 1, cor)
    else:
        t.ret(cx - largura, y, cx + largura, y, cor)
        t.px(cx - largura - 1, y - 1, cor)


def marina(fala):
    # Sala clara com planta e quadro; blusa azul; cabelo castanho comprido com franja; brincos.
    t = Tela("#c9b8a6")
    t.ret(0, 0, 79, 4, "#b5a290")
    t.ret(58, 8, 74, 22, "#6f8b9b")                 # quadro na parede
    t.ret(60, 10, 72, 20, "#a9c4cf")
    t.ret(61, 15, 71, 20, "#7aa37a")
    for i, (x, y) in enumerate([(8, 30), (12, 26), (5, 25), (10, 21), (14, 31), (6, 34)]):
        t.elipse(x, y, 4, 2, "#4f7a3a" if i % 2 else "#3d6330")   # folhas da planta
    t.ret(6, 38, 14, 59, "#8a5a3a")                 # vaso
    cabelo, cabelo2 = "#4a2c1c", "#2f1b11"
    t.elipse(40, 30, 16, 20, cabelo)                # cabelo de trás, até os ombros
    t.ret(24, 30, 56, 52, cabelo)
    t.pontilhado(24, 34, 30, 52, cabelo2)
    t.elipse(40, 62, 24, 12, "#3f6fb0")             # blusa
    t.pontilhado(16, 52, 40, 59, "#2f5690", 1)
    t.ret(36, 47, 44, 50, "#d9a184")                # colo
    rosto(t, "#e7b493", "#cf977a")
    t.elipse(40, 18, 13, 7, cabelo)                 # franja
    t.ret(28, 18, 52, 21, cabelo)
    t.pontilhado(28, 14, 52, 21, cabelo2)
    t.ret(27, 20, 29, 40, cabelo)                   # mechas na frente das orelhas
    t.ret(51, 20, 53, 40, cabelo)
    t.px(28, 33, "#e8c35a"); t.px(52, 33, "#e8c35a")  # brincos
    t.ret(33, 24, 36, 24, cabelo2); t.ret(44, 24, 47, 24, cabelo2)  # sobrancelhas
    olhos(t, 40, 27, "#5a3a22", afastar=5)
    t.ret(40, 29, 40, 31, "#cf977a"); t.px(41, 32, "#cf977a")      # nariz
    t.px(32, 31, "#e9a08f"); t.px(48, 31, "#e9a08f")              # bochechas
    boca(t, 40, 35, "#b5555a", fala)
    return t


def diego(fala):
    # Quarto escuro de dev: pôster, luz de LED roxa; moletom verde; cabelo crespo; óculos e headset.
    t = Tela("#2b2436")
    t.pontilhado(0, 0, 79, 59, "#352c45")
    t.ret(4, 6, 18, 26, "#1b1824")                  # pôster
    t.ret(6, 8, 16, 18, "#c8402e")
    t.ret(6, 20, 16, 24, "#e8b04a")
    t.ret(0, 0, 79, 1, "#8c5adb")                   # fita de LED
    t.ret(62, 30, 79, 59, "#1b1824")                # cadeira gamer
    t.ret(64, 32, 77, 59, "#c8402e")
    t.elipse(40, 63, 25, 13, "#3d6b45")             # moletom
    t.pontilhado(15, 52, 38, 59, "#2c5034", 1)
    t.ret(33, 50, 35, 59, "#d8d2c4"); t.ret(45, 50, 47, 59, "#d8d2c4")  # cordões do capuz
    rosto(t, "#8a5a3c", "#70472e")
    cab, cab2 = "#16110e", "#2a211b"
    t.elipse(40, 17, 15, 9, cab)                    # cabelo crespo
    for x in range(26, 55, 3):
        t.elipse(x, 12 + (x % 2), 2, 2, cab)
    t.pontilhado(27, 10, 53, 20, cab2)
    t.ret(26, 17, 28, 26, cab); t.ret(52, 17, 54, 26, cab)
    t.ret(32, 23, 36, 23, cab); t.ret(44, 23, 48, 23, cab)  # sobrancelhas
    olhos(t, 40, 27, "#2a1a10", afastar=5)
    t.ret(31, 24, 38, 29, "#0e0e12"); t.ret(42, 24, 49, 29, "#0e0e12")  # óculos
    t.ret(32, 25, 37, 28, "#9fb3c7"); t.ret(43, 25, 48, 28, "#9fb3c7")
    t.ret(39, 25, 41, 25, "#0e0e12")
    olhos(t, 40, 27, "#2a1a10", afastar=5)
    t.ret(40, 30, 41, 32, "#70472e")                # nariz
    t.ret(36, 37, 44, 38, cab2)                     # barbinha
    boca(t, 40, 35, "#5a2f22", fala, largura=4)
    t.ret(25, 15, 26, 33, "#222222")                   # headset
    t.ret(26, 12, 54, 13, "#222222")
    t.ret(54, 15, 55, 33, "#222222")
    t.ret(23, 26, 27, 34, "#3a3a44"); t.ret(53, 26, 57, 34, "#3a3a44")
    t.ret(28, 33, 34, 34, "#222222"); t.px(35, 34, "#c8402e")  # microfone
    return t


def rogerio(fala):
    # Escritório: estante com pastas; camisa social e gravata; calvo com laterais grisalhas; bigode.
    t = Tela("#5b4a3c")
    for y in (8, 22, 36):
        t.ret(0, y + 11, 79, y + 12, "#3e3127")     # prateleiras
        for i, x in enumerate(range(2, 78, 5)):
            if (x // 5 + y) % 4 == 0:
                continue
            cor = ["#7a2f2a", "#2f4a6b", "#8a7a4a", "#3d5a3a"][(i + y) % 4]
            t.ret(x, y + 2 + (i % 2), x + 3, y + 10, cor)
    t.elipse(40, 62, 26, 13, "#e9e6df")             # camisa
    t.pontilhado(14, 52, 34, 59, "#c9c4b8", 1)
    t.ret(38, 48, 42, 59, "#8a1f22")                # gravata
    t.ret(39, 48, 41, 50, "#5e1416")
    t.ret(34, 47, 37, 50, "#ffffff"); t.ret(43, 47, 46, 50, "#ffffff")  # gola
    rosto(t, "#d9a07c", "#bf8563", rx=12, ry=13)
    t.elipse(40, 19, 12, 6, "#d9a07c")              # testa alta (calvo)
    t.ret(27, 21, 29, 32, "#9a958c"); t.ret(51, 21, 53, 32, "#9a958c")  # laterais grisalhas
    t.pontilhado(27, 21, 29, 32, "#c9c4b8")
    t.pontilhado(51, 21, 53, 32, "#c9c4b8")
    t.ret(33, 20, 37, 20, "#bf8563")                # ruga na testa
    t.ret(32, 24, 36, 24, "#6b665f"); t.ret(44, 24, 48, 24, "#6b665f")  # sobrancelhas
    olhos(t, 40, 27, "#3a4a5a", afastar=5)
    t.ret(33, 29, 35, 29, "#bf8563"); t.ret(45, 29, 47, 29, "#bf8563")  # olheiras
    t.ret(40, 29, 41, 32, "#bf8563")
    t.ret(35, 33, 45, 34, "#7d776c")                # bigode
    t.px(34, 34, "#7d776c"); t.px(46, 34, "#7d776c")
    boca(t, 40, 36, "#8a4a3a", fala, largura=3)
    return t


if __name__ == "__main__":
    os.makedirs(PASTA, exist_ok=True)
    for nome, f in (("marina", marina), ("diego", diego), ("rogerio", rogerio)):
        f(False).salvar(os.path.join(PASTA, nome + ".png"))
        f(True).salvar(os.path.join(PASTA, nome + "_fala.png"))
        print("ok", nome)
