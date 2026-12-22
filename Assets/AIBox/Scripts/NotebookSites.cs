using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Navegação do Kez(i)avana (como no aluOS): barra de endereço digitável, voltar, Alulugle (início e busca),
    /// Clima da Selva de Pedra (climaselva.com, 7 dias) e a página 404. Os sites antigos (Portal Agora, desligados.net,
    /// PomboMail, páginas de texto) continuam em NotebookPanteao/NotebookTrabalho; aqui eles são achados pelo endereço.
    /// </summary>
    public partial class NotebookTrabalho
    {
        const string EnderecoInicio = "alulugle.com", EnderecoClima = "climaselva.com";

        InputField campoEndereco;
        Button botaoVoltarSite;
        readonly List<string> historicoSites = new List<string>();
        string enderecoAtual;
        readonly List<GameObject> paginasNavegador = new List<GameObject>();
        GameObject paginaInicio, paginaBusca, paginaClima, pagina404;
        InputField campoBuscaInicio, campoBuscaResultados;
        RectTransform listaResultados;
        ScrollRect rolagemResultados;
        Text textoQtdResultados, texto404;
        // clima
        Text climaTitulo, climaAgoraTemp, climaAgoraCond, climaAgoraExtra, climaConselho;
        RawImage climaAgoraIcone;
        readonly List<(Text dia, RawImage icone, Text max, Text min, Text ar)> climaDias = new List<(Text, RawImage, Text, Text, Text)>();

        /// <summary>Um site que a busca acha: endereço, título, descrição e palavras-chave (sem acento).</summary>
        struct ResultadoBusca
        {
            public string url, titulo, descricao, chaves;
            public ResultadoBusca(string url, string titulo, string descricao, string chaves) { this.url = url; this.titulo = titulo; this.descricao = descricao; this.chaves = chaves; }
        }

        static readonly ResultadoBusca[] indiceBusca =
        {
            new ResultadoBusca("agora.com.br", "Portal Agora · notícias", "As manchetes de hoje, o tempo e o que a ANC quer que você saiba.", "noticias jornal portal agora manchete anc"),
            new ResultadoBusca("desligados.net/d/todas", "desligados.net · d/todas", "Fórum de quem desligou a própria IA em 2029. Moderado.", "forum desligados ia saudade 2029 3h03 relato"),
            new ResultadoBusca("neonduelo.gg/ranking", "NEON DUELO · ranking", "O ranking do jogo de luta mais jogado do 22º andar.", "jogo neon duelo ranking luta videogame"),
            new ResultadoBusca("doghub.com/eu", "DogHub · seus repositórios", "Código, commits e aquele projeto que você nunca terminou.", "github doghub codigo repositorio commit"),
            new ResultadoBusca("ligadin.com/feed", "Feed | LigadIn", "Posts de gratidão corporativa e vagas sênior que pagam como estágio.", "linkedin ligadin vagas emprego feed"),
            new ResultadoBusca("pombomail.com/entrada", "PomboMail · caixa de entrada", "Seus e-mails. O pombo entrega, às vezes.", "email pombo mail caixa entrada mae"),
            new ResultadoBusca("pedidoja.com.br", "Pedido Já · peça agora", "Marmita, mercado e farmácia. Entrega pelo celular.", "comida delivery pedido ja marmita fome farmacia"),
            new ResultadoBusca(EnderecoClima, "Clima da Selva de Pedra", "Previsão de 7 dias, índice do ar e quando a chuva ácida chega.", "clima tempo previsao chuva acida ar fuligem garoa"),
            new ResultadoBusca(RoteiroPilha.Endereco, "pileunderflow · perguntas de programação", "A gente dá a dica e o exemplo. A lógica é sua.", "programacao codigo javascript duvida ajuda dica resposta pergunta pilha stack overflow stackoverflow pile underflow"),
        };

        // =====================================================================
        // Montagem (chamada pelo MontarNavegadorPanteao)
        // =====================================================================
        void MontarBarraEndereco(RectTransform nav)
        {
            botaoVoltarSite = TemaAero.Botao(nav, fonte, "<b><</b>", VoltarSite, 15);
            UIKit.Posicionar((RectTransform)botaoVoltarSite.transform, 12f, 44f, 34f, 28f);
            var inicio = TemaAero.Botao(nav, fonte, "Início", () => Navegar(EnderecoInicio, true), 14);
            UIKit.Posicionar((RectTransform)inicio.transform, 52f, 44f, 70f, 28f);
            campoEndereco = UIKit.Campo(nav, fonte, "digite um endereço ou pesquise no Alulugle", false, 14, UIKit.Cor("eef0f3"), corTexto, corApagado, corTexto);
            UIKit.Posicionar((RectTransform)campoEndereco.transform, 130f, 44f, 898f, 28f);
            UIKit.Arredondar(campoEndereco, 14);
            enderecoSite = campoEndereco.textComponent;
            // O campo tem só 28 px: com a margem padrão (6 px) a linha não cabe e o Text corta tudo.
            foreach (var g in new[] { campoEndereco.textComponent, (Text)campoEndereco.placeholder })
            {
                UIKit.Ancorar(g.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 1), new Vector2(-16, -1));
                g.verticalOverflow = VerticalWrapMode.Overflow;
            }
            campoEndereco.onSubmit.AddListener(t => Navegar(t, true));
        }

        void MontarPaginasNovas(RectTransform nav)
        {
            paginasNavegador.Clear();
            paginasNavegador.Add(paginaGenerica);
            paginasNavegador.Add(paginaPortal);
            paginasNavegador.Add(paginaForum);
            paginasNavegador.Add(paginaPombo);
            paginaInicio = MontarAlulugle(nav);
            paginaBusca = MontarResultados(nav);
            paginaClima = MontarClima(nav);
            pagina404 = Montar404(nav);
            paginaPilha = MontarPilha(nav);
            paginasNavegador.AddRange(new[] { paginaInicio, paginaBusca, paginaClima, pagina404, paginaPilha });
        }

        static RectTransform NovaPagina(RectTransform nav, string nome, Color fundo)
        {
            var p = UIKit.Painel(nav, nome, fundo);
            UIKit.Posicionar(p, 0f, 80f, 1040f, 486f);
            p.gameObject.SetActive(false);
            return p;
        }

        /// <summary>Mostra uma página do navegador e esconde as outras.</summary>
        void MostrarPagina(GameObject pagina)
        {
            foreach (var p in paginasNavegador) if (p != null) p.SetActive(p == pagina);
        }

        // ---------------------------------------------------------------- Alulugle (início)
        static string LogoAlulugle(int tamanho)
        {
            string[] cores = { "2f6bff", "e0413a", "f2a23a", "2f6bff", "3aa34a" };
            var sb = new System.Text.StringBuilder("<size=" + tamanho + "><b>");
            string nome = "Alulugle";
            for (int i = 0; i < nome.Length; i++) sb.Append("<color=#" + cores[i % 5] + ">" + nome[i] + "</color>");
            return sb.Append("</b></size>").ToString();
        }

        GameObject MontarAlulugle(RectTransform nav)
        {
            var p = NovaPagina(nav, "Pagina_Alulugle", Color.white);
            var logo = UIKit.Texto(p, fonteRelogio, LogoAlulugle(64), 64, corTexto, TextAnchor.MiddleCenter);
            UIKit.Posicionar(logo.rectTransform, 0f, 40f, 1040f, 90f);
            campoBuscaInicio = UIKit.Campo(p, fonte, "pesquise na selva de pedra ou digite um endereço", false, 16, UIKit.Cor("f3f6f8"), corTexto, corApagado, corTexto);
            UIKit.Posicionar((RectTransform)campoBuscaInicio.transform, 240f, 150f, 560f, 40f);
            UIKit.Arredondar(campoBuscaInicio, 18);
            campoBuscaInicio.onSubmit.AddListener(t => Pesquisar(t));
            var pesq = TemaAero.Botao(p, fonte, "Pesquisar no Alulugle", () => Pesquisar(campoBuscaInicio.text), 14);
            UIKit.Posicionar((RectTransform)pesq.transform, 330f, 204f, 180f, 30f);
            var sorte = TemaAero.Botao(p, fonte, "Estou com sorte", () => EstouComSorte(campoBuscaInicio.text), 14);
            UIKit.Posicionar((RectTransform)sorte.transform, 530f, 204f, 180f, 30f);

            (string url, string icone, string nome)[] atalhos =
            {
                ("agora.com.br", "notas", "Portal Agora"), ("desligados.net/d/todas", "kez", "desligados"), ("pombomail.com/entrada", "pombo", "PomboMail"),
                ("doghub.com/eu", "doghub", "DogHub"), ("ligadin.com/feed", "ligadin", "LigadIn"), (RoteiroPilha.Endereco, "pilha", "pileunderflow"), (EnderecoClima, "clima", "Clima"),
            };
            for (int i = 0; i < atalhos.Length; i++)
            {
                var a = atalhos[i];
                var b = UIKit.Botao(p, fonte, a.nome, () => Navegar(a.url, true), Color.white, corTexto, 13);
                UIKit.Posicionar((RectTransform)b.transform, 524f - atalhos.Length * 52f + i * 104f, 262f, 96f, 92f);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.LowerCenter;
                UIKit.Ancorar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(2, 6), new Vector2(-2, 0));
                var ic = UIKit.Imagem((RectTransform)b.transform, "Icone", PixelIcone.Textura(a.icone));
                UIKit.Posicionar(ic.rectTransform, 32f, 12f, 32f, 32f);
            }
            var rodape = UIKit.Texto(p, fonte, "Alulugle oferecido em: <b>Português</b> · <b>Concretês</b> · <b>Pombês</b>", 13, corApagado, TextAnchor.MiddleCenter);
            UIKit.Posicionar(rodape.rectTransform, 0f, 420f, 1040f, 30f);
            return p.gameObject;
        }

        // ---------------------------------------------------------------- Alulugle (resultados)
        GameObject MontarResultados(RectTransform nav)
        {
            var p = NovaPagina(nav, "Pagina_Busca", Color.white);
            var logo = UIKit.Texto(p, fonteRelogio, LogoAlulugle(30), 30, corTexto, TextAnchor.MiddleLeft);
            UIKit.Posicionar(logo.rectTransform, 24f, 10f, 180f, 44f);
            campoBuscaResultados = UIKit.Campo(p, fonte, "pesquisar", false, 15, UIKit.Cor("f3f6f8"), corTexto, corApagado, corTexto);
            UIKit.Posicionar((RectTransform)campoBuscaResultados.transform, 210f, 14f, 520f, 36f);
            UIKit.Arredondar(campoBuscaResultados, 16);
            campoBuscaResultados.onSubmit.AddListener(t => Pesquisar(t));
            textoQtdResultados = UIKit.Texto(p, fonte, "", 13, corApagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(textoQtdResultados.rectTransform, 210f, 56f, 700f, 22f);
            rolagemResultados = UIKit.Rolagem(p, Color.white, out listaResultados, 14);
            UIKit.Posicionar((RectTransform)rolagemResultados.transform, 198f, 82f, 720f, 396f);
            return p.gameObject;
        }

        static string SemAcento(string s) => RoteiroChat.Normalizar(s);

        List<ResultadoBusca> Buscar(string q)
        {
            var r = new List<(ResultadoBusca, int)>();
            var palavras = SemAcento(q).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var indice = new List<ResultadoBusca>(indiceBusca);
            foreach (var p in RoteiroPilha.Perguntas(estado)) indice.Add(new ResultadoBusca(p.Url, p.titulo + " · pileunderflow", p.corpo, TextoDeBusca(p)));
            foreach (var item in indice)
            {
                string alvo = SemAcento(item.titulo + " " + item.descricao + " " + item.chaves + " " + item.url);
                int pontos = 0;
                foreach (var w in palavras) if (w.Length > 1 && alvo.Contains(w)) pontos++;
                if (pontos > 0) r.Add((item, pontos));
            }
            r.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            var l = new List<ResultadoBusca>();
            foreach (var x in r) l.Add(x.Item1);
            return l;
        }

        void Pesquisar(string q)
        {
            q = (q ?? "").Trim();
            if (q.Length == 0) return;
            Navegar("alulugle.com/busca?q=" + q, true);
        }

        void EstouComSorte(string q)
        {
            var r = string.IsNullOrWhiteSpace(q) ? null : Buscar(q);
            var alvo = r != null && r.Count > 0 ? r[0].url : indiceBusca[Random.Range(0, indiceBusca.Length)].url;
            Navegar(alvo, true);
        }

        void MostrarResultados(string q)
        {
            MostrarPagina(paginaBusca);
            campoBuscaResultados.text = q;
            var lista = Buscar(q);
            UIKit.LimparFilhos(listaResultados);
            string n = SemAcento(q).Trim();
            textoQtdResultados.text = "Aproximadamente " + (lista.Count * 1337).ToString("N0", new System.Globalization.CultureInfo("pt-BR")) + " resultados (0,42 segundo)" +
                                      (n == "alulugle" ? "   ·   Você quis dizer: <b>alulugle</b>" : "");
            if (lista.Count == 0)
            {
                UIKit.Linha(listaResultados, fonte, "Sua pesquisa <b>" + q + "</b> não encontrou nenhum documento na selva de pedra.\n\n" +
                                                    "<color=#7e8087>Sugestões: tente \"clima\", \"email\" ou \"comida\". Ou pergunte no desligados.net.</color>", 15, corTexto);
            }
            foreach (var item in lista)
            {
                var it = item;
                var bloco = new GameObject("Resultado", typeof(RectTransform), typeof(LayoutElement));
                var rt = (RectTransform)bloco.transform;
                rt.SetParent(listaResultados, false);
                bloco.layer = listaResultados.gameObject.layer;
                bloco.GetComponent<LayoutElement>().preferredHeight = 70f;
                var url = UIKit.Texto(rt, fonte, "kez://" + it.url, 12, UIKit.Cor("3aa34a"), TextAnchor.UpperLeft);
                UIKit.Posicionar(url.rectTransform, 0f, 0f, 680f, 16f);
                var link = UIKit.Botao(rt, fonte, it.titulo, () => Navegar(it.url, true), Color.white, UIKit.Cor("1a4fd6"), 17);
                UIKit.Posicionar((RectTransform)link.transform, -8f, 16f, 680f, 26f);
                var tl = link.GetComponentInChildren<Text>();
                tl.alignment = TextAnchor.MiddleLeft;
                var d = UIKit.Texto(rt, fonte, it.descricao, 13, corApagado, TextAnchor.UpperLeft);
                UIKit.Posicionar(d.rectTransform, 0f, 44f, 680f, 22f);
            }
            Canvas.ForceUpdateCanvases();
            rolagemResultados.verticalNormalizedPosition = 1f;
        }

        // ---------------------------------------------------------------- Clima da Selva de Pedra
        GameObject MontarClima(RectTransform nav)
        {
            var p = NovaPagina(nav, "Pagina_Clima", UIKit.Cor("eaf4f7"));
            var topo = UIKit.Painel(p, "Topo", Color.white);
            UIKit.Posicionar(topo, 0f, 0f, 1040f, 50f);
            TemaAero.Vestir(topo, TemaAero.Tarefas);
            var ic = UIKit.Imagem(topo, "Icone", PixelIcone.Textura("clima"));
            UIKit.Posicionar(ic.rectTransform, 16f, 9f, 32f, 32f);
            climaTitulo = UIKit.Texto(topo, fonte, "<b>Clima da Selva de Pedra</b>", 20, Color.white, TextAnchor.MiddleLeft);
            UIKit.Posicionar(climaTitulo.rectTransform, 58f, 0f, 500f, 50f);
            var cidade = UIKit.Texto(topo, fonte, "Cidade: <b>Selva de Pedra (SP)</b>  ·  outras cidades: indisponível", 13, UIKit.Cor("e6f4fa"), TextAnchor.MiddleRight);
            UIKit.Posicionar(cidade.rectTransform, 540f, 0f, 484f, 50f);

            // agora
            var agora = UIKit.Painel(p, "Agora", Color.white);
            UIKit.Posicionar(agora, 16f, 62f, 1008f, 150f);
            climaAgoraIcone = UIKit.Imagem(agora, "Icone", PixelIcone.Textura("tempo_acida"));
            UIKit.Posicionar(climaAgoraIcone.rectTransform, 20f, 11f, 128f, 128f);
            climaAgoraTemp = UIKit.Texto(agora, fonteRelogio, "", 56, corTexto, TextAnchor.MiddleLeft);
            UIKit.Posicionar(climaAgoraTemp.rectTransform, 170f, 20f, 200f, 70f);
            climaAgoraCond = UIKit.Texto(agora, fonte, "", 18, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(climaAgoraCond.rectTransform, 170f, 92f, 330f, 50f);
            climaAgoraExtra = UIKit.Texto(agora, fonte, "", 15, corTexto, TextAnchor.UpperLeft);
            climaAgoraExtra.lineSpacing = 1.3f;
            UIKit.Posicionar(climaAgoraExtra.rectTransform, 520f, 22f, 470f, 110f);

            // 7 dias
            climaDias.Clear();
            for (int i = 0; i < 7; i++)
            {
                var c = UIKit.Painel(p, "Dia_" + i, Color.white);
                UIKit.Posicionar(c, 16f + i * 144f, 224f, 136f, 172f);
                var dia = UIKit.Texto(c, fonte, "", 15, corTexto, TextAnchor.UpperCenter);
                UIKit.Posicionar(dia.rectTransform, 0f, 10f, 136f, 22f);
                var icd = UIKit.Imagem(c, "Icone", PixelIcone.Textura("tempo_sol"));
                UIKit.Posicionar(icd.rectTransform, 36f, 36f, 64f, 64f);
                var max = UIKit.Texto(c, fonteRelogio, "", 22, corTexto, TextAnchor.UpperCenter);
                UIKit.Posicionar(max.rectTransform, 0f, 104f, 80f, 30f);
                var min = UIKit.Texto(c, fonteRelogio, "", 18, corApagado, TextAnchor.UpperCenter);
                UIKit.Posicionar(min.rectTransform, 64f, 108f, 64f, 26f);
                var ar = UIKit.Texto(c, fonte, "", 13, corTexto, TextAnchor.UpperCenter);
                UIKit.Posicionar(ar.rectTransform, 0f, 140f, 136f, 22f);
                climaDias.Add((dia, icd, max, min, ar));
            }

            climaConselho = UIKit.Texto(p, fonte, "", 15, corTexto, TextAnchor.MiddleLeft);
            UIKit.Posicionar(climaConselho.rectTransform, 20f, 404f, 1000f, 26f);
            var fonteDados = UIKit.Texto(p, fonte, "Dados da Defesa Civil e de 3 sensores que ainda funcionam. Os conselhos são por nossa conta.", 12, corApagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(fonteDados.rectTransform, 20f, 432f, 1000f, 22f);
            return p.gameObject;
        }

        void MostrarClima()
        {
            MostrarPagina(paginaClima);
            int hoje = estado != null ? estado.dia : 1;
            var d = RoteiroClima.DoDia(hoje);
            climaAgoraIcone.texture = PixelIcone.Textura("tempo_" + d.tempo);
            climaAgoraTemp.text = "<b>" + d.max + "°C</b>";
            climaAgoraCond.text = "<b>" + d.condicao + "</b>\n<color=#7e8087>" + RoteiroDias.NomeDia(hoje).ToLowerInvariant() + "  ·  agora</color>";
            climaAgoraExtra.text =
                "Índice do ar: <color=#" + RoteiroClima.CorAr(d.ar) + "><b>" + d.ar + " · " + RoteiroClima.RotuloAr(d.ar) + "</b></color>\n" +
                "Umidade: <b>" + d.umidade + "%</b>     Vento: <b>" + d.vento + " km/h</b>\n" +
                "<color=#7e8087>" + RoteiroPanteao.ArDoDia(Mathf.Min(hoje, 3)).alerta + "</color>";
            for (int i = 0; i < climaDias.Count; i++)
            {
                var x = RoteiroClima.DoDia(hoje + i);
                var c = climaDias[i];
                c.dia.text = i == 0 ? "<b>hoje</b>" : RoteiroClima.Sigla(hoje + i);
                c.icone.texture = PixelIcone.Textura("tempo_" + x.tempo);
                c.max.text = "<b>" + x.max + "°</b>";
                c.min.text = x.min + "°";
                c.ar.text = "ar <color=#" + RoteiroClima.CorAr(x.ar) + "><b>" + x.ar + "</b></color>";
            }
            climaConselho.text = "<b>Conselho do dia:</b> " + RoteiroClima.Conselho(d.tempo);
        }

        // ---------------------------------------------------------------- 404
        GameObject Montar404(RectTransform nav)
        {
            var p = NovaPagina(nav, "Pagina_404", Color.white);
            var grande = UIKit.Texto(p, fonteRelogio, "<b>404</b>", 96, UIKit.Cor("c8d3da"), TextAnchor.MiddleCenter);
            UIKit.Posicionar(grande.rectTransform, 0f, 50f, 1040f, 120f);
            texto404 = UIKit.Texto(p, fonte, "", 17, corTexto, TextAnchor.UpperCenter);
            UIKit.Posicionar(texto404.rectTransform, 120f, 180f, 800f, 120f);
            var voltar = TemaAero.Botao(p, fonte, "Ir para o Alulugle", () => Navegar(EnderecoInicio, true), 14);
            UIKit.Posicionar((RectTransform)voltar.transform, 430f, 320f, 180f, 32f);
            return p.gameObject;
        }

        // =====================================================================
        // Navegar por endereço
        // =====================================================================

        bool voltandoSite;

        /// <summary>Mostra o endereço na barra e guarda o anterior no histórico (o "<" volta por ele).</summary>
        void DefinirEndereco(string url)
        {
            if (!voltandoSite && enderecoAtual != null && enderecoAtual != url) historicoSites.Add(enderecoAtual);
            enderecoAtual = url;
            if (botaoVoltarSite != null) botaoVoltarSite.interactable = historicoSites.Count > 0;
            if (campoEndereco != null) campoEndereco.SetTextWithoutNotify("https://" + url);
        }

        static string Limpar(string url)
        {
            url = (url ?? "").Trim();
            foreach (var pre in new[] { "https://", "http://", "kez://" })
                if (url.StartsWith(pre, System.StringComparison.OrdinalIgnoreCase)) url = url.Substring(pre.Length);
            if (url.StartsWith("www.", System.StringComparison.OrdinalIgnoreCase)) url = url.Substring(4);
            return url.TrimEnd('/');
        }

        /// <summary>Abre um endereço (digitado, de um link ou de um atalho). Texto sem ponto vira pesquisa no Alulugle.</summary>
        public void Navegar(string url, bool cobrarTempo)
        {
            url = Limpar(url);
            if (url.Length == 0) url = EnderecoInicio;
            if (url.IndexOf('.') < 0 && url != "inicio") url = "alulugle.com/busca?q=" + url; // pesquisa
            Ir(url, cobrarTempo);
        }

        void VoltarSite()
        {
            if (historicoSites.Count == 0) return;
            string anterior = historicoSites[historicoSites.Count - 1];
            historicoSites.RemoveAt(historicoSites.Count - 1);
            voltandoSite = true;
            Ir(anterior, false);
            voltandoSite = false;
        }

        void Ir(string url, bool cobrarTempo)
        {
            string minusculo = url.ToLowerInvariant();
            string host = minusculo.Split('/', '?')[0];

            // sites que já existiam (abas): o endereço leva ao número do site
            if (host == RoteiroPilha.Endereco) { AbrirPilha(url, cobrarTempo); return; }
            var enderecos = RoteiroSites.Enderecos;
            for (int i = 0; i < enderecos.Length; i++)
            {
                if (host != enderecos[i].Split('/')[0]) continue;
                if (i == RoteiroSites.SiteDelivery) { AbrirCelular(); return; }
                AbrirSite(i, cobrarTempo);
                return;
            }
            if (cobrarTempo && estado != null) estado.AvancarTempo(5f, true);
            site = -1;
            MarcarAbaSite(-1);
            DefinirEndereco(url);
            if (host == "alulugle.com" || minusculo == "inicio")
            {
                int q = url.IndexOf("busca?q=", System.StringComparison.OrdinalIgnoreCase);
                if (q >= 0) MostrarResultados(url.Substring(q + 8));
                else { MostrarPagina(paginaInicio); campoBuscaInicio.text = ""; }
                return;
            }
            if (host == EnderecoClima) { MostrarClima(); return; }
            MostrarPagina(pagina404);
            texto404.text = "A página <b>" + url + "</b> não foi encontrada.\n\n" +
                            "<color=#7e8087>Ela pode ter sido removida pela ANC, desligada da tomada ou nunca ter existido.\n" +
                            "O Kez(i)avana não guarda o que você digitou aqui. Provavelmente.</color>";
        }
    }
}
