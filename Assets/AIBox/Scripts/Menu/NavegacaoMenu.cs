using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Seleção de uma lista de itens no CRT: setas (ou W/S) andam, Enter/Espaço confirmam, Esc volta.
    /// O mouse por cima seleciona e o clique confirma. Itens desabilitados são pulados.
    /// Classe comum (não é componente): quem a usa é a TelaComputador, que chama LerTeclado() no Update dela.
    /// </summary>
    public class NavegacaoMenu
    {
        public class Item
        {
            public string rotulo;
            public bool habilitado = true;
            public string descricao;
            public Button botao;
            public Image fundo;
            public Text texto;
        }

        /// <summary>Um item foi confirmado (índice na lista atual).</summary>
        public event Action<int> AoConfirmar;
        /// <summary>A seleção mudou (para tocar o clique da tecla e trocar a descrição).</summary>
        public event Action<int> AoSelecionar;
        /// <summary>Esc apertado.</summary>
        public event Action AoVoltar;

        public Color corTexto = new Color(0.79f, 0.76f, 0.69f);
        public Color corApagado = new Color(0.36f, 0.35f, 0.32f);
        public Color corFundoSelecionado = new Color(0.79f, 0.76f, 0.69f);
        public Color corTextoSelecionado = new Color(0.03f, 0.04f, 0.04f);

        readonly List<Item> itens = new List<Item>();
        public int Selecionado { get; private set; } = -1;
        public IReadOnlyList<Item> Itens => itens;
        public bool Ativa { get; set; } = true;

        /// <summary>Troca a lista (uma por página) e seleciona o primeiro item habilitado.</summary>
        public void Definir(List<Item> novos)
        {
            itens.Clear();
            itens.AddRange(novos);
            for (int i = 0; i < itens.Count; i++)
            {
                int indice = i;
                var it = itens[i];
                if (it.botao == null) continue;
                it.botao.onClick.RemoveAllListeners();
                // Sem navegação nem seleção do EventSystem: senão o Enter confirmaria duas vezes (aqui e no Submit do uGUI).
                it.botao.navigation = new Navigation { mode = Navigation.Mode.None };
                it.botao.onClick.AddListener(() =>
                {
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                    Selecionar(indice, false);
                    Confirmar();
                });
                // Mouse por cima seleciona (EventTrigger é o jeito nativo do uGUI de ouvir o PointerEnter).
                var gatilho = it.botao.GetComponent<EventTrigger>() ?? it.botao.gameObject.AddComponent<EventTrigger>();
                gatilho.triggers.Clear();
                var entrada = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                entrada.callback.AddListener(_ => { if (itens.Count > indice && itens[indice].habilitado) Selecionar(indice, true); });
                gatilho.triggers.Add(entrada);
            }
            Selecionado = -1;
            int primeiro = itens.FindIndex(x => x.habilitado);
            Selecionar(primeiro < 0 ? 0 : primeiro, false);
        }

        public void Selecionar(int indice, bool avisar = true)
        {
            if (itens.Count == 0) return;
            indice = Mathf.Clamp(indice, 0, itens.Count - 1);
            bool mudou = indice != Selecionado;
            Selecionado = indice;
            Redesenhar();
            if (mudou && avisar) AoSelecionar?.Invoke(indice);
        }

        /// <summary>Anda na lista (+1 desce, -1 sobe), pulando itens desabilitados e dando a volta.</summary>
        public void Mover(int passo)
        {
            if (itens.Count == 0) return;
            int i = Selecionado;
            for (int n = 0; n < itens.Count; n++)
            {
                i = (i + passo + itens.Count) % itens.Count;
                if (itens[i].habilitado) { Selecionar(i); return; }
            }
        }

        public void Confirmar()
        {
            if (Selecionado < 0 || Selecionado >= itens.Count || !itens[Selecionado].habilitado) return;
            AoConfirmar?.Invoke(Selecionado);
        }

        /// <summary>Atualiza rótulo, indicador ">" e a faixa invertida do item selecionado.</summary>
        public void Redesenhar()
        {
            for (int i = 0; i < itens.Count; i++)
            {
                var it = itens[i];
                bool sel = i == Selecionado;
                if (it.texto != null)
                {
                    it.texto.text = (sel ? "> " : "  ") + it.rotulo;
                    it.texto.color = !it.habilitado ? corApagado : sel ? corTextoSelecionado : corTexto;
                }
                if (it.fundo != null) it.fundo.color = sel && it.habilitado ? corFundoSelecionado : new Color(0f, 0f, 0f, 0f);
                if (it.botao != null) it.botao.interactable = it.habilitado;
            }
        }

        /// <summary>Lê o teclado (Input System). Chamar uma vez por quadro.</summary>
        public void LerTeclado()
        {
            if (!Ativa || !Application.isFocused) return; // no editor, teclas de outros programas também chegam
            var t = Keyboard.current;
            if (t == null) return;
            if (t.downArrowKey.wasPressedThisFrame || t.sKey.wasPressedThisFrame) Mover(+1);
            else if (t.upArrowKey.wasPressedThisFrame || t.wKey.wasPressedThisFrame) Mover(-1);
            else if (t.enterKey.wasPressedThisFrame || t.numpadEnterKey.wasPressedThisFrame || t.spaceKey.wasPressedThisFrame) Confirmar();
            else if (t.escapeKey.wasPressedThisFrame) AoVoltar?.Invoke();
        }
    }
}
