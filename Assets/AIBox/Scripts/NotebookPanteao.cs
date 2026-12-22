using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Conteúdo dos apps do notebook: PomboMail, Kez(i)avana (Portal Agora, desligados.net e as páginas comuns),
    /// Pastas e o celular do Pedido Já. A área de trabalho, as janelas e a barra de tarefas ficam em NotebookAero.cs.
    /// </summary>
    public partial class NotebookTrabalho
    {
        enum App { Nenhum, Concord, PomboMail, Navegador, Pastas, Celular, Terminal, Peep }

        // Os apps grandes foram desenhados em 1040x566 e abrem na janela reduzidos a 78%
        // (maximizar a janela devolve o tamanho cheio, com texto maior).
        const float EscalaApp = 0.78f;

        Font fonteLonga, fonteRelogio;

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
        readonly List<int> sitesDasAbas = new List<int>();
        GameObject paginaPombo;
        GameObject paginaGenerica, paginaPortal, paginaForum;
        Text portalData, portalManchete, portalTexto, portalLegenda, portalMais;
        RectTransform feedForum;
        ScrollRect rolagemFeed;

        // Pedido Já (celular)
        RectTransform conteudoCelular, acoesCelular;
        ScrollRect rolagemCelular;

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

        static void Peca(RectTransform pai, float x, float y, float l, float a, Color c, int raio)
        {
            var p = UIKit.Painel(pai, "Peca", c);
            UIKit.Posicionar(p, x, y, l, a);
            if (raio > 0) UIKit.Arredondar(p, raio);
            p.GetComponent<Image>().raycastTarget = false;
        }

        // =====================================================================
        // PomboMail
        // =====================================================================
        void MontarPomboMail()
        {
            // Página do navegador (abaixo das abas e do endereço): 1040x486.
            var c = UIKit.Painel(painelNavegador.GetComponent<RectTransform>(), "Pagina_PomboMail", corFundo);
            UIKit.Posicionar(c, 0f, 80f, 1040f, 486f);
            paginaPombo = c.gameObject;
            paginaPombo.SetActive(false);

            var pastas = UIKit.Painel(c, "Pastas", corLateral);
            UIKit.Posicionar(pastas, 0f, 0f, 190f, 486f);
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
            UIKit.Posicionar((RectTransform)rolagemListaEmails.transform, 190f, 0f, 330f, 486f);
            var div = UIKit.Painel(c, "Divisoria", UIKit.Cor("e3e3e3"));
            UIKit.Posicionar(div, 520f, 0f, 1f, 486f);

            leituraAssunto = UIKit.Texto(c, fonte, "", 22, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(leituraAssunto.rectTransform, 540f, 18f, 480f, 60f);
            leituraDe = UIKit.Texto(c, fonte, "", 14, corApagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(leituraDe.rectTransform, 540f, 80f, 480f, 22f);
            rolagemLeitura = UIKit.Rolagem(c, corJanela, out conteudoLeitura, 6);
            UIKit.Posicionar((RectTransform)rolagemLeitura.transform, 530f, 110f, 500f, 366f);
        }

        void MostrarPomboMail()
        {
            MostrarPagina(paginaPombo);
            MostrarPastaEmail(pastaEmail);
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
            NovaJanela(App.Navegador, "Kez(i)avana", 1040f, 566f, EscalaApp, out var nav);
            painelNavegador = nav.gameObject;

            fundosAbasSite.Clear();
            sitesDasAbas.Clear();
            var favoritos = new List<string>(RoteiroSites.Favoritos) { "PomboMail", "pileunderflow" };
            for (int i = 0; i < favoritos.Count; i++)
            {
                int qual = i < RoteiroSites.Favoritos.Length ? i : i == RoteiroSites.Favoritos.Length ? RoteiroSites.SitePombo : RoteiroSites.SitePilha;
                sitesDasAbas.Add(qual);
                var b = UIKit.Botao(nav, fonte, favoritos[i], () => AbrirSite(qual, true), corLateral, corTexto, 14);
                UIKit.Posicionar((RectTransform)b.transform, 12f + i * 146f, 8f, 140f, 30f);
                UIKit.Arredondar(b, 6);
                fundosAbasSite.Add(b.GetComponent<Image>());
            }
            MontarBarraEndereco(nav); // voltar, Início e o endereço digitável (NotebookSites.cs)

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
            MontarPomboMail();
            MontarPaginasNovas(nav);
        }

        void MarcarAbaSite(int qual)
        {
            for (int i = 0; i < fundosAbasSite.Count; i++) fundosAbasSite[i].color = sitesDasAbas[i] == qual ? corFundo : corLateral;
        }

        void MostrarSiteGenerico()
        {
            MostrarPagina(paginaGenerica);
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
            MostrarPagina(paginaPortal);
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
            MostrarPagina(paginaForum);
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
        // Pedido Já: o app abre no celular. Até o celular 3D existir, ele aparece como um aparelho
        // desenhado por cima da área de trabalho (provisório).
        // =====================================================================
        void MontarCelular()
        {
            var corpo = UIKit.Painel(camadaSobre, "Janela_Celular", UIKit.Cor("1c1c1e"));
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
            celular = corpo.gameObject;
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

    }
}

