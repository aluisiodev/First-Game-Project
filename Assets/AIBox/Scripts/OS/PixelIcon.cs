using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// 16x16 pixel art icons, the same as in aluOS (the portfolio's js/pixel.js), translated to C#.
    /// Each icon is drawn in code on a grid and becomes a Texture2D with Point filter (sharp at any whole scale).
    /// The local copy of the portfolio may be outdated: Concord only exists in the published version (aluisiodev.github.io/js/pixel.js).
    /// </summary>
    public static class PixelIcon
    {
        const int N = 16;
        static readonly Color K = UIKit.Hex("1b1426");
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        class Px
        {
            public readonly Color?[,] p = new Color?[N, N]; // [y, x], y = 0 at the top

            public Px Point(int x, int y, Color? c) { if (x >= 0 && y >= 0 && x < N && y < N) p[y, x] = c; return this; }
            public Px FillRect(int x, int y, int w, int h, Color? c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Point(i, j, c); return this; }
            public Px Oval(float cx, float cy, float rx, float ry, Color c, Func<int, int, bool> f = null)
            {
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f && (f == null || f(x, y))) Point(x, y, c);
                    }
                return this;
            }
            public Px Grid(int x0, int y0, string[] lines, Dictionary<char, Color> pal)
            {
                for (int j = 0; j < lines.Length; j++)
                    for (int i = 0; i < lines[j].Length; i++)
                        if (lines[j][i] != '.' && pal.TryGetValue(lines[j][i], out var c)) Point(x0 + i, y0 + j, c);
                return this;
            }
            bool HasAny(int x, int y) => x >= 0 && y >= 0 && x < N && y < N && p[y, x].HasValue;
            public Px Outline(Color c)
            {
                var add = new List<(int, int)>();
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        if (!p[y, x].HasValue && (HasAny(x + 1, y) || HasAny(x - 1, y) || HasAny(x, y + 1) || HasAny(x, y - 1))) add.Add((x, y));
                foreach (var (x, y) in add) p[y, x] = c;
                return this;
            }
            public Px Corners() { p[0, 0] = p[0, N - 1] = p[N - 1, 0] = p[N - 1, N - 1] = null; return this; }

            public Texture2D GetTexture(string name)
            {
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Icon_" + name };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        px[(N - 1 - y) * N + x] = p[y, x] ?? new Color(0f, 0f, 0f, 0f);
                tex.SetPixels(px);
                tex.Apply(false);
                return tex;
            }
        }

        static Color C(string hex) => UIKit.Hex(hex);
        static Dictionary<char, Color> Pal(params (char, string)[] colors)
        {
            var d = new Dictionary<char, Color>();
            foreach (var (k, v) in colors) d[k] = C(v);
            return d;
        }

        /// <summary>Icon texture: folder, folder_gray, kez, pigeon, chat, concord, terminal, trash, peep, doghub, ligadin.</summary>
        public static Texture2D GetTexture(string name)
        {
            if (cache.TryGetValue(name, out var t) && t != null) return t;
            Px c = name switch
            {
                "folder" => Folder("f0b429", "f7c948", "fde68a", "d69e2e", "7a4f0b"),
                "folder_gray" => Folder("a39fb5", "b9b4c9", "d8d4e4", "8f8aa3", "4a4560"),
                "kez" => Kez(),
                "pigeon" => Pigeon(),
                "chat" => Chat(),
                "concord" => Concord(),
                "terminal" => Terminal(),
                "trash" => Trash(),
                "peep" => Peep(),
                "doghub" => DogHub(),
                "ligadin" => LigadIn(),
                "pile" => Pile(),
                "notes" => Notes(),
                "cert" => Cert(),
                "photo" => Photo(),
                "weather_sun" => WeatherIcon("sun"),
                "weather_cloud" => WeatherIcon("cloud"),
                "weather_rain" => WeatherIcon("rain"),
                "weather_acid" => WeatherIcon("acid"),
                "weather_drizzle" => WeatherIcon("drizzle"),
                "weather_soot" => WeatherIcon("soot"),
                "weather" => WeatherIcon("acid"),
                _ => null,
            };
            if (c == null) return null;
            return cache[name] = c.GetTexture(name);
        }

        static Px Folder(string tab, string body, string glow, string shadow, string outline)
        {
            var c = new Px();
            c.FillRect(1, 3, 6, 2, C(tab)).FillRect(1, 4, 14, 10, C(body)).FillRect(1, 5, 14, 1, C(glow)).FillRect(1, 13, 14, 1, C(shadow));
            return c.Outline(C(outline));
        }

        static Px Kez()
        {
            var c = new Px();
            c.Oval(8, 8, 7.6f, 7.6f, C("ff9a3c")).Oval(8, 8, 7.6f, 7.6f, C("ffb85c"), (x, y) => y > 5).Oval(8, 8, 7.6f, 7.6f, C("ffd27f"), (x, y) => y > 8);
            c.Oval(11, 5, 2.2f, 2.2f, C("fff3b0"));
            c.Oval(8, 8, 7.6f, 7.6f, C("c89b3c"), (x, y) => y > 11).Oval(8, 8, 7.6f, 7.6f, C("a77f2c"), (x, y) => y > 13);
            c.FillRect(5, 7, 1, 6, C("3b2414")).FillRect(2, 5, 8, 1, C("3b2414")).FillRect(3, 4, 6, 1, C("4b3018")).Point(4, 6, C("3b2414")).Point(7, 6, C("3b2414")).Point(6, 6, C("3b2414"));
            c.FillRect(10, 10, 1, 3, C("3b2414")).FillRect(9, 9, 3, 1, C("4b3018"));
            return c.Outline(K);
        }

        static Px Pigeon()
        {
            var c = new Px();
            c.FillRect(1, 3, 14, 10, Color.white);
            for (int i = 0; i < 14; i++)
            {
                c.Point(1 + i, 3, i % 4 < 2 ? C("e0413a") : C("2f6bff"));
                c.Point(1 + i, 12, i % 4 < 2 ? C("2f6bff") : C("e0413a"));
            }
            c.Grid(2, 4, new[] { "k..........k", ".k........k.", "..k......k..", "...kk..kk...", ".....kk....." }, Pal(('k', "9aa0b4")));
            return c.Outline(K);
        }

        static Px Chat()
        {
            var c = new Px();
            c.Oval(8, 8.5f, 6.5f, 6.5f, C("18c3d6")).Oval(8, 9.5f, 6, 5.5f, C("0ea5b7"), (x, y) => y > 11);
            c.FillRect(3, 6, 10, 3, C("ffd9b0")).Point(5, 7, K).Point(6, 7, K).Point(10, 7, K).Point(11, 7, K).Point(5, 6, Color.white).Point(10, 6, Color.white);
            c.FillRect(2, 4, 12, 1, C("0b7285")).FillRect(13, 3, 2, 1, C("0b7285")).FillRect(14, 2, 2, 1, C("0b7285")).FillRect(13, 5, 2, 1, C("0b7285"));
            return c.Outline(K);
        }

        /// <summary>
        /// aluOS's Concord: the "smiling controller" of a street stall, with misaligned printing, one eye bigger than the other
        /// and a crooked horn. It is a parody, not anybody's logo.
        /// </summary>
        static Px Concord()
        {
            var c = new Px();
            c.FillRect(0, 0, 16, 16, C("6f5ff7")).FillRect(0, 13, 16, 3, C("5a49e0")).Corners();
            c.FillRect(1, 1, 3, 1, C("8f84ff"));
            var face = new[]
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
            c.Grid(3, 2, face, Pal(('w', "ff5fa2"), ('b', "ff5fa2"))); // the color "leaking" from the crooked printing
            c.Grid(2, 2, face, Pal(('w', "f4f1e6"), ('b', "6f5ff7")));
            return c.Point(12, 1, C("f4f1e6")); // the horn that got bent at the factory
        }

        static Px Terminal()
        {
            var c = new Px();
            c.FillRect(1, 2, 14, 12, C("2b2d42")).FillRect(2, 4, 12, 9, C("0d0c14")).FillRect(1, 2, 14, 2, C("5b5f80"));
            c.Grid(3, 6, new[] { "g...", ".g..", "g..." }, Pal(('g', "5dff9c"))).FillRect(7, 8, 4, 1, C("5dff9c"));
            return c.Outline(K);
        }

        static Px Trash()
        {
            var c = new Px();
            c.FillRect(3, 4, 10, 11, C("b8c2cc")).FillRect(2, 3, 12, 2, C("8796a5")).FillRect(6, 1, 4, 2, C("8796a5"));
            foreach (int x in new[] { 5, 8, 11 }) c.FillRect(x, 6, 1, 7, C("7a8896"));
            return c.Outline(K);
        }

        static Px Peep()
        {
            var c = new Px();
            c.Oval(7, 10.5f, 6, 4, C("9b6bff")).Oval(10.5f, 5.5f, 3.2f, 3.2f, C("9b6bff"));
            c.Oval(6.5f, 10.5f, 3.5f, 2, C("7a45e6")).FillRect(13, 5, 3, 2, C("ff9f1c")).FillRect(13, 6, 2, 1, C("e07b00"));
            c.Point(11, 4, K).Point(10, 4, Color.white).FillRect(1, 8, 2, 2, C("9b6bff")).Oval(7, 12.5f, 5, 1.5f, C("b893ff"));
            return c.Outline(C("2b1060"));
        }

        static Px DogHub()
        {
            var c = new Px();
            c.FillRect(0, 0, 16, 16, C("24292f")).Corners();
            Color y = C("f6b73c"), f = C("24292f");
            c.Oval(8, 7, 5, 4, y).Oval(8, 10, 6, 3, y).FillRect(1, 6, 2, 6, y).FillRect(13, 6, 2, 6, y).FillRect(5, 12, 2, 3, y).FillRect(9, 12, 2, 3, y);
            c.Point(6, 7, f).Point(10, 7, f).FillRect(7, 9, 3, 1, f).Point(8, 10, f);
            return c;
        }

        /// <summary>pileunderflow (does not exist in aluOS): the tray upside down with the sheets falling from it.</summary>
        static Px Pile()
        {
            var c = new Px();
            c.FillRect(2, 1, 12, 2, C("8a94a3")).FillRect(2, 1, 2, 6, C("8a94a3")).FillRect(12, 1, 2, 6, C("8a94a3"));
            c.FillRect(5, 5, 6, 2, C("f2a23a")).FillRect(6, 9, 6, 2, C("e57a2e")).FillRect(4, 13, 6, 2, C("d9502b"));
            return c;
        }

        static Px Notes()
        {
            var c = new Px();
            c.FillRect(3, 1, 10, 14, Color.white).FillRect(10, 1, 3, 3, null).Grid(10, 1, new[] { "k..", "kk.", "kkk" }, Pal(('k', "c9c9d6")));
            int[] ys = { 4, 6, 8, 10, 12 };
            for (int i = 0; i < ys.Length; i++) c.FillRect(5, ys[i], i % 2 == 1 ? 6 : 5, 1, C("5b7bd5"));
            c.FillRect(3, 1, 1, 14, C("e8e8f0"));
            return c.Outline(K);
        }

        static Px Cert()
        {
            var c = new Px();
            c.FillRect(1, 2, 14, 10, C("fff4d6")).FillRect(2, 3, 12, 8, C("fff9ea"));
            foreach (int y in new[] { 4, 6, 8 }) c.FillRect(4, y, 7, 1, C("c8b68a"));
            c.Oval(11.5f, 11, 2.6f, 2.6f, C("e0413a")).Point(11, 10, C("ff8a7a")).FillRect(10, 13, 1, 3, C("b3261e")).FillRect(12, 13, 1, 3, C("b3261e"));
            return c.Outline(K);
        }

        /// <summary>Photo (does not exist in aluOS): frame with sky, sun and hill, in the same style.</summary>
        static Px Photo()
        {
            var c = new Px();
            c.FillRect(1, 3, 14, 11, Color.white).FillRect(2, 4, 12, 9, C("8fc7d6"));
            c.FillRect(10, 5, 2, 2, C("fff3b0"));
            c.Oval(5, 14, 6, 5, C("6f9a5e"), (x, y) => y < 13 && x > 1 && x < 14).Oval(11, 15, 5, 5, C("557d48"), (x, y) => y < 13 && x > 1 && x < 14);
            return c.Outline(K);
        }

        /// <summary>Weather icons (do not exist in aluOS): sun, cloud and the city's rains.</summary>
        static Px WeatherIcon(string type)
        {
            var c = new Px();
            Color cloud = type == "soot" ? C("7d7f86") : type == "acid" || type == "drizzle" ? C("b8c4b0") : C("dfe7ef");
            Color shadow = type == "soot" ? C("5d5f66") : C("9aa8b4");
            if (type == "sun" || type == "cloud")
            {
                c.Oval(type == "sun" ? 8 : 10.5f, type == "sun" ? 8 : 5.5f, type == "sun" ? 4.6f : 3.4f, type == "sun" ? 4.6f : 3.4f, C("ffcf3a"));
                if (type == "sun")
                {
                    foreach (var (x, y) in new[] { (7, 0), (8, 0), (7, 15), (8, 15), (0, 7), (0, 8), (15, 7), (15, 8), (2, 2), (13, 2), (2, 13), (13, 13) })
                        c.Point(x, y, C("ffb020"));
                    return c.Outline(K);
                }
            }
            int topBar = type == "cloud" ? 6 : 3;
            c.Oval(6, topBar + 3.5f, 3.6f, 3.2f, cloud).Oval(10, topBar + 2.6f, 3.6f, 3.2f, cloud).FillRect(2, topBar + 4, 12, 3, cloud).FillRect(2, topBar + 6, 12, 1, shadow);
            if (type == "rain" || type == "acid" || type == "drizzle")
            {
                Color drop = type == "rain" ? C("4f8fe0") : C("a8d84a");
                int step = type == "drizzle" ? 4 : 3;
                for (int x = 3; x < 14; x += step)
                {
                    c.Point(x, 12, drop).Point(x - 1, 13, drop);
                    if (type != "drizzle") c.Point(x - 1, 14, drop);
                }
            }
            if (type == "soot")
                for (int x = 1; x < 15; x += 2) { c.Point(x, 12, C("8b8d93")).Point(x + 1, 14, C("6b6d73")); }
            return c.Outline(K);
        }

        static Px LigadIn()
        {
            var c = new Px();
            c.FillRect(0, 0, 16, 16, C("1d6fd1")).Corners().FillRect(1, 1, 14, 1, C("3d8ae6"));
            c.Grid(3, 4, new[] { "w.....w..", "w........", "w.....w..", "w.....w..", "w.....w..", "w.....w..", "w.....w..", "wwwww.w.." }, Pal(('w', "ffffff")));
            c.Grid(10, 9, new[] { "kk.kk", "k.k.k", "kk.kk" }, Pal(('k', "bfe0ff")));
            return c;
        }
    }
}
