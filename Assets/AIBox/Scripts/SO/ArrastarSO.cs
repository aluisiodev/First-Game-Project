using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AIBox
{
    /// <summary>
    /// Arrastar um elemento da tela do notebook (janela pela barra, ícone da área de trabalho) com as interfaces
    /// nativas do uGUI. Também separa clique simples de duplo clique (clickCount do próprio EventSystem).
    ///
    /// O canvas está no mundo 3D: a posição do mouse é convertida para o plano do pai do alvo com
    /// ScreenPointToLocalPointInRectangle e a câmera do evento, senão o arrasto "escorrega".
    /// </summary>
    public class ArrastarSO : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        /// <summary>O que se move (a janela inteira, quando este componente está na barra de título).</summary>
        public RectTransform alvo;
        /// <summary>Retorna false para não deixar arrastar agora (ex.: janela maximizada).</summary>
        public Func<bool> podeArrastar;
        public Action aoTocar, aoDuploClique, aoComecar;
        /// <summary>Chamado ao soltar, com a posição final (canto superior esquerdo, em pixels da tela do notebook).</summary>
        public Action<Vector2> aoSoltar;
        /// <summary>Quanto do alvo precisa continuar visível dentro do pai (px).</summary>
        public float margem = 40f;

        RectTransform pai;
        Vector2 inicioAlvo, inicioMouse;
        bool arrastando;

        public bool Arrastando => arrastando;

        void Awake()
        {
            if (alvo == null) alvo = (RectTransform)transform;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || alvo == null) return;
            if (podeArrastar != null && !podeArrastar()) return;
            pai = alvo.parent as RectTransform;
            if (pai == null || !Local(e, out inicioMouse)) return;
            inicioAlvo = alvo.anchoredPosition;
            arrastando = true;
            aoComecar?.Invoke();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!arrastando || !Local(e, out var agora)) return;
            Vector2 p = inicioAlvo + (agora - inicioMouse);
            // As posições usam o canto superior esquerdo (UIKit.Posicionar): x cresce para a direita, y para baixo (negativo).
            Vector2 tam = alvo.rect.size, area = pai.rect.size;
            p.x = Mathf.Clamp(p.x, -tam.x + margem, area.x - margem);
            p.y = Mathf.Clamp(p.y, -area.y + margem * 0.5f, 0f);
            alvo.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)); // pixel inteiro: sem borrar
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!arrastando) return;
            arrastando = false;
            aoSoltar?.Invoke(new Vector2(alvo.anchoredPosition.x, -alvo.anchoredPosition.y));
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || arrastando || e.dragging) return;
            aoTocar?.Invoke();
            if (e.clickCount >= 2) aoDuploClique?.Invoke();
        }

        bool Local(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pai, e.position, e.pressEventCamera ?? e.enterEventCamera, out local);
    }

    /// <summary>Canto de redimensionar da janela. Mantém um tamanho mínimo e avisa a janela a cada mudança.</summary>
    public class RedimensionarSO : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform alvo;
        public Vector2 minimo = new Vector2(320f, 220f);
        public Action aoMudar;
        Vector2 inicioTam, inicioMouse;
        RectTransform pai;
        bool ativo;

        public void OnBeginDrag(PointerEventData e)
        {
            if (alvo == null) return;
            pai = alvo.parent as RectTransform;
            ativo = pai != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(pai, e.position, e.pressEventCamera, out inicioMouse);
            inicioTam = alvo.sizeDelta;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!ativo || !RectTransformUtility.ScreenPointToLocalPointInRectangle(pai, e.position, e.pressEventCamera, out var agora)) return;
            Vector2 d = agora - inicioMouse;
            // Não passa da borda direita/de baixo da área de trabalho.
            float maxL = pai.rect.width - alvo.anchoredPosition.x, maxA = pai.rect.height + alvo.anchoredPosition.y;
            float l = Mathf.Clamp(inicioTam.x + d.x, minimo.x, Mathf.Max(minimo.x, maxL));
            float a = Mathf.Clamp(inicioTam.y - d.y, minimo.y, Mathf.Max(minimo.y, maxA));
            alvo.sizeDelta = new Vector2(Mathf.Round(l), Mathf.Round(a));
            aoMudar?.Invoke();
        }

        public void OnEndDrag(PointerEventData e) => ativo = false;
    }

    /// <summary>Clique (qualquer botão do mouse) num elemento sem Button, como o papel de parede.</summary>
    public class CliqueSO : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData> aoClicar;
        public void OnPointerClick(PointerEventData e) => aoClicar?.Invoke(e);
    }
}
