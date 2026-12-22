using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// SO do notebook no visual "Aero Morto" (port do aluOS): papel de parede, ícones arrastáveis na área de
    /// trabalho, janelas que se movem/redimensionam/minimizam (GerenciadorJanelas), barra de tarefas com
    /// Iniciar, atalhos, botões das janelas abertas, Ar, VPN e a hora do jogo; menu Iniciar, menu do botão
    /// direito, Lixeira, selo do Clima e o aviso de chamada.
    ///
    /// Camadas da tela (1040x620), de trás para a frente:
    ///   Parede → Selo do Clima → Ícones → Janelas (1040x580) → Sobre (celular, aviso) → Barra de tarefas → Menus.
    /// </summary>
    public partial class NotebookTrabalho
    {
        const float LarguraTela = 1040f, AlturaTela = 620f, AlturaTarefas = 40f;
        const float PassoIcone = 84f, LarguraIcone = 76f;

        static Texture2D texFoto;

        GerenciadorJanelas gerenciador;
        RectTransform raizTela, camadaIcones, camadaSobre, botoesTarefas, menuIniciar, menuContexto;
        Button botaoIniciar;
        GameObject celular;
        Text seloClima, chipAr;
        Image chipArFundo;
        int diaDoClima = -1;
        GameObject badgePombo, badgeConcord;
        Text textoBadgePombo, textoBadgeConcord;
        GameObject notificacao;
        Text textoNotificacao;
        bool notificacaoDispensada;

        class IconeArea
        {
            public string nome;
            public RectTransform rt;
            public Image selecao;
            public bool vaiParaLixeira;
            public System.Action abrir;
        }
        readonly List<IconeArea> icones = new List<IconeArea>();
        readonly List<IconeArea> naLixeira = new List<IconeArea>();
        IconeArea iconeLixeira, iconeSelecionado;
        RectTransform listaLixeira;

        // =====================================================================
        // Montagem
        // =====================================================================

        /// <summary>
        /// Monta o fundo da área de trabalho e a janela do Concord. Devolve o conteúdo do Concord (1040x566),
        /// onde o NotebookTrabalho põe as telas de bloqueio, chamada e trabalho.
        /// </summary>
        RectTransform MontarAreaDeTrabalho(RectTransform tela)
        {
            raizTela = tela;
            fonteLonga = UIKit.FonteTextos();
            fonteRelogio = UIKit.FonteMenu();
            icones.Clear();
            naLixeira.Clear();
            iconeSelecionado = null;

            var parede = UIKit.Imagem(tela, "Papel_de_Parede", TemaAero.PapelDeParede());
            parede.raycastTarget = true; // clicar no fundo não atravessa a tela
            parede.gameObject.AddComponent<CliqueSO>().aoClicar = CliqueNaParede;

            MontarSeloClima(tela);
            camadaIcones = Camada(tela, "Icones", 0f, LarguraTela, AlturaTela - AlturaTarefas);
            var janelas = Camada(tela, "Janelas", 0f, LarguraTela, AlturaTela - AlturaTarefas);
            gerenciador = new GerenciadorJanelas(janelas) { MargemEsquerda = PassoIcone + 8f };
            gerenciador.Mudou += RedesenharTarefas;
            camadaSobre = Camada(tela, "Sobre", 0f, LarguraTela, AlturaTela - AlturaTarefas);

            var concord = NovaJanela(App.Concord, "Concord  ·  equipe-produto", 1040f, 566f, EscalaApp, out var area);
            concord.podeFechar = () => !(estado != null && estado.chamadaEmAndamento); // a daily não espera
            return area;
        }

        /// <summary>Depois das telas do Concord: os outros apps, ícones, barra de tarefas, menus e aviso.</summary>
        void MontarAppsPanteao()
        {
            MontarNavegadorPanteao(); // o PomboMail é um site dentro do navegador
            MontarJanelaPastas();
            MontarPeep();
            MontarTerminal(); // depois das Pastas: usa o mesmo SistemaArquivos
            MontarLixeira();
            MontarCelular();
            MontarIcones();
            MontarNotificacao(camadaSobre);
            MontarBarraDeTarefas(raizTela);
            MontarMenuIniciar(raizTela);
            MontarMenuContexto(raizTela);
            diaDoClima = -1;
            AtualizarPanteao();
        }

        static RectTransform Camada(RectTransform pai, string nome, float y, float l, float a)
        {
            var go = new GameObject(nome, typeof(RectTransform));
            go.layer = pai.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(pai, false);
            UIKit.Posicionar(rt, 0f, y, l, a);
            return rt;
        }

        /// <summary>Cria a janela de um app (fechada) e devolve onde desenhar o conteúdo, no tamanho-base.</summary>
        JanelaSO NovaJanela(App app, string titulo, float baseL, float baseA, float escala, out RectTransform conteudo)
        {
            var j = gerenciador.Criar(fonte, app.ToString(), titulo, baseL, baseA, escala);
            conteudo = j.Conteudo;
            return j;
        }

        // ---------------------------------------------------------------- selo do Clima
        void MontarSeloClima(RectTransform tela)
        {
            var selo = UIKit.Painel(tela, "Selo_Clima", Color.white);
            UIKit.Posicionar(selo, LarguraTela - 268f, 10f, 256f, 30f);
            TemaAero.Vestir(selo, TemaAero.Faixa("f4fbfd", "d4ecf4"));
            selo.GetComponent<Image>().raycastTarget = false;
            var borda = UIKit.Painel(tela, "Selo_Borda", TemaAero.Borda);
            borda.SetSiblingIndex(selo.GetSiblingIndex());
            UIKit.Posicionar(borda, LarguraTela - 269f, 9f, 258f, 32f);
            borda.GetComponent<Image>().raycastTarget = false;
            seloClima = UIKit.Texto(selo, fonte, "", 14, TemaAero.Tinta, TextAnchor.MiddleCenter);
        }

        static int TemperaturaDoDia(int dia) => RoteiroClima.DoDia(dia).max;

        void AtualizarClima(int dia)
        {
            var ar = RoteiroPanteao.ArDoDia(dia);
            seloClima.text = "Clima <b>" + TemperaturaDoDia(dia) + "°</b>  ·  Ar <color=#a12a1e><b>" + ar.indice + "</b></color>  ·  " + ar.resumo;
            chipAr.text = "<b>Ar " + ar.indice + "</b>";
        }

        // =====================================================================
        // Ícones da área de trabalho (arrastar, selecionar, duplo clique abre, Lixeira)
        // =====================================================================
        void MontarIcones()
        {
            NovoIcone("Concord", "balao", "7a5af5", false, () => AbrirApp(App.Concord));
            NovoIcone("PomboMail", "carta", "3689e6", false, () => AbrirApp(App.PomboMail));
            NovoIcone("Kez(i)avana", "globo", "2ea7a0", false, () => AbrirApp(App.Navegador));
            NovoIcone("Pedido Já", "celular", "e8574a", false, AbrirCelular);
            NovoIcone("Terminal", "terminal", "0c1a1f", false, () => AbrirApp(App.Terminal));
            NovoIcone("Peep Studio", "peep", "6b4fa8", false, () => AbrirApp(App.Peep));
            foreach (var p in RoteiroPanteao.Pastas)
            {
                if (p == "Pedido Já") continue;
                string nome = p;
                NovoIcone(nome, "pasta", nome == "nao_abrir" ? "b9b4c9" : "f2c94c", true, () => AbrirPasta(nome));
            }
            iconeLixeira = NovoIcone("Lixeira", "lixeira", "8fa3ad", false, () => gerenciador.Abrir("Lixeira"));
            OrganizarIcones();
        }

        IconeArea NovoIcone(string nome, string desenho, string corHex, bool vaiParaLixeira, System.Action abrir)
        {
            var rt = UIKit.Painel(camadaIcones, "Icone_" + nome, new Color(1f, 1f, 1f, 0f)); // transparente, mas recebe o clique
            UIKit.Posicionar(rt, 0f, 0f, LarguraIcone, 76f);
            var icone = new IconeArea { nome = nome, rt = rt, vaiParaLixeira = vaiParaLixeira, abrir = abrir };
            var sel = UIKit.Painel(rt, "Selecao", new Color(0.84f, 0.94f, 0.97f, 0.55f));
            sel.GetComponent<Image>().raycastTarget = false;
            icone.selecao = sel.GetComponent<Image>();
            icone.selecao.enabled = false;
            var desenhoRt = Camada(rt, "Desenho", 4f, 40f, 40f);
            desenhoRt.anchoredPosition = new Vector2((LarguraIcone - 40f) * 0.5f, -4f);
            DesenharIcone(desenhoRt, desenho, corHex);
            var rotulo = UIKit.Texto(rt, fonte, nome, 13, UIKit.Cor("0b2a3a"), TextAnchor.UpperCenter);
            UIKit.Posicionar(rotulo.rectTransform, -4f, 46f, LarguraIcone + 8f, 30f);
            var brilho = rotulo.gameObject.AddComponent<Shadow>();
            brilho.effectColor = new Color(1f, 1f, 1f, 0.75f);
            brilho.effectDistance = new Vector2(1f, -1f);

            var arrastar = rt.gameObject.AddComponent<ArrastarSO>();
            arrastar.margem = 30f;
            arrastar.aoComecar = () => Selecionar(icone);
            arrastar.aoTocar = () => Selecionar(icone);
            arrastar.aoDuploClique = () => { Selecionar(icone); icone.abrir?.Invoke(); };
            arrastar.aoSoltar = _ => SoltouIcone(icone);
            icones.Add(icone);
            return icone;
        }

        void Selecionar(IconeArea icone)
        {
            iconeSelecionado = icone;
            foreach (var i in icones) i.selecao.enabled = i == icone;
        }

        /// <summary>Coloca os ícones na grade (colunas de cima para baixo, a partir da esquerda), como no aluOS.</summary>
        void OrganizarIcones()
        {
            int porColuna = Mathf.Max(1, Mathf.FloorToInt((AlturaTela - AlturaTarefas - 8f) / PassoIcone));
            int n = 0;
            foreach (var i in icones)
            {
                if (!i.rt.gameObject.activeSelf) continue;
                if (i == iconeLixeira)
                {
                    // A Lixeira fica no canto de baixo à direita, como no protótipo Aero Morto.
                    i.rt.anchoredPosition = new Vector2(LarguraTela - LarguraIcone - 8f, -(AlturaTela - AlturaTarefas - 84f));
                    continue;
                }
                i.rt.anchoredPosition = new Vector2(8f + (n / porColuna) * PassoIcone, -(8f + (n % porColuna) * PassoIcone));
                n++;
            }
        }

        void SoltouIcone(IconeArea icone)
        {
            if (icone == iconeLixeira || iconeLixeira == null) return;
            var a = icone.rt.anchoredPosition;
            var l = iconeLixeira.rt.anchoredPosition;
            bool emCima = Mathf.Abs(a.x - l.x) < LarguraIcone * 0.6f && Mathf.Abs(a.y - l.y) < 60f;
            if (!emCima) return;
            if (!icone.vaiParaLixeira)
            {
                // Apps não vão para a Lixeira: o ícone volta para o lado.
                icone.rt.anchoredPosition = l + new Vector2(PassoIcone, 0f);
                return;
            }
            icone.rt.gameObject.SetActive(false);
            naLixeira.Add(icone);
            if (iconeSelecionado == icone) iconeSelecionado = null;
            AtualizarLixeira();
        }

        // ---------------------------------------------------------------- desenhos dos ícones (40x40, em pixel)
        void DesenharIcone(RectTransform pai, string desenho, string corHex)
        {
            // Os ícones dos apps e pastas são os mesmos do aluOS (PixelIcone, 16x16 em escala 2).
            string doAluOS = desenho switch
            {
                "pasta" => corHex == "b9b4c9" ? "pasta_cinza" : "pasta",
                "carta" => "pombo",
                "globo" => "kez",
                "balao" => "concord",
                "lixeira" => "lixeira",
                "terminal" => "terminal",
                "peep" => "peep",
                _ => null,
            };
            var tex = doAluOS != null ? PixelIcone.Textura(doAluOS) : null;
            if (tex != null)
            {
                var img = UIKit.Imagem(pai, "Icone_" + doAluOS, tex);
                UIKit.Posicionar(img.rectTransform, 4f, 4f, 32f, 32f);
                return;
            }
            Color c = UIKit.Cor(corHex), branco = Color.white;
            switch (desenho)
            {
                case "pasta":
                    Peca(pai, 2f, 4f, 16f, 6f, c * 0.85f + new Color(0, 0, 0, 0.15f), 0);
                    Peca(pai, 0f, 8f, 40f, 30f, TemaAero.Borda * 0.9f, 0);
                    Peca(pai, 1f, 9f, 38f, 28f, c, 0);
                    Peca(pai, 1f, 9f, 38f, 2f, Color.Lerp(c, branco, 0.6f), 0);
                    break;
                case "carta":
                    Peca(pai, 0f, 7f, 40f, 28f, TemaAero.Borda, 0);
                    Peca(pai, 1f, 8f, 38f, 26f, c, 0);
                    Peca(pai, 6f, 13f, 28f, 3f, branco, 0);
                    Peca(pai, 6f, 19f, 18f, 3f, branco, 0);
                    break;
                case "balao":
                    Peca(pai, 0f, 4f, 40f, 26f, TemaAero.Borda, 0);
                    Peca(pai, 1f, 5f, 38f, 24f, c, 0);
                    Peca(pai, 6f, 29f, 8f, 7f, c, 0);
                    Peca(pai, 7f, 12f, 26f, 3f, branco, 0);
                    Peca(pai, 7f, 18f, 16f, 3f, branco, 0);
                    break;
                case "globo":
                    Peca(pai, 4f, 4f, 32f, 32f, TemaAero.Borda, 6);
                    Peca(pai, 5f, 5f, 30f, 30f, c, 6);
                    Peca(pai, 5f, 19f, 30f, 2f, branco, 0);
                    Peca(pai, 19f, 5f, 2f, 30f, branco, 0);
                    Peca(pai, 9f, 9f, 6f, 4f, Color.Lerp(c, branco, 0.5f), 0);
                    break;
                case "celular":
                    Peca(pai, 4f, 2f, 32f, 36f, UIKit.Cor("7a1d14"), 0);
                    Peca(pai, 5f, 3f, 30f, 34f, c, 0);
                    var p = UIKit.Texto(pai, fonteRelogio, "<b>P</b>", 22, branco, TextAnchor.MiddleCenter);
                    UIKit.Posicionar(p.rectTransform, 5f, 3f, 30f, 30f);
                    break;
                case "lixeira":
                    Peca(pai, 6f, 6f, 28f, 4f, TemaAero.Borda, 0);
                    Peca(pai, 15f, 3f, 10f, 3f, TemaAero.Borda, 0);
                    Peca(pai, 8f, 10f, 24f, 28f, TemaAero.Borda, 0);
                    Peca(pai, 9f, 11f, 22f, 26f, c, 0);
                    for (int i = 0; i < 3; i++) Peca(pai, 13f + i * 6f, 14f, 2f, 20f, Color.Lerp(c, branco, 0.55f), 0);
                    break;
            }
        }

        // =====================================================================
        // Lixeira
        // =====================================================================
        void MontarLixeira()
        {
            NovaJanela(App.Nenhum, "Lixeira", 420f, 260f, 1f, out var c);
            // A janela é criada com id "Nenhum": renomeia para "Lixeira" no gerenciador.
            gerenciador.Renomear(App.Nenhum.ToString(), "Lixeira");
            var go = new GameObject("Lista", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listaLixeira = (RectTransform)go.transform;
            listaLixeira.SetParent(c, false);
            UIKit.Posicionar(listaLixeira, 12f, 12f, 396f, 236f);
            var vl = go.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 6f;
            vl.childControlHeight = vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            AtualizarLixeira();
        }

        void AtualizarLixeira()
        {
            if (listaLixeira == null) return;
            UIKit.LimparFilhos(listaLixeira);
            int arquivos = sistema != null ? sistema.lixeira.Count : 0;
            if (naLixeira.Count == 0 && arquivos == 0)
            {
                var vazio = UIKit.Linha(listaLixeira, fonte, "<color=#5c7480>A Lixeira está vazia.\nArraste uma pasta da área de trabalho até a Lixeira,\nou use Excluir no explorador.</color>", 14, TemaAero.Tinta);
                vazio.alignment = TextAnchor.UpperLeft;
                return;
            }
            foreach (var icone in naLixeira)
            {
                var item = icone;
                LinhaDaLixeira(item.nome + "  <color=#5c7480>(atalho)</color>", () => Restaurar(item));
            }
            if (sistema == null) return;
            foreach (var no in sistema.lixeira)
            {
                var item = no;
                LinhaDaLixeira(item.nome, () => RestaurarArquivo(item));
            }
        }

        void LinhaDaLixeira(string rotulo, UnityEngine.Events.UnityAction restaurar)
        {
            var linha = UIKit.Painel(listaLixeira, "Item", TemaAero.Selecao);
            linha.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            var t = UIKit.Texto(linha, fonte, rotulo, 14, TemaAero.Tinta, TextAnchor.MiddleLeft);
            UIKit.Ancorar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-104, 0));
            var b = TemaAero.Botao(linha, fonte, "Restaurar", restaurar, 13);
            UIKit.Posicionar((RectTransform)b.transform, 302f, 3f, 88f, 24f);
        }

        void Restaurar(IconeArea icone)
        {
            naLixeira.Remove(icone);
            icone.rt.gameObject.SetActive(true);
            OrganizarIcones();
            AtualizarLixeira();
        }

        // =====================================================================
        // Barra de tarefas
        // =====================================================================
        void MontarBarraDeTarefas(RectTransform tela)
        {
            var barra = UIKit.Painel(tela, "Barra_de_Tarefas", Color.white);
            UIKit.Posicionar(barra, 0f, AlturaTela - AlturaTarefas, LarguraTela, AlturaTarefas);
            TemaAero.Vestir(barra, TemaAero.Tarefas);
            var linha = UIKit.Painel(barra, "Brilho", new Color(1f, 1f, 1f, 0.7f));
            UIKit.Posicionar(linha, 0f, 0f, LarguraTela, 1f);
            linha.GetComponent<Image>().raycastTarget = false;

            botaoIniciar = TemaAero.Botao(barra, fonte, "<b>Iniciar</b>", AlternarMenuIniciar, 15, TemaAero.BotaoVerde, UIKit.Cor("123d12"));
            UIKit.Posicionar((RectTransform)botaoIniciar.transform, 6f, 6f, 92f, 28f);

            // atalhos (o nome fica invisível: o teste automático acha o botão por ele)
            float x = 108f;
            Atalho(barra, ref x, "Concord", "balao", "7a5af5", () => AbrirApp(App.Concord), out badgeConcord, out textoBadgeConcord);
            Atalho(barra, ref x, "PomboMail", "carta", "3689e6", () => AbrirApp(App.PomboMail), out badgePombo, out textoBadgePombo);
            Atalho(barra, ref x, "Kez(i)avana", "globo", "2ea7a0", () => AbrirApp(App.Navegador), out _, out _);
            Atalho(barra, ref x, "Pastas", "pasta", "f2c94c", () => AbrirApp(App.Pastas), out _, out _);
            Atalho(barra, ref x, "Terminal", "terminal", "0c1a1f", () => AbrirApp(App.Terminal), out _, out _);
            Atalho(barra, ref x, "Pedido Já", "celular", "e8574a", AbrirCelular, out _, out _);
            var sep = UIKit.Painel(barra, "Separador", new Color(1f, 1f, 1f, 0.5f));
            UIKit.Posicionar(sep, x + 2f, 8f, 1f, 24f);

            botoesTarefas = Camada(barra, "Janelas_Abertas", 0f, 0f, AlturaTarefas);
            UIKit.Posicionar(botoesTarefas, x + 10f, 0f, 760f - x, AlturaTarefas);

            // bandeja: Ar, VPN e a hora do jogo
            var arFundo = UIKit.Painel(barra, "Chip_Ar", Color.white);
            UIKit.Posicionar(arFundo, 774f, 8f, 70f, 24f);
            chipArFundo = TemaAero.Vestir(arFundo, TemaAero.Faixa("fdecea", "f6c9c2"));
            chipAr = UIKit.Texto(arFundo, fonte, "", 13, UIKit.Cor("a12a1e"), TextAnchor.MiddleCenter);
            var vpn = UIKit.Painel(barra, "Chip_VPN", Color.white);
            UIKit.Posicionar(vpn, 850f, 8f, 112f, 24f);
            TemaAero.Vestir(vpn, TemaAero.Faixa("d7f0f8", "b5dcea"));
            UIKit.Texto(vpn, fonte, "VPN Vértice <color=#2e9d4a>●</color>", 13, UIKit.Cor("1d4f91"), TextAnchor.MiddleCenter);
            textoRelogio = UIKit.Texto(barra, fonteRelogio, "", 15, Color.white, TextAnchor.MiddleCenter);
            UIKit.Posicionar(textoRelogio.rectTransform, 966f, 0f, 70f, AlturaTarefas);
            var sombra = textoRelogio.gameObject.AddComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0.2f, 0.3f, 0.6f);
            sombra.effectDistance = new Vector2(1f, -1f);
            RedesenharTarefas();
        }

        void Atalho(RectTransform barra, ref float x, string nome, string desenho, string corHex, UnityEngine.Events.UnityAction acao, out GameObject badge, out Text textoBadge)
        {
            var rt = UIKit.Painel(barra, "Atalho_" + nome, new Color(1f, 1f, 1f, 0f));
            UIKit.Posicionar(rt, x, 4f, 32f, 32f);
            var b = rt.gameObject.AddComponent<Button>();
            b.onClick.AddListener(acao);
            var cores = b.colors;
            cores.highlightedColor = new Color(1f, 1f, 1f, 0.35f);
            cores.pressedColor = new Color(1f, 1f, 1f, 0.55f);
            b.colors = cores;
            // Nome (invisível), o primeiro texto do atalho: o teste automático acha o botão por ele.
            var rotulo = UIKit.Texto(rt, fonte, nome, 1, new Color(0f, 0f, 0f, 0f), TextAnchor.MiddleCenter);
            rotulo.raycastTarget = false;
            var d = Camada(rt, "Desenho", 0f, 40f, 40f);
            d.localScale = new Vector3(0.7f, 0.7f, 1f);
            d.anchoredPosition = new Vector2(2f, -2f);
            DesenharIcone(d, desenho, corHex);
            var bd = UIKit.Painel(rt, "Badge", UIKit.Cor("e5484d"));
            UIKit.Posicionar(bd, 20f, -2f, 16f, 14f);
            bd.GetComponent<Image>().raycastTarget = false;
            textoBadge = UIKit.Texto(bd, fonte, "", 10, Color.white, TextAnchor.MiddleCenter);
            badge = bd.gameObject;
            badge.SetActive(false);
            x += 36f;
        }

        /// <summary>Um botão por janela aberta (na ordem em que abriram); a focada fica "afundada".</summary>
        void RedesenharTarefas()
        {
            if (botoesTarefas == null) return;
            UIKit.LimparFilhos(botoesTarefas);
            var abertas = gerenciador.Abertas;
            float largura = abertas.Count == 0 ? 0f : Mathf.Min(150f, (botoesTarefas.rect.width - 4f * abertas.Count) / abertas.Count);
            for (int i = 0; i < abertas.Count; i++)
            {
                string id = abertas[i];
                var j = gerenciador.Janela(id);
                bool focada = gerenciador.Focada == id && !j.Minimizada;
                var b = TemaAero.Botao(botoesTarefas, fonte, j.Titulo, () => gerenciador.CliqueNaBarra(id), 13,
                    focada ? TemaAero.Faixa("a9d6ea", "6fb3d3") : TemaAero.BotaoClaro);
                UIKit.Posicionar((RectTransform)b.transform, i * (largura + 4f), 6f, largura, 28f);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                if (j.Minimizada) t.color = TemaAero.Apagado;
                // Texto vazio como primeiro texto: o teste automático não confunde este botão com o atalho do app.
                var vazio = UIKit.Texto((RectTransform)b.transform, fonte, "", 1, Color.clear, TextAnchor.MiddleCenter);
                vazio.transform.SetAsFirstSibling();
            }
        }

        // =====================================================================
        // Menu Iniciar e menu do botão direito
        // =====================================================================
        void MontarMenuIniciar(RectTransform tela)
        {
            menuIniciar = UIKit.Painel(tela, "Menu_Iniciar", TemaAero.Borda);
            UIKit.Posicionar(menuIniciar, 4f, AlturaTela - AlturaTarefas - 410f, 262f, 408f);
            UIKit.SombraDura(menuIniciar, 5f, 0.3f);
            var vidro = UIKit.Painel(menuIniciar, "Vidro", TemaAero.Corpo);
            UIKit.Ancorar(vidro, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            var topo = UIKit.Painel(vidro, "Topo", Color.white);
            UIKit.Posicionar(topo, 0f, 0f, 260f, 44f);
            TemaAero.Vestir(topo, TemaAero.BarraAtiva);
            var quem = UIKit.Texto(topo, fonte, "<b>voce@casa</b>\n<color=#5c7480>0 contatos online</color>", 13, TemaAero.Tinta, TextAnchor.MiddleLeft);
            UIKit.Ancorar(quem.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-8, 0));

            (string nome, string desenho, string cor, System.Action acao)[] itens =
            {
                ("Concord", "balao", "7a5af5", () => AbrirApp(App.Concord)),
                ("PomboMail", "carta", "3689e6", () => AbrirApp(App.PomboMail)),
                ("Kez(i)avana", "globo", "2ea7a0", () => AbrirApp(App.Navegador)),
                ("Pastas", "pasta", "f2c94c", () => AbrirApp(App.Pastas)),
                ("Terminal", "terminal", "0c1a1f", () => AbrirApp(App.Terminal)),
                ("Peep Studio", "peep", "6b4fa8", () => AbrirApp(App.Peep)),
                ("Pedido Já", "celular", "e8574a", AbrirCelular),
                ("Lixeira", "lixeira", "8fa3ad", () => gerenciador.Abrir("Lixeira")),
            };
            for (int i = 0; i < itens.Length; i++)
            {
                var item = itens[i];
                var b = UIKit.Botao(vidro, fonte, item.nome, () => { FecharMenus(); item.acao(); }, TemaAero.Corpo, TemaAero.Tinta, 15);
                UIKit.Posicionar((RectTransform)b.transform, 4f, 50f + i * 38f, 252f, 36f);
                var tItem = b.GetComponentInChildren<Text>();
                tItem.alignment = TextAnchor.MiddleLeft;
                UIKit.Ancorar(tItem.rectTransform, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-6, 0));
                var cores = b.colors;
                cores.highlightedColor = TemaAero.Selecao;
                b.colors = cores;
                var d = Camada((RectTransform)b.transform, "Desenho", 0f, 40f, 40f);
                d.localScale = new Vector3(0.65f, 0.65f, 1f);
                d.anchoredPosition = new Vector2(8f, -5f);
                DesenharIcone(d, item.desenho, item.cor);
            }
            var desligar = UIKit.Botao(vidro, fonte, "Desligar  <color=#8b6a64>(bloqueado pela TI)</color>", null, UIKit.Cor("f3e4e1"), UIKit.Cor("a12a1e"), 13);
            UIKit.Posicionar((RectTransform)desligar.transform, 4f, 362f, 252f, 38f);
            desligar.interactable = false;
            menuIniciar.gameObject.SetActive(false);
        }

        void MontarMenuContexto(RectTransform tela)
        {
            menuContexto = UIKit.Painel(tela, "Menu_Contexto", TemaAero.Borda);
            UIKit.Posicionar(menuContexto, 0f, 0f, 212f, 132f);
            UIKit.SombraDura(menuContexto, 4f, 0.3f);
            var vidro = UIKit.Painel(menuContexto, "Vidro", TemaAero.Corpo);
            UIKit.Ancorar(vidro, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            (string rotulo, System.Action acao)[] itens =
            {
                ("Organizar ícones", OrganizarIcones),
                ("Abrir Pastas", () => AbrirApp(App.Pastas)),
                ("Abrir Kez(i)avana", () => AbrirApp(App.Navegador)),
            };
            for (int i = 0; i < itens.Length; i++)
            {
                var item = itens[i];
                var b = UIKit.Botao(vidro, fonte, item.rotulo, () => { FecharMenus(); item.acao(); }, TemaAero.Corpo, TemaAero.Tinta, 14);
                UIKit.Posicionar((RectTransform)b.transform, 3f, 3f + i * 30f, 204f, 28f);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                var cores = b.colors;
                cores.highlightedColor = TemaAero.Selecao;
                b.colors = cores;
            }
            var personalizar = UIKit.Botao(vidro, fonte, "Personalizar  <color=#8b9aa3>(TI)</color>", null, TemaAero.Corpo, TemaAero.Apagado, 14);
            UIKit.Posicionar((RectTransform)personalizar.transform, 3f, 97f, 204f, 28f);
            personalizar.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            personalizar.interactable = false;
            menuContexto.gameObject.SetActive(false);
        }

        void AlternarMenuIniciar()
        {
            bool abrir = !menuIniciar.gameObject.activeSelf;
            FecharMenus();
            menuIniciar.gameObject.SetActive(abrir);
            if (abrir) menuIniciar.SetAsLastSibling();
        }

        void FecharMenus()
        {
            if (menuIniciar != null) menuIniciar.gameObject.SetActive(false);
            if (menuContexto != null) menuContexto.gameObject.SetActive(false);
        }

        /// <summary>Clique no papel de parede: esquerdo tira a seleção; direito abre o menu onde clicou.</summary>
        void CliqueNaParede(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) { Selecionar(null); FecharMenus(); return; }
            if (e.button != PointerEventData.InputButton.Right) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(raizTela, e.position, e.pressEventCamera ?? e.enterEventCamera, out var local)) return;
            // local é relativo ao centro da tela; converte para "a partir do canto superior esquerdo".
            float x = local.x + raizTela.rect.width * 0.5f, y = raizTela.rect.height * 0.5f - local.y;
            FecharMenus();
            x = Mathf.Min(x, LarguraTela - menuContexto.rect.width - 4f);
            y = Mathf.Min(y, AlturaTela - AlturaTarefas - menuContexto.rect.height - 4f);
            menuContexto.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            menuContexto.gameObject.SetActive(true);
            menuContexto.SetAsLastSibling();
        }

        /// <summary>
        /// Para a MesaTrabalho: com o notebook aproximado, o botão direito sobre a tela é do SO (menu),
        /// não da câmera.
        /// </summary>
        public bool UsaBotaoDireito(Vector2 posTela)
        {
            var cam = EfeitoPixel.CameraParaCliques();
            return raizUI != null && raizUI.activeSelf && aberto && cam != null && AreaNoMundo != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(AreaNoMundo, posTela, cam);
        }

        // =====================================================================
        // Aviso de chamada (no canto, acima da barra de tarefas)
        // =====================================================================
        void MontarNotificacao(RectTransform camada)
        {
            var card = UIKit.Painel(camada, "Notificacao", TemaAero.Borda);
            UIKit.Posicionar(card, LarguraTela - 330f, AlturaTela - AlturaTarefas - 110f, 320f, 102f);
            UIKit.SombraDura(card, 5f, 0.3f);
            var vidro = UIKit.Painel(card, "Vidro", TemaAero.Corpo);
            UIKit.Ancorar(vidro, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            var topo = UIKit.Painel(vidro, "Topo", Color.white);
            UIKit.Posicionar(topo, 0f, 0f, 318f, 24f);
            TemaAero.Vestir(topo, TemaAero.BarraAtiva);
            UIKit.Texto(topo, fonte, "   <b>Concord</b>", 13, TemaAero.Tinta, TextAnchor.MiddleLeft);
            textoNotificacao = UIKit.Texto(vidro, fonte, "", 16, TemaAero.Tinta, TextAnchor.UpperLeft);
            UIKit.Posicionar(textoNotificacao.rectTransform, 14f, 32f, 290f, 24f);
            var atender = TemaAero.Botao(vidro, fonte, "<b>Atender</b>", () => { AbrirApp(App.Concord); IniciarChamada(); }, 14, TemaAero.BotaoVerde, UIKit.Cor("123d12"));
            UIKit.Posicionar((RectTransform)atender.transform, 14f, 64f, 140f, 28f);
            var depois = TemaAero.Botao(vidro, fonte, "Depois", () => { notificacaoDispensada = true; notificacao.SetActive(false); }, 14);
            UIKit.Posicionar((RectTransform)depois.transform, 164f, 64f, 140f, 28f);
            notificacao = card.gameObject;
            notificacao.SetActive(false);
        }

        // =====================================================================
        // Abrir e fechar apps
        // =====================================================================
        void AbrirApp(App app) => AbrirApp(app, true);

        void AbrirApp(App app, bool preparar)
        {
            FecharMenus();
            if (app == App.Celular) { celular.SetActive(true); celular.transform.SetAsLastSibling(); }
            else if (app == App.PomboMail) gerenciador.Abrir(App.Navegador.ToString()); // o PomboMail é um site
            else gerenciador.Abrir(app.ToString());
            if (!preparar) return;
            switch (app)
            {
                case App.PomboMail: AbrirSite(RoteiroSites.SitePombo, false); break;
                case App.Navegador: if (campoEndereco != null) Ir(enderecoAtual ?? EnderecoInicio, false); break;
                case App.Pastas: IrPara(pastaAtual ?? sistema.Raiz); break;
                case App.Celular: AbrirCelular(); break;
                case App.Terminal: terminalFocar = true; break;
                case App.Peep: PrepararPeep(); break;
                case App.Concord:
                    if (TelaAtual() == 3 && aba == 0) { naoLidas = 0; AtualizarAbas(); }
                    break;
            }
        }

        void FecharApp(App app)
        {
            if (app == App.Celular) { if (celular != null) celular.SetActive(false); return; }
            gerenciador.Fechar(app.ToString());
        }

        bool ConcordNaFrente => gerenciador != null && gerenciador.Focada == App.Concord.ToString() && gerenciador.Visivel(App.Concord.ToString());

        /// <summary>Chamado pelo AtualizarTela: a chamada abre o Concord; o toque mostra o aviso.</summary>
        void AtualizarTelaPanteao(int t)
        {
            if (gerenciador == null) return;
            if (t == 2 && !ConcordNaFrente) AbrirApp(App.Concord, false);
            if (!tocando) notificacaoDispensada = false;
        }

        /// <summary>A cada quadro: cliques (foco, fechar menus), relógio, clima, badges e o aviso de chamada.</summary>
        void AtualizarPanteao()
        {
            if (gerenciador == null || estado == null) return;
            gerenciador.LerCliques();
            AtualizarTerminal();
            AtualizarPeep();
            if (gerenciador.CliqueNovo)
            {
                var alvo = gerenciador.UltimoAlvo.transform;
                bool noMenu = (menuIniciar != null && alvo.IsChildOf(menuIniciar)) || (menuContexto != null && alvo.IsChildOf(menuContexto)) ||
                              (botaoIniciar != null && alvo.IsChildOf(botaoIniciar.transform));
                if (!noMenu) FecharMenus();
            }
            textoRelogio.text = estado.Hora;
            if (diaDoClima != estado.dia)
            {
                diaDoClima = estado.dia;
                AtualizarClima(estado.dia);
            }
            int emails = EmailsNaoLidos();
            badgePombo.SetActive(emails > 0);
            textoBadgePombo.text = emails.ToString();
            badgeConcord.SetActive(naoLidas > 0);
            textoBadgeConcord.text = naoLidas > 9 ? "9+" : naoLidas.ToString();
            bool mostrar = tocando && !notificacaoDispensada && !ConcordNaFrente;
            if (notificacao.activeSelf != mostrar)
            {
                notificacao.SetActive(mostrar);
                if (mostrar)
                {
                    notificacao.transform.SetAsLastSibling();
                    textoNotificacao.text = "<b>" + RoteiroChamadas.DoDia(estado, estado.dia).quem + "</b> está chamando";
                }
            }
        }
    }
}
