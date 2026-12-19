using System;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Menu inicial: Começar, "DEV mode: off/on" e Sair. Com DEV mode desligado (padrão) os chamados são puzzles;
    /// ligado, viram tarefas de programação em JavaScript. Também aplica o cursor próprio do jogo.
    /// </summary>
    public class MenuPrincipal : MonoBehaviour
    {
        [Tooltip("Cursor do jogo (PNG com fundo transparente, importado como Cursor). Pode trocar pela sua arte.")]
        public Texture2D cursor;
        public Vector2 pontaDoCursor = new Vector2(1f, 1f);
        [Tooltip("O menu de verdade está no CRT (MenuDiegetico): esta janela não aparece, só cursor e a ação de começar.")]
        public bool diegetico;

        GameObject raiz;
        Font fonte;
        Text rotuloDev, descricaoDev;
        Image fundoDev;
        bool modoDev;
        Action<bool> aoComecar, interceptador;

        public bool Aberto => raiz != null && raiz.activeSelf;

        /// <summary>Troca o que o botão Começar faz (o menu diegético leva a câmera até o jogador antes).</summary>
        public void Interceptar(Action<bool> acao) => interceptador = acao;

        public void AplicarCursor()
        {
            if (cursor != null) Cursor.SetCursor(cursor, pontaDoCursor, CursorMode.Auto);
        }

        public void Mostrar(Action<bool> comecar)
        {
            aoComecar = comecar;
            if (diegetico)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                AplicarCursor();
                return;
            }
            if (raiz == null) Construir();
            raiz.SetActive(true);
            UIKit.GarantirEventSystem();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AplicarCursor();
            AtualizarDev();
        }

        void Construir()
        {
            fonte = UIKit.FonteNormal();
            var r = UIKit.CriarCanvas("UI_Menu", 300, out raiz);
            UIKit.Painel(r, "Fundo", UIKit.Cor("06080c"));

            // Faixas de "scanline" bem leves, para não parecer uma tela de app moderno.
            var linhas = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Menu_Linhas" };
            linhas.SetPixels32(new[] { new Color32(255, 255, 255, 6), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
            linhas.Apply(false);
            var img = UIKit.Imagem(r, "Linhas", linhas);
            img.uvRect = new Rect(0f, 0f, 1f, 240f);
            img.raycastTarget = false;

            var titulo = UIKit.Texto(r, fonte, "A.I. BOX", 76, UIKit.Cor("dfe6ea"), TextAnchor.LowerCenter);
            titulo.fontStyle = FontStyle.Bold;
            UIKit.Ancorar(titulo.rectTransform, new Vector2(0f, 0.66f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero);
            var sub = UIKit.Texto(r, fonte, "protótipo  ·  3 noites  ·  a caixa está no quarto ao lado", 17, UIKit.Cor("6b7d94"), TextAnchor.UpperCenter);
            UIKit.Ancorar(sub.rectTransform, new Vector2(0f, 0.6f), new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero);

            var coluna = new GameObject("Botoes", typeof(RectTransform));
            var c = (RectTransform)coluna.transform;
            c.SetParent(r, false);
            UIKit.Centro(c, 360f, 260f);
            c.anchoredPosition = new Vector2(0f, -70f);

            var comecar = UIKit.Botao(c, fonte, "Começar", Comecar, UIKit.Cor("2f4a32"), UIKit.Cor("dfe6ea"), 22);
            UIKit.Posicionar((RectTransform)comecar.transform, 0f, 0f, 360f, 56f);

            var dev = UIKit.Botao(c, fonte, "", AlternarDev, UIKit.Cor("1b2433"), UIKit.Cor("dfe6ea"), 18);
            UIKit.Posicionar((RectTransform)dev.transform, 0f, 70f, 360f, 46f);
            rotuloDev = dev.GetComponentInChildren<Text>();
            fundoDev = dev.GetComponent<Image>();
            descricaoDev = UIKit.Texto(c, fonte, "", 14, UIKit.Cor("8a96a8"), TextAnchor.UpperCenter);
            UIKit.Posicionar(descricaoDev.rectTransform, -60f, 122f, 480f, 40f);

            var sair = UIKit.Botao(c, fonte, "Sair", Sair, UIKit.Cor("2a1d1d"), UIKit.Cor("b9ad9b"), 17);
            UIKit.Posicionar((RectTransform)sair.transform, 80f, 176f, 200f, 42f);

            var dica = UIKit.Texto(r, fonte, "WASD andar  ·  mouse olhar  ·  E usar  ·  Shift correr  ·  Esc sair de uma tela", 14, UIKit.Cor("4a5466"), TextAnchor.MiddleCenter);
            UIKit.Ancorar(dica.rectTransform, new Vector2(0f, 0.03f), new Vector2(1f, 0.08f), Vector2.zero, Vector2.zero);
        }

        void AtualizarDev()
        {
            if (rotuloDev == null) return;
            rotuloDev.text = modoDev ? "DEV mode: <b>on</b>" : "DEV mode: <b>off</b>";
            rotuloDev.color = modoDev ? UIKit.Cor("e8b04a") : UIKit.Cor("dfe6ea");
            fundoDev.color = modoDev ? UIKit.Cor("3a2f1b") : UIKit.Cor("1b2433");
            descricaoDev.text = modoDev
                ? "Chamados são tarefas de programação (JavaScript que compila de verdade)."
                : "Chamados são puzzles do dia a dia de quem trabalha de casa.";
        }

        void AlternarDev()
        {
            modoDev = !modoDev;
            AtualizarDev();
        }

        void Comecar()
        {
            if (raiz != null) raiz.SetActive(false);
            var acao = interceptador ?? aoComecar;
            aoComecar = null;
            interceptador = null;
            acao?.Invoke(modoDev);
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
