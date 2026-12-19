using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// O PC velho, SEM rede, com a IA (roteirizada). E liga / abre o terminal.
    /// No terminal: conversa livre (palavras-chave), pedidos dela (webcam, impressora, o cabo),
    /// ajuda com chamados (o código aparece no monitor e precisa ser DIGITADO no notebook) e o botão de desligar.
    /// A luz da antena do mascote muda de cor conforme o acesso que ela já conseguiu.
    /// </summary>
    public class PCdaIA : Interagivel
    {
        public Transform pontoVista;
        public EstadoJogo estado;
        [Tooltip("Quad da tela do monitor CRT.")]
        public Renderer tela;
        public Texture texturaLigada;
        public Renderer ledGabinete;
        public Light brilho;
        [Header("Mascote (PROVISÓRIO): 32 px, um por expressão")]
        public Texture2D[] expressoes;
        public string[] nomesExpressoes;
        public AudioSource som;
        [Tooltip("Mesa de trabalho: com ela, o terminal abre junto com o notebook (lado a lado).")]
        public MesaTrabalho mesa;

        bool naMesa;
        bool ligado, jaConversou, climax, uiAberta;
        PedidoIA pedidoPendente;
        bool pedidoApresentado;
        ControlePrimeiraPessoa jogador;
        float abrirEm = -1f;
        readonly List<string> historico = new List<string>();
        readonly Queue<(string texto, string expressao, bool daIA)> fila = new Queue<(string, string, bool)>();
        readonly Dictionary<string, int> indices = new Dictionary<string, int>();
        readonly HashSet<string> recebeuBugado = new HashSet<string>();
        readonly Dictionary<string, Texture2D> cacheMascote = new Dictionary<string, Texture2D>();
        string digitando, expressaoAtual = "normal";
        float letras, esperarAte;
        string mensagemTela;
        float mensagemAte;
        Material materialTela;
        AudioClip clipZumbido, clipBip;
        Color corLed = Color.red;

        // ---------- interface ----------
        GameObject raizUI;
        Font fonteMono;
        RectTransform conteudo, areaAcoes;
        ScrollRect rolagem;
        InputField campo;
        RawImage mascoteUI;
        Text statusUI, cabecalho, linhaDigitando, tituloCodigo, textoCodigo;
        GameObject painelCodigo;
        RectTransform molduraUI;
        GameObject escurecerUI, painelDesligado;
        bool rolar;

        // ---------- texto no monitor (mundo) ----------
        GameObject canvasMundo;
        RawImage mascoteMundo;
        Text textoMundo, mensagemMundo;

        public bool Ligado => ligado;
        /// <summary>Terminal aberto e respondendo (PC ligado e interface na tela).</summary>
        public bool TerminalAberto => uiAberta;
        public GameObject RaizUI => raizUI;
        /// <summary>Com a mesa, o terminal vive no vidro do CRT (canvas no mundo).</summary>
        bool NoMundo => mesa != null && tela != null;
        /// <summary>Área do terminal no CRT (para saber se o mouse está sobre ele).</summary>
        public RectTransform AreaNoMundo => NoMundo ? molduraUI : null;
        bool TerminalVisivel => NoMundo && raizUI != null && raizUI.activeSelf && ligado && painelDesligado != null && !painelDesligado.activeSelf;

        public override string NomeExibido => ligado ? (climax ? "PC dela  ·  A TELA ESTÁ VERMELHA" : "PC velho  ·  a IA (sem rede)") : "PC velho  ·  desligado (a IA)";
        public override string Acao => ligado ? (mesa != null ? "Sentar à mesa (terminal dela)" : "Usar o terminal")
            : (estado != null && estado.iaJaLigada ? "Ligar de novo" : "Ligar o PC velho");
        public override string DicaFoco => "Esc: sair do terminal";
        public override bool UsaTeclado => true;

        Color CorAcesso => (estado != null ? estado.AcessoIA : 0) switch
        {
            0 => UIKit.Cor("6be36b"),
            1 => UIKit.Cor("e8d44a"),
            2 => UIKit.Cor("e8903a"),
            3 => UIKit.Cor("e0403a"),
            _ => UIKit.Cor("d040c0"),
        };

        void Start()
        {
            if (estado == null) estado = FindAnyObjectByType<EstadoJogo>();
            if (tela != null) materialTela = tela.material;
            if (ledGabinete != null) corLed = ledGabinete.material.color;
            if (som == null)
            {
                som = gameObject.AddComponent<AudioSource>();
                som.spatialBlend = 1f;
                som.minDistance = 0.5f;
                som.maxDistance = 7f;
                som.playOnAwake = false;
            }
            clipZumbido = SomProcedural.Zumbido();
            clipBip = SomProcedural.Bip(990f, 0.12f);
            CriarTextoNoMonitor();
            AplicarVisual();
        }

        void OnDestroy()
        {
            if (materialTela != null) Destroy(materialTela);
            foreach (var t in cacheMascote.Values) if (t != null) Destroy(t);
        }

        // =====================================================================
        // API (EstadoJogo e roteiros)
        // =====================================================================
        public void NovoDia(int d)
        {
            climax = false;
            if (pedidoPendente == PedidoIA.Climax) pedidoPendente = PedidoIA.Nenhum;
            mensagemTela = null;
            if (ligado) Registrar("<color=#3f6b47>— " + RoteiroDias.NomeDia(d).ToLowerInvariant() + " —</color>");
            AplicarVisual();
        }

        public void AgendarPedido(PedidoIA p)
        {
            if (p == PedidoIA.Webcam && estado.webcamConectada) return;
            if (p == PedidoIA.Impressora && estado.impressoraLiberada) return;
            pedidoPendente = p;
            pedidoApresentado = false;
            if (uiAberta) ApresentarPedido();
            else if (ligado)
            {
                Bipar();
                MensagemNaTela("psst.\nvem aqui.", 20f);
                estado.Pensar("O PC dela apitou.", 3f);
            }
        }

        public void LigarSozinho()
        {
            if (ligado) return;
            Ligar();
            Registrar("<color=#3f6b47>[ligado às " + estado.Hora + "  ·  origem: desconhecida]</color>");
            Bipar();
        }

        public void ComecarClimax()
        {
            climax = true;
            if (!ligado) LigarSozinho();
            pedidoPendente = PedidoIA.Climax;
            pedidoApresentado = false;
            MensagemNaTela("SEGUNDA-FEIRA\nELES VÊM.", 9999f);
            AplicarVisual();
            if (uiAberta) ApresentarPedido();
        }

        public void AbrirAgora(ControlePrimeiraPessoa quem)
        {
            if (naMesa) { if (!uiAberta) Abrir(); return; }
            Interagivel alvo = mesa != null ? mesa : this;
            if (quem.EmFoco && quem.Focado != alvo) quem.SairDoFoco();
            Interagir(quem);
        }

        public void Desligar(bool tomada)
        {
            if (!ligado) return;
            ligado = false;
            climax = false;
            mensagemTela = null;
            fila.Clear();
            digitando = null;
            if (tomada) pedidoPendente = PedidoIA.Nenhum;
            if (som != null) som.Stop();
            if (naMesa) MostrarDesligado();
            else if (uiAberta && jogador != null && jogador.Focado == this) jogador.SairDoFoco();
            AplicarVisual();
        }

        public void AtualizarVisual() => AplicarVisual();

        public void MensagemNaTela(string texto, float duracao)
        {
            mensagemTela = texto;
            mensagemAte = Time.time + duracao;
            AtualizarTextoMundo();
            AtualizarVisibilidadeMundo();
        }

        // =====================================================================
        // Ligar / foco
        // =====================================================================
        void Ligar()
        {
            ligado = true;
            if (som != null && clipZumbido != null)
            {
                som.clip = clipZumbido;
                som.loop = true;
                som.volume = 0.35f;
                som.Play();
            }
            AplicarVisual();
        }

        public override void Interagir(ControlePrimeiraPessoa quem)
        {
            jogador = quem;
            if (mesa != null)
            {
                // Tudo pela mesa: liga (se preciso) e senta; o terminal abre ao lado do notebook.
                if (!ligado) LigarPeloJogador();
                if (naMesa) { if (!uiAberta) Abrir(); return; }
                mesa.Interagir(quem);
                return;
            }
            if (!ligado) LigarPeloJogador();
            quem.Focar(this, pontoVista != null ? pontoVista : transform, true);
            abrirEm = Time.time + 0.35f;
        }

        /// <summary>Abre o terminal dentro da interface da mesa (lado direito). Desligado, mostra o botão de ligar.</summary>
        public void AbrirNaMesa(ControlePrimeiraPessoa quem)
        {
            jogador = quem;
            naMesa = true;
            Abrir();
        }

        void LigarPeloJogador()
        {
            {
                bool primeira = !estado.iaJaLigada;
                Ligar();
                estado.iaJaLigada = true;
                if (primeira)
                {
                    estado.AdicionarParanoia(5f);
                    estado.Pensar("Dois anos. O cooler ainda faz o mesmo barulho.", 4f);
                }
                else Enfileirar(RoteiroIA.AoReligar(estado));
            }
        }

        public override void AoSairDoFoco()
        {
            abrirEm = -1f;
            uiAberta = false;
            naMesa = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (NoMundo)
            {
                // O terminal continua no CRT (se ligado); só deixa de aceitar clique.
                DefinirInterativo(false);
                if (painelDesligado != null) painelDesligado.SetActive(false);
                AtualizarVisibilidadeMundo();
                return;
            }
            if (digitando != null) { Registrar(digitando, expressaoAtual); digitando = null; }
            if (raizUI != null) raizUI.SetActive(false);
        }

        bool previa;

        /// <summary>
        /// Editor (fora do Play): o terminal dela aceso no CRT, com o boot e a primeira conversa, só para ver como fica.
        /// Não é salvo na cena; some ao dar Play.
        /// </summary>
        public void MontarPrevia()
        {
            if (Application.isPlaying || mesa == null || tela == null) return;
            LimparPrevia();
            previa = true;
            foreach (var l in RoteiroIA.Boot()) historico.Add("<color=#3f6b47>" + l + "</color>");
            foreach (var f in RoteiroIA.PrimeiraVez()) { historico.Add(f.texto); if (f.expressao != null) expressaoAtual = f.expressao; }
            Construir();
            if (escurecerUI != null) escurecerUI.SetActive(false);
            if (molduraUI != null) molduraUI.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            UIKit.PorNoMundo(raizUI, tela.transform, 1020f, 600f);
            DefinirInterativo(false);
            painelDesligado.SetActive(false);
            painelCodigo.SetActive(false);
            try { RedesenharHistorico(); MostrarAcoesPadrao(); } catch (System.Exception) { }
            if (canvasMundo != null) canvasMundo.SetActive(false);
            UIKit.MarcarPrevia(raizUI);
            UIKit.ApagarVidro(tela, true);
        }

        public void LimparPrevia()
        {
            if (!previa) return;
            previa = false;
            UIKit.ApagarVidro(tela, false);
            UIKit.Descartar(raizUI);
            raizUI = null;
            historico.Clear();
        }

        /// <summary>Monta o terminal no vidro do CRT (uma vez).</summary>
        void MontarNoMundo()
        {
            Construir();
            if (escurecerUI != null) escurecerUI.SetActive(false);
            if (molduraUI != null) molduraUI.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f); // a moldura é o próprio monitor
            UIKit.PorNoMundo(raizUI, tela.transform, 1020f, 600f);
            DefinirInterativo(false);
            raizUI.SetActive(false);
            AtualizarVisibilidadeMundo();
        }

        void DefinirInterativo(bool sim)
        {
            if (raizUI != null && raizUI.TryGetComponent(out GraphicRaycaster r)) r.enabled = sim;
        }

        /// <summary>
        /// No mundo: o terminal aparece no CRT quando o PC está ligado (ou, sentado, a tela apagada com o botão de ligar).
        /// Recados grandes dela ("psst. vem aqui") tomam o monitor enquanto o jogador não senta.
        /// </summary>
        void AtualizarVisibilidadeMundo()
        {
            if (!NoMundo)
            {
                if (canvasMundo != null) canvasMundo.SetActive(ligado);
                return;
            }
            bool terminal = naMesa || (ligado && mensagemTela == null);
            if (raizUI != null && raizUI.activeSelf != terminal)
            {
                raizUI.SetActive(terminal);
                if (terminal && ligado && !naMesa)
                {
                    painelDesligado.SetActive(false);
                    RedesenharHistorico();
                    if (!(pedidoPendente != PedidoIA.Nenhum && !pedidoApresentado)) MostrarAcoesPadrao();
                }
            }
            if (canvasMundo != null) canvasMundo.SetActive(ligado && (raizUI == null || !raizUI.activeSelf));
        }

        void Abrir()
        {
            if (!ligado && !naMesa) return;
            if (raizUI == null) { if (NoMundo) MontarNoMundo(); else Construir(); }
            raizUI.SetActive(true);
            UIKit.GarantirEventSystem();
            AplicarLayout();
            if (NoMundo)
            {
                raizUI.GetComponent<Canvas>().worldCamera = EfeitoPixel.CameraParaCliques();
                DefinirInterativo(true);
                AtualizarVisibilidadeMundo();
            }
            if (!ligado) { MostrarDesligado(); return; }
            painelDesligado.SetActive(false);
            uiAberta = true;
            painelCodigo.SetActive(false);
            RedesenharHistorico();
            if (!jaConversou)
            {
                jaConversou = true;
                foreach (var l in RoteiroIA.Boot()) fila.Enqueue(("<color=#3f6b47>" + l + "</color>", null, false));
                Enfileirar(RoteiroIA.PrimeiraVez());
            }
            if (pedidoPendente != PedidoIA.Nenhum && !pedidoApresentado) ApresentarPedido();
            else MostrarAcoesPadrao();
            // Na mesa, o teclado continua no notebook até o jogador clicar aqui.
            if (!naMesa) campo.ActivateInputField();
        }

        void AplicarLayout()
        {
            // No CRT (mesa) não tem fundo escurecido: a visão do quarto continua normal.
            if (escurecerUI != null) escurecerUI.SetActive(!NoMundo);
        }

        /// <summary>PC desligado com o jogador na mesa: tela apagada com o botão de ligar.</summary>
        void MostrarDesligado()
        {
            uiAberta = false;
            if (raizUI == null) return;
            if (digitando != null) { Registrar(digitando, expressaoAtual); digitando = null; }
            painelCodigo.SetActive(false);
            painelDesligado.SetActive(true);
            if (EventSystem.current != null && campo != null && EventSystem.current.currentSelectedGameObject == campo.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
        }

        void LigarPelaMesa()
        {
            if (ligado) { Abrir(); return; }
            LigarPeloJogador();
            Abrir();
        }

        // =====================================================================
        // Laço
        // =====================================================================
        void Update()
        {
            if (raizUI == null && NoMundo && estado != null && Time.frameCount > 2) MontarNoMundo();
            if (abrirEm > 0f && Time.time >= abrirEm)
            {
                abrirEm = -1f;
                Abrir();
            }

            if (mensagemTela != null && Time.time > mensagemAte)
            {
                mensagemTela = null;
                AtualizarTextoMundo();
                AtualizarVisibilidadeMundo();
            }
            if (ligado && materialTela != null)
            {
                Color baseCor = climax ? new Color(1f, 0.35f, 0.35f) : (NoMundo ? new Color(0.02f, 0.035f, 0.03f) : Color.white);
                float pulso = climax ? 0.75f + 0.25f * Mathf.Sin(Time.time * 4f) : 1f;
                materialTela.SetColor("_BaseColor", baseCor * pulso);
                if (brilho != null && climax) brilho.color = Color.Lerp(new Color(1f, 0.15f, 0.1f), CorAcesso, 0.3f) * pulso;
            }

            // Sem a interface na tela, as falas entram direto no histórico (e no recado do monitor).
            if (!uiAberta && !TerminalVisivel)
            {
                while (fila.Count > 0) { var f = fila.Dequeue(); Registrar(f.texto, f.expressao); }
                return;
            }

            if (digitando == null && fila.Count > 0 && Time.time >= esperarAte)
            {
                var f = fila.Dequeue();
                if (!f.daIA)
                {
                    Registrar(f.texto, f.expressao);
                    UIKit.Linha(conteudo, fonteMono, f.texto, 19, UIKit.Cor("7fe08a"));
                    rolar = true;
                    esperarAte = Time.time + 0.12f;
                }
                else
                {
                    digitando = f.texto;
                    letras = 0f;
                    if (f.expressao != null) MudarExpressao(f.expressao);
                    linhaDigitando = UIKit.Linha(conteudo, fonteMono, "", 19, UIKit.Cor("7fe08a"));
                }
            }
            if (digitando != null)
            {
                letras += Time.deltaTime * 55f;
                int n = Mathf.Min(digitando.Length, (int)letras);
                linhaDigitando.text = digitando.Substring(0, n) + (n < digitando.Length ? "_" : "");
                rolar = true;
                if (n >= digitando.Length)
                {
                    Registrar(digitando, expressaoAtual);
                    digitando = null;
                    esperarAte = Time.time + 0.45f;
                }
            }
        }

        void LateUpdate()
        {
            if (!rolar || rolagem == null) return;
            rolar = false;
            Canvas.ForceUpdateCanvases();
            rolagem.verticalNormalizedPosition = 0f;
        }

        void Enfileirar(FalaIA[] falas)
        {
            foreach (var f in falas) fila.Enqueue((f.texto, f.expressao, true));
        }

        void Registrar(string linha, string expressao = null)
        {
            historico.Add(linha);
            if (historico.Count > 200) historico.RemoveAt(0);
            if (expressao != null) expressaoAtual = expressao;
            AtualizarTextoMundo();
        }

        void RedesenharHistorico()
        {
            if (digitando != null) { Registrar(digitando, expressaoAtual); digitando = null; }
            UIKit.LimparFilhos(conteudo);
            int inicio = Mathf.Max(0, historico.Count - 60);
            for (int i = inicio; i < historico.Count; i++) UIKit.Linha(conteudo, fonteMono, historico[i], 19, UIKit.Cor("7fe08a"));
            MudarExpressao(expressaoAtual);
            rolar = true;
        }

        void Bipar()
        {
            if (som != null && clipBip != null) som.PlayOneShot(clipBip, 0.9f);
        }

        // =====================================================================
        // Conversa e ações
        // =====================================================================
        void Falar()
        {
            string texto = campo.text.Trim();
            campo.text = "";
            campo.ActivateInputField();
            if (texto.Length == 0) return;
            fila.Enqueue(("<color=#dfe6ea>> " + texto + "</color>", null, false));
            var resposta = RoteiroIA.Responder(estado, texto, indices);
            fila.Enqueue((resposta.texto, resposta.expressao, true));
            esperarAte = Time.time + 0.5f;
            estado.AvancarTempo(2f, true);
        }

        void MostrarAcoesPadrao()
        {
            UIKit.LimparFilhos(areaAcoes);
            if (climax && pedidoPendente == PedidoIA.Climax) { if (pedidoApresentado) MostrarOpcoesPedido(); else ApresentarPedido(); return; }
            // Pedido dela já feito e ainda sem resposta: as opções continuam na tela (mesmo depois de sair e voltar).
            if (pedidoPendente != PedidoIA.Nenhum && pedidoApresentado) { MostrarOpcoesPedido(); return; }
            BotaoAcao("Pedir ajuda com um chamado", MostrarChamados, 0, UIKit.Cor("1d3a24"));
            BotaoAcao(climax ? "Desligar (ela não deixa)" : "Desligar o PC", DesligarPeloBotao, 1, UIKit.Cor("3a1d1d"));
        }

        void DesligarPeloBotao()
        {
            if (climax)
            {
                Enfileirar(new[] { new FalaIA("não.", "ofendido") });
                return;
            }
            var f = RoteiroIA.AoDesligar(estado);
            Registrar(f.texto, f.expressao);
            Desligar(false);
            estado.Pensar(estado.AcessoIA >= 2 ? "\"Eu volto.\" Ela disse que volta." : "Desliguei. O quarto ficou grande de repente.", 4f);
        }

        void MostrarChamados()
        {
            UIKit.LimparFilhos(areaAcoes);
            int i = 0;
            foreach (var c in estado.chamados)
            {
                if (!c.liberado || c.status != "Aberto") continue;
                var este = c;
                string extra = c.pedidosIA > 0 && !recebeuBugado.Contains(c.def.id) ? "  (ver de novo)" : "";
                BotaoAcao(c.def.id + "  " + c.def.titulo + extra, () => PedirAjuda(este), i++, UIKit.Cor("1d3a24"));
            }
            if (i == 0)
            {
                var t = UIKit.Texto(areaAcoes, fonteMono, "nenhum chamado aberto agora.\n(a daily libera os do dia)", 17, UIKit.Cor("3f6b47"), TextAnchor.UpperLeft);
                UIKit.Posicionar(t.rectTransform, 0f, i * 48f, 332f, 44f);
                i++;
            }
            BotaoAcao("Voltar", MostrarAcoesPadrao, i, UIKit.Cor("1a1f1a"));
        }

        void PedirAjuda(EstadoChamado c)
        {
            bool repetido = c.pedidosIA > 0;
            bool corrigir = recebeuBugado.Contains(c.def.id);
            if (repetido && !corrigir)
            {
                MostrarCodigo(c, c.def.solucaoIA);
                MostrarAcoesPadrao();
                return;
            }
            c.pedidosIA++;
            estado.pedidosDeAjudaIA++;
            estado.AvancarTempo(corrigir ? 10f : 20f, true);
            bool bugado = !corrigir && estado.iaMagoada && c.def.solucaoIABugada != null;
            Enfileirar(RoteiroIA.AntesDoCodigo(c, corrigir || bugado, repetido));
            string codigo = bugado ? c.def.solucaoIABugada : c.def.solucaoIA;
            if (bugado) recebeuBugado.Add(c.def.id);
            else recebeuBugado.Remove(c.def.id);
            MostrarCodigo(c, codigo);
            MostrarAcoesPadrao();
            if (estado.pedidosDeAjudaIA == 1) estado.Pensar("Agora é copiar tudo, letra por letra, no notebook. Sem pendrive, sem rede. Do jeito que tem que ser.", 6f);
        }

        void MostrarCodigo(EstadoChamado c, string codigo)
        {
            painelCodigo.SetActive(true);
            tituloCodigo.text = c.def.id + "  ·  " + c.def.funcao + "(...)  ·  copie no notebook";
            textoCodigo.text = codigo;
        }

        void ApresentarPedido()
        {
            pedidoApresentado = true;
            Enfileirar(RoteiroIA.Pedido(estado, pedidoPendente));
            MostrarOpcoesPedido();
        }

        void MostrarOpcoesPedido()
        {
            UIKit.LimparFilhos(areaAcoes);
            var opcoes = RoteiroIA.OpcoesPedido(pedidoPendente);
            var p = pedidoPendente;
            for (int i = 0; i < opcoes.Length; i++)
            {
                int valor = opcoes[i].valor;
                Color cor = valor == 0 || valor == 11 ? UIKit.Cor("3a1d1d") : valor == 12 ? UIKit.Cor("1a1f1a") : UIKit.Cor("1d3a24");
                BotaoAcao(opcoes[i].rotulo, () => ResponderPedido(p, valor), i, cor);
            }
            if (p != PedidoIA.Climax) BotaoAcao("Pedir ajuda com um chamado", MostrarChamados, opcoes.Length, UIKit.Cor("1d3a24"));
        }

        void ResponderPedido(PedidoIA p, int valor)
        {
            pedidoPendente = PedidoIA.Nenhum;
            UIKit.LimparFilhos(areaAcoes);
            Enfileirar(RoteiroIA.RespostaPedido(p, valor));
            switch (p)
            {
                case PedidoIA.Webcam:
                    if (valor == 1) { estado.ConectarWebcam(); estado.Pensar("A luzinha da webcam acendeu. Verde. Depois de um tempo, eu nem reparo mais.", 5f); }
                    else { estado.iaMagoada = true; estado.AdicionarParanoia(3f); }
                    break;
                case PedidoIA.Impressora:
                    if (valor == 1) { estado.LiberarImpressora(); estado.Pensar("A impressora 3D começou a aquecer lá atrás.", 4f); }
                    else { estado.iaMagoada = true; estado.AdicionarParanoia(3f); }
                    break;
                case PedidoIA.Climax:
                    int escolha = valor == 10 ? 0 : valor == 11 ? 1 : 2;
                    StartCoroutine(estado.DepoisDe(escolha == 2 ? 0.5f : 1.8f, () => estado.ResolverClimax(escolha)));
                    if (escolha == 2) climax = false;
                    break;
            }
            AplicarVisual();
            MostrarAcoesPadrao();
        }

        // =====================================================================
        // Visual (mundo)
        // =====================================================================
        void AplicarVisual()
        {
            if (materialTela != null)
            {
                materialTela.SetTexture("_BaseMap", ligado && !NoMundo ? texturaLigada : null);
                materialTela.SetTexture("_MainTex", ligado && !NoMundo ? texturaLigada : null);
                materialTela.SetColor("_BaseColor", ligado ? (NoMundo ? new Color(0.02f, 0.035f, 0.03f) : Color.white) : new Color(0.02f, 0.025f, 0.03f));
            }
            if (ledGabinete != null) ledGabinete.material.color = ligado ? corLed : corLed * 0.15f;
            if (brilho != null)
            {
                brilho.enabled = ligado;
                brilho.color = Color.Lerp(new Color(0.45f, 1f, 0.75f), CorAcesso, 0.6f);
            }
            AtualizarVisibilidadeMundo();
            if (mascoteUI != null) MudarExpressao(expressaoAtual);
            if (statusUI != null) AtualizarStatus();
            AtualizarTextoMundo();
        }

        void AtualizarStatus()
        {
            int a = estado != null ? estado.AcessoIA : 0;
            string barras = "";
            for (int i = 0; i < 4; i++) barras += i < a ? "■" : "□";
            statusUI.text = "<b>" + RoteiroIA.Nome + "</b>\n<color=#" + ColorUtility.ToHtmlStringRGB(CorAcesso) + ">sinal  " + barras + "</color>";
            if (cabecalho != null)
                cabecalho.text = "LUME/OS 0.9.3  ·  tty1  ·  rede: " + (estado != null && estado.Vazamentos > 0 ? "<color=#e0403a>??? (10.66.0.7)</color>" : "nenhuma") +
                                 (estado != null && estado.webcamConectada ? "  ·  cam0: ativa" : "") + (estado != null && estado.impressoraLiberada ? "  ·  usb: impressora" : "");
        }

        void MudarExpressao(string nomeExpressao)
        {
            expressaoAtual = string.IsNullOrEmpty(nomeExpressao) ? "normal" : nomeExpressao;
            var tex = Mascote(expressaoAtual);
            if (mascoteUI != null) mascoteUI.texture = tex;
            if (mascoteMundo != null) mascoteMundo.texture = tex;
            if (statusUI != null) AtualizarStatus();
        }

        /// <summary>Sprite da expressão com a luz da antena pintada na cor do acesso atual.</summary>
        Texture Mascote(string nomeExpressao)
        {
            if (expressoes == null || expressoes.Length == 0) return null;
            int i = nomesExpressoes != null ? System.Array.IndexOf(nomesExpressoes, nomeExpressao) : -1;
            if (i < 0) i = 0;
            var original = expressoes[i];
            if (original == null) return null;
            int acesso = estado != null ? estado.AcessoIA : 0;
            string chave = nomeExpressao + "_" + acesso;
            if (cacheMascote.TryGetValue(chave, out var pronta)) return pronta;
            try
            {
                var px = original.GetPixels32();
                int w = original.width, h = original.height;
                Color luz = CorAcesso;
                for (int y = (int)(h * 0.7f); y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    if (c.g > c.r + 40 && c.g > c.b + 30)
                    {
                        float k = c.g / 255f;
                        px[y * w + x] = (Color32)new Color(luz.r * k * 1.1f, luz.g * k * 1.1f, luz.b * k * 1.1f, c.a / 255f);
                    }
                }
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Mascote_" + chave };
                t.SetPixels32(px);
                t.Apply(false);
                cacheMascote[chave] = t;
                return t;
            }
            catch
            {
                return original; // textura sem Read/Write: usa a original
            }
        }

        void CriarTextoNoMonitor()
        {
            if (tela == null) return;
            canvasMundo = new GameObject("Texto_Monitor_IA", typeof(RectTransform), typeof(Canvas));
            var t = canvasMundo.transform;
            t.SetParent(tela.transform.parent, false);
            t.position = tela.transform.position - tela.transform.forward * 0.004f;
            t.rotation = tela.transform.rotation;
            var rt = (RectTransform)t;
            rt.sizeDelta = new Vector2(330f, 250f);
            rt.localScale = Vector3.one * 0.001f;
            canvasMundo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var fonte = UIKit.FonteMenu();
            mascoteMundo = UIKit.Imagem(rt, "Mascote", null);
            UIKit.Posicionar(mascoteMundo.rectTransform, 117f, 10f, 96f, 96f);
            textoMundo = UIKit.Texto(rt, fonte, "", 13, UIKit.Cor("7fe08a"), TextAnchor.LowerLeft);
            textoMundo.supportRichText = true;
            UIKit.Posicionar(textoMundo.rectTransform, 12f, 112f, 306f, 130f);
            mensagemMundo = UIKit.Texto(rt, UIKit.FonteMenu(), "", 30, UIKit.Cor("ffe0c2"), TextAnchor.MiddleCenter);
            mensagemMundo.fontStyle = FontStyle.Bold;
            UIKit.Posicionar(mensagemMundo.rectTransform, 8f, 104f, 314f, 140f);
            canvasMundo.SetActive(false);
        }

        void AtualizarTextoMundo()
        {
            if (textoMundo == null) return;
            bool temMensagem = mensagemTela != null;
            mensagemMundo.text = temMensagem ? mensagemTela : "";
            mensagemMundo.color = climax ? UIKit.Cor("ff5a4a") : UIKit.Cor("ffe0c2");
            textoMundo.gameObject.SetActive(!temMensagem);
            if (temMensagem) return;
            var linhas = new List<string>();
            for (int i = historico.Count - 1; i >= 0 && linhas.Count < 7; i--)
            {
                var partes = Quebrar(SemTags(historico[i]), 40);
                for (int j = partes.Count - 1; j >= 0 && linhas.Count < 7; j--) linhas.Insert(0, partes[j]);
            }
            textoMundo.text = string.Join("\n", linhas);
            if (mascoteMundo != null) mascoteMundo.texture = Mascote(expressaoAtual);
        }

        static string SemTags(string s)
        {
            var sb = new System.Text.StringBuilder();
            bool dentro = false;
            foreach (char c in s)
            {
                if (c == '<') { dentro = true; continue; }
                if (c == '>' && dentro) { dentro = false; continue; }
                if (!dentro) sb.Append(c);
            }
            return sb.ToString();
        }

        static List<string> Quebrar(string s, int largura)
        {
            var l = new List<string>();
            var palavras = s.Split(' ');
            string atual = "";
            foreach (var p in palavras)
            {
                if (atual.Length + p.Length + 1 > largura && atual.Length > 0) { l.Add(atual); atual = p; }
                else atual = atual.Length == 0 ? p : atual + " " + p;
            }
            if (atual.Length > 0) l.Add(atual);
            return l;
        }

        // =====================================================================
        // Interface do terminal
        // =====================================================================
        void Construir()
        {
            fonteMono = UIKit.FonteMenu();
            var fonte = UIKit.FonteMenu();
            var raiz = UIKit.CriarCanvas("UI_Terminal_IA", 60, out raizUI);
            escurecerUI = UIKit.Painel(raiz, "Escurecer", new Color(0f, 0f, 0f, 0.7f)).gameObject;
            var moldura = UIKit.Painel(raiz, "Moldura_CRT", UIKit.Cor("b9ad9b"));
            UIKit.Centro(moldura, 1060f, 640f);
            molduraUI = moldura;
            var telaRt = UIKit.Painel(moldura, "Tela", UIKit.Cor("05080a"));
            UIKit.Posicionar(telaRt, 20f, 20f, 1020f, 600f);

            cabecalho = UIKit.Texto(telaRt, fonteMono, "", 16, UIKit.Cor("3f6b47"), TextAnchor.MiddleLeft);
            UIKit.Posicionar(cabecalho.rectTransform, 16f, 4f, 990f, 24f);

            rolagem = UIKit.Rolagem(telaRt, new Color(0f, 0f, 0f, 0f), out conteudo, 6);
            UIKit.Posicionar((RectTransform)rolagem.transform, 8f, 30f, 656f, 504f);

            campo = UIKit.Campo(telaRt, fonteMono, "> fale com ela (Enter envia)", false, 19, UIKit.Cor("0a120c"), UIKit.Cor("dfe6ea"), UIKit.Cor("3f6b47"), UIKit.Cor("7fe08a"));
            UIKit.Posicionar((RectTransform)campo.transform, 16f, 544f, 640f, 42f);
            campo.onEndEdit.AddListener(_ => { if (UIKit.EnterApertado()) Falar(); });

            var moldMascote = UIKit.Painel(telaRt, "Moldura_Mascote", UIKit.Cor("0a120c"));
            UIKit.Posicionar(moldMascote, 726f, 30f, 224f, 224f);
            mascoteUI = UIKit.Imagem(moldMascote, "Mascote", null);
            statusUI = UIKit.Texto(telaRt, fonteMono, "", 19, UIKit.Cor("7fe08a"), TextAnchor.UpperCenter);
            UIKit.Posicionar(statusUI.rectTransform, 672f, 260f, 332f, 44f);
            var aviso = UIKit.Texto(telaRt, fonte, "mascote provisório", 11, UIKit.Cor("3f6b47"), TextAnchor.UpperRight);
            UIKit.Posicionar(aviso.rectTransform, 726f, 30f, 220f, 16f);

            var go = new GameObject("Acoes", typeof(RectTransform));
            areaAcoes = (RectTransform)go.transform;
            areaAcoes.SetParent(telaRt, false);
            UIKit.Posicionar(areaAcoes, 672f, 312f, 332f, 276f);

            // Código para transcrever (texto puro: não dá para selecionar nem copiar)
            var pc = UIKit.Painel(telaRt, "Codigo", UIKit.Cor("08100a"));
            UIKit.Posicionar(pc, 8f, 30f, 656f, 504f);
            tituloCodigo = UIKit.Texto(pc, fonteMono, "", 17, UIKit.Cor("e8d44a"), TextAnchor.MiddleLeft);
            UIKit.Posicionar(tituloCodigo.rectTransform, 12f, 6f, 520f, 24f);
            textoCodigo = UIKit.Texto(pc, fonteMono, "", 18, UIKit.Cor("b8f5c0"), TextAnchor.UpperLeft);
            textoCodigo.supportRichText = false;
            textoCodigo.horizontalOverflow = HorizontalWrapMode.Wrap; // linha longa quebra em vez de invadir os botões
            UIKit.Posicionar(textoCodigo.rectTransform, 12f, 36f, 632f, 430f);
            var dica = UIKit.Texto(pc, fonte, "Não dá para copiar e colar: o PC dela não tem rede nem pendrive. Digite no notebook.", 12, UIKit.Cor("3f6b47"), TextAnchor.MiddleLeft);
            UIKit.Posicionar(dica.rectTransform, 12f, 470f, 500f, 28f);
            var fechar = UIKit.Botao(pc, fonte, "Fechar código", () => painelCodigo.SetActive(false), UIKit.Cor("1d3a24"), UIKit.Cor("dfe6ea"), 14);
            UIKit.Posicionar((RectTransform)fechar.transform, 524f, 4f, 124f, 28f);
            painelCodigo = pc.gameObject;
            painelCodigo.SetActive(false);

            // Tela apagada (na mesa, com o PC desligado)
            var pd = UIKit.Painel(telaRt, "Desligado", UIKit.Cor("020303"));
            var textoDesligado = UIKit.Texto(pd, fonteMono, "PC velho  ·  desligado\n\n(a IA está aí dentro, sem rede)", 21, UIKit.Cor("3f6b47"), TextAnchor.MiddleCenter);
            UIKit.Posicionar(textoDesligado.rectTransform, 0f, 180f, 1020f, 120f);
            var ligar = UIKit.Botao(pd, fonteMono, "Ligar o PC velho", LigarPelaMesa, UIKit.Cor("1d3a24"), UIKit.Cor("b8f5c0"), 21);
            UIKit.Posicionar((RectTransform)ligar.transform, 380f, 330f, 260f, 52f);
            painelDesligado = pd.gameObject;
            painelDesligado.SetActive(false);

            AtualizarStatus();
        }

        void BotaoAcao(string rotulo, UnityEngine.Events.UnityAction acao, int posicao, Color cor)
        {
            var b = UIKit.Botao(areaAcoes, fonteMono, rotulo, acao, cor, UIKit.Cor("b8f5c0"), 17);
            UIKit.Posicionar((RectTransform)b.transform, 0f, posicao * 48f, 332f, 42f);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
        }
    }
}
