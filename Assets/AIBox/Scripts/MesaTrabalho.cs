using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// A mesa de trabalho: o jogador senta na cadeira e "se conecta" à mesa.
    /// Nada abre por cima da tela: a visão continua a do jogo, de frente para o notebook (na rede) e o CRT dela (sem rede),
    /// lado a lado. O conteúdo dos dois aparece nas próprias telas dos modelos e o jogador clica e digita direto nelas.
    /// Roda do mouse (fora de áreas com rolagem) ou botão direito: aproxima da tela sob o cursor / volta para a visão da mesa.
    /// Esc levanta (menos no meio da daily).
    /// </summary>
    public class MesaTrabalho : Interagivel
    {
        [Tooltip("Visão sentada: as duas telas inteiras.")]
        public Transform pontoVista;
        [Tooltip("Perto do notebook (para ler melhor).")]
        public Transform vistaNotebook;
        [Tooltip("Perto do CRT dela.")]
        public Transform vistaPC;
        public NotebookTrabalho notebook;
        public PCdaIA pcIA;
        public EstadoJogo estado;
        [Tooltip("Tempo da câmera chegar antes de liberar as telas.")]
        public float atrasoAbrir = 0.35f;

        ControlePrimeiraPessoa jogador;
        float abrirEm = -1f;
        bool sentado;
        Transform vistaAtual;
        readonly List<RaycastResult> acertos = new List<RaycastResult>();

        public bool Sentado => sentado;
        public override string Acao => "Sentar à mesa (notebook + PC dela)";
        public override bool UsaTeclado => true;
        public override bool PodeSairDoFoco => notebook == null || notebook.PodeSairDoFoco;
        public override string DicaFoco => estado != null && estado.chamadaEmAndamento
            ? "Em chamada: escolha uma resposta (1 a 5)"
            : "Clique nas telas para usar  ·  roda do mouse / botão direito: aproximar  ·  Esc: levantar";

        void Start()
        {
            if (estado == null) estado = FindAnyObjectByType<EstadoJogo>();
        }

        public override void Interagir(ControlePrimeiraPessoa quem)
        {
            jogador = quem;
            if (quem.Focado == this && sentado) return;
            vistaAtual = pontoVista != null ? pontoVista : transform;
            quem.Focar(this, vistaAtual, true);
            abrirEm = Time.time + atrasoAbrir;
        }

        public override void AoSairDoFoco()
        {
            abrirEm = -1f;
            sentado = false;
            if (notebook != null) notebook.AoSairDoFoco();
            if (pcIA != null) pcIA.AoSairDoFoco();
        }

        void Update()
        {
            if (abrirEm > 0f && Time.time >= abrirEm)
            {
                abrirEm = -1f;
                if (jogador == null || jogador.Focado != this) return;
                sentado = true;
                UIKit.GarantirEventSystem();
                if (notebook != null) notebook.AbrirNaMesa(jogador);
                if (pcIA != null) pcIA.AbrirNaMesa(jogador);
            }
            if (sentado && jogador != null && jogador.Focado == this) LerZoom();
        }

        // =====================================================================
        // Aproximar de uma tela
        // =====================================================================
        void LerZoom()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            float rolar = mouse.scroll.ReadValue().y;
            bool alternar = mouse.rightButton.wasPressedThisFrame;
            bool perto = vistaAtual != pontoVista;
            // Com o notebook aproximado, o botão direito sobre a tela é do SO (menu da área de trabalho).
            if (alternar && perto && vistaAtual == vistaNotebook && notebook != null && notebook.UsaBotaoDireito(pos)) alternar = false;
            if (rolar == 0f && !alternar) return;
            if (rolar != 0f && SobreAreaRolavel(pos)) return; // a roda rola o chat / o código

            bool aproximar = alternar ? !perto : rolar > 0f;
            if (aproximar) IrPara(TelaSobCursor(pos));
            else IrPara(pontoVista);
        }

        /// <summary>Aproxima da tela indicada (ou volta para a visão da mesa).</summary>
        public void IrPara(Transform vista)
        {
            if (vista == null || jogador == null || jogador.Focado != this) return;
            vistaAtual = vista;
            jogador.TrocarPontoFoco(vista);
        }

        Transform TelaSobCursor(Vector2 pos)
        {
            var cam = EfeitoPixel.CameraParaCliques();
            if (cam != null && pcIA != null && pcIA.AreaNoMundo != null &&
                RectTransformUtility.RectangleContainsScreenPoint(pcIA.AreaNoMundo, pos, cam)) return vistaPC;
            if (cam != null && notebook != null && notebook.AreaNoMundo != null &&
                RectTransformUtility.RectangleContainsScreenPoint(notebook.AreaNoMundo, pos, cam)) return vistaNotebook;
            // Fora das telas: o lado da tela decide (notebook à esquerda, CRT à direita).
            return pos.x < Screen.width * 0.5f ? vistaNotebook : vistaPC;
        }

        bool SobreAreaRolavel(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            var dados = new PointerEventData(EventSystem.current) { position = pos };
            acertos.Clear();
            EventSystem.current.RaycastAll(dados, acertos);
            foreach (var a in acertos)
            {
                var r = a.gameObject.GetComponentInParent<ScrollRect>();
                if (r != null && r.content != null && r.viewport != null && r.content.rect.height > r.viewport.rect.height + 1f) return true;
            }
            return false;
        }
    }
}
