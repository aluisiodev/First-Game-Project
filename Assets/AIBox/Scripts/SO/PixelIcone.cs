using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Ícones em pixel art 16x16, os mesmos do aluOS (js/pixel.js do portfólio), traduzidos para C#.
    /// Cada ícone é desenhado em código numa grade e vira uma Texture2D com filtro Point (nítida em qualquer escala inteira).
    /// A cópia local do portfólio pode estar atrasada: o Concord só existe na versão publicada (aluisiodev.github.io/js/pixel.js).
    /// </summary>
    public static class PixelIcone
    {
        const int N = 16;
        static readonly Color K = UIKit.Cor("1b1426");
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        class Px
        {
            public readonly Color?[,] p = new Color?[N, N]; // [y, x], y = 0 no topo

            public Px Ponto(int x, int y, Color? c) { if (x >= 0 && y >= 0 && x < N && y < N) p[y, x] = c; return this; }
            public Px Ret(int x, int y, int w, int h, Color? c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Ponto(i, j, c); return this; }
            public Px Oval(float cx, float cy, float rx, float ry, Color c, Func<int, int, bool> f = null)
            {
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f && (f == null || f(x, y))) Ponto(x, y, c);
                    }
                return this;
            }
            public Px Grade(int x0, int y0, string[] linhas, Dictionary<char, Color> pal)
            {
                for (int j = 0; j < linhas.Length; j++)
                    for (int i = 0; i < linhas[j].Length; i++)
                        if (linhas[j][i] != '.' && pal.TryGetValue(linhas[j][i], out var c)) Ponto(x0 + i, y0 + j, c);
                return this;
            }
            bool Tem(int x, int y) => x >= 0 && y >= 0 && x < N && y < N && p[y, x].HasValue;
            public Px Contorno(Color c)
            {
                var add = new List<(int, int)>();
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        if (!p[y, x].HasValue && (Tem(x + 1, y) || Tem(x - 1, y) || Tem(x, y + 1) || Tem(x, y - 1))) add.Add((x, y));
                foreach (var (x, y) in add) p[y, x] = c;
                return this;
            }
            public Px Cantos() { p[0, 0] = p[0, N - 1] = p[N - 1, 0] = p[N - 1, N - 1] = null; return this; }

            public Texture2D Textura(string nome)
            {
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Icone_" + nome };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        px[(N - 1 - y) * N + x] = p[y, x] ?? new Color(0f, 0f, 0f, 0f);
                tex.SetPixels(px);
                tex.Apply(false);
                return tex;
            }
        }

        static Color C(string hex) => UIKit.Cor(hex);
        static Dictionary<char, Color> Pal(params (char, string)[] cores)
        {
            var d = new Dictionary<char, Color>();
            foreach (var (k, v) in cores) d[k] = C(v);
            return d;
        }

        /// <summary>Textura do ícone: pasta, pasta_cinza, kez, pombo, chat, concord, terminal, lixeira, peep, doghub, ligadin.</summary>
        public static Texture2D Textura(string nome)
        {
            if (cache.TryGetValue(nome, out var t) && t != null) return t;
            Px c = nome switch
            {
                "pasta" => Pasta("f0b429", "f7c948", "fde68a", "d69e2e", "7a4f0b"),
                "pasta_cinza" => Pasta("a39fb5", "b9b4c9", "d8d4e4", "8f8aa3", "4a4560"),
                "kez" => Kez(),
                "pombo" => Pombo(),
                "chat" => Chat(),
                "concord" => Concord(),
                "terminal" => Terminal(),
                "lixeira" => Lixeira(),
                "peep" => Peep(),
                "doghub" => DogHub(),
                "ligadin" => LigadIn(),
                "pilha" => Pilha(),
                "notas" => Notas(),
                "cert" => Cert(),
                "foto" => Foto(),
                "tempo_sol" => Tempo("sol"),
                "tempo_nuvem" => Tempo("nuvem"),
                "tempo_chuva" => Tempo("chuva"),
                "tempo_acida" => Tempo("acida"),
                "tempo_garoa" => Tempo("garoa"),
                "tempo_fuligem" => Tempo("fuligem"),
                "clima" => Tempo("acida"),
                _ => null,
            };
            if (c == null) return null;
            return cache[nome] = c.Textura(nome);
        }

        static Px Pasta(string aba, string corpo, string brilho, string sombra, string contorno)
        {
            var c = new Px();
            c.Ret(1, 3, 6, 2, C(aba)).Ret(1, 4, 14, 10, C(corpo)).Ret(1, 5, 14, 1, C(brilho)).Ret(1, 13, 14, 1, C(sombra));
            return c.Contorno(C(contorno));
        }

        static Px Kez()
        {
            var c = new Px();
            c.Oval(8, 8, 7.6f, 7.6f, C("ff9a3c")).Oval(8, 8, 7.6f, 7.6f, C("ffb85c"), (x, y) => y > 5).Oval(8, 8, 7.6f, 7.6f, C("ffd27f"), (x, y) => y > 8);
            c.Oval(11, 5, 2.2f, 2.2f, C("fff3b0"));
            c.Oval(8, 8, 7.6f, 7.6f, C("c89b3c"), (x, y) => y > 11).Oval(8, 8, 7.6f, 7.6f, C("a77f2c"), (x, y) => y > 13);
            c.Ret(5, 7, 1, 6, C("3b2414")).Ret(2, 5, 8, 1, C("3b2414")).Ret(3, 4, 6, 1, C("4b3018")).Ponto(4, 6, C("3b2414")).Ponto(7, 6, C("3b2414")).Ponto(6, 6, C("3b2414"));
            c.Ret(10, 10, 1, 3, C("3b2414")).Ret(9, 9, 3, 1, C("4b3018"));
            return c.Contorno(K);
        }

        static Px Pombo()
        {
            var c = new Px();
            c.Ret(1, 3, 14, 10, Color.white);
            for (int i = 0; i < 14; i++)
            {
                c.Ponto(1 + i, 3, i % 4 < 2 ? C("e0413a") : C("2f6bff"));
                c.Ponto(1 + i, 12, i % 4 < 2 ? C("2f6bff") : C("e0413a"));
            }
            c.Grade(2, 4, new[] { "k..........k", ".k........k.", "..k......k..", "...kk..kk...", ".....kk....." }, Pal(('k', "9aa0b4")));
            return c.Contorno(K);
        }

        static Px Chat()
        {
            var c = new Px();
            c.Oval(8, 8.5f, 6.5f, 6.5f, C("18c3d6")).Oval(8, 9.5f, 6, 5.5f, C("0ea5b7"), (x, y) => y > 11);
            c.Ret(3, 6, 10, 3, C("ffd9b0")).Ponto(5, 7, K).Ponto(6, 7, K).Ponto(10, 7, K).Ponto(11, 7, K).Ponto(5, 6, Color.white).Ponto(10, 6, Color.white);
            c.Ret(2, 4, 12, 1, C("0b7285")).Ret(13, 3, 2, 1, C("0b7285")).Ret(14, 2, 2, 1, C("0b7285")).Ret(13, 5, 2, 1, C("0b7285"));
            return c.Contorno(K);
        }

        /// <summary>
        /// Concord do aluOS: o "controle sorridente" de camelô, com impressão desalinhada, um olho maior que o outro
        /// e um chifre torto. É paródia, não é o logo de ninguém.
        /// </summary>
        static Px Concord()
        {
            var c = new Px();
            c.Ret(0, 0, 16, 16, C("6f5ff7")).Ret(0, 13, 16, 3, C("5a49e0")).Cantos();
            c.Ret(1, 1, 3, 1, C("8f84ff"));
            var cara = new[]
            {
                "..w.......w.",
                ".ww......ww.",
                ".wwwwwwwwwww",
                "wwwwwwwwwwww",
                "wwbbwwwwbbww",
                "wwbbwwwwbwww",
                "wwwwwwwwwwww",
                "wbwwwwwwwwbw",
                "wwbbbbbbbbww",
                "wwwwwwwwwwww",
                "www......www",
                "ww........ww",
            };
            c.Grade(3, 2, cara, Pal(('w', "ff5fa2"), ('b', "ff5fa2"))); // a cor "vazando" da impressão torta
            c.Grade(2, 2, cara, Pal(('w', "f4f1e6"), ('b', "6f5ff7")));
            return c.Ponto(12, 1, C("f4f1e6")); // o chifre que entortou na fábrica
        }

        static Px Terminal()
        {
            var c = new Px();
            c.Ret(1, 2, 14, 12, C("2b2d42")).Ret(2, 4, 12, 9, C("0d0c14")).Ret(1, 2, 14, 2, C("5b5f80"));
            c.Grade(3, 6, new[] { "g...", ".g..", "g..." }, Pal(('g', "5dff9c"))).Ret(7, 8, 4, 1, C("5dff9c"));
            return c.Contorno(K);
        }

        static Px Lixeira()
        {
            var c = new Px();
            c.Ret(3, 4, 10, 11, C("b8c2cc")).Ret(2, 3, 12, 2, C("8796a5")).Ret(6, 1, 4, 2, C("8796a5"));
            foreach (int x in new[] { 5, 8, 11 }) c.Ret(x, 6, 1, 7, C("7a8896"));
            return c.Contorno(K);
        }

        static Px Peep()
        {
            var c = new Px();
            c.Oval(7, 10.5f, 6, 4, C("9b6bff")).Oval(10.5f, 5.5f, 3.2f, 3.2f, C("9b6bff"));
            c.Oval(6.5f, 10.5f, 3.5f, 2, C("7a45e6")).Ret(13, 5, 3, 2, C("ff9f1c")).Ret(13, 6, 2, 1, C("e07b00"));
            c.Ponto(11, 4, K).Ponto(10, 4, Color.white).Ret(1, 8, 2, 2, C("9b6bff")).Oval(7, 12.5f, 5, 1.5f, C("b893ff"));
            return c.Contorno(C("2b1060"));
        }

        static Px DogHub()
        {
            var c = new Px();
            c.Ret(0, 0, 16, 16, C("24292f")).Cantos();
            Color y = C("f6b73c"), f = C("24292f");
            c.Oval(8, 7, 5, 4, y).Oval(8, 10, 6, 3, y).Ret(1, 6, 2, 6, y).Ret(13, 6, 2, 6, y).Ret(5, 12, 2, 3, y).Ret(9, 12, 2, 3, y);
            c.Ponto(6, 7, f).Ponto(10, 7, f).Ret(7, 9, 3, 1, f).Ponto(8, 10, f);
            return c;
        }

        /// <summary>pileunderflow (não existe no aluOS): a bandeja virada para baixo e as folhas caindo dela.</summary>
        static Px Pilha()
        {
            var c = new Px();
            c.Ret(2, 1, 12, 2, C("8a94a3")).Ret(2, 1, 2, 6, C("8a94a3")).Ret(12, 1, 2, 6, C("8a94a3"));
            c.Ret(5, 5, 6, 2, C("f2a23a")).Ret(6, 9, 6, 2, C("e57a2e")).Ret(4, 13, 6, 2, C("d9502b"));
            return c;
        }

        static Px Notas()
        {
            var c = new Px();
            c.Ret(3, 1, 10, 14, Color.white).Ret(10, 1, 3, 3, null).Grade(10, 1, new[] { "k..", "kk.", "kkk" }, Pal(('k', "c9c9d6")));
            int[] ys = { 4, 6, 8, 10, 12 };
            for (int i = 0; i < ys.Length; i++) c.Ret(5, ys[i], i % 2 == 1 ? 6 : 5, 1, C("5b7bd5"));
            c.Ret(3, 1, 1, 14, C("e8e8f0"));
            return c.Contorno(K);
        }

        static Px Cert()
        {
            var c = new Px();
            c.Ret(1, 2, 14, 10, C("fff4d6")).Ret(2, 3, 12, 8, C("fff9ea"));
            foreach (int y in new[] { 4, 6, 8 }) c.Ret(4, y, 7, 1, C("c8b68a"));
            c.Oval(11.5f, 11, 2.6f, 2.6f, C("e0413a")).Ponto(11, 10, C("ff8a7a")).Ret(10, 13, 1, 3, C("b3261e")).Ret(12, 13, 1, 3, C("b3261e"));
            return c.Contorno(K);
        }

        /// <summary>Foto (não existe no aluOS): moldura com céu, sol e morro, no mesmo estilo.</summary>
        static Px Foto()
        {
            var c = new Px();
            c.Ret(1, 3, 14, 11, Color.white).Ret(2, 4, 12, 9, C("8fc7d6"));
            c.Ret(10, 5, 2, 2, C("fff3b0"));
            c.Oval(5, 14, 6, 5, C("6f9a5e"), (x, y) => y < 13 && x > 1 && x < 14).Oval(11, 15, 5, 5, C("557d48"), (x, y) => y < 13 && x > 1 && x < 14);
            return c.Contorno(K);
        }

        /// <summary>Ícones do tempo (não existem no aluOS): sol, nuvem e as chuvas da cidade.</summary>
        static Px Tempo(string tipo)
        {
            var c = new Px();
            Color nuvem = tipo == "fuligem" ? C("7d7f86") : tipo == "acida" || tipo == "garoa" ? C("b8c4b0") : C("dfe7ef");
            Color sombra = tipo == "fuligem" ? C("5d5f66") : C("9aa8b4");
            if (tipo == "sol" || tipo == "nuvem")
            {
                c.Oval(tipo == "sol" ? 8 : 10.5f, tipo == "sol" ? 8 : 5.5f, tipo == "sol" ? 4.6f : 3.4f, tipo == "sol" ? 4.6f : 3.4f, C("ffcf3a"));
                if (tipo == "sol")
                {
                    foreach (var (x, y) in new[] { (7, 0), (8, 0), (7, 15), (8, 15), (0, 7), (0, 8), (15, 7), (15, 8), (2, 2), (13, 2), (2, 13), (13, 13) })
                        c.Ponto(x, y, C("ffb020"));
                    return c.Contorno(K);
                }
            }
            int topo = tipo == "nuvem" ? 6 : 3;
            c.Oval(6, topo + 3.5f, 3.6f, 3.2f, nuvem).Oval(10, topo + 2.6f, 3.6f, 3.2f, nuvem).Ret(2, topo + 4, 12, 3, nuvem).Ret(2, topo + 6, 12, 1, sombra);
            if (tipo == "chuva" || tipo == "acida" || tipo == "garoa")
            {
                Color gota = tipo == "chuva" ? C("4f8fe0") : C("a8d84a");
                int passo = tipo == "garoa" ? 4 : 3;
                for (int x = 3; x < 14; x += passo)
                {
                    c.Ponto(x, 12, gota).Ponto(x - 1, 13, gota);
                    if (tipo != "garoa") c.Ponto(x - 1, 14, gota);
                }
            }
            if (tipo == "fuligem")
                for (int x = 1; x < 15; x += 2) { c.Ponto(x, 12, C("8b8d93")).Ponto(x + 1, 14, C("6b6d73")); }
            return c.Contorno(K);
        }

        static Px LigadIn()
        {
            var c = new Px();
            c.Ret(0, 0, 16, 16, C("1d6fd1")).Cantos().Ret(1, 1, 14, 1, C("3d8ae6"));
            c.Grade(3, 4, new[] { "w.....w..", "w........", "w.....w..", "w.....w..", "w.....w..", "w.....w..", "w.....w..", "wwwww.w.." }, Pal(('w', "ffffff")));
            c.Grade(10, 9, new[] { "kk.kk", "k.k.k", "kk.kk" }, Pal(('k', "bfe0ff")));
            return c;
        }
    }
}
