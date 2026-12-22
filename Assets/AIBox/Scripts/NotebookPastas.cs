using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Explorador de arquivos do notebook (como o do aluOS): caminho, Voltar, pastas em grade e arquivos em lista.
    /// Um clique seleciona, dois cliques abrem. Arquivos abrem no Bloco de notas. A pasta nao_abrir pede senha.
    /// Os dados ficam no SistemaArquivos.
    /// </summary>
    public partial class NotebookTrabalho
    {
        const float PastasL = 720f, PastasA = 420f;

        SistemaArquivos sistema;
        NoSO pastaAtual, itemSelecionado;
        Text pastasCaminho, notasTexto, avisoSenha;
        Button botaoVoltar, botaoAbrirItem, botaoExcluirItem;
        RectTransform conteudoPastas, painelSenha;
        ScrollRect rolagemPastas, rolagemNotas;
        InputField campoSenha;
        readonly Dictionary<NoSO, Image> fundosItens = new Dictionary<NoSO, Image>();
        readonly Dictionary<string, Image> fundosLaterais = new Dictionary<string, Image>();

        // =====================================================================
        // Montagem
        // =====================================================================
        void MontarJanelaPastas()
        {
            sistema = new SistemaArquivos();
            NovaJanela(App.Pastas, "Pastas", PastasL, PastasA, 1f, out var c);

            // barra de ferramentas
            var barra = UIKit.Painel(c, "Ferramentas", TemaAero.Selecao);
            UIKit.Posicionar(barra, 0f, 0f, PastasL, 36f);
            botaoVoltar = TemaAero.Botao(barra, fonte, "< Voltar", Voltar, 13);
            UIKit.Posicionar((RectTransform)botaoVoltar.transform, 8f, 6f, 84f, 24f);
            var caixa = UIKit.Painel(barra, "Caminho", Color.white);
            UIKit.Posicionar(caixa, 100f, 6f, 410f, 24f);
            pastasCaminho = UIKit.Texto(caixa, fonte, "", 13, TemaAero.Tinta, TextAnchor.MiddleLeft);
            UIKit.Ancorar(pastasCaminho.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            botaoAbrirItem = TemaAero.Botao(barra, fonte, "Abrir", () => AbrirItem(itemSelecionado), 13);
            UIKit.Posicionar((RectTransform)botaoAbrirItem.transform, 520f, 6f, 90f, 24f);
            botaoExcluirItem = TemaAero.Botao(barra, fonte, "Excluir", ExcluirSelecionado, 13);
            UIKit.Posicionar((RectTransform)botaoExcluirItem.transform, 618f, 6f, 94f, 24f);

            // lateral: as pastas de /home/voce
            var lateral = UIKit.Painel(c, "Lateral", corLateral);
            UIKit.Posicionar(lateral, 0f, 36f, 150f, PastasA - 36f);
            fundosLaterais.Clear();
            var inicio = UIKit.Botao(lateral, fonte, "voce", () => IrPara(sistema.Raiz), corLateral, TemaAero.Tinta, 14);
            UIKit.Posicionar((RectTransform)inicio.transform, 4f, 6f, 142f, 28f);
            PrepararBotaoLateral(inicio, "", true);
            for (int i = 0; i < sistema.Raiz.filhos.Count; i++)
            {
                var no = sistema.Raiz.filhos[i];
                var b = UIKit.Botao(lateral, fonte, no.nome, () => IrPara(no), corLateral, TemaAero.Tinta, 14);
                UIKit.Posicionar((RectTransform)b.transform, 4f, 40f + i * 32f, 142f, 28f);
                PrepararBotaoLateral(b, no.nome, false);
            }

            // área principal
            rolagemPastas = UIKit.Rolagem(c, Color.white, out conteudoPastas, 4);
            UIKit.Posicionar((RectTransform)rolagemPastas.transform, 150f, 36f, PastasL - 150f, PastasA - 36f);

            // senha (por cima da área principal)
            painelSenha = UIKit.Painel(c, "Senha", Color.white);
            UIKit.Posicionar(painelSenha, 150f, 36f, PastasL - 150f, PastasA - 36f);
            var cadeado = UIKit.Texto(painelSenha, fonte, "<b>Pasta protegida</b>\n\nSenha de 4 dígitos\n<color=#5c7480>dica: \"" + RoteiroArquivos.DicaNaoAbrir + "\"</color>", 16, TemaAero.Tinta, TextAnchor.UpperCenter);
            UIKit.Posicionar(cadeado.rectTransform, 20f, 60f, PastasL - 190f, 110f);
            campoSenha = UIKit.Campo(painelSenha, fonte, "0000", false, 18, UIKit.Cor("f3f8fa"), TemaAero.Tinta, TemaAero.Apagado, TemaAero.Tinta);
            UIKit.Posicionar((RectTransform)campoSenha.transform, (PastasL - 150f) * 0.5f - 70f, 180f, 140f, 34f);
            campoSenha.characterLimit = 4;
            campoSenha.contentType = InputField.ContentType.IntegerNumber;
            campoSenha.onSubmit.AddListener(_ => TentarSenha());
            var entrar = TemaAero.Botao(painelSenha, fonte, "Destrancar", TentarSenha, 14);
            UIKit.Posicionar((RectTransform)entrar.transform, (PastasL - 150f) * 0.5f - 70f, 224f, 140f, 28f);
            avisoSenha = UIKit.Texto(painelSenha, fonte, "", 14, TemaAero.Alerta, TextAnchor.UpperCenter);
            UIKit.Posicionar(avisoSenha.rectTransform, 20f, 264f, PastasL - 190f, 24f);
            painelSenha.gameObject.SetActive(false);

            MontarBlocoNotas();
            IrPara(sistema.Raiz);
        }

        /// <summary>Botão da lateral: alinhado à esquerda e com um texto vazio na frente (o teste automático não o confunde com outros).</summary>
        void PrepararBotaoLateral(Button b, string chave, bool inicio)
        {
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            UIKit.Ancorar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-4, 0));
            var vazio = UIKit.Texto((RectTransform)b.transform, fonte, "", 1, Color.clear, TextAnchor.MiddleCenter);
            vazio.transform.SetAsFirstSibling();
            var ic = UIKit.Imagem((RectTransform)b.transform, "Icone", PixelIcone.Textura(inicio ? "pasta" : chave == "nao_abrir" ? "pasta_cinza" : "pasta"));
            UIKit.Posicionar(ic.rectTransform, 6f, 6f, 16f, 16f);
            fundosLaterais[chave] = b.GetComponent<Image>();
        }

        void MontarBlocoNotas()
        {
            var j = NovaJanela(App.Nenhum, "Bloco de notas", 560f, 380f, 1f, out var c);
            gerenciador.Renomear(App.Nenhum.ToString(), "Notas");
            rolagemNotas = UIKit.Rolagem(c, Color.white, out var conteudo, 0);
            UIKit.Posicionar((RectTransform)rolagemNotas.transform, 0f, 0f, 560f, 380f);
            notasTexto = UIKit.Linha(conteudo, fonteLonga, "", 15, TemaAero.Tinta);
        }

        // =====================================================================
        // Navegar
        // =====================================================================

        /// <summary>Abre o explorador numa pasta da raiz (ícone da área de trabalho, menu Iniciar).</summary>
        void AbrirPasta(string nome)
        {
            AbrirApp(App.Pastas, false);
            IrPara(sistema.Raiz.Filho(nome) ?? sistema.Raiz);
        }

        /// <summary>Para o teste automático: abre um caminho relativo a /home/voce (pasta ou arquivo).</summary>
        public void AbrirCaminho(string caminho)
        {
            var no = sistema?.Achar(caminho);
            if (no == null) return;
            AbrirApp(App.Pastas, false);
            if (no.pasta) IrPara(no);
            else { IrPara(no.pai); AbrirItem(no); }
        }

        void IrPara(NoSO pasta)
        {
            if (pasta == null) return;
            pastaAtual = pasta;
            itemSelecionado = null;
            pastasCaminho.text = pasta.Caminho;
            botaoVoltar.interactable = pasta.pai != null;
            string chave = pasta.pai == null ? "" : pasta.pai == sistema.Raiz ? pasta.nome : null;
            foreach (var kv in fundosLaterais) kv.Value.color = kv.Key == chave ? corPrincipal : corLateral;
            bool trancada = pasta.Trancada;
            painelSenha.gameObject.SetActive(trancada);
            if (trancada)
            {
                campoSenha.text = "";
                avisoSenha.text = "";
            }
            DesenharItens();
            AtualizarBotoesItem();
        }

        void Voltar() { if (pastaAtual?.pai != null) IrPara(pastaAtual.pai); }

        void TentarSenha()
        {
            if (sistema.Destrancar(pastaAtual, campoSenha.text)) IrPara(pastaAtual);
            else
            {
                avisoSenha.text = "Senha errada.";
                campoSenha.text = "";
            }
        }

        /// <summary>Pastas em grade (ícones grandes) e, embaixo, os arquivos em lista com o tamanho.</summary>
        void DesenharItens()
        {
            UIKit.LimparFilhos(conteudoPastas);
            fundosItens.Clear();
            if (pastaAtual.Trancada) return;
            var pastas = new List<NoSO>();
            var arquivos = new List<NoSO>();
            foreach (var f in pastaAtual.filhos) (f.pasta ? pastas : arquivos).Add(f);

            if (pastas.Count > 0)
            {
                const float celula = 92f;
                int porLinha = Mathf.Max(1, Mathf.FloorToInt((PastasL - 150f - 16f) / celula));
                int linhas = (pastas.Count + porLinha - 1) / porLinha;
                var grade = new GameObject("Grade", typeof(RectTransform), typeof(LayoutElement));
                var g = (RectTransform)grade.transform;
                g.SetParent(conteudoPastas, false);
                grade.layer = conteudoPastas.gameObject.layer;
                grade.GetComponent<LayoutElement>().preferredHeight = linhas * 86f + 8f;
                for (int i = 0; i < pastas.Count; i++)
                {
                    var no = pastas[i];
                    var item = UIKit.Painel(g, "Pasta_" + no.nome, new Color(1f, 1f, 1f, 0f));
                    UIKit.Posicionar(item, 8f + (i % porLinha) * celula, 8f + (i / porLinha) * 86f, celula - 6f, 80f);
                    var ic = UIKit.Imagem(item, "Icone", PixelIcone.Textura(no.senha != null || no.nome == "nao_abrir" ? "pasta_cinza" : "pasta"));
                    UIKit.Posicionar(ic.rectTransform, (celula - 6f - 32f) * 0.5f, 4f, 32f, 32f);
                    var t = UIKit.Texto(item, fonte, no.nome, 13, TemaAero.Tinta, TextAnchor.UpperCenter);
                    UIKit.Posicionar(t.rectTransform, 0f, 40f, celula - 6f, 36f);
                    Interacao(item, no);
                }
            }

            foreach (var no in arquivos)
            {
                var linha = UIKit.Painel(conteudoPastas, "Arquivo_" + no.nome, new Color(1f, 1f, 1f, 0f));
                linha.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
                var ic = UIKit.Imagem(linha, "Icone", PixelIcone.Textura(IconeDoArquivo(no)));
                UIKit.Posicionar(ic.rectTransform, 10f, 6f, 16f, 16f);
                var t = UIKit.Texto(linha, fonte, no.nome, 14, TemaAero.Tinta, TextAnchor.MiddleLeft);
                UIKit.Ancorar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(34, 0), new Vector2(-110, 0));
                var tam = UIKit.Texto(linha, fonte, no.Tamanho, 13, TemaAero.Apagado, TextAnchor.MiddleRight);
                UIKit.Ancorar(tam.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-104, 0), new Vector2(-10, 0));
                Interacao(linha, no);
            }

            if (pastas.Count == 0 && arquivos.Count == 0)
                UIKit.Linha(conteudoPastas, fonte, "<color=#5c7480>Esta pasta está vazia.</color>", 14, TemaAero.Tinta);
            Canvas.ForceUpdateCanvases();
            rolagemPastas.verticalNormalizedPosition = 1f;
        }

        static string IconeDoArquivo(NoSO no) => no.Extensao switch
        {
            "png" => "foto",
            "pdf" or "ods" => "cert",
            "js" => "peep",
            _ => "notas",
        };

        void Interacao(RectTransform alvo, NoSO no)
        {
            fundosItens[no] = alvo.GetComponent<Image>();
            var a = alvo.gameObject.AddComponent<ArrastarSO>();
            a.podeArrastar = () => false; // só clique: arrastar fica para a rolagem
            a.aoTocar = () => SelecionarItem(no);
            a.aoDuploClique = () => AbrirItem(no);
        }

        void SelecionarItem(NoSO no)
        {
            itemSelecionado = no;
            foreach (var kv in fundosItens) kv.Value.color = kv.Key == no ? new Color(0.84f, 0.94f, 0.97f, 1f) : new Color(1f, 1f, 1f, 0f);
            AtualizarBotoesItem();
        }

        void AtualizarBotoesItem()
        {
            botaoAbrirItem.interactable = itemSelecionado != null;
            botaoExcluirItem.interactable = itemSelecionado != null;
        }

        void AbrirItem(NoSO no)
        {
            if (no == null) return;
            if (no.pasta) { IrPara(no); return; }
            if (no.Extensao == "js") { AbrirNoPeep(no); return; }
            var notas = gerenciador.Janela("Notas");
            notas.DefinirTitulo(no.nome + "  ·  Bloco de notas");
            notasTexto.text = no.texto != null
                ? UIKit.Legivel(no.texto)
                : no.Extensao == "png"
                    ? "<color=#5c7480>[imagem]  " + no.nome + "\n\nA prévia não carregou: o arquivo foi copiado de um disco antigo e está pela metade.</color>"
                    : "<color=#5c7480>[documento]  " + no.nome + "\n\nPrévia indisponível no notebook da empresa.\nPolítica de segurança da Vértice, item 4.2.</color>";
            gerenciador.Abrir("Notas");
            Canvas.ForceUpdateCanvases();
            rolagemNotas.verticalNormalizedPosition = 1f;
        }

        void ExcluirSelecionado()
        {
            if (itemSelecionado == null) return;
            sistema.ParaLixeira(itemSelecionado);
            IrPara(pastaAtual);
            AtualizarLixeira();
        }

        /// <summary>Volta um item do explorador que estava na Lixeira (chamado pela janela da Lixeira).</summary>
        void RestaurarArquivo(NoSO no)
        {
            sistema.Restaurar(no);
            if (pastaAtual != null) IrPara(pastaAtual);
            AtualizarLixeira();
        }
    }
}
