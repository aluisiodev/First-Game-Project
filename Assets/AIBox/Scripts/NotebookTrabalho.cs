using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Notebook do trabalho (NA REDE). Abre o "Ponte", app inventado de trabalho remoto:
    /// 1) antes da daily: tela de espera; 2) a daily: chamada de vídeo com UM colega (estilo Papers, Please);
    /// 3) depois da daily: chat da equipe, chamados (puzzles no modo normal; JavaScript compilado de verdade no DEV mode),
    ///    o assistente da empresa (que recusa) e um navegador com sites inventados.
    /// </summary>
    public class NotebookTrabalho : Interagivel
    {
        public Transform pontoVista;
        public EstadoJogo estado;
        [Tooltip("Tempo da câmera chegar antes de abrir o app.")]
        public float atrasoAbrir = 0.35f;
        [Header("Retratos da chamada (PROVISÓRIOS)")]
        public Texture retratoMarina;
        public Texture retratoDiego;
        public Texture retratoRogerio;
        [Tooltip("Mesmos retratos de boca aberta: alternam enquanto a pessoa fala na chamada.")]
        public Texture retratoMarinaFala, retratoDiegoFala, retratoRogerioFala;
        [Tooltip("Tela do notebook no cenário (pisca quando a chamada toca, apaga sem rede).")]
        public Renderer telaMundo;
        public AudioSource som;
        [Tooltip("Mesa de trabalho: com ela, o notebook abre junto com o terminal da IA (lado a lado).")]
        public MesaTrabalho mesa;

        // ---------- cores (paleta "Noite azul") ----------
        // Paleta do aluOS (o "sistema" do portfólio): janelas bege com relevo, barra de título azul, área de trabalho à noite.
        Color corFundo => UIKit.Cor("ffffff");
        Color corJanela => UIKit.Cor("ece9d8");
        Color corLateral => UIKit.Cor("d6dff5");
        Color corBotao => UIKit.Cor("f4f3ee");
        Color corTexto => UIKit.Cor("1b1426");
        Color corApagado => UIKit.Cor("6b6552");
        Color corDestaque => UIKit.Cor("2f6bff");
        Color corVerde => UIKit.Cor("b6e3a1");
        Color corVermelho => UIKit.Cor("f0b2a8");
        Color corPrincipal => UIKit.Cor("bcd2ff");
        Color corTitulo => UIKit.Cor("0b5fa5");
        Color corConsole => UIKit.Cor("cfe8d0");

        ControlePrimeiraPessoa jogador;
        float abrirEm = -1f;
        bool aberto, naMesa;
        RectTransform janelaUI;
        GameObject escurecerUI;

        // ---------- dados (existem mesmo sem a interface montada) ----------
        readonly List<MensagemChat> chat = new List<MensagemChat>();
        readonly List<MensagemChat> assistente = new List<MensagemChat>();
        readonly List<(float quando, MensagemChat m, bool doAssistente)> agendadas = new List<(float, MensagemChat, bool)>();
        int chatDesenhadas, assistenteDesenhadas, naoLidas, indiceResposta, indiceAssistente;
        bool tocando, semRede;
        int aba;
        EstadoChamado chamadoAtual;
        readonly CompiladorJS compilador = new CompiladorJS();
        AudioClip clipToque, clipPlim;

        // ---------- chamada ----------
        Chamada chamada;
        NoDialogo noAtual;
        string falaAtual = "";
        float letras;
        bool opcoesMostradas, encerrando;
        float inicioChamada;
        readonly List<OpcaoDialogo> opcoesVisiveis = new List<OpcaoDialogo>();

        // ---------- interface ----------
        GameObject raizUI;
        Font fonte, fonteMono;
        Text textoRelogio;
        GameObject telaBloqueio, telaTocando, telaChamada, telaTrabalho, telaSemRede;
        RawImage retratoTocando, retratoChamada, linhasVideo;
        Text nomeTocando, textoRec, placaNome, nomeLegenda, legenda;
        RectTransform conteudoTranscricao, areaOpcoes;
        ScrollRect rolagemTranscricao;
        GameObject painelChat, painelChamados, painelAssistente;
        Image fundoAbaChat, fundoAbaChamados, fundoAbaAssistente;
        Text rotuloAbaChat, textoSprint;
        RectTransform conteudoChat, conteudoAssistente, conteudoConsole, conteudoDescricao, abasChamados;
        ScrollRect rolagemChat, rolagemAssistente, rolagemConsole, rolagemDescricao;
        InputField campoChat, campoAssistente, campoCodigo;
        Text tituloChamado, infoChamado, descricaoChamado, avisoChamado;
        Button botaoCompilar, botaoEnviar;
        GameObject detalheChamado;
        Text semChamado;
        RectTransform painelPuzzle;
        Text rotuloBotaoCompilar;
        readonly List<Text> opcoesPuzzle = new List<Text>();
        // navegador
        GameObject painelNavegador;
        Image fundoAbaNavegador;
        Text enderecoSite;
        RectTransform conteudoSite, acoesSite;
        ScrollRect rolagemSite;
        int site;
        readonly List<(string rotulo, System.Action acao)> acoesDoSite = new List<(string, System.Action)>();
        bool rolarNoProximoQuadro, rolarTranscricao;

        Material materialTela;
        Color corTelaOriginal = Color.white;

        public override string NomeExibido => tocando ? "Notebook do trabalho  ·  CHAMADA TOCANDO" : nome;
        public override string Acao => tocando ? "Atender a chamada" : (mesa != null ? "Sentar à mesa (notebook)" : "Usar notebook");
        public bool Aberto => aberto;
        public GameObject RaizUI => raizUI;
        /// <summary>Com a mesa, o app vive na tela do modelo (canvas no mundo) e fica sempre visível.</summary>
        bool NoMundo => mesa != null && telaMundo != null;
        /// <summary>Área do app na tela do modelo (para saber se o mouse está sobre ele).</summary>
        public RectTransform AreaNoMundo => NoMundo ? janelaUI : null;
        public override string DicaFoco => estado != null && estado.chamadaEmAndamento ? "Em chamada: escolha uma resposta (1 a 5)" : "Esc: fechar o notebook";
        public override bool UsaTeclado => true;
        public override bool PodeSairDoFoco => estado == null || !estado.chamadaEmAndamento;

        void Start()
        {
            if (estado == null) estado = FindAnyObjectByType<EstadoJogo>();
            if (telaMundo != null)
            {
                materialTela = telaMundo.material;
                corTelaOriginal = materialTela.HasProperty("_BaseColor") ? materialTela.GetColor("_BaseColor") : Color.white;
            }
            if (som == null)
            {
                som = gameObject.AddComponent<AudioSource>();
                som.spatialBlend = 1f;
                som.minDistance = 0.6f;
                som.maxDistance = 9f;
                som.playOnAwake = false;
            }
            clipToque = SomProcedural.Toque();
            clipPlim = SomProcedural.Plim();
            assistente.Add(new MensagemChat("Assistente Corporativo",
                "Olá! Sou o assistente licenciado da sua empresa (versão regulada, nível 2). Como posso ajudar dentro dos limites permitidos?", RoteiroChat.CorSistema));
        }

        void OnDestroy()
        {
            if (materialTela != null) Destroy(materialTela);
        }

        // =====================================================================
        // API usada pelo EstadoJogo e pelos roteiros
        // =====================================================================
        public void NovoDia(int d)
        {
            tocando = false;
            semRede = false;
            chamada = null;
            noAtual = null;
            encerrando = false;
            chamadoAtual = null;
            if (som != null) som.Stop();
            chat.Add(new MensagemChat("—", RoteiroDias.NomeDia(d).ToUpperInvariant() + "  ·  SPRINT 14, DIA " + d + " DE 3", RoteiroChat.CorSistema));
            if (raizUI != null)
            {
                MontarAbasChamados();
                AtualizarDetalheChamado();
                AtualizarTela();
            }
        }

        public void Tocar()
        {
            if (estado != null && (estado.chamadaFeita || estado.chamadaPerdida)) return;
            tocando = true;
            if (som != null && clipToque != null)
            {
                som.clip = clipToque;
                som.loop = true;
                som.Play();
            }
            if (raizUI != null) AtualizarTela();
        }

        public void PerderChamada()
        {
            if (estado == null || estado.chamadaFeita || estado.chamadaPerdida || estado.chamadaEmAndamento) return;
            tocando = false;
            if (som != null) som.Stop();
            estado.chamadaPerdida = true;
            estado.Advertencia("faltou à daily");
            var m = RoteiroChat.ChamadaPerdida(estado.dia);
            AdicionarMensagem(m.autor, m.texto, m.cor);
            if (raizUI != null) AtualizarTela();
        }

        public void AdicionarMensagem(string autor, string texto, string corHex)
        {
            chat.Add(new MensagemChat(autor, texto, corHex));
            if (!(aberto && aba == 0 && TelaAtual() == 3)) naoLidas++;
            if (som != null && !tocando && clipPlim != null) som.PlayOneShot(clipPlim, 0.8f);
            AtualizarAbas();
        }

        public void TelaApagada(bool apagada)
        {
            semRede = apagada;
            if (raizUI != null) AtualizarTela();
        }

        public void AtualizarChamados()
        {
            if (raizUI == null) return;
            MontarAbasChamados();
            AtualizarDetalheChamado();
            AtualizarSprint();
        }

        // =====================================================================
        // Foco
        // =====================================================================
        public override void Interagir(ControlePrimeiraPessoa quem)
        {
            jogador = quem;
            if (mesa != null) { mesa.Interagir(quem); return; }
            quem.Focar(this, pontoVista != null ? pontoVista : transform, true);
            abrirEm = Time.time + atrasoAbrir;
        }

        /// <summary>Abre o notebook dentro da interface da mesa (lado esquerdo).</summary>
        public void AbrirNaMesa(ControlePrimeiraPessoa quem)
        {
            jogador = quem;
            naMesa = true;
            Abrir();
        }

        public override void AoSairDoFoco()
        {
            abrirEm = -1f;
            aberto = false;
            naMesa = false;
            GuardarCodigo();
            if (raizUI != null)
            {
                if (NoMundo) DefinirInterativo(false); // continua aparecendo na tela do notebook
                else raizUI.SetActive(false);
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Monta o app na tela do notebook (uma vez). Ele fica sempre lá; só aceita clique com o jogador sentado.</summary>
        bool previa;

        /// <summary>
        /// Editor (fora do Play): desenha o app na tela do modelo com o chat do 1º dia, só para ver como fica.
        /// Não é salvo na cena; some ao dar Play (o jogo monta o seu).
        /// </summary>
        public void MontarPrevia()
        {
            if (Application.isPlaying || mesa == null || telaMundo == null) return;
            LimparPrevia();
            previa = true;
            chat.Add(new MensagemChat("—", "QUARTA-FEIRA  ·  SPRINT 14, DIA 1 DE 3", RoteiroChat.CorSistema));
            try
            {
                var e = estado != null ? estado : FindAnyObjectByType<EstadoJogo>();
                chat.AddRange(RoteiroChat.DepoisDaChamada(e, 1));
            }
            catch (System.Exception) { }
            Construir();
            if (escurecerUI != null) escurecerUI.SetActive(false);
            UIKit.PorNoMundo(raizUI, telaMundo.transform, 1040f, 620f);
            DefinirInterativo(false);
            telaBloqueio.SetActive(false);
            telaTocando.SetActive(false);
            telaChamada.SetActive(false);
            telaSemRede.SetActive(false);
            telaTrabalho.SetActive(true);
            try { MostrarAba(0); } catch (System.Exception) { }
            if (textoRelogio != null) textoRelogio.text = "09:58   ·   Esc: levantar";
            DesenharNovasMensagens();
            UIKit.MarcarPrevia(raizUI);
            UIKit.ApagarVidro(telaMundo, true);
        }

        public void LimparPrevia()
        {
            if (!previa) return;
            previa = false;
            UIKit.ApagarVidro(telaMundo, false);
            UIKit.Descartar(raizUI);
            raizUI = null;
            chat.Clear();
            chatDesenhadas = 0;
            assistenteDesenhadas = 0;
        }

        void MontarNoMundo()
        {
            Construir();
            if (escurecerUI != null) escurecerUI.SetActive(false);
            UIKit.PorNoMundo(raizUI, telaMundo.transform, 1040f, 620f);
            DefinirInterativo(false);
            AtualizarTela();
        }

        void DefinirInterativo(bool sim)
        {
            if (raizUI != null && raizUI.TryGetComponent(out GraphicRaycaster r)) r.enabled = sim;
        }

        void Abrir()
        {
            if (raizUI == null) { if (NoMundo) MontarNoMundo(); else Construir(); }
            raizUI.SetActive(true);
            aberto = true;
            UIKit.GarantirEventSystem();
            if (NoMundo)
            {
                var canvas = raizUI.GetComponent<Canvas>();
                canvas.worldCamera = EfeitoPixel.CameraParaCliques();
                DefinirInterativo(true);
            }
            AtualizarTela();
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

            for (int i = agendadas.Count - 1; i >= 0; i--)
            {
                if (Time.time < agendadas[i].quando) continue;
                var a = agendadas[i];
                agendadas.RemoveAt(i);
                if (a.doAssistente) assistente.Add(a.m);
                else AdicionarMensagem(a.m.autor, a.m.texto, a.m.cor);
            }

            AtualizarTelaMundo();
            if (raizUI == null || !raizUI.activeSelf) return;

            if (textoRelogio != null && estado != null) textoRelogio.text = estado.Hora + (naMesa ? "   ·   Esc: levantar" : "   ·   Esc: fechar");
            DesenharNovasMensagens();
            if (telaChamada.activeSelf) AtualizarChamada();
        }

        void LateUpdate()
        {
            if (raizUI == null || !raizUI.activeSelf) return;
            if (rolarNoProximoQuadro)
            {
                rolarNoProximoQuadro = false;
                Canvas.ForceUpdateCanvases();
                rolagemChat.verticalNormalizedPosition = 0f;
                rolagemAssistente.verticalNormalizedPosition = 0f;
                rolagemConsole.verticalNormalizedPosition = 1f;
            }
            if (rolarTranscricao)
            {
                rolarTranscricao = false;
                Canvas.ForceUpdateCanvases();
                rolagemTranscricao.verticalNormalizedPosition = 0f;
            }
        }

        /// <summary>Tela apagada (o menu do CRT liga isso enquanto está aberto).</summary>
        public bool repouso;

        void AtualizarTelaMundo()
        {
            if (raizUI != null && NoMundo && raizUI.activeSelf == repouso) raizUI.SetActive(!repouso);
            if (materialTela == null) return;
            Color c = corTelaOriginal;
            if (repouso) c = new Color(0.02f, 0.025f, 0.03f);
            else if (semRede) c = corTelaOriginal * 0.15f;
            else if (tocando) c = Mathf.Repeat(Time.time, 1f) < 0.5f ? corTelaOriginal * 1.8f : corTelaOriginal * 0.5f;
            c.a = 1f;
            materialTela.SetColor("_BaseColor", c);
        }

        /// <summary>0 bloqueio, 1 tocando, 2 chamada, 3 trabalho.</summary>
        int TelaAtual()
        {
            if (previa || estado == null) return 3;
            if (chamada != null) return 2;
            if (tocando) return 1;
            if (!estado.chamadaFeita && !estado.chamadaPerdida) return 0;
            return 3;
        }

        void AtualizarTela()
        {
            if (raizUI == null) return;
            int t = TelaAtual();
            telaBloqueio.SetActive(t == 0);
            telaTocando.SetActive(t == 1);
            telaChamada.SetActive(t == 2);
            telaTrabalho.SetActive(t == 3);
            telaSemRede.SetActive(semRede && t != 2);
            if (t == 1 && estado != null)
            {
                var c = RoteiroChamadas.DoDia(estado, estado.dia);
                retratoTocando.texture = Retrato(c.chaveRetrato);
                nomeTocando.text = UIKit.Legivel("<b>" + c.quem + "</b>\n<color=#" + c.corHex + ">" + c.cargo + "</color>\n\n" + c.assunto);
            }
            if (t == 3)
            {
                MostrarAba(aba);
                AtualizarSprint();
            }
        }

        Texture Retrato(string chave, bool falando = false) => chave switch
        {
            "marina" => falando && retratoMarinaFala != null ? retratoMarinaFala : retratoMarina,
            "diego" => falando && retratoDiegoFala != null ? retratoDiegoFala : retratoDiego,
            _ => falando && retratoRogerioFala != null ? retratoRogerioFala : retratoRogerio,
        };

        // =====================================================================
        // Chamada (estilo Papers, Please)
        // =====================================================================
        void IniciarChamada()
        {
            if (estado == null || estado.chamadaFeita || estado.chamadaPerdida) return;
            tocando = false;
            if (som != null) som.Stop();
            chamada = RoteiroChamadas.DoDia(estado, estado.dia);
            estado.chamadaEmAndamento = true;
            inicioChamada = Time.time;
            encerrando = false;
            UIKit.LimparFilhos(conteudoTranscricao);
            UIKit.Linha(conteudoTranscricao, fonteMono, "TRANSCRIÇÃO  ·  " + chamada.assunto.ToUpperInvariant() + "  ·  " + estado.Hora, 16, UIKit.Cor("6b6157"));
            retratoChamada.texture = Retrato(chamada.chaveRetrato);
            placaNome.text = chamada.quem.ToUpperInvariant() + "  ·  " + chamada.cargo.ToUpperInvariant();
            nomeLegenda.text = chamada.quem.ToUpperInvariant();
            nomeLegenda.color = UIKit.Cor(chamada.corHex);
            IrPara(chamada.inicio);
            AtualizarTela();
        }

        void IrPara(string id)
        {
            if (!chamada.nos.TryGetValue(id, out noAtual))
            {
                EncerrarChamada();
                return;
            }
            noAtual.aoEntrar?.Invoke();
            falaAtual = noAtual.fala != null ? noAtual.fala() : "";
            letras = 0f;
            opcoesMostradas = false;
            UIKit.LimparFilhos(areaOpcoes);
            UIKit.Linha(conteudoTranscricao, fonteMono, chamada.quem.Split(' ')[0].ToUpperInvariant() + ": " + falaAtual, 17, UIKit.Cor("2a2622"));
            rolarTranscricao = true;
        }

        void AtualizarChamada()
        {
            if (chamada == null) return;
            float seg = Time.time - inicioChamada;
            bool piscar = Mathf.Repeat(Time.time, 1f) < 0.6f;
            textoRec.text = (piscar ? "<color=#c62828>●</color>" : "  ") + " REC   " + ((int)seg / 60).ToString("00") + ":" + ((int)seg % 60).ToString("00");
            if (linhasVideo != null) linhasVideo.uvRect = new Rect(0f, Time.time * 0.6f, 1f, 110f);

            if (encerrando) return;
            if (letras < falaAtual.Length)
            {
                // Boca mexendo enquanto a fala aparece (abre e fecha a cada ~0,12 s, com uma pausa nos espaços).
                int i = Mathf.Min(falaAtual.Length - 1, (int)letras);
                bool aberta = falaAtual[i] != ' ' && Mathf.Repeat(Time.time, 0.24f) < 0.12f;
                retratoChamada.texture = Retrato(chamada.chaveRetrato, aberta);
                letras += Time.deltaTime * 42f;
                legenda.text = falaAtual.Substring(0, Mathf.Min(falaAtual.Length, (int)letras));
                var m = Mouse.current;
                var t = Keyboard.current;
                if ((m != null && m.rightButton.wasPressedThisFrame) || (t != null && t.spaceKey.wasPressedThisFrame)) letras = falaAtual.Length;
                return;
            }
            legenda.text = falaAtual;
            retratoChamada.texture = Retrato(chamada.chaveRetrato);
            if (!opcoesMostradas) MostrarOpcoes();

            var teclado = Keyboard.current;
            if (teclado == null) return;
            if (CampoDeTextoEmUso()) return; // digitando no terminal dela, ao lado: os números não escolhem resposta
            for (int i = 0; i < opcoesVisiveis.Count && i < 5; i++)
            {
                var tecla = i switch { 0 => teclado.digit1Key, 1 => teclado.digit2Key, 2 => teclado.digit3Key, 3 => teclado.digit4Key, _ => teclado.digit5Key };
                if (tecla.wasPressedThisFrame) { Escolher(opcoesVisiveis[i]); return; }
            }
        }

        static bool CampoDeTextoEmUso()
        {
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return sel != null && sel.TryGetComponent(out InputField campo) && campo.isFocused;
        }

        void MostrarOpcoes()
        {
            opcoesMostradas = true;
            opcoesVisiveis.Clear();
            UIKit.LimparFilhos(areaOpcoes);
            if (noAtual.opcoes != null)
                foreach (var o in noAtual.opcoes) if (o.Visivel) opcoesVisiveis.Add(o);
            if (opcoesVisiveis.Count == 0) opcoesVisiveis.Add(new OpcaoDialogo("Encerrar chamada", null));
            for (int i = 0; i < opcoesVisiveis.Count; i++)
            {
                var o = opcoesVisiveis[i];
                var b = UIKit.Botao(areaOpcoes, fonte, (i + 1) + ".  " + o.texto, () => Escolher(o), corBotao, corTexto, 16);
                UIKit.Posicionar((RectTransform)b.transform, 0f, i * 54f, 540f, 46f);
                var rotulo = b.GetComponentInChildren<Text>();
                rotulo.alignment = TextAnchor.MiddleLeft;
                UIKit.Ancorar(rotulo.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 2), new Vector2(-10, -2));
            }
            Relevos(areaOpcoes);
        }

        void Escolher(OpcaoDialogo o)
        {
            if (encerrando || chamada == null) return;
            UIKit.LimparFilhos(areaOpcoes);
            opcoesVisiveis.Clear();
            if (o.texto != "Encerrar chamada")
                UIKit.Linha(conteudoTranscricao, fonteMono, "VOCÊ: " + o.texto, 17, UIKit.Cor("3b5874"));
            rolarTranscricao = true;
            o.efeito?.Invoke();
            if (o.proximo == null) EncerrarChamada();
            else IrPara(o.proximo);
        }

        void EncerrarChamada()
        {
            if (encerrando) return;
            encerrando = true;
            legenda.text = "<color=#6b7d94>[ chamada encerrada ]</color>";
            UIKit.Linha(conteudoTranscricao, fonteMono, "— fim da chamada —", 16, UIKit.Cor("6b6157"));
            rolarTranscricao = true;
            Invoke(nameof(FinalizarChamada), 1.4f);
        }

        void FinalizarChamada()
        {
            if (estado == null) return;
            int dia = estado.dia;
            chamada = null;
            noAtual = null;
            encerrando = false;
            estado.chamadaEmAndamento = false;
            estado.chamadaFeita = true;
            estado.AvancarTempo(20f, true);

            if (estado.denunciado)
            {
                AtualizarTela();
                StartCoroutine(estado.DepoisDe(1.5f, () => estado.Fim(TipoFim.Denunciado)));
                return;
            }

            var msgs = RoteiroChat.DepoisDaChamada(estado, dia);
            for (int i = 0; i < msgs.Count; i++) agendadas.Add((Time.time + 0.8f + i * 1.6f, msgs[i], false));
            aba = 0;
            AtualizarTela();
            estado.Pensar(estado.CotaHoje() == 1 ? "Chat e chamados liberados. Um chamado para hoje." : "Chat e chamados liberados. Bora.", 4f);
        }

        // =====================================================================
        // Trabalho: abas
        // =====================================================================
        void MostrarAba(int qual)
        {
            if (qual == 1) GuardarCodigo();
            aba = qual;
            painelChat.SetActive(qual == 0);
            painelChamados.SetActive(qual == 1);
            painelAssistente.SetActive(qual == 2);
            painelNavegador.SetActive(qual == 3);
            fundoAbaChat.color = qual == 0 ? corBotao : corLateral;
            fundoAbaChamados.color = qual == 1 ? corBotao : corLateral;
            fundoAbaAssistente.color = qual == 2 ? corBotao : corLateral;
            fundoAbaNavegador.color = qual == 3 ? corBotao : corLateral;
            if (qual == 3) AbrirSite(site, false);
            if (qual == 0) naoLidas = 0;
            AtualizarAbas();
            if (qual == 1)
            {
                if (chamadoAtual == null || !chamadoAtual.liberado)
                {
                    chamadoAtual = null;
                    foreach (var c in estado.chamados)
                        if (c.liberado && c.status == "Aberto") { chamadoAtual = c; break; }
                }
                MontarAbasChamados();
                AtualizarDetalheChamado();
            }
            rolarNoProximoQuadro = true;
        }

        void AtualizarAbas()
        {
            if (rotuloAbaChat == null) return;
            rotuloAbaChat.text = "# Chat da equipe" + (naoLidas > 0 ? "  <color=#b26a00>(" + naoLidas + ")</color>" : "");
        }

        void AtualizarSprint()
        {
            if (textoSprint == null || estado == null) return;
            textoSprint.text =
                "SPRINT 14  ·  dia " + estado.dia + " de 3\nFecha: sexta-feira\n\n" +
                "Entregues hoje: " + estado.EntreguesHoje() + " / " + estado.CotaHoje() + "\n" +
                "Abertos na sprint: " + estado.Pendentes() + "\n" +
                "Advertências: " + estado.advertencias + " / 3\n\n" +
                "<color=#6b7d94>Chamado aberto no fechamento\nvira advertência.</color>";
        }

        // ---------------- chat ----------------
        void DesenharNovasMensagens()
        {
            while (chatDesenhadas < chat.Count) Mensagem(conteudoChat, chat[chatDesenhadas++]);
            while (assistenteDesenhadas < assistente.Count) Mensagem(conteudoAssistente, assistente[assistenteDesenhadas++]);
        }

        void Mensagem(RectTransform conteudo, MensagemChat m)
        {
            string texto = m.autor == "—"
                ? "<color=#" + m.cor + ">———  " + m.texto + "  ———</color>"
                : "<b><color=#" + m.cor + ">" + m.autor + "</color></b>   " + m.texto;
            UIKit.Linha(conteudo, fonte, UIKit.Legivel(texto), 16, corTexto);
            rolarNoProximoQuadro = true;
        }

        void EnviarChat()
        {
            string texto = campoChat.text.Trim();
            if (texto.Length == 0) return;
            chat.Add(new MensagemChat("Você", texto, "dfe6ea"));
            campoChat.text = "";
            campoChat.ActivateInputField();

            if (RoteiroChat.FalaDaPropriaIA(texto))
            {
                estado.mencoesIAChat++;
                bool segunda = estado.mencoesIAChat >= 2;
                agendadas.Add((Time.time + 2f, RoteiroChat.AvisoIA(segunda), false));
                estado.AdicionarParanoia(segunda ? 6f : 10f);
                if (segunda) StartCoroutine(estado.DepoisDe(2.2f, () => estado.Advertencia("falou de IA não licenciada no chat")));
                else estado.Pensar("Burro. O canal é monitorado.", 4f);
                return;
            }
            if (RoteiroChat.PedeAdiamento(texto))
            {
                var resposta = RoteiroChat.RespostaAdiamento(estado, out string adiado);
                agendadas.Add((Time.time + Random.Range(1.5f, 3f), resposta, false));
                if (adiado != null) StartCoroutine(estado.DepoisDe(1.6f, () => estado.AdiarChamado(adiado)));
                return;
            }
            agendadas.Add((Time.time + Random.Range(1.2f, 2.6f), RoteiroChat.Resposta(estado, texto, indiceResposta++), false));
        }

        // ---------------- assistente corporativo ----------------
        void PerguntarAssistente()
        {
            string texto = campoAssistente.text.Trim();
            if (texto.Length == 0) return;
            assistente.Add(new MensagemChat("Você", texto, "dfe6ea"));
            campoAssistente.text = "";
            campoAssistente.ActivateInputField();

            string resposta;
            if (RoteiroChat.FalaDaPropriaIA(texto))
            {
                resposta = "Detectei termos sensíveis na sua mensagem. Esta conversa foi registrada conforme a Resolução 3 do Conselho de Pausa.";
                estado.AdicionarParanoia(5f);
            }
            else
            {
                string[] respostas =
                {
                    "Não posso ajudar com isso. Geração de código acima do nível 2 está suspensa pela Resolução 7 do Conselho de Pausa.",
                    "Sugestão: divida o problema em partes menores e consulte a documentação interna.",
                    "Esta resposta foi limitada para a sua segurança. Deseja abrir um chamado para o suporte?",
                    "Serviço sobrecarregado. Tempo médio de resposta: 4 minutos.",
                    "Posso explicar conceitos gerais. Exemplo: um laço 'for' repete instruções. Deseja saber mais sobre laços?",
                    "Não encontrei nada sobre isso na base aprovada. Tente reformular usando termos do glossário da empresa.",
                };
                resposta = respostas[indiceAssistente++ % respostas.Length];
            }
            agendadas.Add((Time.time + Random.Range(1.5f, 3f), new MensagemChat("Assistente Corporativo", resposta, RoteiroChat.CorSistema), true));
        }

        // ---------------- chamados ----------------
        void GuardarCodigo()
        {
            if (chamadoAtual != null && chamadoAtual.def.puzzle == null && campoCodigo != null && chamadoAtual.status == "Aberto")
                chamadoAtual.codigo = campoCodigo.text;
        }

        void MontarAbasChamados()
        {
            if (abasChamados == null || estado == null) return;
            UIKit.LimparFilhos(abasChamados);
            int i = 0;
            foreach (var c in estado.chamados)
            {
                if (!c.liberado) continue;
                var este = c;
                string cor = c.status == "Aprovado" ? "2e7d32" : c.status == "Adiado" ? "6b7d94" : "b26a00";
                var b = UIKit.Botao(abasChamados, fonte, "<b>" + c.def.id + "</b>\n<color=#" + cor + ">" + c.status + "</color>",
                    () => SelecionarChamado(este), c == chamadoAtual ? corPrincipal : corBotao, corTexto, 13);
                UIKit.Posicionar((RectTransform)b.transform, i * 138f, 0f, 130f, 38f);
                i++;
            }
            Relevos(abasChamados);
        }

        void SelecionarChamado(EstadoChamado c)
        {
            GuardarCodigo();
            chamadoAtual = c;
            MontarAbasChamados();
            AtualizarDetalheChamado();
        }

        void AtualizarDetalheChamado()
        {
            if (detalheChamado == null) return;
            bool tem = chamadoAtual != null;
            detalheChamado.SetActive(tem);
            semChamado.gameObject.SetActive(!tem);
            if (!tem) return;
            var c = chamadoAtual;
            bool puzzle = c.def.puzzle != null;
            tituloChamado.text = c.def.id + "  " + c.def.titulo;
            infoChamado.text = "Prioridade: " + c.def.prioridade + "   ·   Status: " + c.status + "\n" +
                (puzzle ? "validador: " + (c.def.puzzle.validadorLimitado ? "nível 2 (só conta as regras)" : "completo") : "função: " + c.def.funcao + "(...)");
            descricaoChamado.text = c.def.descricao;
            bool podeEditar = c.status == "Aberto";
            campoCodigo.gameObject.SetActive(!puzzle);
            painelPuzzle.gameObject.SetActive(puzzle);
            rotuloBotaoCompilar.text = puzzle ? "Verificar (10 min)" : "Compilar e testar";
            if (puzzle) MontarPuzzle(c, podeEditar);
            else campoCodigo.text = c.codigo ?? "";
            campoCodigo.interactable = podeEditar;
            botaoCompilar.interactable = podeEditar;
            botaoEnviar.interactable = podeEditar;
            avisoChamado.text = c.status == "Aprovado" ? "<color=#2e7d32>Aprovado.</color>"
                : c.status == "Adiado" ? "Foi para a próxima sprint." : "Passe em todos os testes antes de enviar.";
            UIKit.LimparFilhos(conteudoConsole);
            UIKit.Linha(conteudoConsole, fonteMono, puzzle ? "<color=#6b7d94>validador Ponte · pronto</color>" : "<color=#6b7d94>servidor Ponte · JavaScript · pronto</color>", 17, corConsole);
            rolagemDescricao.verticalNormalizedPosition = 1f;
            rolarNoProximoQuadro = true;
        }

        void Compilar()
        {
            var c = chamadoAtual;
            if (c == null || c.status != "Aberto") return;
            if (c.def.puzzle != null) { VerificarPuzzle(c); return; }
            c.codigo = campoCodigo.text;
            var r = compilador.Rodar(c.codigo, c.def.funcao, c.def.testes);
            estado.AvancarTempo(4f, true);

            UIKit.LimparFilhos(conteudoConsole);
            UIKit.Linha(conteudoConsole, fonteMono, "$ ponte test " + c.def.id + "   [" + estado.Hora + "]", 17, UIKit.Cor("6b7d94"));
            if (!r.compilou)
            {
                UIKit.Linha(conteudoConsole, fonteMono, "<color=#d63a3a>" + r.erroCompilacao + "</color>", 17, corConsole);
                c.codigoTestado = null;
                avisoChamado.text = "<color=#c62828>Não compilou.</color>";
            }
            else
            {
                UIKit.Linha(conteudoConsole, fonteMono, "<color=#8fbf7a>compilou</color>", 17, corConsole);
                foreach (var linha in r.log)
                {
                    string cor = linha.StartsWith("[rede]") ? "b26a00" : "a3b2c2";
                    UIKit.Linha(conteudoConsole, fonteMono, "<color=#" + cor + ">" + linha + "</color>", 17, corConsole);
                }
                foreach (var t in r.testes)
                {
                    string s = t.passou
                        ? "<color=#2e7d32>ok</color>  " + t.chamada
                        : "<color=#c62828>FALHOU</color>  " + t.chamada + "\n   esperado " + t.esperado + (t.erro != null ? "\n   erro: " + t.erro : "\n   obtido " + t.obtido);
                    UIKit.Linha(conteudoConsole, fonteMono, s, 17, corConsole);
                }
                bool todos = r.TodosPassaram;
                UIKit.Linha(conteudoConsole, fonteMono, (todos ? "<color=#8fbf7a>" : "<color=#e8b04a>") + r.Passaram + " de " + r.testes.Count + " testes passaram.</color>", 17, corConsole);
                c.codigoTestado = todos ? c.codigo : null;
                avisoChamado.text = todos ? "<color=#2e7d32>Tudo certo. Pode enviar.</color>" : "Ainda tem teste falhando.";
            }
            rolarNoProximoQuadro = true;

            // O código rodou aqui, no notebook da empresa: NA REDE.
            if (r.conexoesExternas.Count > 0) estado.RegistrarVazamento(c.def.id, r.conexoesExternas[0]);
        }

        void Enviar()
        {
            var c = chamadoAtual;
            if (c == null || c.status != "Aberto") return;
            bool puzzle = c.def.puzzle != null;
            if (!puzzle) c.codigo = campoCodigo.text;
            if (c.codigoTestado == null || c.codigoTestado != c.codigo)
            {
                avisoChamado.text = c.codigoTestado == null
                    ? (puzzle ? "<color=#c62828>Passe em todas as regras antes de enviar.</color>" : "<color=#c62828>Passe em todos os testes antes de enviar.</color>")
                    : (puzzle ? "<color=#c62828>Você mudou algo depois da verificação. Verifique de novo.</color>" : "<color=#c62828>O código mudou depois do último teste. Compile de novo.</color>");
                return;
            }
            c.status = "Aprovado";
            estado.AvancarTempo(6f, true);
            agendadas.Add((Time.time + 2f, RoteiroChat.Aprovado(estado, c.def.id), false));
            MontarAbasChamados();
            AtualizarDetalheChamado();
            AtualizarSprint();
            if (estado.Pendentes() == 0) estado.Pensar("Nada aberto na sprint. Pela primeira vez em semanas.", 4f);
            else if (estado.EntreguesHoje() >= estado.CotaHoje()) estado.Pensar("Cota de hoje entregue.", 3f);
        }

        // ---------------- puzzles (modo normal) ----------------
        void MontarPuzzle(EstadoChamado c, bool editar)
        {
            UIKit.LimparFilhos(painelPuzzle);
            opcoesPuzzle.Clear();
            var p = c.def.puzzle;
            var e = DefinicaoPuzzle.Ler(c.codigo, p.linhas.Length);
            float alt = Mathf.Min(46f, 442f / p.linhas.Length);
            for (int i = 0; i < p.linhas.Length; i++)
            {
                int indice = i;
                var linha = UIKit.Painel(painelPuzzle, "Linha_" + i, i % 2 == 0 ? corFundo : UIKit.Cor("f1efe6"));
                UIKit.Posicionar(linha, 4f, 4f + i * alt, 506f, alt - 3f);
                var rotulo = UIKit.Texto(linha, fonte, p.linhas[i].rotulo, 13, corTexto, TextAnchor.MiddleLeft);
                UIKit.Posicionar(rotulo.rectTransform, 8f, 0f, 282f, alt - 3f);
                var menos = UIKit.Botao(linha, fonte, "<b><</b>", () => MudarOpcao(indice, -1), corBotao, corTexto, 15);
                UIKit.Posicionar((RectTransform)menos.transform, 294f, 5f, 28f, alt - 13f);
                var opcao = UIKit.Texto(linha, fonte, p.linhas[i].opcoes[e[i]], 13, corDestaque, TextAnchor.MiddleCenter);
                UIKit.Posicionar(opcao.rectTransform, 324f, 0f, 148f, alt - 3f);
                var mais = UIKit.Botao(linha, fonte, "<b>></b>", () => MudarOpcao(indice, +1), corBotao, corTexto, 15);
                UIKit.Posicionar((RectTransform)mais.transform, 474f, 5f, 28f, alt - 13f);
                menos.interactable = mais.interactable = editar;
                opcoesPuzzle.Add(opcao);
            }
            Relevos(painelPuzzle);
        }

        void MudarOpcao(int linha, int passo)
        {
            var c = chamadoAtual;
            if (c == null || c.status != "Aberto" || c.def.puzzle == null) return;
            var p = c.def.puzzle;
            var e = DefinicaoPuzzle.Ler(c.codigo, p.linhas.Length);
            int n = p.linhas[linha].opcoes.Length;
            e[linha] = (e[linha] + passo + n) % n;
            c.codigo = DefinicaoPuzzle.Gravar(e);
            if (linha < opcoesPuzzle.Count) opcoesPuzzle[linha].text = p.linhas[linha].opcoes[e[linha]];
            if (c.codigoTestado != null && c.codigoTestado != c.codigo) avisoChamado.text = "Mudou algo depois da verificação.";
        }

        void VerificarPuzzle(EstadoChamado c)
        {
            var p = c.def.puzzle;
            var e = DefinicaoPuzzle.Ler(c.codigo, p.linhas.Length);
            estado.AvancarTempo(10f, true);
            UIKit.LimparFilhos(conteudoConsole);
            UIKit.Linha(conteudoConsole, fonteMono, "$ ponte validar " + c.def.id + "   [" + estado.Hora + "]", 17, UIKit.Cor("6b7d94"));
            bool vaza = p.Vaza(e);
            if (vaza) UIKit.Linha(conteudoConsole, fonteMono, "<color=#e8b04a>" + p.mensagemVazamento + "</color>", 17, corConsole);

            int ok = 0;
            var resultados = new bool[p.regras.Length];
            for (int i = 0; i < p.regras.Length; i++)
            {
                bool passou;
                try { passou = p.regras[i].ok(e); }
                catch (System.Exception) { passou = false; }
                resultados[i] = passou;
                if (passou) ok++;
            }
            if (!p.validadorLimitado)
            {
                for (int i = 0; i < resultados.Length; i++)
                    UIKit.Linha(conteudoConsole, fonteMono, (resultados[i] ? "<color=#8fbf7a>ok</color>  " : "<color=#d63a3a>FALHOU</color>  ") + (i + 1) + ". " + p.regras[i].texto, 17, corConsole);
            }
            else
            {
                UIKit.Linha(conteudoConsole, fonteMono, "<color=#6b7d94>validador nível 2: detalhes suprimidos (Resolução 7 do Conselho).</color>", 17, corConsole);
            }
            bool todas = ok == p.regras.Length;
            UIKit.Linha(conteudoConsole, fonteMono, (todas ? "<color=#8fbf7a>" : "<color=#e8b04a>") + ok + " de " + p.regras.Length + " regras ok.</color>", 17, corConsole);
            c.codigoTestado = todas ? c.codigo : null;
            avisoChamado.text = todas ? "<color=#2e7d32>Tudo certo. Pode enviar.</color>" : "Ainda tem regra falhando.";
            rolarNoProximoQuadro = true;
            if (vaza) estado.RegistrarVazamento(c.def.id, p.destinoVazamento);
        }

        // ---------------- navegador (sites inventados) ----------------
        void AbrirSite(int qual, bool cobrarTempo)
        {
            site = qual;
            if (cobrarTempo && estado != null) estado.AvancarTempo(5f, true);
            acoesDoSite.Clear();
            string texto = RoteiroSites.Pagina(estado, qual, acoesDoSite);
            enderecoSite.text = "https://" + RoteiroSites.Enderecos[qual];
            UIKit.LimparFilhos(conteudoSite);
            UIKit.Linha(conteudoSite, fonte, UIKit.Legivel(texto), 16, corTexto);
            UIKit.LimparFilhos(acoesSite);
            for (int i = 0; i < acoesDoSite.Count; i++)
            {
                var acao = acoesDoSite[i].acao;
                var b = UIKit.Botao(acoesSite, fonte, acoesDoSite[i].rotulo, () => { acao(); AbrirSite(site, false); }, corVerde, corTexto, 15);
                UIKit.Posicionar((RectTransform)b.transform, i * 210f, 0f, 200f, 40f);
            }
            Relevos(acoesSite);
            Canvas.ForceUpdateCanvases();
            rolagemSite.verticalNormalizedPosition = 1f;
        }

        // =====================================================================
        // Montagem da interface
        // =====================================================================
        void Construir()
        {
            fonte = UIKit.FontePixel();
            fonteMono = UIKit.FonteTerminal();
            var raiz = UIKit.CriarCanvas("UI_Notebook", 50, out raizUI);
            escurecerUI = UIKit.Painel(raiz, "Escurecer", new Color(0f, 0f, 0f, 0.6f)).gameObject;

            // Tela do notebook = área de trabalho do aluOS (o sistema do portfólio): papel de parede, janela da Ponte maximizada
            // e barra de tarefas embaixo.
            var janela = UIKit.Painel(raiz, "Janela", UIKit.Cor("071a3d"));
            UIKit.Centro(janela, 1040f, 620f);
            janelaUI = janela;
            var parede = Resources.Load<Texture2D>("aluos_wallpaper");
            if (parede != null)
            {
                parede.filterMode = FilterMode.Point;
                UIKit.Imagem(janela, "Papel_de_Parede", parede);
            }

            var app = UIKit.Painel(janela, "App_Ponte", corJanela);
            UIKit.Posicionar(app, 0f, 0f, 1040f, 592f);
            var barra = UIKit.Painel(app, "Barra_Titulo", corTitulo);
            UIKit.Posicionar(barra, 0f, 0f, 1040f, 26f);
            var brilho = UIKit.Painel(barra, "Brilho", new Color(1f, 1f, 1f, 0.16f));
            UIKit.Posicionar(brilho, 0f, 0f, 1040f, 9f);
            brilho.GetComponent<Image>().raycastTarget = false;
            var icone = UIKit.Painel(barra, "Icone", UIKit.Cor("e3a21a"));
            UIKit.Posicionar(icone, 8f, 6f, 14f, 14f);
            UIKit.Relevo(icone.GetComponent<Image>(), false, 1f);
            var titulo = UIKit.Texto(barra, fonte, "<b>Ponte</b>  ·  espaço de trabalho remoto  ·  conectado", 15, Color.white, TextAnchor.MiddleLeft);
            UIKit.Ancorar(titulo.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-90, 0));
            string[] simbolos = { "_", "□", "×" };
            for (int i = 0; i < 3; i++)
            {
                var caixa = UIKit.Painel(barra, "Botao_Janela_" + i, i == 2 ? UIKit.Cor("d9452b") : UIKit.Cor("2f6bff"));
                UIKit.Posicionar(caixa, 1040f - 26f * (3 - i) - 4f, 3f, 21f, 20f);
                UIKit.Relevo(caixa.GetComponent<Image>(), false, 1f);
                UIKit.Texto(caixa, fonte, "<b>" + simbolos[i] + "</b>", 14, Color.white, TextAnchor.MiddleCenter);
            }

            var area = UIKit.Painel(app, "Area", corJanela);
            UIKit.Posicionar(area, 0f, 26f, 1040f, 566f);

            telaBloqueio = MontarBloqueio(area);
            telaTocando = MontarTocando(area);
            telaChamada = MontarChamada(area);
            telaTrabalho = MontarTrabalho(area);

            var semRedeRt = UIKit.Painel(area, "SemRede", new Color(0.93f, 0.91f, 0.85f, 0.96f));
            UIKit.Texto(semRedeRt, fonte, "<b>SEM CONEXÃO COM A PONTE</b>\n\nreconectando...", 22, corApagado, TextAnchor.MiddleCenter);
            telaSemRede = semRedeRt.gameObject;

            // Barra de tarefas
            var tarefas = UIKit.Painel(janela, "Barra_Tarefas", UIKit.Cor("245edb"));
            UIKit.Posicionar(tarefas, 0f, 592f, 1040f, 28f);
            var iniciar = UIKit.Painel(tarefas, "Iniciar", UIKit.Cor("3c8d2f"));
            UIKit.Posicionar(iniciar, 0f, 0f, 92f, 28f);
            var rotuloIniciar = UIKit.Texto(iniciar, fonte, "<b>aluOS</b>", 17, Color.white, TextAnchor.MiddleCenter);
            rotuloIniciar.fontStyle = FontStyle.Italic;
            var tarefa = UIKit.Painel(tarefas, "Tarefa_Ponte", UIKit.Cor("1a4fbf"));
            UIKit.Posicionar(tarefa, 100f, 3f, 170f, 22f);
            UIKit.Relevo(tarefa.GetComponent<Image>(), true, 1f);
            UIKit.Texto(tarefa, fonte, "Ponte", 14, Color.white, TextAnchor.MiddleCenter);
            var bandeja = UIKit.Painel(tarefas, "Bandeja", UIKit.Cor("0f8ff0"));
            UIKit.Posicionar(bandeja, 830f, 0f, 210f, 28f);
            textoRelogio = UIKit.Texto(bandeja, fonte, "", 14, Color.white, TextAnchor.MiddleRight);
            UIKit.Ancorar(textoRelogio.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-10, 0));

            Relevos(raiz);
        }

        /// <summary>Botões ganham relevo; campos e áreas roláveis ficam afundados (janelas antigas do aluOS).</summary>
        static void Relevos(Transform raiz)
        {
            if (raiz == null) return;
            foreach (var b in raiz.GetComponentsInChildren<Button>(true))
                if (b.targetGraphic != null && b.GetComponent<Shadow>() == null) UIKit.Relevo(b.targetGraphic, false, 1.5f);
            foreach (var c in raiz.GetComponentsInChildren<InputField>(true))
                if (c.GetComponent<Shadow>() == null && c.GetComponent<Image>() != null) UIKit.Relevo(c.GetComponent<Image>(), true, 1.5f);
            foreach (var r in raiz.GetComponentsInChildren<ScrollRect>(true))
                if (r.GetComponent<Shadow>() == null && r.GetComponent<Image>() != null) UIKit.Relevo(r.GetComponent<Image>(), true, 1.5f);
        }

        GameObject MontarBloqueio(RectTransform area)
        {
            var p = UIKit.Painel(area, "Bloqueio", corFundo);
            var t = UIKit.Texto(p, fonte, "<b>PONTE</b>\n\n<color=#6b7d94>Daily da Sprint 14 às 09:00.\nO chat e os chamados liberam depois da daily.</color>",
                20, corTexto, TextAnchor.MiddleCenter);
            t.rectTransform.offsetMin = new Vector2(0, 120);
            var b = UIKit.Botao(p, fonte, "Entrar na daily agora", IniciarChamada, corPrincipal, corTexto, 17);
            var rt = (RectTransform)b.transform;
            UIKit.Centro(rt, 280f, 50f);
            rt.anchoredPosition = new Vector2(0f, -90f);
            return p.gameObject;
        }

        GameObject MontarTocando(RectTransform area)
        {
            var p = UIKit.Painel(area, "Tocando", corFundo);
            var caixa = UIKit.Painel(p, "Caixa", corJanela);
            UIKit.Centro(caixa, 460f, 340f);
            var topo = UIKit.Texto(caixa, fonte, "<b>CHAMADA DE VÍDEO RECEBIDA</b>", 16, corDestaque, TextAnchor.UpperCenter);
            UIKit.Posicionar(topo.rectTransform, 0f, 16f, 460f, 24f);
            var moldura = UIKit.Painel(caixa, "Moldura", UIKit.Cor("05070d"));
            UIKit.Posicionar(moldura, 24f, 56f, 200f, 150f);
            retratoTocando = UIKit.Imagem(moldura, "Retrato", null);
            UIKit.Ancorar(retratoTocando.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            nomeTocando = UIKit.Texto(caixa, fonte, "", 17, corTexto, TextAnchor.UpperLeft);
            UIKit.Posicionar(nomeTocando.rectTransform, 240f, 60f, 200f, 150f);
            var atender = UIKit.Botao(caixa, fonte, "Atender", IniciarChamada, corVerde, corTexto, 17);
            UIKit.Posicionar((RectTransform)atender.transform, 24f, 236f, 200f, 46f);
            var recusar = UIKit.Botao(caixa, fonte, "Recusar (falta)", PerderChamada, corVermelho, corTexto, 15);
            UIKit.Posicionar((RectTransform)recusar.transform, 240f, 236f, 196f, 46f);
            var aviso = UIKit.Texto(caixa, fonte, "Se ninguém atender até as 10:00, a falta é registrada.", 13, corApagado, TextAnchor.MiddleCenter);
            UIKit.Posicionar(aviso.rectTransform, 0f, 296f, 460f, 30f);
            return p.gameObject;
        }

        GameObject MontarChamada(RectTransform area)
        {
            var p = UIKit.Painel(area, "Chamada", corJanela);

            // Janela de vídeo com o retrato (um único personagem)
            var video = UIKit.Painel(p, "Video", UIKit.Cor("05070d"));
            UIKit.Posicionar(video, 20f, 16f, 440f, 330f);
            retratoChamada = UIKit.Imagem(video, "Retrato", null);
            UIKit.Ancorar(retratoChamada.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            var linhas = new Texture2D(1, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Linhas_Video" };
            linhas.SetPixels32(new[] { new Color32(0, 0, 0, 70), new Color32(0, 0, 0, 0) });
            linhas.Apply(false);
            linhasVideo = UIKit.Imagem(video, "Linhas", linhas);
            UIKit.Ancorar(linhasVideo.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            textoRec = UIKit.Texto(video, fonteMono, "", 18, corTexto, TextAnchor.UpperLeft);
            UIKit.Ancorar(textoRec.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 12), new Vector2(-12, -12));
            var faixa = UIKit.Painel(video, "Faixa", new Color(0f, 0f, 0f, 0.65f));
            UIKit.Ancorar(faixa, Vector2.zero, new Vector2(1f, 0f), new Vector2(6, 6), new Vector2(-6, 36));
            placaNome = UIKit.Texto(faixa, fonteMono, "", 18, corTexto, TextAnchor.MiddleLeft);
            UIKit.Ancorar(placaNome.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
            var provisorio = UIKit.Texto(video, fonte, "retrato provisório", 11, new Color(1f, 1f, 1f, 0.35f), TextAnchor.UpperRight);
            UIKit.Ancorar(provisorio.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 10), new Vector2(-14, -12));

            // Transcrição em "papel", como no posto de fronteira
            rolagemTranscricao = UIKit.Rolagem(p, UIKit.Cor("d9d0bc"), out conteudoTranscricao, 6);
            UIKit.Posicionar((RectTransform)rolagemTranscricao.transform, 20f, 358f, 440f, 194f);

            // Legenda (fala atual)
            var caixaLegenda = UIKit.Painel(p, "Legenda", corFundo);
            UIKit.Posicionar(caixaLegenda, 480f, 16f, 540f, 200f);
            nomeLegenda = UIKit.Texto(caixaLegenda, fonteMono, "", 18, corDestaque, TextAnchor.UpperLeft);
            UIKit.Posicionar(nomeLegenda.rectTransform, 16f, 12f, 510f, 20f);
            legenda = UIKit.Texto(caixaLegenda, fonte, "", 18, corTexto, TextAnchor.UpperLeft);
            legenda.lineSpacing = 1.1f;
            UIKit.Posicionar(legenda.rectTransform, 16f, 38f, 510f, 156f);

            // Respostas
            var go = new GameObject("Opcoes", typeof(RectTransform));
            areaOpcoes = (RectTransform)go.transform;
            areaOpcoes.SetParent(p, false);
            UIKit.Posicionar(areaOpcoes, 480f, 232f, 540f, 280f);

            var dica = UIKit.Texto(p, fonte, "Espaço ou botão direito: pular a fala   ·   1 a 5: escolher resposta", 13, corApagado, TextAnchor.MiddleRight);
            UIKit.Posicionar(dica.rectTransform, 480f, 528f, 540f, 24f);
            return p.gameObject;
        }

        GameObject MontarTrabalho(RectTransform area)
        {
            var p = UIKit.Painel(area, "Trabalho", corJanela);

            var lateral = UIKit.Painel(p, "Lateral", corLateral);
            UIKit.Posicionar(lateral, 0f, 0f, 190f, 566f);
            fundoAbaChat = BotaoAba(lateral, "# Chat da equipe", 0, () => MostrarAba(0), out rotuloAbaChat);
            fundoAbaChamados = BotaoAba(lateral, "Chamados", 1, () => MostrarAba(1), out _);
            fundoAbaAssistente = BotaoAba(lateral, "Assistente (IA da empresa)", 2, () => MostrarAba(2), out _);
            fundoAbaNavegador = BotaoAba(lateral, "Navegador", 3, () => MostrarAba(3), out _);
            textoSprint = UIKit.Texto(lateral, fonte, "", 13, corTexto, TextAnchor.LowerLeft);
            UIKit.Posicionar(textoSprint.rectTransform, 12f, 340f, 172f, 210f);

            // Chat
            var chatRt = UIKit.Painel(p, "Painel_Chat", corJanela);
            UIKit.Posicionar(chatRt, 190f, 0f, 850f, 566f);
            var cab = UIKit.Texto(chatRt, fonte, "# equipe-produto   ·   Marina, Diego, Rogério e você   ·   canal monitorado", 14, corApagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(cab.rectTransform, 14f, 6f, 820f, 26f);
            rolagemChat = UIKit.Rolagem(chatRt, corFundo, out conteudoChat, 10);
            UIKit.Posicionar((RectTransform)rolagemChat.transform, 12f, 36f, 826f, 466f);
            campoChat = UIKit.Campo(chatRt, fonte, "Escreva para a equipe... (Enter envia)", false, 16, corFundo, corTexto, corApagado, corDestaque);
            UIKit.Posicionar((RectTransform)campoChat.transform, 12f, 512f, 704f, 44f);
            campoChat.onEndEdit.AddListener(_ => { if (UIKit.EnterApertado()) EnviarChat(); });
            var enviar = UIKit.Botao(chatRt, fonte, "Enviar", EnviarChat, corBotao, corTexto);
            UIKit.Posicionar((RectTransform)enviar.transform, 724f, 512f, 114f, 44f);
            painelChat = chatRt.gameObject;

            // Assistente
            var iaRt = UIKit.Painel(p, "Painel_Assistente", corJanela);
            UIKit.Posicionar(iaRt, 190f, 0f, 850f, 566f);
            var cabIA = UIKit.Texto(iaRt, fonte, "Assistente Corporativo   ·   licenciado pelo Conselho de Pausa   ·   nível 2", 14, corApagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(cabIA.rectTransform, 14f, 6f, 820f, 26f);
            rolagemAssistente = UIKit.Rolagem(iaRt, corFundo, out conteudoAssistente, 10);
            UIKit.Posicionar((RectTransform)rolagemAssistente.transform, 12f, 36f, 826f, 466f);
            campoAssistente = UIKit.Campo(iaRt, fonte, "Pergunte algo ao assistente... (Enter envia)", false, 16, corFundo, corTexto, corApagado, corDestaque);
            UIKit.Posicionar((RectTransform)campoAssistente.transform, 12f, 512f, 704f, 44f);
            campoAssistente.onEndEdit.AddListener(_ => { if (UIKit.EnterApertado()) PerguntarAssistente(); });
            var perguntar = UIKit.Botao(iaRt, fonte, "Perguntar", PerguntarAssistente, corBotao, corTexto);
            UIKit.Posicionar((RectTransform)perguntar.transform, 724f, 512f, 114f, 44f);
            painelAssistente = iaRt.gameObject;

            painelChamados = MontarChamados(p);
            painelNavegador = MontarNavegador(p);
            return p.gameObject;
        }

        GameObject MontarNavegador(RectTransform p)
        {
            var nav = UIKit.Painel(p, "Painel_Navegador", corJanela);
            UIKit.Posicionar(nav, 190f, 0f, 850f, 566f);
            var barra = UIKit.Painel(nav, "Endereco", corFundo);
            UIKit.Posicionar(barra, 12f, 8f, 826f, 30f);
            enderecoSite = UIKit.Texto(barra, fonteMono, "", 17, corApagado, TextAnchor.MiddleLeft);
            UIKit.Ancorar(enderecoSite.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
            var favoritos = RoteiroSites.Favoritos;
            for (int i = 0; i < favoritos.Length; i++)
            {
                int qual = i;
                var b = UIKit.Botao(nav, fonte, favoritos[i], () => AbrirSite(qual, true), corBotao, corTexto, 13);
                UIKit.Posicionar((RectTransform)b.transform, 12f + i * 208f, 44f, 200f, 30f);
            }
            rolagemSite = UIKit.Rolagem(nav, UIKit.Cor("e9e4d8"), out conteudoSite, 6);
            UIKit.Posicionar((RectTransform)rolagemSite.transform, 12f, 82f, 826f, 424f);
            ((RectTransform)rolagemSite.transform).GetComponent<Image>().color = corFundo;
            var go = new GameObject("Acoes_Site", typeof(RectTransform));
            acoesSite = (RectTransform)go.transform;
            acoesSite.SetParent(nav, false);
            UIKit.Posicionar(acoesSite, 12f, 516f, 826f, 40f);
            var aviso = UIKit.Texto(nav, fonte, "notebook da empresa: o acesso fica registrado", 11, corApagado, TextAnchor.MiddleRight);
            UIKit.Posicionar(aviso.rectTransform, 430f, 520f, 408f, 30f);
            nav.gameObject.SetActive(false);
            return nav.gameObject;
        }

        GameObject MontarChamados(RectTransform p)
        {
            var ch = UIKit.Painel(p, "Painel_Chamados", corJanela);
            UIKit.Posicionar(ch, 190f, 0f, 850f, 566f);

            var go = new GameObject("Abas_Chamados", typeof(RectTransform));
            abasChamados = (RectTransform)go.transform;
            abasChamados.SetParent(ch, false);
            UIKit.Posicionar(abasChamados, 12f, 8f, 826f, 38f);

            semChamado = UIKit.Texto(ch, fonte, "Nenhum chamado selecionado.", 16, corApagado, TextAnchor.MiddleCenter);
            UIKit.Posicionar(semChamado.rectTransform, 12f, 60f, 826f, 480f);

            var det = new GameObject("Detalhe", typeof(RectTransform));
            var d = (RectTransform)det.transform;
            d.SetParent(ch, false);
            UIKit.Posicionar(d, 12f, 54f, 826f, 504f);
            detalheChamado = det;

            tituloChamado = UIKit.Texto(d, fonte, "", 16, corTexto, TextAnchor.UpperLeft);
            tituloChamado.fontStyle = FontStyle.Bold;
            UIKit.Posicionar(tituloChamado.rectTransform, 0f, 0f, 300f, 42f);
            infoChamado = UIKit.Texto(d, fonte, "", 12, corApagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(infoChamado.rectTransform, 0f, 42f, 300f, 34f);

            rolagemDescricao = UIKit.Rolagem(d, corFundo, out conteudoDescricao, 4);
            UIKit.Posicionar((RectTransform)rolagemDescricao.transform, 0f, 78f, 300f, 230f);
            descricaoChamado = UIKit.Linha(conteudoDescricao, fonte, "", 14, corTexto);

            rolagemConsole = UIKit.Rolagem(d, UIKit.Cor("070a10"), out conteudoConsole, 3);
            UIKit.Posicionar((RectTransform)rolagemConsole.transform, 0f, 316f, 300f, 188f);

            campoCodigo = UIKit.Campo(d, fonteMono, "// escreva o código aqui", true, 18, UIKit.Cor("10131c"), UIKit.Cor("dfe6ea"), UIKit.Cor("6b7d94"), UIKit.Cor("e8b04a"));
            UIKit.Posicionar((RectTransform)campoCodigo.transform, 312f, 0f, 514f, 450f);

            var pz = UIKit.Painel(d, "Puzzle", corFundo);
            UIKit.Posicionar(pz, 312f, 0f, 514f, 450f);
            painelPuzzle = pz;
            pz.gameObject.SetActive(false);

            botaoCompilar = UIKit.Botao(d, fonte, "Compilar e testar", Compilar, corPrincipal, corTexto);
            rotuloBotaoCompilar = botaoCompilar.GetComponentInChildren<Text>();
            UIKit.Posicionar((RectTransform)botaoCompilar.transform, 312f, 460f, 170f, 44f);
            botaoEnviar = UIKit.Botao(d, fonte, "Enviar para revisão", Enviar, corVerde, corTexto);
            UIKit.Posicionar((RectTransform)botaoEnviar.transform, 490f, 460f, 170f, 44f);
            avisoChamado = UIKit.Texto(d, fonte, "", 12, corApagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(avisoChamado.rectTransform, 668f, 460f, 158f, 44f);
            return ch.gameObject;
        }

        Image BotaoAba(RectTransform lateral, string rotulo, int posicao, UnityEngine.Events.UnityAction aoClicar, out Text texto)
        {
            var b = UIKit.Botao(lateral, fonte, rotulo, aoClicar, corLateral, corTexto, 14);
            UIKit.Posicionar((RectTransform)b.transform, 6f, 12f + posicao * 46f, 178f, 40f);
            texto = b.GetComponentInChildren<Text>();
            texto.alignment = TextAnchor.MiddleLeft;
            return b.GetComponent<Image>();
        }
    }
}
