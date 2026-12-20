using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// SO "Panteão" do notebook (inspirado no elementary OS, em pixel art): papel de parede, barra superior,
    /// pastas e relógio na área de trabalho, widget "Ar lá fora", dock e as janelas dos apps.
    /// Só uma janela fica aberta por vez. O Concord (trabalho) usa as telas que já existiam no NotebookTrabalho.
    /// Tudo continua na tela 3D do notebook (canvas no mundo), sem sobreposição na tela do jogador.
    /// </summary>
    public partial class NotebookTrabalho
    {
        enum App { Nenhum, Concord, PomboMail, Navegador, Pastas, Celular }

        // Os apps foram desenhados em 1040x566 e cabem na janela reduzidos a 88%.
        const float EscalaApp = 0.88f;
        const float JanelaX = 62f, JanelaY = 32f, JanelaL = 915f, JanelaA = 528f;

        App appAtual = App.Nenhum;
        readonly Dictionary<App, GameObject> janelas = new Dictionary<App, GameObject>();
        Font fonteLonga, fonteRelogio;
        RectTransform raizTela;

        // área de trabalho
        Text relogioGrande, dataGrande, chipAr;
        Image chipArFundo;
        Text arIndice, arRotulo, arTexto, arAlerta;
        Image arQuadro;
        readonly List<Image> arBarras = new List<Image>();
        readonly List<Text> arValores = new List<Text>();
        int diaDoAr = -1;
        GameObject badgePombo, badgeConcord;
        Text textoBadgePombo, textoBadgeConcord;
        GameObject notificacao;
        Text textoNotificacao;
        bool notificacaoDispensada;

        // PomboMail
        string pastaEmail = "Entrada";
        RoteiroPanteao.Email emailAberto;
        readonly HashSet<string> emailsLidos = new HashSet<string>();
        readonly Dictionary<string, Image> fundosPastasEmail = new Dictionary<string, Image>();
        readonly Dictionary<string, Text> rotulosPastasEmail = new Dictionary<string, Text>();
        RectTransform listaEmails;
        ScrollRect rolagemListaEmails, rolagemLeitura;
        RectTransform conteudoLeitura;
        Text leituraAssunto, leituraDe;

        // Kez(i)avana
        readonly List<Image> fundosAbasSite = new List<Image>();
        GameObject paginaGenerica, paginaPortal, paginaForum;
        Text portalData, portalManchete, portalTexto, portalLegenda, portalMais;
        RectTransform feedForum;
        ScrollRect rolagemFeed;

        // Pastas
        Text pastasTitulo, pastasArquivos;
        readonly Dictionary<string, Image> fundosPastas = new Dictionary<string, Image>();

        // Pedido Já (celular)
        RectTransform conteudoCelular, acoesCelular;
        ScrollRect rolagemCelular;

        // =====================================================================
        // Montagem
        // =====================================================================

        /// <summary>Papel de parede, área de trabalho e a janela do Concord. Devolve a área do Concord (1040x566).</summary>
        RectTransform MontarAreaDeTrabalho(RectTransform tela)
        {
            raizTela = tela;
            fonteLonga = UIKit.FonteTextos();
            fonteRelogio = UIKit.FonteMenu();
            janelas.Clear();
            appAtual = App.Nenhum;

            var parede = UIKit.Imagem(tela, "Papel_de_Parede", PapelDeParede());
            parede.raycastTarget = true; // clicar no fundo não atravessa a tela

            MontarPastasNaArea(tela);
            MontarRelogioGrande(tela);
            MontarWidgetAr(tela);

            NovaJanela(tela, App.Concord, "Concord  ·  equipe-produto", JanelaX, JanelaY, JanelaL, JanelaA, true, out var area);
            return area;
        }

        /// <summary>Janelas dos outros apps, barra superior, dock e notificação (nessa ordem, para ficarem por cima).</summary>
        void MontarAppsPanteao()
        {
            MontarPomboMail();
            MontarNavegadorPanteao();
            MontarJanelaPastas();
            MontarCelular();
            MontarBarraSuperior(raizTela);
            MontarDock(raizTela);
            MontarNotificacao(raizTela);
            diaDoAr = -1;
            AtualizarPanteao();
        }

        RectTransform NovaJanela(RectTransform pai, App app, string titulo, float x, float y, float l, float a, bool escalar, out RectTransform conteudo)
        {
            var j = UIKit.Painel(pai, "Janela_" + app, corJanela);
            UIKit.Posicionar(j, x, y, l, a);
            UIKit.Arredondar(j, 10);
            UIKit.SombraDura(j);

            var linha = UIKit.Painel(j, "Linha_Titulo", UIKit.Cor("e3e3e3"));
            UIKit.Posicionar(linha, 0f, 30f, l, 1f);
            var fechar = UIKit.Painel(j, "Fechar", UIKit.Cor("ed5353"));
            UIKit.Posicionar(fechar, 10f, 8f, 15f, 15f);
            UIKit.Arredondar(fechar, 7);
            var b = fechar.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => FecharApp(app));
            var rotulo = UIKit.Texto(j, fonte, "<b>" + titulo + "</b>", 14, corTexto, TextAnchor.MiddleCenter);
            UIKit.Posicionar(rotulo.rectTransform, 40f, 0f, l - 80f, 30f);

            conteudo = UIKit.Painel(j, "Conteudo", corJanela);
            if (escalar)
            {
                UIKit.Posicionar(conteudo, 0f, 31f, 1040f, 566f);
                conteudo.localScale = new Vector3(EscalaApp, EscalaApp, 1f);
            }
            else UIKit.Posicionar(conteudo, 0f, 31f, l, a - 41f);
            conteudo.gameObject.AddComponent<RectMask2D>();

            janelas[app] = j.gameObject;
            j.gameObject.SetActive(false);
            return j;
        }

        // ---------------------------------------------------------------- papel de parede
        static Texture2D texParede, texFoto;

        /// <summary>Gradiente pêssego → lilás → azul (160°) com duas serras de montanha embaixo, em 208x124 pixels.</summary>
        static Texture2D PapelDeParede()
        {
            if (texParede != null) return texParede;
            const int L = 208, A = 124;
            texParede = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Panteao_Parede" };
            Color c0 = UIKit.Cor("f5d6c6"), c1 = UIKit.Cor("d9c6e6"), c2 = UIKit.Cor("9fb8d9");
            Color serraLonge = UIKit.Cor("a3b1cf"), serraPerto = UIKit.Cor("7f93b8");
            float dx = Mathf.Sin(160f * Mathf.Deg2Rad), dy = -Mathf.Cos(160f * Mathf.Deg2Rad);
            var px = new Color[L * A];
            for (int y = 0; y < A; y++)
                for (int x = 0; x < L; x++)
                {
                    float u = x / (float)(L - 1) - 0.5f, v = y / (float)(A - 1) - 0.5f;
                    float t = Mathf.Clamp01((u * dx + v * dy) / (0.5f * (Mathf.Abs(dx) + Mathf.Abs(dy))) * 0.5f + 0.5f);
                    Color c = t < 0.5f ? Color.Lerp(c0, c1, t * 2f) : Color.Lerp(c1, c2, (t - 0.5f) * 2f);
                    float longe = A - 30 - 14f * Mathf.Abs(Mathf.Sin(x * 0.045f + 0.6f)) - 6f * Mathf.Abs(Mathf.Sin(x * 0.13f));
                    float perto = A - 14 - 12f * Mathf.Abs(Mathf.Sin(x * 0.028f + 2.1f)) - 3f * Mathf.Abs(Mathf.Sin(x * 0.21f));
                    if (y >= perto) c = serraPerto;
                    else if (y >= longe) c = serraLonge;
                    c = new Color(Mathf.Round(c.r * 24f) / 24f, Mathf.Round(c.g * 24f) / 24f, Mathf.Round(c.b * 24f) / 24f, 1f); // poucas cores
                    px[(A - 1 - y) * L + x] = c;
                }
            texParede.SetPixels(px);
            texParede.Apply(false);
            return texParede;
        }

        /// <summary>"Foto" da manchete: céu cinza-alaranjado, prédios e a avenida alagada, em 132x34 pixels.</summary>
        static Texture2D FotoManchete()
        {
            if (texFoto != null) return texFoto;
            const int L = 132, A = 34;
            texFoto = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Portal_Foto" };
            var px = new Color[L * A];
            var rnd = new System.Random(31);
            var alturas = new int[L];
            for (int x = 0; x < L;)
            {
                int largura = rnd.Next(5, 13), h = rnd.Next(8, 22);
                for (int i = 0; i < largura && x < L; i++, x++) alturas[x] = h;
                x++;
            }
            for (int y = 0; y < A; y++)
                for (int x = 0; x < L; x++)
                {
                    Color c = Color.Lerp(UIKit.Cor("b9a08a"), UIKit.Cor("8c8f96"), y / (float)A);
                    int chao = A - 9;
                    if (y < chao && y >= chao - alturas[x]) c = (x + y) % 5 == 0 && y < chao - 2 ? UIKit.Cor("d8c27a") : UIKit.Cor("4a4f5c");
                    if (y >= chao) c = (x + y * 3) % 7 == 0 ? UIKit.Cor("8a8152") : UIKit.Cor("6b6a4c"); // água amarelada
                    px[(A - 1 - y) * L + x] = c;
                }
            texFoto.SetPixels(px);
            texFoto.Apply(false);
            return texFoto;
        }

        // ---------------------------------------------------------------- barra superior
        void MontarBarraSuperior(RectTransform tela)
        {
            var barra = UIKit.Painel(tela, "Barra_Superior", new Color(1f, 1f, 1f, 0.85f));
            UIKit.Posicionar(barra, 0f, 0f, 1040f, 26f);
            var apps = UIKit.Texto(barra, fonte, "<b>Aplicativos</b>", 14, corTexto, TextAnchor.MiddleLeft);
            UIKit.Posicionar(apps.rectTransform, 12f, 0f, 160f, 26f);
            textoRelogio = UIKit.Texto(barra, fonte, "", 14, corTexto, TextAnchor.MiddleCenter);
            UIKit.Posicionar(textoRelogio.rectTransform, 320f, 0f, 400f, 26f);

            chipArFundo = Chip(barra, "fdecea", "a12a1e", "", 704f, 172f, out chipAr);
            Chip(barra, "e8f0fb", "1d4f91", "VPN Vértice  <color=#2e9d4a>●</color>", 882f, 96f, out _);
            var wifi = UIKit.Texto(barra, fonte, "", 12, corTexto, TextAnchor.MiddleRight);
            UIKit.Posicionar(wifi.rectTransform, 982f, 0f, 52f, 26f);
            wifi.text = "61%";
        }

        Image Chip(RectTransform pai, string fundoHex, string textoHex, string texto, float x, float l, out Text rotulo)
        {
            var c = UIKit.Painel(pai, "Chip", UIKit.Cor(fundoHex));
            UIKit.Posicionar(c, x, 4f, l, 18f);
            UIKit.Arredondar(c, 8);
            rotulo = UIKit.Texto(c, fonte, texto, 12, UIKit.Cor(textoHex), TextAnchor.MiddleCenter);
            return c.GetComponent<Image>();
        }

        // ---------------------------------------------------------------- área de trabalho
        void MontarPastasNaArea(RectTransform tela)
        {
            var nomes = RoteiroPanteao.Pastas;
            for (int i = 0; i < nomes.Length; i++)
            {
                string nome = nomes[i];
                float x = 18f + (i % 2) * 82f, y = 40f + (i / 2) * 84f;
                var celula = UIKit.Painel(tela, "Pasta_" + nome, new Color(1f, 1f, 1f, 0f));
                UIKit.Posicionar(celula, x, y, 78f, 78f);
                var b = celula.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => AbrirPasta(nome));
                IconePasta(celula, 17f, 6f, nome == "nao_abrir" ? "a9adb4" : nome == "Pedido Já" ? "e8574a" : "64baff");
                // O nome fica fora do botão: assim o teste automático não confunde a pasta "Chamados" com a aba do Concord.
                var rotulo = UIKit.Texto(tela, fonte, nome, 12, corTexto, TextAnchor.UpperCenter);
                UIKit.Posicionar(rotulo.rectTransform, x, y + 50f, 78f, 28f);
            }
        }

        void IconePasta(RectTransform pai, float x, float y, string corHex)
        {
            Color c = UIKit.Cor(corHex);
            var aba = UIKit.Painel(pai, "Aba", c * 0.85f + new Color(0, 0, 0, 0.15f));
            UIKit.Posicionar(aba, x, y, 18f, 8f);
            aba.GetComponent<Image>().raycastTarget = false;
            var corpo = UIKit.Painel(pai, "Corpo", c);
            UIKit.Posicionar(corpo, x, y + 5f, 44f, 34f);
            UIKit.Arredondar(corpo, 3);
            UIKit.SombraDura(corpo, 2f, 0.18f);
            corpo.GetComponent<Image>().raycastTarget = false;
        }

        void MontarRelogioGrande(RectTransform tela)
        {
            relogioGrande = UIKit.Texto(tela, fonteRelogio, "", 72, Color.white, TextAnchor.UpperLeft);
            UIKit.Posicionar(relogioGrande.rectTransform, 196f, 40f, 300f, 80f);
            UIKit.SombraDura(relogioGrande, 3f, 0.22f);
            dataGrande = UIKit.Texto(tela, fonte, "", 18, Color.white, TextAnchor.UpperLeft);
            UIKit.Posicionar(dataGrande.rectTransform, 200f, 120f, 320f, 26f);
            UIKit.SombraDura(dataGrande, 2f, 0.22f);
        }

        void MontarWidgetAr(RectTransform tela)
        {
            var card = UIKit.Painel(tela, "Widget_Ar", Color.white);
            UIKit.Posicionar(card, 646f, 40f, 376f, 300f);
            UIKit.Arredondar(card, 10);
            UIKit.SombraDura(card);
            var titulo = UIKit.Texto(card, fonte, "<b>Ar lá fora</b>", 18, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(titulo.rectTransform, 16f, 12f, 340f, 24f);
            var sub = UIKit.Texto(card, fonte, "São Paulo · centro · 22º andar", 12, corApagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(sub.rectTransform, 16f, 36f, 340f, 18f);

            var quadro = UIKit.Painel(card, "Indice", UIKit.Cor("e8452c"));
            UIKit.Posicionar(quadro, 16f, 62f, 76f, 70f);
            UIKit.Arredondar(quadro, 6);
            arQuadro = quadro.GetComponent<Image>();
            arIndice = UIKit.Texto(quadro, fonteRelogio, "", 34, Color.white, TextAnchor.UpperCenter);
            UIKit.Posicionar(arIndice.rectTransform, 0f, 6f, 76f, 40f);
            arRotulo = UIKit.Texto(quadro, fonte, "", 12, Color.white, TextAnchor.UpperCenter);
            UIKit.Posicionar(arRotulo.rectTransform, 0f, 46f, 76f, 20f);
            arTexto = UIKit.Texto(card, fonteLonga, "", 13, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(arTexto.rectTransform, 104f, 62f, 258f, 72f);

            arBarras.Clear();
            arValores.Clear();
            for (int i = 0; i < 5; i++)
            {
                float x = 22f + i * 68f;
                var barra = UIKit.Painel(card, "Barra_" + i, UIKit.Cor("f2a93b"));
                barra.anchorMin = barra.anchorMax = new Vector2(0f, 1f);
                barra.pivot = new Vector2(0f, 0f);
                barra.anchoredPosition = new Vector2(x, -206f);
                barra.sizeDelta = new Vector2(40f, 40f);
                arBarras.Add(barra.GetComponent<Image>());
                var valor = UIKit.Texto(card, fonte, "", 11, corApagado, TextAnchor.LowerCenter);
                UIKit.Posicionar(valor.rectTransform, x - 10f, 140f, 60f, 18f);
                arValores.Add(valor);
                var hora = UIKit.Texto(card, fonte, RoteiroPanteao.HorasDasBarras[i], 11, corApagado, TextAnchor.UpperCenter);
                UIKit.Posicionar(hora.rectTransform, x - 10f, 208f, 60f, 16f);
            }

            var alerta = UIKit.Painel(card, "Alerta", UIKit.Cor("b3261e"));
            UIKit.Posicionar(alerta, 14f, 228f, 348f, 62f);
            UIKit.Arredondar(alerta, 6);
            var dentro = UIKit.Painel(alerta, "Fundo", UIKit.Cor("fdecea"));
            UIKit.Ancorar(dentro, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            UIKit.Arredondar(dentro, 5);
            arAlerta = UIKit.Texto(dentro, fonteLonga, "", 12, UIKit.Cor("7a1a12"), TextAnchor.MiddleLeft);
            UIKit.Ancorar(arAlerta.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 4), new Vector2(-8, -4));
        }

        void AtualizarAr(int dia)
        {
            var ar = RoteiroPanteao.ArDoDia(dia);
            arIndice.text = ar.indice.ToString();
            arRotulo.text = ar.rotulo;
            arQuadro.color = CorDoIndice(ar.indice);
            arTexto.text = ar.texto;
            arAlerta.text = "<b>Defesa Civil</b>  " + ar.alerta;
            int maximo = 1;
            foreach (int v in ar.barras) maximo = Mathf.Max(maximo, v);
            for (int i = 0; i < arBarras.Count && i < ar.barras.Length; i++)
            {
                int v = ar.barras[i];
                arBarras[i].rectTransform.sizeDelta = new Vector2(40f, Mathf.Round(46f * v / maximo));
                arBarras[i].color = v == maximo ? UIKit.Cor("b3261e") : CorDoIndice(v);
                arValores[i].text = v.ToString();
            }
            if (chipAr != null) chipAr.text = "Ar " + ar.indice + " · " + ar.resumo;
        }

        static Color CorDoIndice(int v) => v <= 120 ? UIKit.Cor("f2a93b") : v <= 200 ? UIKit.Cor("e8452c") : UIKit.Cor("b3261e");

        // ---------------------------------------------------------------- dock
        void MontarDock(RectTransform tela)
        {
            const int n = 5;
            float largura = n * 58f + 16f;
            var dock = UIKit.Painel(tela, "Dock", new Color(1f, 1f, 1f, 0.55f));
            UIKit.Posicionar(dock, (1040f - largura) * 0.5f, 556f, largura, 60f);
            UIKit.Arredondar(dock, 18);
            IconeDock(dock, 0, "Pastas", "64baff", () => AbrirApp(App.Pastas), "pasta");
            IconeDock(dock, 1, "PomboMail", "3689e6", () => AbrirApp(App.PomboMail), "carta", out badgePombo, out textoBadgePombo);
            IconeDock(dock, 2, "Concord", "7a5af5", () => AbrirApp(App.Concord), "balao", out badgeConcord, out textoBadgeConcord);
            IconeDock(dock, 3, "Kez(i)avana", "2ea7a0", () => AbrirApp(App.Navegador), "globo");
            IconeDock(dock, 4, "Pedido Já", "e8574a", AbrirCelular, "celular");
        }

        void IconeDock(RectTransform dock, int i, string nome, string corHex, UnityEngine.Events.UnityAction acao, string desenho) =>
            IconeDock(dock, i, nome, corHex, acao, desenho, out _, out _);

        void IconeDock(RectTransform dock, int i, string nome, string corHex, UnityEngine.Events.UnityAction acao, string desenho, out GameObject badge, out Text textoBadge)
        {
            var icone = UIKit.Painel(dock, "Icone_" + nome, Color.white);
            UIKit.Posicionar(icone, 14f + i * 58f, 7f, 46f, 46f);
            UIKit.Arredondar(icone, 10);
            UIKit.SombraDura(icone, 3f, 0.2f);
            var b = icone.gameObject.AddComponent<Button>();
            b.onClick.AddListener(acao);
            // Nome (invisível), o primeiro texto do ícone: leitores de tela e o teste automático acham o ícone por ele.
            var rotulo = UIKit.Texto(icone, fonte, nome, 1, new Color(0f, 0f, 0f, 0f), TextAnchor.MiddleCenter);
            rotulo.raycastTarget = false;
            Color c = UIKit.Cor(corHex);
            switch (desenho)
            {
                case "pasta": IconePasta(icone, 9f, 7f, corHex); break;
                case "carta":
                    Peca(icone, 8f, 12f, 30f, 22f, c, 3);
                    Peca(icone, 12f, 16f, 22f, 3f, Color.white, 0);
                    Peca(icone, 12f, 21f, 14f, 3f, Color.white, 0);
                    break;
                case "balao":
                    Peca(icone, 8f, 9f, 30f, 21f, c, 5);
                    Peca(icone, 13f, 28f, 7f, 8f, c, 0);
                    Peca(icone, 14f, 16f, 18f, 3f, Color.white, 0);
                    break;
                case "globo":
                    Peca(icone, 9f, 9f, 28f, 28f, c, 13);
                    Peca(icone, 9f, 21f, 28f, 3f, Color.white, 0);
                    Peca(icone, 21f, 9f, 3f, 28f, Color.white, 0);
                    break;
                default:
                    Peca(icone, 9f, 9f, 28f, 28f, c, 6);
                    var pj = UIKit.Texto(icone, fonte, "<b>PJ</b>", 14, Color.white, TextAnchor.MiddleCenter);
                    UIKit.Posicionar(pj.rectTransform, 9f, 9f, 28f, 28f);
                    Peca(icone, 30f, 26f, 11f, 16f, UIKit.Cor("2b2d33"), 2); // selo de celular
                    Peca(icone, 32f, 28f, 7f, 10f, UIKit.Cor("cfe3ff"), 0);
                    break;
            }

            badge = null;
            textoBadge = null;
            if (nome == "PomboMail" || nome == "Concord")
            {
                var bg = UIKit.Painel(icone, "Badge", UIKit.Cor("ed5353"));
                UIKit.Posicionar(bg, 32f, -6f, 20f, 18f);
                UIKit.Arredondar(bg, 8);
                bg.GetComponent<Image>().raycastTarget = false;
                textoBadge = UIKit.Texto(bg, fonte, "", 11, Color.white, TextAnchor.MiddleCenter);
                badge = bg.gameObject;
                badge.SetActive(false);
            }
        }

        static void Peca(RectTransform pai, float x, float y, float l, float a, Color c, int raio)
        {
            var p = UIKit.Painel(pai, "Peca", c);
            UIKit.Posicionar(p, x, y, l, a);
            if (raio > 0) UIKit.Arredondar(p, raio);
            p.GetComponent<Image>().raycastTarget = false;
        }

        // ---------------------------------------------------------------- notificação
        void MontarNotificacao(RectTransform tela)
        {
            var card = UIKit.Painel(tela, "Notificacao", Color.white);
            UIKit.Posicionar(card, 706f, 34f, 318f, 98f);
            UIKit.Arredondar(card, 10);
            UIKit.SombraDura(card);
            var app = UIKit.Texto(card, fonte, "Concord", 12, corApagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(app.rectTransform, 14f, 10f, 290f, 16f);
            textoNotificacao = UIKit.Texto(card, fonte, "", 16, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(textoNotificacao.rectTransform, 14f, 28f, 290f, 24f);
            var atender = UIKit.Botao(card, fonte, "Atender", () => { AbrirApp(App.Concord); IniciarChamada(); }, corDestaque, Color.white, 14);
            UIKit.Posicionar((RectTransform)atender.transform, 14f, 58f, 140f, 28f);
            UIKit.Arredondar(atender, 6);
            var depois = UIKit.Botao(card, fonte, "Depois", () => { notificacaoDispensada = true; notificacao.SetActive(false); }, UIKit.Cor("eef0f3"), corTexto, 14);
            UIKit.Posicionar((RectTransform)depois.transform, 164f, 58f, 140f, 28f);
            UIKit.Arredondar(depois, 6);
            notificacao = card.gameObject;
            notificacao.SetActive(false);
        }

        // =====================================================================
        // PomboMail
        // =====================================================================
        void MontarPomboMail()
        {
            NovaJanela(raizTela, App.PomboMail, "PomboMail", JanelaX, JanelaY, JanelaL, JanelaA, true, out var c);

            var pastas = UIKit.Painel(c, "Pastas", corLateral);
            UIKit.Posicionar(pastas, 0f, 0f, 190f, 566f);
            var escrever = UIKit.Botao(pastas, fonte, "Escrever", null, corDestaque, Color.white, 15);
            UIKit.Posicionar((RectTransform)escrever.transform, 12f, 12f, 166f, 38f);
            escrever.interactable = false; // notebook da empresa: envio desativado fora do Concord
            fundosPastasEmail.Clear();
            rotulosPastasEmail.Clear();
            var nomes = RoteiroPanteao.PastasEmail;
            for (int i = 0; i < nomes.Length; i++)
            {
                string nome = nomes[i];
                var b = UIKit.Botao(pastas, fonte, nome, () => MostrarPastaEmail(nome), corLateral, corTexto, 15);
                UIKit.Posicionar((RectTransform)b.transform, 6f, 66f + i * 42f, 178f, 38f);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                fundosPastasEmail[nome] = b.GetComponent<Image>();
                rotulosPastasEmail[nome] = t;
            }

            rolagemListaEmails = UIKit.Rolagem(c, corFundo, out listaEmails, 0);
            UIKit.Posicionar((RectTransform)rolagemListaEmails.transform, 190f, 0f, 330f, 566f);
            var div = UIKit.Painel(c, "Divisoria", UIKit.Cor("e3e3e3"));
            UIKit.Posicionar(div, 520f, 0f, 1f, 566f);

            leituraAssunto = UIKit.Texto(c, fonte, "", 22, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(leituraAssunto.rectTransform, 540f, 18f, 480f, 60f);
            leituraDe = UIKit.Texto(c, fonte, "", 14, corApagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(leituraDe.rectTransform, 540f, 80f, 480f, 22f);
            rolagemLeitura = UIKit.Rolagem(c, corJanela, out conteudoLeitura, 6);
            UIKit.Posicionar((RectTransform)rolagemLeitura.transform, 530f, 110f, 500f, 446f);
        }

        void MostrarPastaEmail(string pasta)
        {
            pastaEmail = pasta;
            foreach (var kv in fundosPastasEmail) kv.Value.color = kv.Key == pasta ? corPrincipal : corLateral;
            var emails = RoteiroPanteao.Emails(estado);
            foreach (var kv in rotulosPastasEmail)
            {
                int n = 0;
                foreach (var m in emails) if (m.pasta == kv.Key && !emailsLidos.Contains(m.id) && kv.Key != "Enviados") n++;
                kv.Value.text = kv.Key + (n > 0 ? "   <color=#3689e6><b>" + n + "</b></color>" : "");
            }

            UIKit.LimparFilhos(listaEmails);
            RoteiroPanteao.Email primeiro = null;
            foreach (var m in emails)
            {
                if (m.pasta != pasta) continue;
                if (primeiro == null) primeiro = m;
                var este = m;
                bool novo = !emailsLidos.Contains(m.id) && pasta != "Enviados";
                var item = UIKit.Botao(listaEmails, fonte, "", () => AbrirEmail(este), emailAberto == m ? corPrincipal : corFundo, corTexto, 14);
                var le = item.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 74f;
                var t = item.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.UpperLeft;
                t.rectTransform.offsetMin = new Vector2(24, 6);
                t.rectTransform.offsetMax = new Vector2(-10, -8);
                t.text = (novo ? "<b>" : "") + m.de + (novo ? "</b>" : "") + "   <color=#7e8087>" + m.hora + "</color>\n" +
                         (novo ? "<b>" : "") + m.assunto + (novo ? "</b>" : "") + "\n<color=#7e8087>" + Resumo(m.corpo) + "</color>";
                if (novo) Peca((RectTransform)item.transform, 8f, 12f, 8f, 8f, corDestaque, 4);
                var linha = UIKit.Painel((RectTransform)item.transform, "Linha", UIKit.Cor("ececec"));
                UIKit.Ancorar(linha, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f));
            }
            if (primeiro == null) UIKit.Linha(listaEmails, fonte, "\n   Nada nesta pasta.", 14, corApagado);
            AbrirEmail(emailAberto != null && emailAberto.pasta == pasta ? emailAberto : primeiro, false);
            Canvas.ForceUpdateCanvases();
            rolagemListaEmails.verticalNormalizedPosition = 1f;
        }

        static string Resumo(string corpo)
        {
            string s = corpo.Replace("\n", " ");
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }

        void AbrirEmail(RoteiroPanteao.Email m) => AbrirEmail(m, true);

        void AbrirEmail(RoteiroPanteao.Email m, bool redesenhar)
        {
            emailAberto = m;
            UIKit.LimparFilhos(conteudoLeitura);
            if (m == null)
            {
                leituraAssunto.text = "";
                leituraDe.text = "";
                return;
            }
            bool eraNovo = emailsLidos.Add(m.id);
            leituraAssunto.text = "<b>" + m.assunto + "</b>";
            leituraDe.text = m.de + "  ·  " + m.hora;
            UIKit.Linha(conteudoLeitura, fonteLonga, m.corpo, 16, corTexto).lineSpacing = 1.15f;
            Canvas.ForceUpdateCanvases();
            rolagemLeitura.verticalNormalizedPosition = 1f;
            if (redesenhar && eraNovo) MostrarPastaEmail(pastaEmail);
        }

        int EmailsNaoLidos()
        {
            int n = 0;
            foreach (var m in RoteiroPanteao.Emails(estado))
                if ((m.pasta == "Entrada" || m.pasta == "Trabalho") && !emailsLidos.Contains(m.id)) n++;
            return n;
        }

        // =====================================================================
        // Kez(i)avana (navegador)
        // =====================================================================
        void MontarNavegadorPanteao()
        {
            NovaJanela(raizTela, App.Navegador, "Kez(i)avana", JanelaX, JanelaY, JanelaL, JanelaA, true, out var nav);
            painelNavegador = nav.gameObject;

            fundosAbasSite.Clear();
            var favoritos = RoteiroSites.Favoritos;
            for (int i = 0; i < favoritos.Length; i++)
            {
                int qual = i;
                var b = UIKit.Botao(nav, fonte, favoritos[i], () => AbrirSite(qual, true), corLateral, corTexto, 14);
                UIKit.Posicionar((RectTransform)b.transform, 12f + i * 172f, 8f, 166f, 30f);
                UIKit.Arredondar(b, 6);
                fundosAbasSite.Add(b.GetComponent<Image>());
            }
            var barra = UIKit.Painel(nav, "Endereco", UIKit.Cor("eef0f3"));
            UIKit.Posicionar(barra, 12f, 44f, 1016f, 28f);
            UIKit.Arredondar(barra, 14);
            enderecoSite = UIKit.Texto(barra, fonte, "", 14, corApagado, TextAnchor.MiddleLeft);
            UIKit.Ancorar(enderecoSite.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-16, 0));

            // Página comum (texto rico + botões de ação)
            var gen = UIKit.Painel(nav, "Pagina_Generica", corFundo);
            UIKit.Posicionar(gen, 0f, 80f, 1040f, 486f);
            rolagemSite = UIKit.Rolagem(gen, corFundo, out conteudoSite, 6);
            UIKit.Posicionar((RectTransform)rolagemSite.transform, 12f, 4f, 1016f, 424f);
            var go = new GameObject("Acoes_Site", typeof(RectTransform));
            acoesSite = (RectTransform)go.transform;
            acoesSite.SetParent(gen, false);
            UIKit.Posicionar(acoesSite, 12f, 436f, 1016f, 40f);
            var aviso = UIKit.Texto(gen, fonte, "notebook da empresa: o acesso fica registrado", 11, corApagado, TextAnchor.MiddleRight);
            UIKit.Posicionar(aviso.rectTransform, 620f, 440f, 408f, 30f);
            paginaGenerica = gen.gameObject;

            paginaPortal = MontarPortal(nav);
            paginaForum = MontarDesligados(nav);
        }

        void MarcarAbaSite(int qual)
        {
            for (int i = 0; i < fundosAbasSite.Count; i++) fundosAbasSite[i].color = i == qual ? corFundo : corLateral;
        }

        void MostrarSiteGenerico()
        {
            paginaGenerica.SetActive(true);
            paginaPortal.SetActive(false);
            paginaForum.SetActive(false);
        }

        // ---------------------------------------------------------------- Portal Agora
        GameObject MontarPortal(RectTransform nav)
        {
            var p = UIKit.Painel(nav, "Pagina_Portal", corFundo);
            UIKit.Posicionar(p, 0f, 80f, 1040f, 486f);
            var topo = UIKit.Painel(p, "Topo", UIKit.Cor("b3261e"));
            UIKit.Posicionar(topo, 0f, 0f, 1040f, 50f);
            var logo = UIKit.Texto(topo, fonte, "<b>PORTAL AGORA</b>", 28, Color.white, TextAnchor.MiddleLeft);
            UIKit.Posicionar(logo.rectTransform, 18f, 0f, 400f, 50f);
            portalData = UIKit.Texto(topo, fonte, "", 13, UIKit.Cor("fbd3cf"), TextAnchor.MiddleRight);
            UIKit.Posicionar(portalData.rectTransform, 600f, 0f, 420f, 50f);

            portalManchete = UIKit.Texto(p, fonte, "", 21, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(portalManchete.rectTransform, 18f, 60f, 660f, 56f);
            var foto = UIKit.Imagem(p, "Foto", FotoManchete());
            UIKit.Posicionar(foto.rectTransform, 18f, 120f, 660f, 140f);
            portalLegenda = UIKit.Texto(p, fonte, "", 11, corApagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(portalLegenda.rectTransform, 18f, 262f, 660f, 16f);
            portalTexto = UIKit.Texto(p, fonteLonga, "", 14, corTexto, TextAnchor.UpperLeft);
            portalTexto.lineSpacing = 1.1f;
            UIKit.Posicionar(portalTexto.rectTransform, 18f, 284f, 660f, 140f);

            var mais = UIKit.Texto(p, fonte, "<b>Mais lidas</b>", 16, UIKit.Cor("b3261e"), TextAnchor.UpperLeft);
            UIKit.Posicionar(mais.rectTransform, 706f, 62f, 316f, 22f);
            var traco = UIKit.Painel(p, "Traco", UIKit.Cor("b3261e"));
            UIKit.Posicionar(traco, 706f, 86f, 316f, 2f);
            portalMais = UIKit.Texto(p, fonte, "", 14, corTexto, TextAnchor.UpperLeft);
            portalMais.lineSpacing = 1.2f;
            UIKit.Posicionar(portalMais.rectTransform, 706f, 96f, 316f, 320f);

            var anuncio = UIKit.Painel(p, "Anuncio_ANC", UIKit.Cor("fdecea"));
            UIKit.Posicionar(anuncio, 0f, 436f, 1040f, 50f);
            UIKit.Texto(anuncio, fonte, "<b>Viu algo suspeito?</b> Disque 0800-ANC-0000. Denunciar é proteger.", 15, UIKit.Cor("a12a1e"), TextAnchor.MiddleCenter);
            p.gameObject.SetActive(false);
            return p.gameObject;
        }

        void MostrarPortal()
        {
            paginaGenerica.SetActive(false);
            paginaForum.SetActive(false);
            paginaPortal.SetActive(true);
            int dia = estado != null ? estado.dia : 1;
            portalData.text = RoteiroDias.NomeDia(dia).ToLowerInvariant() + "  ·  edição das " + (estado != null ? estado.Hora : "09:00");
            portalManchete.text = "<b>" + RoteiroDias.Manchete(dia) + "</b>";
            portalLegenda.text = RoteiroPanteao.Legenda(dia);
            // O corpo reaproveita a página de notícias (sem as 4 primeiras linhas: logo, data, linha em branco e manchete).
            var linhas = RoteiroSites.Pagina(estado, RoteiroSites.SitePortal, acoesDoSite).Split('\n');
            portalTexto.text = UIKit.Legivel(string.Join("\n", linhas, Mathf.Min(4, linhas.Length), Mathf.Max(0, linhas.Length - 4)));
            var mais = RoteiroPanteao.MaisLidas(dia);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < mais.Length; i++) sb.Append("<color=#b3261e><b>" + (i + 1) + "</b></color>  " + mais[i] + "\n\n");
            portalMais.text = sb.ToString();
        }

        // ---------------------------------------------------------------- desligados.net
        GameObject MontarDesligados(RectTransform nav)
        {
            Color fundo = UIKit.Cor("111316"), cartao = UIKit.Cor("1b1e22"), verde = UIKit.Cor("9be37a"), claro = UIKit.Cor("e6e6e6"), cinza = UIKit.Cor("8b9098");
            var p = UIKit.Painel(nav, "Pagina_Desligados", fundo);
            UIKit.Posicionar(p, 0f, 80f, 1040f, 486f);

            var topo = UIKit.Painel(p, "Topo", cartao);
            UIKit.Posicionar(topo, 0f, 0f, 1040f, 44f);
            var logo = UIKit.Texto(topo, fonte, "<b>desligados.net</b>", 20, verde, TextAnchor.MiddleLeft);
            UIKit.Posicionar(logo.rectTransform, 16f, 0f, 220f, 44f);
            var busca = UIKit.Painel(topo, "Busca", UIKit.Cor("26292e"));
            UIKit.Posicionar(busca, 250f, 8f, 420f, 28f);
            UIKit.Arredondar(busca, 14);
            UIKit.Texto(busca, fonte, "   buscar em desligados", 13, cinza, TextAnchor.MiddleLeft);
            var usuario = UIKit.Texto(topo, fonte, "anon_22andar  ·  14 pts", 13, claro, TextAnchor.MiddleRight);
            UIKit.Posicionar(usuario.rectTransform, 700f, 0f, 324f, 44f);

            var sb = new System.Text.StringBuilder("<b>comunidades</b>\n\n");
            foreach (var c in RoteiroPanteao.Comunidades)
                sb.Append(c == "d/todas" ? "<color=#9be37a><b>" + c + "</b></color>\n" : c + "\n");
            var lista = UIKit.Texto(p, fonte, sb.ToString(), 14, cinza, TextAnchor.UpperLeft);
            lista.lineSpacing = 1.3f;
            UIKit.Posicionar(lista.rectTransform, 16f, 58f, 160f, 400f);

            rolagemFeed = UIKit.Rolagem(p, fundo, out feedForum, 8);
            UIKit.Posicionar((RectTransform)rolagemFeed.transform, 186f, 54f, 540f, 426f);

            var sobre = UIKit.Painel(p, "Sobre", cartao);
            UIKit.Posicionar(sobre, 740f, 54f, 286f, 92f);
            UIKit.Arredondar(sobre, 6);
            var tSobre = UIKit.Texto(sobre, fonte, "<b>Sobre</b>\n<color=#8b9098>fórum de quem desligou a própria IA em 2029. moderado.</color>", 13, claro, TextAnchor.UpperLeft);
            UIKit.Ancorar(tSobre.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 8), new Vector2(-10, -8));
            var regras = UIKit.Painel(p, "Regras", cartao);
            UIKit.Posicionar(regras, 740f, 154f, 286f, 150f);
            UIKit.Arredondar(regras, 6);
            var tRegras = UIKit.Texto(regras, fonte, "<b>Regras</b>\n<color=#8b9098>" + string.Join("\n", RoteiroPanteao.Regras) + "</color>", 13, claro, TextAnchor.UpperLeft);
            tRegras.lineSpacing = 1.2f;
            UIKit.Ancorar(tRegras.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 8), new Vector2(-10, -8));
            var anc = UIKit.Painel(p, "Aviso_ANC", UIKit.Cor("b3261e"));
            UIKit.Posicionar(anc, 740f, 312f, 286f, 92f);
            UIKit.Arredondar(anc, 6);
            var dentro = UIKit.Painel(anc, "Fundo", UIKit.Cor("2a1513"));
            UIKit.Ancorar(dentro, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            UIKit.Arredondar(dentro, 5);
            var tAnc = UIKit.Texto(dentro, fonte, "<b>Aviso da ANC</b>\nEste fórum é monitorado conforme a Lei 14.229. Conteúdo pode ser removido sem aviso.", 12, UIKit.Cor("f0b2a8"), TextAnchor.UpperLeft);
            UIKit.Ancorar(tAnc.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-8, -6));

            p.gameObject.SetActive(false);
            return p.gameObject;
        }

        void MostrarDesligados()
        {
            paginaGenerica.SetActive(false);
            paginaPortal.SetActive(false);
            paginaForum.SetActive(true);
            Color cartao = UIKit.Cor("1b1e22"), claro = UIKit.Cor("e6e6e6");
            UIKit.LimparFilhos(feedForum);
            foreach (var post in RoteiroPanteao.Posts(estado))
            {
                var c = UIKit.Painel(feedForum, "Post", cartao);
                UIKit.Arredondar(c, 6);
                var le = c.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 104f;
                var votos = UIKit.Texto(c, fonteLonga, "<color=#9be37a>^</color>\n<b>" + post.votos + "</b>\n<color=#8b9098>v</color>", 13, claro, TextAnchor.UpperCenter);
                UIKit.Posicionar(votos.rectTransform, 4f, 8f, 52f, 70f);
                string etiqueta = post.etiqueta == null ? "" :
                    post.etiqueta == "removido" ? "   <color=#f0857a>[removido]</color>" : "   <color=#9be37a>[" + post.etiqueta + "]</color>";
                var cab = UIKit.Texto(c, fonte, "<color=#9be37a>" + post.comunidade + "</color>  ·  por " + post.autor + etiqueta, 12, UIKit.Cor("8b9098"), TextAnchor.UpperLeft);
                UIKit.Posicionar(cab.rectTransform, 60f, 8f, 460f, 18f);
                var titulo = UIKit.Texto(c, fonte, "<b>" + post.titulo + "</b>", 16, claro, TextAnchor.UpperLeft);
                UIKit.Posicionar(titulo.rectTransform, 60f, 26f, 460f, 22f);
                var trecho = UIKit.Texto(c, fonteLonga, post.trecho, 13, UIKit.Cor("b5b8bd"), TextAnchor.UpperLeft);
                UIKit.Posicionar(trecho.rectTransform, 60f, 50f, 460f, 34f);
                var rodape = UIKit.Texto(c, fonte, post.comentarios == 0 ? "comentários fechados" : post.comentarios + " comentários", 11, UIKit.Cor("8b9098"), TextAnchor.UpperLeft);
                UIKit.Posicionar(rodape.rectTransform, 60f, 86f, 460f, 16f);
            }
            Canvas.ForceUpdateCanvases();
            rolagemFeed.verticalNormalizedPosition = 1f;
        }

        // =====================================================================
        // Pastas
        // =====================================================================
        void MontarJanelaPastas()
        {
            NovaJanela(raizTela, App.Pastas, "Pastas", 200f, 80f, 640f, 400f, false, out var c);
            var lateral = UIKit.Painel(c, "Lateral", corLateral);
            UIKit.Posicionar(lateral, 0f, 0f, 170f, 359f);
            fundosPastas.Clear();
            var nomes = RoteiroPanteao.Pastas;
            for (int i = 0; i < nomes.Length; i++)
            {
                string nome = nomes[i];
                var b = UIKit.Botao(lateral, fonte, nome, () => AbrirPasta(nome), corLateral, corTexto, 14);
                UIKit.Posicionar((RectTransform)b.transform, 6f, 8f + i * 36f, 158f, 32f);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                fundosPastas[nome] = b.GetComponent<Image>();
            }
            pastasTitulo = UIKit.Texto(c, fonte, "", 18, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(pastasTitulo.rectTransform, 190f, 14f, 430f, 26f);
            pastasArquivos = UIKit.Texto(c, fonte, "", 15, corTexto, TextAnchor.UpperLeft);
            pastasArquivos.lineSpacing = 1.4f;
            UIKit.Posicionar(pastasArquivos.rectTransform, 190f, 50f, 430f, 300f);
        }

        void AbrirPasta(string nome)
        {
            if (nome == "Pedido Já") { AbrirCelular(); return; }
            AbrirApp(App.Pastas, false);
            foreach (var kv in fundosPastas) kv.Value.color = kv.Key == nome ? corPrincipal : corLateral;
            pastasTitulo.text = "<b>" + nome + "</b>";
            var arquivos = RoteiroPanteao.ArquivosDaPasta(nome);
            pastasArquivos.text = nome == "nao_abrir"
                ? "<color=#7e8087>" + arquivos[0] + "</color>"
                : "<color=#64baff>■</color>  " + string.Join("\n<color=#64baff>■</color>  ", arquivos);
        }

        // =====================================================================
        // Pedido Já: o app abre no celular. Até o celular 3D existir, ele aparece como um aparelho
        // desenhado por cima da área de trabalho (provisório).
        // =====================================================================
        void MontarCelular()
        {
            var corpo = UIKit.Painel(raizTela, "Janela_Celular", UIKit.Cor("1c1c1e"));
            UIKit.Posicionar(corpo, 384f, 40f, 272f, 508f);
            UIKit.Arredondar(corpo, 24);
            UIKit.SombraDura(corpo);
            var tela = UIKit.Painel(corpo, "Tela", Color.white);
            UIKit.Posicionar(tela, 10f, 14f, 252f, 480f);
            UIKit.Arredondar(tela, 14);
            tela.gameObject.AddComponent<RectMask2D>();
            var topo = UIKit.Painel(tela, "Topo", UIKit.Cor("e8574a"));
            UIKit.Posicionar(topo, 0f, 0f, 252f, 48f);
            UIKit.Texto(topo, fonte, "<b>Pedido Já</b>", 20, Color.white, TextAnchor.MiddleCenter);
            rolagemCelular = UIKit.Rolagem(tela, Color.white, out conteudoCelular, 6);
            UIKit.Posicionar((RectTransform)rolagemCelular.transform, 8f, 54f, 236f, 290f);
            var go = new GameObject("Acoes_Celular", typeof(RectTransform), typeof(VerticalLayoutGroup));
            acoesCelular = (RectTransform)go.transform;
            acoesCelular.SetParent(tela, false);
            UIKit.Posicionar(acoesCelular, 10f, 350f, 232f, 84f);
            var vl = go.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 6f;
            vl.childControlHeight = vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            var guardar = UIKit.Botao(tela, fonte, "Guardar o celular", () => FecharApp(App.Celular), UIKit.Cor("eef0f3"), corTexto, 14);
            UIKit.Posicionar((RectTransform)guardar.transform, 10f, 440f, 232f, 32f);
            UIKit.Arredondar(guardar, 6);
            janelas[App.Celular] = corpo.gameObject;
            corpo.gameObject.SetActive(false);
        }

        void AbrirCelular()
        {
            AbrirApp(App.Celular, false);
            var acoes = new List<(string rotulo, System.Action acao)>();
            string texto = RoteiroSites.Pagina(estado, RoteiroSites.SiteDelivery, acoes);
            var linhas = texto.Split('\n'); // sem o logo (já está no topo do app)
            UIKit.LimparFilhos(conteudoCelular);
            UIKit.Linha(conteudoCelular, fonte, UIKit.Legivel(string.Join("\n", linhas, 1, linhas.Length - 1)), 14, corTexto);
            UIKit.LimparFilhos(acoesCelular);
            foreach (var a in acoes)
            {
                var acao = a.acao;
                var b = UIKit.Botao(acoesCelular, fonte, a.rotulo, () => { acao(); AbrirCelular(); }, UIKit.Cor("e8574a"), Color.white, 14);
                var le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 36f;
                UIKit.Arredondar(b, 6);
            }
            Canvas.ForceUpdateCanvases();
            rolagemCelular.verticalNormalizedPosition = 1f;
        }

        // =====================================================================
        // Janelas
        // =====================================================================
        void AbrirApp(App app) => AbrirApp(app, true);

        void AbrirApp(App app, bool preparar)
        {
            appAtual = app;
            foreach (var kv in janelas) if (kv.Value != null) kv.Value.SetActive(kv.Key == app);
            if (!preparar) return;
            switch (app)
            {
                case App.PomboMail: MostrarPastaEmail(pastaEmail); break;
                case App.Navegador: if (enderecoSite != null) AbrirSite(site, false); break;
                case App.Pastas: AbrirPasta("Trabalho"); break;
                case App.Celular: AbrirCelular(); break;
                case App.Concord:
                    if (TelaAtual() == 3 && aba == 0) { naoLidas = 0; AtualizarAbas(); }
                    break;
            }
        }

        void FecharApp(App app)
        {
            // Em chamada, o Concord não fecha (a daily não espera).
            if (app == App.Concord && estado != null && estado.chamadaEmAndamento) return;
            if (janelas.TryGetValue(app, out var j) && j != null) j.SetActive(false);
            if (appAtual == app) appAtual = App.Nenhum;
        }

        /// <summary>Chamado pelo AtualizarTela: a chamada abre o Concord; o toque mostra a notificação.</summary>
        void AtualizarTelaPanteao(int t)
        {
            if (janelas.Count == 0) return;
            if (t == 2 && appAtual != App.Concord) AbrirApp(App.Concord, false);
            if (!tocando) notificacaoDispensada = false;
        }

        /// <summary>A cada quadro: relógio, data, badges, widget do ar (quando o dia muda) e notificação.</summary>
        void AtualizarPanteao()
        {
            if (relogioGrande == null || estado == null) return;
            string dia = RoteiroDias.NomeDia(estado.dia).ToLowerInvariant();
            textoRelogio.text = dia + "  ·  " + estado.Hora;
            relogioGrande.text = estado.Hora;
            dataGrande.text = dia + "  ·  sprint 14, dia " + estado.dia;
            if (diaDoAr != estado.dia)
            {
                diaDoAr = estado.dia;
                AtualizarAr(estado.dia);
            }
            int emails = EmailsNaoLidos();
            badgePombo.SetActive(emails > 0);
            textoBadgePombo.text = emails.ToString();
            badgeConcord.SetActive(naoLidas > 0);
            textoBadgeConcord.text = naoLidas > 9 ? "9+" : naoLidas.ToString();
            bool mostrar = tocando && !notificacaoDispensada && appAtual != App.Concord;
            if (notificacao.activeSelf != mostrar)
            {
                notificacao.SetActive(mostrar);
                if (mostrar && estado != null)
                    textoNotificacao.text = "<b>" + RoteiroChamadas.DoDia(estado, estado.dia).quem + "</b> está chamando";
            }
        }
    }
}

