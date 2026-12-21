using System;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Uma janela do SO do notebook (Aero Morto): borda de pixel, barra de vidro com título e os botões
    /// _ □ X, corpo com o conteúdo do app e o canto de redimensionar.
    ///
    /// O conteúdo de cada app foi desenhado num tamanho-base (ex.: 1040x566). A janela escala esse conteúdo
    /// para caber no corpo: janela maior (ou maximizada) = texto maior. Quem abre, foca e fecha é o GerenciadorJanelas.
    /// </summary>
    public class JanelaSO : MonoBehaviour
    {
        public const float AlturaBarra = 28f, Borda = 4f;

        public string Id { get; private set; }
        public string Titulo { get; private set; }
        public RectTransform Raiz { get; private set; }
        /// <summary>Onde o app desenha, no tamanho-base (escalado para caber).</summary>
        public RectTransform Conteudo { get; private set; }
        public bool Aberta { get; internal set; }
        public bool Minimizada { get; internal set; }
        public bool Maximizada { get; private set; }
        /// <summary>Se devolver false, o X não fecha (ex.: o Concord durante a chamada).</summary>
        public Func<bool> podeFechar;
        /// <summary>Chamado quando a janela é aberta (ou restaurada da barra), para o app se atualizar.</summary>
        public Action aoAbrir;

        GerenciadorJanelas gerenciador;
        RectTransform corpo;
        Image barra;
        Text titulo;
        Vector2 baseConteudo;
        Vector2 posNormal, tamNormal;

        /// <summary>
        /// Cria a janela (fechada). Tamanho-base do conteúdo = baseL x baseA; a janela começa com o conteúdo escalado em "escala".
        /// </summary>
        public static JanelaSO Criar(GerenciadorJanelas g, Font fonte, string id, string titulo, float baseL, float baseA, float escala)
        {
            var raiz = UIKit.Painel(g.Camada, "Janela_" + id, TemaAero.Borda);
            float l = Mathf.Round(baseL * escala + Borda * 2f), a = Mathf.Round(baseA * escala + AlturaBarra + Borda * 2f + 1f);
            UIKit.Posicionar(raiz, 0f, 0f, l, a);
            UIKit.SombraDura(raiz, 5f, 0.3f);
            var j = raiz.gameObject.AddComponent<JanelaSO>();
            j.gerenciador = g;
            j.Id = id;
            j.Titulo = titulo;
            j.Raiz = raiz;
            j.baseConteudo = new Vector2(baseL, baseA);

            // vidro: 1 px de branco por dentro da borda azul
            var brilho = UIKit.Painel(raiz, "Brilho", new Color(1f, 1f, 1f, 0.95f));
            UIKit.Ancorar(brilho, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            brilho.GetComponent<Image>().raycastTarget = false;
            var vidro = UIKit.Painel(raiz, "Vidro", TemaAero.Vidro);
            UIKit.Ancorar(vidro, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            vidro.GetComponent<Image>().raycastTarget = false;

            // barra de título (arrasta a janela inteira)
            var b = UIKit.Painel(raiz, "Barra", Color.white);
            UIKit.Ancorar(b, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(Borda, -Borda - AlturaBarra), new Vector2(-Borda, -Borda));
            j.barra = TemaAero.Vestir(b, TemaAero.BarraAtiva);
            j.titulo = UIKit.Texto(b, fonte, "<b>" + titulo + "</b>", 15, TemaAero.Tinta, TextAnchor.MiddleLeft);
            UIKit.Ancorar(j.titulo.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-92, 0));
            var sombraTitulo = j.titulo.gameObject.AddComponent<Shadow>();
            sombraTitulo.effectColor = new Color(1f, 1f, 1f, 0.7f);
            sombraTitulo.effectDistance = new Vector2(1f, -1f);
            var arrastar = b.gameObject.AddComponent<ArrastarSO>();
            arrastar.alvo = raiz;
            arrastar.podeArrastar = () => !j.Maximizada;
            arrastar.aoComecar = () => g.Focar(id);
            arrastar.aoDuploClique = () => g.AlternarMaximizar(id);

            j.BotaoBarra(b, fonte, "_", "Minimizar", 2, () => g.Minimizar(id), TemaAero.BotaoClaro);
            j.BotaoBarra(b, fonte, "□", "Maximizar", 1, () => g.AlternarMaximizar(id), TemaAero.BotaoClaro);
            j.BotaoBarra(b, fonte, "X", "Fechar", 0, () => g.Fechar(id), TemaAero.BotaoFechar);

            // corpo (recorta o conteúdo do app)
            j.corpo = UIKit.Painel(raiz, "Corpo", TemaAero.Corpo);
            UIKit.Ancorar(j.corpo, Vector2.zero, Vector2.one, new Vector2(Borda, Borda), new Vector2(-Borda, -Borda - AlturaBarra - 1f));
            j.corpo.gameObject.AddComponent<RectMask2D>();
            j.Conteudo = UIKit.Painel(j.corpo, "Conteudo", TemaAero.Corpo);
            UIKit.Posicionar(j.Conteudo, 0f, 0f, baseL, baseA);

            // canto de redimensionar (três degraus de pixel)
            var canto = UIKit.Painel(raiz, "Redimensionar", new Color(1f, 1f, 1f, 0f));
            canto.anchorMin = canto.anchorMax = canto.pivot = new Vector2(1f, 0f);
            canto.sizeDelta = new Vector2(16f, 16f);
            canto.anchoredPosition = Vector2.zero;
            for (int i = 0; i < 3; i++)
            {
                var d = UIKit.Painel(canto, "Degrau", TemaAero.Borda);
                d.anchorMin = d.anchorMax = d.pivot = new Vector2(1f, 0f);
                d.sizeDelta = new Vector2(3f + i * 4f, 2f);
                d.anchoredPosition = new Vector2(-3f, 3f + i * 4f);
                d.GetComponent<Image>().raycastTarget = false;
            }
            var red = canto.gameObject.AddComponent<RedimensionarSO>();
            red.alvo = raiz;
            red.minimo = new Vector2(Mathf.Min(320f, l), Mathf.Min(220f, a));
            red.aoMudar = j.Reescalar;

            j.Reescalar();
            raiz.gameObject.SetActive(false);
            return j;
        }

        void BotaoBarra(RectTransform barra, Font fonte, string simbolo, string nome, int deDireita, UnityEngine.Events.UnityAction acao, Sprite sprite)
        {
            var bt = TemaAero.Botao(barra, fonte, "<b>" + simbolo + "</b>", acao, 13, sprite, simbolo == "X" ? Color.white : TemaAero.Tinta);
            var rt = (RectTransform)bt.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(24f, 20f);
            rt.anchoredPosition = new Vector2(-4f - deDireita * 28f, 0f);
            bt.name = "Botao_" + nome;
            var t = bt.GetComponentInChildren<Text>();
            UIKit.Esticar(t.rectTransform);
            if (simbolo != "□") return;
            // A fonte não tem o "□": o quadrado é desenhado em pixel (moldura com a borda de cima mais grossa).
            t.text = "";
            var q = UIKit.Painel(rt, "Quadrado", TemaAero.Tinta);
            UIKit.Centro(q, 10f, 8f);
            q.GetComponent<Image>().raycastTarget = false;
            var miolo = UIKit.Painel(q, "Vazio", new Color(0.93f, 0.97f, 0.99f, 1f));
            UIKit.Ancorar(miolo, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -3));
            miolo.GetComponent<Image>().raycastTarget = false;
        }

        /// <summary>Recalcula a escala do conteúdo para caber no corpo (depois de redimensionar ou maximizar).</summary>
        public void Reescalar()
        {
            if (corpo == null || Conteudo == null) return;
            Vector2 c = corpo.rect.size;
            float e = Mathf.Max(0.2f, Mathf.Min(c.x / baseConteudo.x, c.y / baseConteudo.y));
            Conteudo.localScale = new Vector3(e, e, 1f);
        }

        public void DefinirTitulo(string novo)
        {
            Titulo = novo;
            titulo.text = "<b>" + novo + "</b>";
        }

        internal void TrocarId(string novo)
        {
            Id = novo;
            Raiz.name = "Janela_" + novo;
        }

        internal void MarcarFoco(bool foco)
        {
            barra.sprite = foco ? TemaAero.BarraAtiva : TemaAero.BarraInativa;
            titulo.color = foco ? TemaAero.Tinta : TemaAero.Apagado;
        }

        internal void Maximizar(bool sim, Vector2 area)
        {
            if (sim == Maximizada) return;
            if (sim)
            {
                posNormal = Raiz.anchoredPosition;
                tamNormal = Raiz.sizeDelta;
                Raiz.anchoredPosition = Vector2.zero;
                Raiz.sizeDelta = area;
            }
            else
            {
                Raiz.anchoredPosition = posNormal;
                Raiz.sizeDelta = tamNormal;
            }
            Maximizada = sim;
            Reescalar();
        }
    }
}
