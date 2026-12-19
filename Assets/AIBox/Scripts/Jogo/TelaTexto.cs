using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Tela preta de texto, em cima de tudo: título, abertura, eventos entre as noites, finais e game over.
    /// As linhas aparecem uma a uma (máquina de escrever). Clique, Espaço ou Enter avançam.
    /// </summary>
    public class TelaTexto : MonoBehaviour
    {
        GameObject raiz;
        Font fonte;
        Text titulo, corpo, dica;
        RectTransform areaBotoes;
        Image fundo;

        string[] linhas;
        int linhaAtual;
        float letras;
        Action aoTerminar;
        bool mostrandoBotoes;
        float podeAvancarEm;

        public bool Aberta => raiz != null && raiz.activeSelf;
        public float velocidadeLetras = 45f;

        void Construir()
        {
            fonte = UIKit.FonteTextos();
            var r = UIKit.CriarCanvas("UI_TelaTexto", 200, out raiz);
            fundo = UIKit.Painel(r, "Fundo", Color.black).GetComponent<Image>();

            titulo = UIKit.Texto(r, fonte, "", 44, UIKit.Cor("dfe6ea"), TextAnchor.LowerCenter);
            titulo.fontStyle = FontStyle.Bold;
            UIKit.Ancorar(titulo.rectTransform, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.85f), Vector2.zero, Vector2.zero);

            corpo = UIKit.Texto(r, fonte, "", 22, UIKit.Cor("b9ad9b"), TextAnchor.UpperCenter);
            corpo.lineSpacing = 1.25f;
            UIKit.Ancorar(corpo.rectTransform, new Vector2(0.14f, 0.18f), new Vector2(0.86f, 0.6f), Vector2.zero, Vector2.zero);

            dica = UIKit.Texto(r, fonte, "", 15, UIKit.Cor("6b6157"), TextAnchor.MiddleCenter);
            UIKit.Ancorar(dica.rectTransform, new Vector2(0f, 0.04f), new Vector2(1f, 0.1f), Vector2.zero, Vector2.zero);

            var go = new GameObject("Botoes", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            areaBotoes = (RectTransform)go.transform;
            areaBotoes.SetParent(r, false);
            UIKit.Ancorar(areaBotoes, new Vector2(0.3f, 0.08f), new Vector2(0.7f, 0.16f), Vector2.zero, Vector2.zero);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 20;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            h.childControlWidth = true;
            h.childControlHeight = true;
        }

        /// <summary>Mostra linhas em sequência; ao final chama aoTerminar e fecha.</summary>
        public void Mostrar(string tituloTexto, string[] linhasTexto, Action depois, Color? corFundo = null)
        {
            if (raiz == null) Construir();
            raiz.SetActive(true);
            UIKit.GarantirEventSystem();
            UIKit.LimparFilhos(areaBotoes);
            mostrandoBotoes = false;
            fundo.color = corFundo ?? Color.black;
            titulo.text = tituloTexto ?? "";
            linhas = linhasTexto ?? new string[0];
            linhaAtual = 0;
            letras = 0f;
            aoTerminar = depois;
            corpo.text = "";
            dica.text = "";
            podeAvancarEm = Time.unscaledTime + 0.4f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Tela final com botões (Recomeçar / Sair).</summary>
        public void MostrarComBotoes(string tituloTexto, string[] linhasTexto, Color? corFundo, params (string rotulo, Action acao)[] botoes)
        {
            Mostrar(tituloTexto, linhasTexto, null, corFundo);
            linhaAtual = linhas.Length; // mostra tudo de uma vez
            corpo.text = string.Join("\n\n", linhas);
            mostrandoBotoes = true;
            foreach (var b in botoes)
            {
                var acao = b.acao;
                UIKit.Botao(areaBotoes, fonte, b.rotulo, () => acao(), UIKit.Cor("2c3a4f"), UIKit.Cor("dfe6ea"), 18);
            }
        }

        /// <summary>Pula o texto inteiro (usado pelo teste automático). Não fecha telas com botões.</summary>
        public void Pular()
        {
            if (!Aberta || mostrandoBotoes) return;
            linhaAtual = linhas != null ? linhas.Length : 0;
            var depois = aoTerminar;
            aoTerminar = null;
            Fechar();
            depois?.Invoke();
        }

        public bool MostrandoBotoes => Aberta && mostrandoBotoes;
        public string TituloAtual => titulo != null ? titulo.text : "";

        public void Fechar()
        {
            if (raiz != null) raiz.SetActive(false);
        }

        void Update()
        {
            if (!Aberta || mostrandoBotoes || linhas == null) return;

            if (linhaAtual < linhas.Length)
            {
                letras += Time.unscaledDeltaTime * velocidadeLetras;
                int primeira = Mathf.Max(0, linhaAtual - 3); // no máximo 3 linhas antigas na tela
                string anteriores = linhaAtual > primeira ? string.Join("\n\n", linhas, primeira, linhaAtual - primeira) + "\n\n" : "";
                string atual = linhas[linhaAtual];
                int n = Mathf.Min(atual.Length, (int)letras);
                corpo.text = anteriores + atual.Substring(0, n);
                dica.text = n >= atual.Length ? "clique ou Espaço para continuar" : "";
            }

            if (!Avancar() || Time.unscaledTime < podeAvancarEm) return;
            podeAvancarEm = Time.unscaledTime + 0.15f;

            if (linhaAtual < linhas.Length && (int)letras < linhas[linhaAtual].Length)
            {
                letras = linhas[linhaAtual].Length; // completa a linha
                return;
            }
            linhaAtual++;
            letras = 0f;
            if (linhaAtual >= linhas.Length)
            {
                var depois = aoTerminar;
                aoTerminar = null;
                Fechar();
                depois?.Invoke();
            }
        }

        static bool Avancar()
        {
            var t = Keyboard.current;
            var m = Mouse.current;
            return (t != null && (t.spaceKey.wasPressedThisFrame || t.enterKey.wasPressedThisFrame || t.numpadEnterKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame);
        }
    }
}
