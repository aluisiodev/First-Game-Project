using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Orquestra o menu que acontece dentro do quarto. É o único que conhece os sistemas do menu
    /// (câmera, luz, boot, tela do CRT) e a única ponte com o EstadoJogo, que não sabe que o menu é diegético.
    ///
    /// Etapas: Boot (o quarto visto da porta; o CRT liga e a câmera se aproxima) → Menu (opções no CRT)
    /// → Transicao (a tela apaga e a câmera vai até os olhos do protagonista) → Jogo.
    /// </summary>
    public class MenuDiegetico : MonoBehaviour
    {
        public enum Etapa { Boot, Menu, Transicao, Jogo }

        public EstadoJogo estado;
        [Tooltip("Menu antigo: aqui só cuida do cursor (fica em modo diegético, sem janela).")]
        public MenuPrincipal opcoes;
        public CameraMenu cameraMenu;
        public LuzMenu luz;
        public SequenciaBoot boot;
        public TelaComputador tela;
        [Tooltip("Plano perto do CRT, para onde a câmera desliza enquanto o computador liga.")]
        public Transform vistaCRT;
        public float campoDeVisaoCRT = 52f;
        [Tooltip("Segundos do deslize da porta até o CRT (começa quando a tela acende).")]
        public float duracaoAproximar = 4.5f;
        [Tooltip("A câmera do menu fica na frente da porta do quarto: ela fecha no menu e volta a abrir no jogo.")]
        public PortaInterativa portaQuarto;
        [Tooltip("Segundos da viagem da câmera do menu até o protagonista.")]
        public float duracaoTransicao = 2.2f;

        public Etapa EtapaAtual { get; private set; } = Etapa.Jogo;
        public bool ModoDev { get; private set; }

        bool portaAbertaNoJogo = true;
        bool aproximou;

        void Awake()
        {
            // Antes de qualquer Start: o ciclo já nasce de noite, sem um quadro de dia antes do menu.
            if (!Ativo()) return;
            if (luz != null && luz.ciclo != null) luz.ciclo.noite = true;
            if (portaQuarto != null) { portaAbertaNoJogo = portaQuarto.aberta; portaQuarto.aberta = false; }
            // O EstadoJogo chama opcoes.Mostrar(...) no Start dele: em modo diegético isso só solta o cursor.
            if (opcoes != null) opcoes.diegetico = true;
        }

        bool Ativo() => estado != null && !estado.pularAbertura && !estado.comecou;

        void Start()
        {
            if (!Ativo()) return;
            EtapaAtual = Etapa.Boot;
            if (luz != null) luz.Aplicar();
            if (cameraMenu != null) cameraMenu.Mostrar();
            // Sem a câmera nítida, o texto do CRT sairia pela imagem pixelada (ilegível) e o clique não chegaria.
            if (estado.efeito != null) estado.efeito.forcarTelasNitidas = true;
            if (estado.notebook != null) estado.notebook.repouso = true; // notebook em repouso durante o menu
            if (tela != null) tela.AoEscolher += Escolheu;
            if (boot != null)
            {
                boot.AoAcender += TelaAcendeu;
                boot.AoTerminar += BootTerminou;
                boot.Comecar();
            }
            else BootTerminou();
        }

        void OnDestroy()
        {
            if (tela != null) tela.AoEscolher -= Escolheu;
            if (boot != null) { boot.AoAcender -= TelaAcendeu; boot.AoTerminar -= BootTerminou; }
        }

        void Update()
        {
            // Se outro caminho começou a partida, o menu sai na hora.
            if ((EtapaAtual == Etapa.Boot || EtapaAtual == Etapa.Menu) && estado != null &&
                (estado.comecou || (estado.telaTexto != null && estado.telaTexto.Aberta)))
                Encerrar();
        }

        void TelaAcendeu() => Aproximar(duracaoAproximar);

        void Aproximar(float duracao)
        {
            if (aproximou) return;
            aproximou = true;
            if (cameraMenu != null && vistaCRT != null) cameraMenu.TrocarVista(vistaCRT, duracao, campoDeVisaoCRT);
        }

        void BootTerminou()
        {
            if (EtapaAtual != Etapa.Boot) return;
            EtapaAtual = Etapa.Menu;
            Aproximar(1.2f); // boot pulado antes do CRT acender: a câmera chega mais rápido
            if (tela != null) tela.MostrarMenu(ModoDev, false);
        }

        void Escolheu(TelaComputador.Opcao op)
        {
            if (EtapaAtual != Etapa.Menu) return;
            switch (op)
            {
                case TelaComputador.Opcao.NovoJogo:
                    Comecar(ModoDev);
                    break;
                case TelaComputador.Opcao.DevMode:
                    ModoDev = !ModoDev;
                    tela.AtualizarDev(ModoDev);
                    break;
                case TelaComputador.Opcao.Desligar:
                    EtapaAtual = Etapa.Transicao;
                    if (boot != null) boot.DesligarZumbido();
                    tela.Desligar(0.6f, Sair);
                    break;
                case TelaComputador.Opcao.Continuar:
                    break; // fase 4 (salvamento): por enquanto o item fica desabilitado
            }
        }

        /// <summary>Novo Jogo: a tela apaga, as luzes do menu somem e a câmera vai até os olhos do protagonista.</summary>
        void Comecar(bool dev)
        {
            EtapaAtual = Etapa.Transicao;
            if (luz != null) luz.Apagar();
            if (boot != null) boot.DesligarZumbido();
            if (tela != null) tela.Desligar(0.5f);

            var jogador = estado != null ? estado.jogador : null;
            if (cameraMenu == null || jogador == null)
            {
                Chegou(dev);
                return;
            }
            Transform corpo = jogador.transform;
            Vector3 olhos = corpo.TransformPoint(new Vector3(0f, jogador.alturaOlhos, 0f));
            cameraMenu.IrAte(olhos, corpo.rotation, duracaoTransicao, () => Chegou(dev));
        }

        void Chegou(bool dev)
        {
            Encerrar();
            if (estado != null) estado.ComecarPartida(dev);
        }

        /// <summary>Sai do menu sem viagem: câmera, luz, tela e porta voltam a ser do jogo.</summary>
        public void Encerrar()
        {
            if (EtapaAtual == Etapa.Jogo) return;
            EtapaAtual = Etapa.Jogo;
            if (boot != null) { boot.Cancelar(); boot.DesligarZumbido(); }
            if (tela != null) tela.Apagar();
            if (estado != null && estado.efeito != null) estado.efeito.forcarTelasNitidas = false;
            if (estado != null && estado.notebook != null) estado.notebook.repouso = false;
            if (cameraMenu != null) cameraMenu.Soltar();
            if (luz != null) luz.Restaurar();
            if (portaQuarto != null) portaQuarto.aberta = portaAbertaNoJogo;
        }

        static void Sair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
