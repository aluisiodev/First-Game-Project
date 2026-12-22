using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// pileunderflow.com dentro do Kez(i)avana: lista de perguntas, busca do site e a pergunta aberta com
    /// resposta, exemplo e comentários. Os textos ficam no RoteiroPilha. Endereços: "/" (lista),
    /// "/busca?q=termo" e "/p/numero". Abrir uma pergunta custa 5 minutos, como qualquer página.
    /// </summary>
    public partial class NotebookTrabalho
    {
        static readonly Color PilhaLink = UIKit.Cor("1a4fd6"), PilhaMarca = UIKit.Cor("d9622b"), PilhaVerde = UIKit.Cor("2f8f4e");

        GameObject paginaPilha;
        InputField campoBuscaPilha;
        ScrollRect rolagemPilha;
        RectTransform conteudoPilha;
        Text contaPilha;

        // =====================================================================
        // Montagem
        // =====================================================================
        GameObject MontarPilha(RectTransform nav)
        {
            var p = NovaPagina(nav, "Pagina_Pilha", UIKit.Cor("eef0f3"));
            var topo = UIKit.Painel(p, "Topo", Color.white);
            UIKit.Posicionar(topo, 0f, 0f, 1040f, 46f);
            var faixa = UIKit.Painel(topo, "Faixa", PilhaMarca);
            UIKit.Posicionar(faixa, 0f, 0f, 1040f, 3f);
            var ic = UIKit.Imagem(topo, "Icone", PixelIcone.Textura("pilha"));
            UIKit.Posicionar(ic.rectTransform, 14f, 8f, 32f, 32f);
            var logo = UIKit.Texto(topo, fonte, RoteiroPilha.Logo, 22, corTexto, TextAnchor.MiddleLeft);
            UIKit.Posicionar(logo.rectTransform, 54f, 3f, 190f, 43f);
            campoBuscaPilha = UIKit.Campo(topo, fonte, RoteiroPilha.DicaBusca, false, 14, UIKit.Cor("eef0f3"), corTexto, corApagado, corTexto);
            UIKit.Posicionar((RectTransform)campoBuscaPilha.transform, 250f, 10f, 510f, 28f);
            foreach (var g in new[] { campoBuscaPilha.textComponent, (Text)campoBuscaPilha.placeholder })
            {
                UIKit.Ancorar(g.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 1), new Vector2(-12, -1));
                g.verticalOverflow = VerticalWrapMode.Overflow;
            }
            campoBuscaPilha.onSubmit.AddListener(BuscarNaPilha);
            var perguntar = TemaAero.Botao(topo, fonte, RoteiroPilha.BotaoPerguntar, () => contaPilha.text = RoteiroPilha.SemPontos, 14);
            UIKit.Posicionar((RectTransform)perguntar.transform, 888f, 9f, 140f, 30f);

            rolagemPilha = UIKit.Rolagem(p, UIKit.Cor("eef0f3"), out conteudoPilha, 6);
            UIKit.Posicionar((RectTransform)rolagemPilha.transform, 0f, 50f, 768f, 432f);

            CaixaPilha(p, RoteiroPilha.Regra, 58f, 116f, UIKit.Cor("fff6e4"));
            CaixaPilha(p, RoteiroPilha.AvisoIA, 182f, 96f, Color.white);
            contaPilha = CaixaPilha(p, RoteiroPilha.Conta, 286f, 122f, Color.white);
            return p.gameObject;
        }

        /// <summary>Caixa de texto da coluna da direita.</summary>
        Text CaixaPilha(RectTransform pai, string texto, float y, float altura, Color cor)
        {
            var c = UIKit.Painel(pai, "Caixa", cor);
            UIKit.Posicionar(c, 776f, y, 252f, altura);
            var t = UIKit.Texto(c, fonteLonga, texto, 13, corTexto, TextAnchor.UpperLeft);
            t.lineSpacing = 1.15f;
            UIKit.Ancorar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 6), new Vector2(-10, -10));
            return t;
        }

        // =====================================================================
        // Navegação
        // =====================================================================
        void AbrirPilha(string url, bool cobrarTempo)
        {
            site = RoteiroSites.SitePilha;
            if (cobrarTempo && estado != null) estado.AvancarTempo(5f, true);
            DefinirEndereco(url);
            MarcarAbaSite(site);
            MostrarPagina(paginaPilha);
            contaPilha.text = RoteiroPilha.Conta;
            UIKit.LimparFilhos(conteudoPilha);

            string resto = url.Substring(RoteiroPilha.Endereco.Length).Trim('/');
            const string marcaBusca = "busca?q=";
            string termo = resto.StartsWith(marcaBusca, System.StringComparison.OrdinalIgnoreCase) ? resto.Substring(marcaBusca.Length) : "";
            campoBuscaPilha.SetTextWithoutNotify(termo);
            if (resto.StartsWith("p/", System.StringComparison.OrdinalIgnoreCase))
            {
                var pergunta = int.TryParse(resto.Substring(2), out int id) ? RoteiroPilha.Achar(estado, id) : null;
                if (pergunta != null) MostrarPergunta(pergunta);
                else UIKit.Linha(conteudoPilha, fonteLonga, RoteiroPilha.NaoExiste, 15, corTexto);
            }
            else ListarPilha(termo);

            Canvas.ForceUpdateCanvases();
            rolagemPilha.verticalNormalizedPosition = 1f;
        }

        void BuscarNaPilha(string termo)
        {
            termo = (termo ?? "").Trim();
            Navegar(RoteiroPilha.Endereco + (termo.Length > 0 ? "/busca?q=" + termo : ""), false);
        }

        // =====================================================================
        // Lista
        // =====================================================================
        void ListarPilha(string termo)
        {
            var palavras = SemAcento(termo).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            int quantas = 0;
            foreach (var p in RoteiroPilha.Perguntas(estado))
            {
                string alvo = SemAcento(TextoDeBusca(p));
                bool serve = true;
                foreach (var w in palavras) if (!alvo.Contains(w)) { serve = false; break; }
                if (!serve) continue;
                ItemDaPilha(p);
                quantas++;
            }
            if (quantas == 0) UIKit.Linha(conteudoPilha, fonteLonga, RoteiroPilha.NadaPara(termo), 15, corTexto);
        }

        static string TextoDeBusca(PerguntaPilha p) => p.titulo + " " + p.corpo + " " + p.etiquetas + " " + p.chaves + " " + p.chamado;

        void ItemDaPilha(PerguntaPilha p)
        {
            bool sugerida = p.chamado != null && estado != null && p.dia == estado.dia;
            var c = UIKit.Painel(conteudoPilha, "Pergunta_" + p.id, sugerida ? UIKit.Cor("fff6e4") : Color.white);
            var le = c.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 102f;

            var votos = UIKit.Texto(c, fonteLonga, "<b>" + p.votos + "</b>\nvotos", 12, corApagado, TextAnchor.UpperCenter);
            UIKit.Posicionar(votos.rectTransform, 4f, 8f, 64f, 44f);
            bool respondida = p.resposta != null;
            var selo = UIKit.Painel(c, "Respostas", respondida ? PilhaVerde : UIKit.Cor("dfe2e6"));
            UIKit.Posicionar(selo, 8f, 58f, 56f, 20f);
            UIKit.Texto(selo, fonteLonga, respondida ? "1 resp." : "0 resp.", 11, respondida ? Color.white : corApagado, TextAnchor.MiddleCenter);

            var link = UIKit.Botao(c, fonte, p.titulo, () => Navegar(p.Url, true), new Color(1f, 1f, 1f, 0f), PilhaLink, 17);
            UIKit.Posicionar((RectTransform)link.transform, 70f, 6f, 660f, 24f);
            var titulo = link.GetComponentInChildren<Text>();
            titulo.alignment = TextAnchor.MiddleLeft;
            titulo.verticalOverflow = VerticalWrapMode.Overflow; // 24 px menos as margens não cabem a linha, e o Text corta tudo
            var trecho = UIKit.Texto(c, fonteLonga, p.corpo, 13, corTexto, TextAnchor.UpperLeft);
            trecho.name = "Trecho";
            UIKit.Posicionar(trecho.rectTransform, 78f, 32f, 645f, 42f);
            var pe = UIKit.Texto(c, fonteLonga, EtiquetasPilha(p) + (sugerida ? "   <color=#d9622b>" + RoteiroPilha.Sugerida + "</color>" : ""), 12, corApagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(pe.rectTransform, 78f, 78f, 440f, 20f);
            var autor = UIKit.Texto(c, fonteLonga, p.autor, 12, corApagado, TextAnchor.MiddleRight);
            UIKit.Posicionar(autor.rectTransform, 520f, 78f, 205f, 20f);
        }

        static string EtiquetasPilha(PerguntaPilha p) => "<color=#2c6f8f>" + p.etiquetas.Replace("  ", "  ·  ") + "</color>";

        // =====================================================================
        // Pergunta aberta
        // =====================================================================
        void MostrarPergunta(PerguntaPilha p)
        {
            BotaoNaColuna(conteudoPilha, "< " + RoteiroPilha.BotaoVoltar, () => Navegar(RoteiroPilha.Endereco, false), 210f);
            UIKit.Linha(conteudoPilha, fonte, "<b>" + p.titulo + "</b>", 21, corTexto);
            UIKit.Linha(conteudoPilha, fonteLonga, "por " + p.autor + "  ·  vista " + p.vistas.ToString("N0", new System.Globalization.CultureInfo("pt-BR")) + " vezes  ·  " + EtiquetasPilha(p), 12, corApagado);
            if (p.aviso != null)
            {
                var a = BlocoPilha(UIKit.Cor("f6d776"), 12);
                UIKit.Linha(a, fonteLonga, p.aviso, 13, UIKit.Cor("5a4300"));
            }
            var pergunta = BlocoPilha(Color.white, 70);
            VotosPilha(pergunta, p.votos);
            UIKit.Linha(pergunta, fonteLonga, p.corpo, 15, corTexto);

            if (p.resposta != null)
            {
                var r = BlocoPilha(UIKit.Cor("f3faf4"), 70);
                VotosPilha(r, p.votosResposta);
                UIKit.Linha(r, fonte, "<b>" + RoteiroPilha.RespostaAceita + "</b>  ·  " + p.autorResposta, 13, PilhaVerde);
                UIKit.Linha(r, fonteLonga, p.resposta, 15, corTexto);
                if (p.exemplo != null) ExemploPilha(r, p);
            }
            if (p.comentarios.Length == 0) return;
            var com = BlocoPilha(Color.white, 70);
            foreach (var linha in p.comentarios)
            {
                int corte = linha.IndexOf(": ", System.StringComparison.Ordinal);
                UIKit.Linha(com, fonteLonga, "<color=#1a4fd6>" + linha.Substring(0, corte) + "</color>  " + linha.Substring(corte + 2), 13, corTexto);
            }
        }

        /// <summary>Caixa que cresce com o conteúdo. A margem da esquerda guarda o lugar dos votos.</summary>
        RectTransform BlocoPilha(Color cor, int margemEsquerda, RectTransform pai = null)
        {
            var b = UIKit.Painel(pai != null ? pai : conteudoPilha, "Bloco", cor);
            var v = b.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(margemEsquerda, 12, 9, 9);
            v.spacing = 8;
            v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return b;
        }

        void VotosPilha(RectTransform bloco, int votos)
        {
            var t = UIKit.Texto(bloco, fonteLonga, "<b>" + votos + "</b>\n<size=11>votos</size>", 16, corApagado, TextAnchor.UpperCenter);
            t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UIKit.Posicionar(t.rectTransform, 4f, 7f, 62f, 48f);
            bloco.gameObject.AddComponent<LayoutElement>().minHeight = 58f; // pergunta de uma linha: os votos não vazam
        }

        void ExemploPilha(RectTransform resposta, PerguntaPilha p)
        {
            var fundo = BlocoPilha(UIKit.Cor("1b1726"), 12, resposta);
            var t = UIKit.Linha(fundo, fonteMono, p.exemplo, 17, UIKit.Cor("e6e1f2"));
            t.supportRichText = false; // "i < 3" no código não pode virar etiqueta
            if (p.codigo) t.gameObject.AddComponent<RealceCodigo>();
            if (p.saida != null)
            {
                var s = UIKit.Linha(fundo, fonteMono, RoteiroPilha.Saida + "\n" + p.saida, 17, UIKit.Cor("8b83a3"));
                s.supportRichText = false;
            }
            if (p.codigo) BotaoNaColuna(resposta, RoteiroPilha.BotaoTestar, () => CopiarDaPilha(p), 200f);
        }

        /// <summary>Um botão de largura fixa numa coluna que estica os filhos: a linha estica, o botão não.</summary>
        void BotaoNaColuna(RectTransform coluna, string rotulo, UnityEngine.Events.UnityAction acao, float largura)
        {
            var linha = new GameObject("Linha_Botao", typeof(RectTransform), typeof(LayoutElement));
            var rt = (RectTransform)linha.transform;
            rt.SetParent(coluna, false);
            linha.layer = coluna.gameObject.layer;
            linha.GetComponent<LayoutElement>().minHeight = linha.GetComponent<LayoutElement>().preferredHeight = 28f;
            var b = TemaAero.Botao(rt, fonte, rotulo, acao, 14);
            UIKit.Posicionar((RectTransform)b.transform, 0f, 0f, largura, 28f);
        }

        /// <summary>Copia o exemplo para a pasta Chamados e abre na IDE. Se a cópia já existe, abre a do jogador sem mexer nela.</summary>
        void CopiarDaPilha(PerguntaPilha p)
        {
            var pasta = sistema.Raiz.Filho("Chamados") ?? sistema.Raiz;
            string nome = RoteiroPilha.ArquivoCopia(p);
            var no = pasta.Filho(nome) ?? pasta.Adicionar(new NoSO { nome = nome, texto = RoteiroPilha.CabecalhoCopia(p) + p.exemplo + "\n" });
            AbrirNoPeep(no);
            if (pastaAtual == pasta) IrPara(pasta);
        }
    }
}
