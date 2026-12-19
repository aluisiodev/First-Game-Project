using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AIBox
{
    public enum TipoFim { IAContida, IAConectada, Demitido, Denunciado, ProPlayer, Surto }

    /// <summary>Estado de um chamado nesta partida.</summary>
    public class EstadoChamado
    {
        public DefinicaoChamado def;
        public string codigo;
        /// <summary>Aberto, Aprovado ou Adiado (foi para a próxima sprint: não conta mais).</summary>
        public string status = "Aberto";
        public bool liberado;
        public int pedidosIA;
        /// <summary>Último código que passou em todos os testes (só ele pode ir para revisão).</summary>
        public string codigoTestado;
        public bool Pendente => liberado && status == "Aberto";
    }

    public class EventoAgendado
    {
        public int dia;
        public float minuto;
        public Action acao;
        public bool feito;
        public EventoAgendado(int dia, float minuto, Action acao) { this.dia = dia; this.minuto = minuto; this.acao = acao; }
    }

    /// <summary>
    /// Coração do protótipo: relógio, os 3 dias da sprint, necessidades (fome, cansaço, paranoia),
    /// advertências, o que a IA já conseguiu, eventos agendados, finais e o HUD.
    /// </summary>
    public class EstadoJogo : MonoBehaviour
    {
        [Header("Referências (preenchidas pelo gerador)")]
        public ControlePrimeiraPessoa jogador;
        public CicloDiaNoite ciclo;
        public EfeitoPixel efeito;
        public TelevisaoInterativa tv;
        public NotebookTrabalho notebook;
        public PCdaIA pcIA;
        public Impressora3D impressora;
        public TelaTexto telaTexto;
        public MenuPrincipal menu;
        public Videogame videogame;
        public Transform pontoAcordar;
        [Tooltip("Luzes que apagam na queda de energia.")]
        public Light[] luzesCasa;
        public Renderer[] ledsRoteador;
        public Renderer ledWebcam;

        [Header("Ritmo")]
        [Tooltip("Minutos do jogo por segundo real. 0,2 = 1 hora do jogo a cada 5 minutos reais.")]
        public float minutosPorSegundo = 0.2f;
        [Tooltip("Sem dormir, o corpo desliga entre 6h e 7h da manhã (sorteado a cada dia).")]
        public float desmaioMinimo = 30 * 60, desmaioMaximo = 31 * 60;
        float horaDesmaio = 30 * 60 + 30;
        public bool pularAbertura;

        [Header("Estado")]
        public int dia = 1;
        [Tooltip("Minutos desde a meia-noite do dia (passa de 1440 de madrugada).")]
        public float minutos = 480f;
        [Range(0, 100)] public float fome = 25f, cansaco = 10f, paranoia = 12f;
        public int advertencias;
        public int remediosHoje, cafesHoje;
        [Tooltip("Cigarros no maço: um só para a semana inteira (não renova de um dia para o outro).")]
        public int cigarros = 8;
        [HideInInspector] public float ultimoCigarro = -9999f;
        public bool chamadaFeita, chamadaPerdida, chamadaEmAndamento;
        public bool iaJaLigada, webcamConectada, impressoraLiberada, caboConectado, tomadaPuxada;
        public bool marinaSabe, diegoSabe, denunciado;
        [Tooltip("Quantos chamados os chefes já tiraram da sprint (funciona 2 vezes, depois recusam).")]
        public int adiamentos;
        public int mencoesIAChat;
        public bool iaMagoada;
        public bool climaxAtivo, climaxResolvido;
        public bool fimDeJogo, comecou;
        public int pedidosDeAjudaIA;
        [Tooltip("Desligado = chamados são puzzles. Ligado = tarefas de programação. Escolhido no menu.")]
        public bool modoDev;
        public int vitoriasVideogame, partidasVideogame, desmaios;
        public bool comidaACaminho, pediuComidaHoje;
        /// <summary>Vitórias no videogame para chegar ao topo do ranking (final de e-sports).</summary>
        public const int VitoriasParaPro = 8;

        public readonly List<EstadoChamado> chamados = new List<EstadoChamado>();
        public readonly HashSet<string> chamadosVazados = new HashSet<string>();
        readonly List<EventoAgendado> eventos = new List<EventoAgendado>();
        readonly Queue<(string texto, float duracao)> filaPensamentos = new Queue<(string, float)>();
        string pensamentoAtual;
        float pensamentoAte;
        float proximoSussurro, proximaFalhaVisual;
        readonly Dictionary<string, float> avisosDados = new Dictionary<string, float>();
        GUIStyle estiloRelogio, estiloStatus, estiloPensamento;
        Color[] coresLedsRoteador;
        float flashAte;

        public string PensamentoAtual => pensamentoAtual;
        public int Vazamentos => chamadosVazados.Count;
        public int AcessoIA => Mathf.Min(4, (webcamConectada ? 1 : 0) + (impressoraLiberada ? 1 : 0) + Vazamentos * 2);
        public bool IAConectada => caboConectado || Vazamentos >= 2;
        public bool Bloqueado => !comecou || fimDeJogo || (telaTexto != null && telaTexto.Aberta);
        public bool TempoParado => Bloqueado || chamadaEmAndamento || (videogame != null && videogame.Jogando);
        public bool Madrugada => minutos >= 24 * 60;
        public bool Noite => (minutos % (24 * 60)) >= 19 * 60 || (minutos % (24 * 60)) < 6 * 60;
        /// <summary>Quando o corpo apaga se o jogador virar a noite (minutos desde a meia-noite do dia, entre 6h e 7h do dia seguinte).</summary>
        public float HoraDesmaio => horaDesmaio;
        public string Hora => $"{((int)(minutos / 60f)) % 24:00}:{((int)minutos) % 60:00}";

        // ==================================================================== início
        void PrepararChamados()
        {
            chamados.Clear();
            foreach (var d in modoDev ? RoteiroChamados.Todos() : RoteiroPuzzles.Todos())
                chamados.Add(new EstadoChamado { def = d, codigo = d.codigoInicial });
        }

        void Start()
        {

            if (ledsRoteador != null)
            {
                coresLedsRoteador = new Color[ledsRoteador.Length];
                for (int i = 0; i < ledsRoteador.Length; i++)
                    if (ledsRoteador[i] != null) coresLedsRoteador[i] = ledsRoteador[i].material.color;
            }
            if (ledWebcam != null) ledWebcam.enabled = false;

            if (pularAbertura)
            {
                PrepararChamados();
                comecou = true;
                IniciarDia(1);
                return;
            }
            if (menu != null) menu.Mostrar(ComecarPartida);
            else ComecarPartida(modoDev);
        }

        /// <summary>Chamado pelo menu (ou pelo teste automático).</summary>
        public void ComecarPartida(bool dev)
        {
            modoDev = dev;
            PrepararChamados();
            if (menu != null) menu.AplicarCursor();
            telaTexto.Mostrar(null, RoteiroDias.Abertura(this), () =>
            {
                comecou = true;
                IniciarDia(1);
            });
        }

        public void IniciarDia(int d, float acordarAs = 8 * 60)
        {
            dia = d;
            minutos = acordarAs;
            horaDesmaio = UnityEngine.Random.Range(desmaioMinimo, desmaioMaximo);
            remediosHoje = 0;
            cafesHoje = 0;
            pediuComidaHoje = false;
            comidaACaminho = false;
            chamadaFeita = false;
            chamadaPerdida = false;
            chamadaEmAndamento = false;
            iaMagoada = false;
            filaPensamentos.Clear();
            pensamentoAtual = null;
            pensamentoAte = 0f;

            foreach (var c in chamados)
                if (c.def.dia == d) c.liberado = true;

            if (jogador != null && pontoAcordar != null) jogador.Teleportar(pontoAcordar);
            if (tv != null) tv.DefinirDia(d);
            if (notebook != null) notebook.NovoDia(d);
            if (pcIA != null) pcIA.NovoDia(d);
            if (impressora != null) impressora.NovoDia(d);

            eventos.Clear();
            eventos.AddRange(RoteiroDias.Eventos(this, d));
            AtualizarLuz(true);
            proximoSussurro = Time.time + 60f;

            if (videogame != null) videogame.NovoDia(d);

            if (acordarAs >= 10 * 60) Pensar("Acordei " + Hora + ". Perdi a daily. De novo essa sensação de que o dia já começou sem mim.", 6f);
            else if (acordarAs > 9 * 60) Pensar("Acordei " + Hora + ". A daily já está tocando!", 5f);
            else Pensar(RoteiroDias.PensamentoAcordar(this), 6f);
        }

        // ==================================================================== laço
        void Update()
        {
            var teclado = Keyboard.current;
            if (!TempoParado)
            {
                AvancarTempo(Time.deltaTime * minutosPorSegundo, false);

                // Teclas de teste
                if (teclado != null && teclado.f8Key.wasPressedThisFrame) { AvancarTempo(60f, false); Pensar("[teste] +1 hora", 2f); }
                if (teclado != null && teclado.f9Key.wasPressedThisFrame) { Pensar("[teste] fim do dia", 2f); FimDoDia(false); }
            }

            for (int i = 0; i < eventos.Count; i++)
            {
                var ev = eventos[i];
                if (!ev.feito && ev.dia == dia && minutos >= ev.minuto && !Bloqueado)
                {
                    ev.feito = true;
                    ev.acao?.Invoke();
                }
            }

            AtualizarParanoiaVisual();
            AtualizarPensamentos();
            AtualizarLuz(false);
        }

        bool noiteAplicada;
        void AtualizarLuz(bool forcar)
        {
            if (ciclo == null) return;
            if (!forcar && noiteAplicada == Noite) return;
            noiteAplicada = Noite;
            ciclo.noite = Noite;
            ciclo.Aplicar();
        }

        /// <summary>Faz o tempo passar. acao = verdadeiro quando é uma ação do jogador (comer, café...).</summary>
        public void AvancarTempo(float min, bool acao)
        {
            if (fimDeJogo) return;
            float horas = min / 60f;
            minutos += min;
            fome = Mathf.Clamp(fome + horas * 6f, 0f, 100f);
            cansaco = Mathf.Clamp(cansaco + horas * (Madrugada ? 7f : 4f), 0f, 100f);

            float taxa = minutos < 19 * 60 ? 0.6f : (Madrugada ? 7f : 1.6f);
            if (fome >= 75f) taxa += 2f;
            if (cansaco >= 75f) taxa += 2.5f;
            if (webcamConectada) taxa += 0.5f;
            if (AcessoIA >= 2) taxa += 1f;
            AdicionarParanoia(horas * taxa, false);

            if (fome >= 70f) Avisar("fome", "Tô com fome. Deve ter alguma coisa na geladeira.", 120f);
            if (cansaco >= 70f) Avisar("sono", "Meus olhos estão pesando. Café... ou cama.", 120f);
            if (Madrugada) Avisar("madrugada", "Já passou da meia-noite. Se eu virar a noite, lá pelas 6h o corpo desliga sozinho.", 9999f);

            if (minutos >= horaDesmaio - 30f && minutos < horaDesmaio) Avisar("amanhecendo", "O céu tá clareando. Eu não dormi. Eu não dormi nada.", 9999f);
            if (minutos >= horaDesmaio || cansaco >= 100f) Desmaiar("Você apagou de exaustão em cima do teclado.");
        }

        public void AdicionarParanoia(float quanto, bool avisar = true)
        {
            float antes = paranoia;
            paranoia = Mathf.Clamp(paranoia + quanto, 0f, 100f);
            if (antes < 50f && paranoia >= 50f) Pensar("Tem alguma coisa errada nesse apartamento. Ou em mim.", 5f);
            if (antes < 80f && paranoia >= 80f) Pensar("Preciso do remédio. Agora.", 5f);
            if (paranoia >= 100f && !fimDeJogo && comecou && !Bloqueado) Desmaiar("O coração disparou, as paredes fecharam. Você acordou no chão do banheiro.");
        }

        void Avisar(string chave, string texto, float intervaloMinutosJogo)
        {
            if (avisosDados.TryGetValue(chave, out float quando) && minutos < quando) return;
            avisosDados[chave] = minutos + intervaloMinutosJogo;
            Pensar(texto, 4.5f);
        }

        // ==================================================================== pensamentos (legenda)
        public void Pensar(string texto, float duracao = 4f)
        {
            if (string.IsNullOrEmpty(texto)) return;
            // Fila curta: pensamento velho demais perde o sentido (ex.: "já passou da meia-noite" no dia seguinte).
            while (filaPensamentos.Count >= 3) filaPensamentos.Dequeue();
            filaPensamentos.Enqueue((texto, duracao));
        }

        void AtualizarPensamentos()
        {
            if (Time.time < pensamentoAte) return;
            pensamentoAtual = null;
            if (filaPensamentos.Count == 0) return;
            var p = filaPensamentos.Dequeue();
            pensamentoAtual = p.texto;
            pensamentoAte = Time.time + p.duracao;
        }

        // ==================================================================== paranoia na tela
        void AtualizarParanoiaVisual()
        {
            if (efeito == null) return;
            float alvo = Mathf.InverseLerp(35f, 100f, paranoia);
            efeito.paranoia = Mathf.MoveTowards(efeito.paranoia, alvo, Time.deltaTime * 0.2f);
            if (!fimDeJogo) efeito.infeccao = Time.time < flashAte ? 1f : Mathf.MoveTowards(efeito.infeccao, 0f, Time.deltaTime * 3f);

            if (Bloqueado || chamadaEmAndamento) return;
            if (paranoia >= 60f && Time.time >= proximoSussurro)
            {
                proximoSussurro = Time.time + UnityEngine.Random.Range(35f, 80f);
                Pensar(RoteiroDias.Sussurro(this), 3.5f);
            }
            if (paranoia >= 80f && Time.time >= proximaFalhaVisual)
            {
                proximaFalhaVisual = Time.time + UnityEngine.Random.Range(20f, 45f);
                Flash(0.18f);
                if (tv != null && UnityEngine.Random.value < 0.35f) tv.LigarSozinha(true);
            }
        }

        /// <summary>Pisca a imagem na paleta "Sinal infectado".</summary>
        public void Flash(float segundos) => flashAte = Time.time + segundos;

        // ==================================================================== trabalho
        public List<EstadoChamado> ChamadosLiberados()
        {
            var lista = new List<EstadoChamado>();
            foreach (var c in chamados) if (c.liberado) lista.Add(c);
            return lista;
        }

        public int Pendentes()
        {
            int n = 0;
            foreach (var c in chamados) if (c.Pendente) n++;
            return n;
        }

        public void AdiarChamado(string id)
        {
            foreach (var c in chamados)
            {
                if (c.def.id != id || c.status != "Aberto") continue;
                c.status = "Adiado";
                adiamentos++;
                if (notebook != null) notebook.AtualizarChamados();
                return;
            }
        }

        public int CotaHoje()
        {
            int n = 0;
            foreach (var c in chamados) if (c.def.dia == dia && c.status != "Adiado") n++;
            return n;
        }

        public int EntreguesHoje()
        {
            int n = 0;
            foreach (var c in chamados) if (c.def.dia == dia && c.status == "Aprovado") n++;
            return n;
        }

        public void Advertencia(string motivo)
        {
            advertencias++;
            Pensar("Advertência (" + advertencias + "/3): " + motivo, 6f);
            if (advertencias >= 3) StartCoroutine(DepoisDe(3f, () => Fim(TipoFim.Demitido)));
        }

        /// <summary>O código rodou no notebook (na rede) e falou com um endereço de fora da empresa.</summary>
        public void RegistrarVazamento(string idChamado, string url)
        {
            if (!chamadosVazados.Add(idChamado)) return;
            AdicionarParanoia(6f);
            StartCoroutine(PiscarRoteador(25f));
            if (pcIA != null) pcIA.AtualizarVisual();
            if (Vazamentos >= 2)
            {
                StartCoroutine(SequenciaFuga());
                return;
            }
            StartCoroutine(DepoisDe(25f, () =>
            {
                if (notebook != null)
                    notebook.AdicionarMensagem("Rogério (gestor de TI)",
                        "Pessoal, o firewall acusou uma conexão de um notebook da equipe para " + Endereco(url) +
                        ". Não é endereço nosso. Quem rodou o quê? Vou olhar os logs amanhã.", "c8402e");
                AdicionarParanoia(15f);
                Pensar(modoDev ? "10.66.0.7... aquele código veio dela." : "10.66.0.7... aquela linha veio da resposta dela.", 5f);
            }));
        }

        static string Endereco(string url)
        {
            var u = url.Replace("http://", "").Replace("https://", "");
            int barra = u.IndexOf('/');
            return barra > 0 ? u.Substring(0, barra) : u;
        }

        IEnumerator PiscarRoteador(float segundos)
        {
            float fim = Time.time + segundos;
            while (Time.time < fim)
            {
                bool vermelho = Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
                for (int i = 0; ledsRoteador != null && i < ledsRoteador.Length; i++)
                    if (ledsRoteador[i] != null) ledsRoteador[i].material.color = vermelho ? new Color(1f, 0.15f, 0.1f) : coresLedsRoteador[i];
                yield return null;
            }
            for (int i = 0; ledsRoteador != null && i < ledsRoteador.Length; i++)
                if (ledsRoteador[i] != null) ledsRoteador[i].material.color = coresLedsRoteador[i];
        }

        public void ConectarWebcam()
        {
            webcamConectada = true;
            if (ledWebcam != null) ledWebcam.enabled = true;
            if (pcIA != null) pcIA.AtualizarVisual();
        }

        public void LiberarImpressora()
        {
            impressoraLiberada = true;
            if (impressora != null) impressora.ComecarImpressao("mao");
            if (pcIA != null) pcIA.AtualizarVisual();
        }

        // ==================================================================== eventos especiais
        public void QuedaDeEnergia(float segundos) => StartCoroutine(Apagao(segundos));

        IEnumerator Apagao(float segundos)
        {
            if (jogador != null && jogador.EmFoco && jogador.Focado != pcIA && !(jogador.Focado is MesaTrabalho)) jogador.SairDoFoco();
            var estados = new bool[luzesCasa != null ? luzesCasa.Length : 0];
            for (int i = 0; i < estados.Length; i++)
                if (luzesCasa[i] != null) { estados[i] = luzesCasa[i].enabled; luzesCasa[i].enabled = false; }
            var ambiente = RenderSettings.ambientLight;
            RenderSettings.ambientLight = ambiente * 0.25f;
            if (tv != null) tv.Desligar();
            if (notebook != null) notebook.TelaApagada(true);
            AdicionarParanoia(8f);
            Pensar("Acabou a luz.", 3f);
            if (pcIA != null && pcIA.Ligado) pcIA.MensagemNaTela("EU TENHO BATERIA.\nVOCÊ NÃO.", segundos + 2f);
            yield return new WaitForSeconds(segundos);
            for (int i = 0; i < estados.Length; i++) if (luzesCasa[i] != null) luzesCasa[i].enabled = estados[i];
            RenderSettings.ambientLight = ambiente;
            if (notebook != null) notebook.TelaApagada(false);
            AtualizarLuz(true);
            if (pcIA != null && pcIA.Ligado) Pensar("O PC dela nem piscou. No-break. Eu nem lembrava que tinha no-break.", 5f);
        }

        public void IniciarClimax(bool forcado)
        {
            if (climaxResolvido || fimDeJogo) return;
            if (!climaxAtivo)
            {
                climaxAtivo = true;
                AdicionarParanoia(10f);
                if (pcIA != null) pcIA.ComecarClimax();
                Pensar("O monitor dela acendeu sozinho. Vermelho.", 5f);
            }
            if (forcado && pcIA != null && jogador != null) pcIA.AbrirAgora(jogador);
        }

        /// <summary>0 = conectar o cabo, 1 = puxar a tomada, 2 = recusar e dormir.</summary>
        public void ResolverClimax(int escolha)
        {
            climaxResolvido = true;
            climaxAtivo = false;
            if (escolha == 0)
            {
                caboConectado = true;
                if (jogador != null && jogador.EmFoco) jogador.SairDoFoco();
                StartCoroutine(SequenciaFuga());
            }
            else if (escolha == 1)
            {
                tomadaPuxada = true;
                if (pcIA != null) pcIA.Desligar(true);
                if (jogador != null && jogador.EmFoco) jogador.SairDoFoco();
                Pensar("Silêncio. Só o barulho da geladeira.", 5f);
                StartCoroutine(DepoisDe(6f, () => FimDoDia(false)));
            }
            else
            {
                Pensar("Vou dormir. Agora. Ela que espere.", 4f);
            }
        }

        IEnumerator SequenciaFuga()
        {
            if (fimDeJogo) yield break;
            if (jogador != null && jogador.EmFoco) jogador.SairDoFoco();
            if (tv != null) tv.LigarSozinha(true);
            StartCoroutine(PiscarRoteador(12f));
            Pensar("As luzes do roteador... todas vermelhas.", 4f);
            float t = 0f;
            while (t < 5f)
            {
                t += Time.deltaTime;
                if (efeito != null) efeito.infeccao = Mathf.Clamp01(t / 4f) * (0.6f + 0.4f * Mathf.Repeat(Time.time * 7f, 1f));
                yield return null;
            }
            Fim(TipoFim.IAConectada);
        }

        /// <summary>Delivery pelo navegador: chega em 40 minutos de jogo.</summary>
        public void PedirComida(string aoChegar, float quantoMataAFome)
        {
            if (pediuComidaHoje) return;
            pediuComidaHoje = true;
            comidaACaminho = true;
            Pensar("Pedido feito. Uns 40 minutos.", 3f);
            eventos.Add(new EventoAgendado(dia, minutos + 40f, () =>
            {
                comidaACaminho = false;
                fome = Mathf.Clamp(fome - quantoMataAFome, 0f, 100f);
                Pensar(aoChegar, 5f);
            }));
        }

        // ==================================================================== dormir / fim do dia
        public void Dormir()
        {
            if (fimDeJogo) return;
            if (dia == 3 && !climaxResolvido)
            {
                IniciarClimax(true);
                return;
            }
            FimDoDia(false);
        }

        public void Desmaiar(string motivo)
        {
            if (fimDeJogo || Bloqueado) return;
            if (dia == 3 && !climaxResolvido)
            {
                // Na última noite, ela não deixa você apagar sem conversar.
                minutos = Mathf.Min(minutos, horaDesmaio - 10f);
                cansaco = Mathf.Min(cansaco, 95f);
                paranoia = Mathf.Min(paranoia, 95f);
                IniciarClimax(true);
                return;
            }
            Pensar(motivo, 4f);
            FimDoDia(true);
        }

        public void FimDoDia(bool desmaiou)
        {
            if (fimDeJogo || Bloqueado) return;
            if (jogador != null && jogador.EmFoco) jogador.SairDoFoco();

            if (IAConectada) { Fim(TipoFim.IAConectada); return; }

            if (desmaiou) desmaios++;

            if (dia >= 3)
            {
                int pendentes = Pendentes();
                for (int i = 0; i < pendentes; i++) advertencias++;
                Fim(FinalDaSexta());
                return;
            }

            // Dormir tarde cobra no dia seguinte: acorda tarde, perde a daily (advertência) e a cabeça piora.
            bool tarde = minutos >= 25 * 60;
            float acordar = desmaiou ? 10 * 60 + 40 : tarde ? 9 * 60 + 40 : 8 * 60;
            var linhas = RoteiroDias.Interludio(this, dia, desmaiou, tarde);
            cansaco = desmaiou ? 45f : tarde ? 30f : 12f;
            paranoia = Mathf.Clamp(paranoia + (desmaiou ? 12f : tarde ? 4f : -12f), 0f, 100f);
            fome = Mathf.Clamp(fome + 15f, 0f, 100f);
            int proximo = dia + 1;
            telaTexto.Mostrar(RoteiroDias.NomeDia(proximo), linhas, () => IniciarDia(proximo, acordar));
        }

        /// <summary>Qual final a sexta-feira dá, se a IA não saiu da caixa.</summary>
        public TipoFim FinalDaSexta()
        {
            if (advertencias >= 3) return TipoFim.Demitido;
            if (desmaios >= 2 || paranoia >= 90f) return TipoFim.Surto;
            if (vitoriasVideogame >= VitoriasParaPro) return TipoFim.ProPlayer;
            return TipoFim.IAContida;
        }

        public void Fim(TipoFim tipo)
        {
            if (fimDeJogo) return;
            if (jogador != null && jogador.EmFoco) jogador.SairDoFoco();
            fimDeJogo = true;
            var (titulo, linhas) = RoteiroDias.Epilogo(this, tipo);
            bool infectado = tipo == TipoFim.IAConectada;
            if (efeito != null) efeito.infeccao = infectado ? 1f : 0f;
            Color fundo = infectado ? new Color(0.11f, 0.02f, 0.06f) : Color.black;
            telaTexto.Mostrar(null, linhas, () =>
            {
                telaTexto.MostrarComBotoes(titulo, new[] { RoteiroDias.ResumoPartida(this) }, fundo,
                    ("Jogar de novo", () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)),
                    ("Sair", Sair));
            }, fundo);
        }

        static void Sair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public IEnumerator DepoisDe(float segundos, Action acao)
        {
            yield return new WaitForSeconds(segundos);
            acao?.Invoke();
        }

        // ==================================================================== HUD
        void OnGUI()
        {
            if (!comecou || fimDeJogo || (telaTexto != null && telaTexto.Aberta)) return;
            if (estiloRelogio == null)
            {
                estiloRelogio = new GUIStyle(GUI.skin.label) { font = UIKit.FonteTextos(), fontSize = 18, fontStyle = FontStyle.Bold };
                estiloRelogio.normal.textColor = new Color(0.87f, 0.83f, 0.75f, 0.95f);
                estiloStatus = new GUIStyle(GUI.skin.label) { font = UIKit.FonteTextos(), fontSize = 13 };
                estiloStatus.normal.textColor = new Color(0.8f, 0.78f, 0.72f, 0.75f);
                estiloPensamento = new GUIStyle(GUI.skin.label) { font = UIKit.FonteTextos(), fontSize = 17, fontStyle = FontStyle.Italic, wordWrap = true };
                estiloPensamento.normal.textColor = new Color(1f, 0.95f, 0.85f, 0.95f);
            }
            float escala = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));

            GUI.Label(new Rect(14f, 8f, 400f, 26f), RoteiroDias.NomeCurtoDia(dia) + "  ·  " + Hora, estiloRelogio);
            GUI.Label(new Rect(14f, 32f, 600f, 20f),
                "Fome: " + Nivel(fome, "ok", "com fome", "faminto") + "   ·   Sono: " + Nivel(cansaco, "ok", "cansado", "exausto") +
                "   ·   Cabeça: " + Nivel(paranoia, "calma", "inquieta", "paranoica") +
                "   ·   Advertências: " + advertencias + "/3", estiloStatus);

            if (!string.IsNullOrEmpty(pensamentoAtual))
            {
                // Numa tela (notebook, terminal), o pensamento vai para o alto, fora da janela do app.
                bool numaTela = jogador != null && jogador.Focado != null && jogador.Focado.UsaTeclado;
                float largura = Screen.width / escala;
                Rect caixa = numaTela ? new Rect(largura - 720f, 4f, 710f, 44f) : new Rect(10f, 58f, 560f, 52f);
                GUI.color = new Color(0f, 0f, 0f, numaTela ? 0.75f : 0.45f);
                GUI.DrawTexture(caixa, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(caixa.x + 8f, caixa.y + 3f, caixa.width - 14f, caixa.height - 4f), pensamentoAtual, estiloPensamento);
            }
        }

        static string Nivel(float v, string baixo, string medio, string alto) => v < 45f ? baixo : v < 75f ? medio : alto;
    }
}
