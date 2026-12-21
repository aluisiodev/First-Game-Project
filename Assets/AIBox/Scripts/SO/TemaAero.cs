using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Visual "Aero Morto" do SO do notebook: Frutiger Aero em pixel (vidro, brilho, faixas de cor),
    /// mas com o céu de fuligem. Tudo gerado por código (texturas pequenas com filtro Point), sem arquivos de imagem.
    /// </summary>
    public static class TemaAero
    {
        // Cores (as mesmas do protótipo da rodada 6)
        public static readonly Color Tinta = UIKit.Cor("0b3a52");       // texto escuro azulado
        public static readonly Color Borda = UIKit.Cor("2c6f8f");       // contorno das janelas e botões
        public static readonly Color Vidro = new Color(0.84f, 0.93f, 0.97f, 0.94f);
        public static readonly Color Corpo = UIKit.Cor("f7fbfc");       // fundo do conteúdo das janelas
        public static readonly Color Selecao = UIKit.Cor("d7f0f8");
        public static readonly Color Apagado = UIKit.Cor("5c7480");
        public static readonly Color Alerta = UIKit.Cor("b3261e");

        static readonly Dictionary<string, Sprite> faixas = new Dictionary<string, Sprite>();

        /// <summary>
        /// Sprite de "vidro" Aero: metade de cima clara, metade de baixo mais escura, com 1 px de brilho no topo.
        /// 9-slice nas bordas de 1 px, então estica para qualquer tamanho sem borrar.
        /// </summary>
        public static Sprite Faixa(string cimaHex, string baixoHex)
        {
            string chave = cimaHex + "/" + baixoHex;
            if (faixas.TryGetValue(chave, out var s) && s != null) return s;
            const int L = 4, A = 16;
            var tex = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Aero_" + chave };
            Color cima = UIKit.Cor(cimaHex), baixo = UIKit.Cor(baixoHex), brilho = Color.Lerp(cima, Color.white, 0.6f);
            var px = new Color[L * A];
            for (int y = 0; y < A; y++)
                for (int x = 0; x < L; x++)
                {
                    int linha = A - 1 - y; // 0 = topo
                    Color c = linha < A / 2 ? cima : baixo;
                    if (linha == 0) c = brilho;
                    px[y * L + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(false);
            // Bordas de 7 px em cima e em baixo: as metades ficam firmes, só a costura do meio estica.
            s = Sprite.Create(tex, new Rect(0, 0, L, A), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(1, 7, 1, 7));
            s.name = tex.name;
            faixas[chave] = s;
            return s;
        }

        public static Sprite BarraAtiva => Faixa("d8f4ff", "86cbe8");
        public static Sprite BarraInativa => Faixa("e6eef0", "b4c3c8");
        public static Sprite BotaoClaro => Faixa("ffffff", "d4ecf4");
        public static Sprite BotaoFechar => Faixa("ffc2b6", "d9533e");
        public static Sprite BotaoVerde => Faixa("d8f8b8", "4fae4a");
        public static Sprite Tarefas => Faixa("7cc0da", "2f7fa4");

        /// <summary>Aplica o vidro a uma Image (cor branca para não tingir o sprite).</summary>
        public static Image Vestir(Component alvo, Sprite sprite)
        {
            var img = alvo.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return img;
        }

        /// <summary>Botão no estilo Aero (vidro claro, contorno azul, texto escuro).</summary>
        public static Button Botao(RectTransform pai, Font fonte, string rotulo, UnityEngine.Events.UnityAction acao, int tamanho = 14, Sprite sprite = null, Color? corTexto = null)
        {
            var b = UIKit.Botao(pai, fonte, rotulo, acao, Color.white, corTexto ?? Tinta, tamanho);
            Vestir(b, sprite ?? BotaoClaro);
            var cores = b.colors;
            cores.highlightedColor = new Color(0.92f, 0.98f, 1f, 1f);
            cores.pressedColor = new Color(0.78f, 0.86f, 0.9f, 1f);
            b.colors = cores;
            var borda = UIKit.Painel((RectTransform)b.transform, "Borda", Borda);
            borda.SetAsFirstSibling();
            UIKit.Ancorar(borda, Vector2.zero, Vector2.one, new Vector2(-1, -1), new Vector2(1, 1));
            borda.GetComponent<Image>().raycastTarget = false;
            // No uGUI o pai desenha antes dos filhos: o fundo do botão fica transparente (só recebe o clique),
            // a borda vem 1 px maior por trás e o "miolo" de vidro por cima dela, antes do texto.
            var miolo = UIKit.Painel((RectTransform)b.transform, "Miolo", Color.white);
            miolo.SetSiblingIndex(1);
            UIKit.Esticar(miolo);
            Vestir(miolo, sprite ?? BotaoClaro);
            miolo.GetComponent<Image>().raycastTarget = false;
            b.targetGraphic = miolo.GetComponent<Image>();
            b.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f); // o fundo do botão só recebe o clique
            return b;
        }

        // ---------------------------------------------------------------- papel de parede
        static Texture2D parede;

        /// <summary>
        /// Papel de parede "Aero Morto" em 260x144 pixels: céu de fuligem em 8 faixas (verde-água → mostarda),
        /// um sol pálido, morros em degrau, bolhas e dois peixes boiando no ar. Sem banco e sem placa.
        /// </summary>
        public static Texture2D PapelDeParede()
        {
            if (parede != null) return parede;
            const int L = 260, A = 144;
            parede = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "AeroMorto_Parede" };
            string[] ceu = { "6faaa6", "7db4aa", "8bbdaa", "9ac4a8", "a9c9a2", "b8cc9a", "c4cc90", "c9c588" };
            var px = new Color[L * A];
            void Pintar(int x, int y, Color c, float alfa = 1f)
            {
                if (x < 0 || y < 0 || x >= L || y >= A) return;
                int i = (A - 1 - y) * L + x;
                px[i] = Color.Lerp(px[i], c, alfa);
            }
            for (int y = 0; y < A; y++)
            {
                Color c = UIKit.Cor(ceu[Mathf.Min(ceu.Length - 1, y * ceu.Length / A)]);
                for (int x = 0; x < L; x++) px[(A - 1 - y) * L + x] = c;
            }
            // sol pálido (dois quadrados, o de dentro mais forte)
            Color sol = UIKit.Cor("faf6d6");
            for (int y = 14; y < 36; y++) for (int x = 166; x < 188; x++) Pintar(x, y, sol, 0.35f);
            for (int y = 18; y < 32; y++) for (int x = 170; x < 184; x++) Pintar(x, y, sol, 0.45f);
            // morros em degrau (2 camadas)
            Color longe = UIKit.Cor("6f9a5e"), perto = UIKit.Cor("557d48");
            for (int x = 0; x < L; x++)
            {
                int degrau = x / 10;
                int hLonge = 52 + (int)(10f * Mathf.Sin(degrau * 0.9f) + 6f * Mathf.Sin(degrau * 2.3f));
                int hPerto = 34 + (int)(12f * Mathf.Sin(degrau * 0.55f + 2f) + 4f * Mathf.Sin(degrau * 1.7f));
                for (int y = A - hLonge; y < A; y++) Pintar(x, y, longe);
                for (int y = A - hPerto; y < A; y++) Pintar(x, y, perto);
            }
            // poças de lama (a grama está morrendo)
            Color lama = UIKit.Cor("8a7a4a");
            for (int x = 66; x < 80; x++) for (int y = A - 22; y < A - 19; y++) Pintar(x, y, lama, 0.6f);
            for (int x = 140; x < 160; x++) for (int y = A - 15; y < A - 13; y++) Pintar(x, y, lama, 0.6f);
            // bolhas: anel claro e um ponto de brilho
            var rnd = new System.Random(7);
            for (int b = 0; b < 16; b++)
            {
                int tam = new[] { 3, 4, 5, 6, 7 }[rnd.Next(5)];
                int bx = 40 + rnd.Next(200), by = 10 + rnd.Next(80);
                for (int i = 0; i < tam; i++)
                {
                    Pintar(bx + i, by, Color.white, 0.7f); Pintar(bx + i, by + tam - 1, Color.white, 0.7f);
                    Pintar(bx, by + i, Color.white, 0.7f); Pintar(bx + tam - 1, by + i, Color.white, 0.7f);
                }
                Pintar(bx + 1, by + 1, Color.white, 0.85f);
            }
            // peixes boiando (corpo, rabo e o olho)
            void Peixe(int x, int y, Color c)
            {
                for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) Pintar(x + i, y + j, c);
                for (int j = -1; j < 4; j++) { Pintar(x + 6, y + j, c); Pintar(x + 7, y + j, c); }
                Pintar(x + 1, y + 1, UIKit.Cor("111111"));
            }
            Peixe(74, 34, UIKit.Cor("e8915a"));
            Peixe(222, 72, UIKit.Cor("9ad0e0"));
            parede.SetPixels(px);
            parede.Apply(false);
            return parede;
        }
    }
}
