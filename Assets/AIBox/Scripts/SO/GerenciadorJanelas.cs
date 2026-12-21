using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Gerenciador de janelas do SO do notebook (classe comum, um por notebook; nada de singleton).
    /// Abre em cascata (como o aluOS), foca (traz para a frente e pinta a barra), minimiza, maximiza e fecha.
    /// A barra de tarefas escuta o evento Mudou para se redesenhar.
    /// </summary>
    public class GerenciadorJanelas
    {
        /// <summary>Camada onde as janelas ficam (do tamanho da área de trabalho, sem a barra de tarefas).</summary>
        public RectTransform Camada { get; }
        public event Action Mudou;

        readonly Dictionary<string, JanelaSO> janelas = new Dictionary<string, JanelaSO>();
        readonly List<string> ordemAbertura = new List<string>(); // ordem dos botões na barra de tarefas
        readonly List<RaycastResult> acertos = new List<RaycastResult>();
        int cascata;

        public string Focada { get; private set; }
        /// <summary>O elemento da tela do notebook que recebeu o último clique (para fechar menus ao clicar fora).</summary>
        public GameObject UltimoAlvo { get; private set; }
        /// <summary>True no quadro em que houve um clique na tela do notebook.</summary>
        public bool CliqueNovo { get; private set; }
        public IReadOnlyList<string> Abertas => ordemAbertura;

        /// <summary>Faixa à esquerda (coluna de ícones) que a cascata evita ao abrir uma janela.</summary>
        public float MargemEsquerda;

        public GerenciadorJanelas(RectTransform camada) { Camada = camada; }

        /// <summary>Troca o id de uma janela criada (antes de ser aberta).</summary>
        public void Renomear(string antigo, string novo)
        {
            if (!janelas.TryGetValue(antigo, out var j)) return;
            janelas.Remove(antigo);
            j.TrocarId(novo);
            janelas[novo] = j;
        }

        public JanelaSO Criar(Font fonte, string id, string titulo, float baseL, float baseA, float escala)
        {
            var j = JanelaSO.Criar(this, fonte, id, titulo, baseL, baseA, escala);
            janelas[id] = j;
            return j;
        }

        public JanelaSO Janela(string id) => id != null && janelas.TryGetValue(id, out var j) ? j : null;
        public bool Visivel(string id) { var j = Janela(id); return j != null && j.Aberta && !j.Minimizada; }

        /// <summary>Abre (ou restaura) e foca. A primeira abertura posiciona em cascata, centrada na área.</summary>
        public void Abrir(string id)
        {
            var j = Janela(id);
            if (j == null) return;
            if (!j.Aberta)
            {
                j.Aberta = true;
                ordemAbertura.Add(id);
                if (!j.Maximizada)
                {
                    Vector2 area = Camada.rect.size, tam = j.Raiz.sizeDelta;
                    float off = (cascata++ % 5) * 26f;
                    float livre = area.x - MargemEsquerda;
                    float x = Mathf.Max(6f, MargemEsquerda + (livre - tam.x) * 0.5f - 40f + off);
                    float y = Mathf.Max(6f, (area.y - tam.y) * 0.5f - 30f + off);
                    if (x + tam.x > area.x) x = Mathf.Max(0f, area.x - tam.x);
                    if (y + tam.y > area.y) y = Mathf.Max(0f, area.y - tam.y);
                    j.Raiz.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
                }
            }
            j.Minimizada = false;
            j.Raiz.gameObject.SetActive(true);
            j.aoAbrir?.Invoke();
            Focar(id);
        }

        public void Focar(string id)
        {
            var j = Janela(id);
            if (j == null || !j.Aberta) return;
            j.Raiz.SetAsLastSibling();
            Focada = id;
            foreach (var kv in janelas) kv.Value.MarcarFoco(kv.Key == id);
            Mudou?.Invoke();
        }

        public void Minimizar(string id)
        {
            var j = Janela(id);
            if (j == null || !j.Aberta) return;
            j.Minimizada = true;
            j.Raiz.gameObject.SetActive(false);
            if (Focada == id) FocarProxima();
            Mudou?.Invoke();
        }

        public void Fechar(string id)
        {
            var j = Janela(id);
            if (j == null || !j.Aberta) return;
            if (j.podeFechar != null && !j.podeFechar()) return;
            j.Aberta = false;
            j.Minimizada = false;
            j.Raiz.gameObject.SetActive(false);
            ordemAbertura.Remove(id);
            if (Focada == id) FocarProxima();
            Mudou?.Invoke();
        }

        public void AlternarMaximizar(string id)
        {
            var j = Janela(id);
            if (j == null) return;
            j.Maximizar(!j.Maximizada, Camada.rect.size);
            Focar(id);
        }

        /// <summary>Botão da janela na barra de tarefas: restaura, foca ou minimiza (como no Windows/aluOS).</summary>
        public void CliqueNaBarra(string id)
        {
            var j = Janela(id);
            if (j == null) return;
            if (j.Minimizada) Abrir(id);
            else if (Focada == id) Minimizar(id);
            else Focar(id);
        }

        /// <summary>Foca a janela visível mais à frente (depois de fechar/minimizar a focada).</summary>
        void FocarProxima()
        {
            Focada = null;
            for (int i = Camada.childCount - 1; i >= 0; i--)
            {
                var j = Camada.GetChild(i).GetComponent<JanelaSO>();
                if (j != null && j.Aberta && !j.Minimizada) { Focar(j.Id); return; }
            }
            foreach (var kv in janelas) kv.Value.MarcarFoco(false);
        }

        /// <summary>
        /// A cada quadro: um clique em qualquer ponto de uma janela (botão, campo, texto) a traz para a frente.
        /// Feito por raycast porque os botões consomem o PointerDown e a janela não o receberia.
        /// Devolve true se o clique caiu numa janela.
        /// </summary>
        public bool LerCliques()
        {
            CliqueNovo = false;
            var mouse = Mouse.current;
            if (mouse == null || EventSystem.current == null) return false;
            if (!mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.wasPressedThisFrame) return false;
            var dados = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
            acertos.Clear();
            EventSystem.current.RaycastAll(dados, acertos);
            UltimoAlvo = null;
            foreach (var a in acertos)
                if (a.gameObject.transform.IsChildOf(Camada.parent)) { UltimoAlvo = a.gameObject; break; }
            CliqueNovo = UltimoAlvo != null;
            if (UltimoAlvo == null) return false;
            var j = UltimoAlvo.GetComponentInParent<JanelaSO>();
            if (j == null || !janelas.ContainsKey(j.Id)) return false;
            if (Focada != j.Id) Focar(j.Id);
            return true;
        }
    }
}
