using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Peep Studio, a IDE do patinho roxo do aluOS: lista de arquivos .js, editor com cores e números de linha, console.
    /// Os arquivos são os do SistemaArquivos (o que se edita aqui muda no explorador e no terminal).
    /// Executa com o CompiladorJS (Jint) só no DEV mode; no modo normal a licença está expirada (PeepLiberado).
    /// </summary>
    public partial class NotebookTrabalho
    {
        const float PeepL = 780f, PeepA = 440f, PeepLateral = 168f, PeepTopo = 36f, PeepConsole = 116f, PeepRodape = 20f;
        const float PeepMargem = 40f, PeepLarguraCodigo = PeepL - PeepLateral - PeepMargem - 12f;
        const int PeepLimite = 6000;

        NoSO peepArquivo;
        InputField campoPeep;
        GuardaNoEsc guardaPeep;
        Text peepNumeros, peepNome, peepPosicao;
        RectTransform peepLista, peepConsole, peepAviso, peepAreaCodigo;
        LayoutElement peepAltura;
        ScrollRect rolagemPeep, rolagemPeepConsole;
        CanvasRenderer peepCursor;
        TextGenerator peepGerador;
        int peepCursorAnterior = -1;
        bool peepAjustar;

        /// <summary>Quem pode executar código. Para liberar nos dois modos, basta devolver true aqui.</summary>
        bool PeepLiberado => estado != null && estado.modoDev;

        // =====================================================================
        // Montagem
        // =====================================================================
        void MontarPeep()
        {
            NovaJanela(App.Peep, RoteiroPeep.Titulo, PeepL, PeepA, 1f, out var c);
            Color fundo = UIKit.Cor("1b1726"), lado = UIKit.Cor("241f33"), letra = UIKit.Cor("e6e1f2"), apagado = UIKit.Cor("8b83a3");
            float alturaMeio = PeepA - PeepTopo - PeepConsole - PeepRodape;

            // topo
            var topo = UIKit.Painel(c, "Topo", TemaAero.Selecao);
            UIKit.Posicionar(topo, 0f, 0f, PeepL, PeepTopo);
            var rodar = TemaAero.Botao(topo, fonte, RoteiroPeep.Executar, ExecutarNoPeep, 13, TemaAero.BotaoVerde, UIKit.Cor("123d12"));
            UIKit.Posicionar((RectTransform)rodar.transform, 8f, 6f, 116f, 24f);
            var novo = TemaAero.Botao(topo, fonte, RoteiroPeep.NovoArquivo, NovoNoPeep, 13);
            UIKit.Posicionar((RectTransform)novo.transform, 132f, 6f, 110f, 24f);
            peepNome = UIKit.Texto(topo, fonte, "", 13, TemaAero.Tinta, TextAnchor.MiddleRight);
            UIKit.Posicionar(peepNome.rectTransform, 260f, 0f, PeepL - 272f, PeepTopo);

            // lateral
            var lateral = UIKit.Painel(c, "Lateral", lado);
            UIKit.Posicionar(lateral, 0f, PeepTopo, PeepLateral, PeepA - PeepTopo - PeepRodape);
            var rotulo = UIKit.Texto(lateral, fonte, RoteiroPeep.Arquivos, 11, apagado, TextAnchor.MiddleLeft);
            UIKit.Posicionar(rotulo.rectTransform, 12f, 6f, 140f, 18f);
            peepLista = Camada(lateral, "Lista", 28f, PeepLateral, PeepA - PeepTopo - PeepRodape - 28f);

            // editor: um InputField da altura do texto dentro de uma rolagem (assim roda do mouse e barra funcionam)
            rolagemPeep = UIKit.Rolagem(c, fundo, out var conteudo, 0);
            peepAreaCodigo = (RectTransform)rolagemPeep.transform;
            UIKit.Posicionar(peepAreaCodigo, PeepLateral, PeepTopo, PeepL - PeepLateral, alturaMeio);
            conteudo.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            var folha = UIKit.Painel(conteudo, "Folha", new Color(0f, 0f, 0f, 0f));
            peepAltura = folha.gameObject.AddComponent<LayoutElement>();
            peepNumeros = UIKit.Texto(folha, fonteMono, "", 17, UIKit.Cor("5f5778"), TextAnchor.UpperRight);
            peepNumeros.verticalOverflow = VerticalWrapMode.Overflow;
            UIKit.Ancorar(peepNumeros.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(PeepMargem - 10f, -6f));
            campoPeep = UIKit.Campo(folha, fonteMono, "", true, 17, new Color(0f, 0f, 0f, 0f), letra, apagado, UIKit.Cor("ffcf5a"));
            UIKit.Ancorar((RectTransform)campoPeep.transform, Vector2.zero, Vector2.one, new Vector2(PeepMargem, 0f), Vector2.zero);
            var t = campoPeep.textComponent;
            UIKit.Ancorar(t.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(PeepLarguraCodigo, -6f));
            t.gameObject.AddComponent<RealceCodigo>();
            campoPeep.characterLimit = PeepLimite;
            guardaPeep = GuardaNoEsc.Em(campoPeep);
            campoPeep.onValueChanged.AddListener(MudouNoPeep);

            // aviso da licença (só no modo normal)
            peepAviso = UIKit.Painel(c, "Licenca", UIKit.Cor("f6d776"));
            UIKit.Posicionar(peepAviso, PeepLateral, PeepTopo, PeepL - PeepLateral, 24f);
            var ta = UIKit.Texto(peepAviso, fonte, RoteiroPeep.Licenca, 12, UIKit.Cor("5a4300"), TextAnchor.MiddleLeft);
            UIKit.Ancorar(ta.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-8, 0));

            // console e rodapé
            rolagemPeepConsole = UIKit.Rolagem(c, UIKit.Cor("120f1a"), out peepConsole, 0);
            UIKit.Posicionar((RectTransform)rolagemPeepConsole.transform, PeepLateral, PeepTopo + alturaMeio, PeepL - PeepLateral, PeepConsole);
            var rodape = UIKit.Painel(c, "Rodape", UIKit.Cor("6b4fa8"));
            UIKit.Posicionar(rodape, 0f, PeepA - PeepRodape, PeepL, PeepRodape);
            peepPosicao = UIKit.Texto(rodape, fonte, "", 11, Color.white, TextAnchor.MiddleRight);
            UIKit.Ancorar(peepPosicao.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-22, 0));

            peepArquivo = null;
            LinhaPeep(RoteiroPeep.Pronto, "8b83a3");
        }

        // =====================================================================
        // Arquivos
        // =====================================================================

        /// <summary>Abre um .js no Peep Studio (explorador, terminal ou a lista da IDE).</summary>
        void AbrirNoPeep(NoSO no)
        {
            AbrirApp(App.Peep, false);
            CarregarNoPeep(no);
            PrepararPeep();
        }

        /// <summary>Ao abrir a janela: licença, lista em dia e algum arquivo na tela.</summary>
        void PrepararPeep()
        {
            bool livre = PeepLiberado;
            peepAviso.gameObject.SetActive(!livre);
            float desce = livre ? 0f : 24f;
            UIKit.Posicionar(peepAreaCodigo, PeepLateral, PeepTopo + desce, PeepL - PeepLateral, PeepA - PeepTopo - PeepConsole - PeepRodape - desce);

            var arquivos = new List<NoSO>();
            JuntarScripts(sistema.Raiz, arquivos);
            if (peepArquivo == null || !arquivos.Contains(peepArquivo)) CarregarNoPeep(arquivos.Count > 0 ? arquivos[0] : null); // foi para a Lixeira
            UIKit.LimparFilhos(peepLista);
            for (int i = 0; i < arquivos.Count; i++)
            {
                var no = arquivos[i];
                bool atual = no == peepArquivo;
                var b = UIKit.Botao(peepLista, fonte, no.nome + "\n<size=10><color=#8b83a3>" + no.pai.nome + "</color></size>",
                    () => { CarregarNoPeep(no); PrepararPeep(); }, atual ? UIKit.Cor("3a3154") : UIKit.Cor("241f33"), UIKit.Cor("e6e1f2"), 13);
                UIKit.Posicionar((RectTransform)b.transform, 4f, i * 38f, PeepLateral - 8f, 36f);
                var tb = b.GetComponentInChildren<Text>();
                tb.alignment = TextAnchor.MiddleLeft;
                UIKit.Ancorar(tb.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-4, 0));
            }
        }

        /// <summary>Todos os .js fora de pastas trancadas: destrancar a nao_abrir faz aparecer mais um.</summary>
        static void JuntarScripts(NoSO pasta, List<NoSO> lista)
        {
            if (pasta.Trancada) return;
            foreach (var f in pasta.filhos)
                if (f.pasta) JuntarScripts(f, lista);
                else if (f.Extensao == "js") lista.Add(f);
        }

        void CarregarNoPeep(NoSO no)
        {
            peepArquivo = no;
            guardaPeep.Definir(no?.texto ?? "");
            campoPeep.interactable = no != null;
            peepNome.text = no != null ? no.Caminho.Replace(sistema.Raiz.Caminho, "~") : "";
            peepCursorAnterior = -1;
            peepPosicao.text = RoteiroPeep.Posicao(1, 1);
            peepAjustar = true;
            rolagemPeep.verticalNormalizedPosition = 1f;
        }

        void NovoNoPeep()
        {
            var pasta = peepArquivo?.pai ?? sistema.Raiz.Filho("Trabalho") ?? sistema.Raiz;
            int n = 1;
            while (pasta.Filho(RoteiroPeep.PrefixoNovo + n + ".js") != null) n++;
            string nome = RoteiroPeep.PrefixoNovo + n + ".js";
            CarregarNoPeep(pasta.Adicionar(new NoSO { nome = nome, texto = RoteiroPeep.ModeloNovo(nome) }));
            PrepararPeep();
            if (pastaAtual == pasta) IrPara(pasta); // o explorador mostra o arquivo novo
        }

        void MudouNoPeep(string v)
        {
            if (campoPeep.wasCanceled || peepArquivo == null) return; // Esc: o GuardaNoEsc devolve o texto
            if (v.IndexOf('\t') >= 0)
            {
                // Tab vira dois espaços (a fonte não tem o desenho do Tab)
                int cursor = campoPeep.caretPosition;
                v = v.Replace("\t", "  ");
                guardaPeep.Definir(v);
                campoPeep.caretPosition = cursor + 1;
            }
            peepArquivo.texto = v;
            peepAjustar = true;
        }

        // =====================================================================
        // Laço: altura da folha, números de linha, cursor sempre visível
        // =====================================================================
        void AtualizarPeep()
        {
            if (campoPeep == null || !gerenciador.Visivel(App.Peep.ToString())) return;
            var teclado = Keyboard.current;
            if (teclado != null && teclado.f5Key.wasPressedThisFrame && gerenciador.Focada == App.Peep.ToString()) ExecutarNoPeep();
            if (peepAjustar) { peepAjustar = false; AjustarFolha(); }

            int cursor = campoPeep.isFocused ? campoPeep.caretPosition : -1;
            if (cursor >= 0 && cursor != peepCursorAnterior) MostrarCursor(cursor);
            peepCursorAnterior = cursor;
            RecortarCursor();
        }

        void AjustarFolha()
        {
            string texto = campoPeep.text;
            var t = campoPeep.textComponent;
            peepGerador ??= new TextGenerator();
            var cfg = t.GetGenerationSettings(new Vector2(PeepLarguraCodigo, 100f));
            cfg.generateOutOfBounds = true;
            cfg.verticalOverflow = VerticalWrapMode.Overflow;
            cfg.horizontalOverflow = HorizontalWrapMode.Wrap;
            cfg.richText = false;
            peepGerador.Populate(texto + " ", cfg);

            // Uma linha longa quebra em duas na tela, mas só a primeira ganha número.
            var sb = new StringBuilder();
            int numero = 0;
            for (int i = 0; i < peepGerador.lineCount; i++)
            {
                int inicio = peepGerador.lines[i].startCharIdx;
                if (inicio == 0 || (inicio <= texto.Length && texto[inicio - 1] == '\n')) sb.Append(++numero);
                sb.Append('\n');
            }
            peepNumeros.text = sb.ToString();
            // uma linha de folga: o InputField corta o texto se a folha crescer só depois da tecla
            float altura = AlturaAteLinha(peepGerador.lineCount) + 6f + AlturaDaLinha * 2f;
            peepAltura.preferredHeight = Mathf.Max(altura, peepAreaCodigo.rect.height);
            Canvas.ForceUpdateCanvases();
            campoPeep.ForceLabelUpdate();
        }

        float AlturaDaLinha => peepGerador == null || peepGerador.lineCount == 0 ? 17f : peepGerador.lines[0].height / campoPeep.textComponent.pixelsPerUnit;

        /// <summary>Distância do topo do texto até o começo da linha i (i = total: até o fim).</summary>
        float AlturaAteLinha(int i)
        {
            if (peepGerador == null || peepGerador.lineCount == 0) return 0f;
            bool fim = i >= peepGerador.lineCount;
            float y = (peepGerador.lines[0].topY - peepGerador.lines[fim ? peepGerador.lineCount - 1 : i].topY) / campoPeep.textComponent.pixelsPerUnit;
            return fim ? y + AlturaDaLinha : y;
        }

        void MostrarCursor(int cursor)
        {
            string texto = campoPeep.text;
            cursor = Mathf.Min(cursor, texto.Length);
            int linha = 1, comeco = 0;
            for (int i = 0; i < cursor; i++) if (texto[i] == '\n') { linha++; comeco = i + 1; }
            peepPosicao.text = RoteiroPeep.Posicao(linha, cursor - comeco + 1);

            if (peepGerador == null) return;
            int visual = 0;
            while (visual + 1 < peepGerador.lineCount && peepGerador.lines[visual + 1].startCharIdx <= cursor) visual++;
            float y = 6f + AlturaAteLinha(visual), janela = peepAreaCodigo.rect.height, sobra = peepAltura.preferredHeight - janela;
            if (sobra <= 0f) return;
            float topo = (1f - rolagemPeep.verticalNormalizedPosition) * sobra;
            if (y < topo) topo = y;
            else if (y + AlturaDaLinha > topo + janela) topo = y + AlturaDaLinha - janela;
            else return;
            rolagemPeep.verticalNormalizedPosition = 1f - Mathf.Clamp01(topo / sobra);
        }

        /// <summary>O cursor e a seleção do InputField ignoram a máscara da rolagem: recorta na área do código.</summary>
        void RecortarCursor()
        {
            if (peepCursor == null)
            {
                foreach (var cr in campoPeep.GetComponentsInChildren<CanvasRenderer>(true))
                    if (cr.name.EndsWith("Input Caret")) peepCursor = cr;
                if (peepCursor == null) return;
            }
            var tela = campoPeep.textComponent.canvas.rootCanvas.transform;
            var cantos = new Vector3[4];
            peepAreaCodigo.GetWorldCorners(cantos);
            Vector2 a = tela.InverseTransformPoint(cantos[0]), b = tela.InverseTransformPoint(cantos[2]);
            peepCursor.EnableRectClipping(Rect.MinMaxRect(a.x, a.y, b.x, b.y));
        }

        // =====================================================================
        // Executar
        // =====================================================================
        void LinhaPeep(string s, string cor)
        {
            var t = UIKit.Linha(peepConsole, fonteMono, s, 16, UIKit.Cor(cor));
            t.supportRichText = false; // a saída do código do jogador aparece como ela é
        }

        /// <summary>O que está escrito no console (para o teste automático).</summary>
        public string SaidaDoPeep
        {
            get
            {
                var sb = new StringBuilder();
                foreach (var t in peepConsole.GetComponentsInChildren<Text>()) sb.Append(t.text).Append('\n');
                return sb.ToString();
            }
        }

        /// <summary>Roda o arquivo aberto (botão, F5 e teste automático).</summary>
        public void ExecutarNoPeep()
        {
            if (peepArquivo == null) return;
            UIKit.LimparFilhos(peepConsole);
            LinhaPeep(RoteiroPeep.Rodando + peepArquivo.nome, "8b83a3");
            if (!PeepLiberado) LinhaPeep(RoteiroPeep.LicencaConsole, "f6d776");
            else
            {
                var r = compilador.Executar(peepArquivo.texto);
                foreach (var l in r.log) LinhaPeep(l, l.StartsWith("[rede]") ? "ffc27a" : "e6e1f2");
                if (r.log.Count >= CompiladorJS.MaxLog) LinhaPeep(RoteiroPeep.SaidaCortada(CompiladorJS.MaxLog), "8b83a3");
                foreach (var url in r.conexoesExternas) LinhaPeep(RoteiroPeep.Conexao(url), "ff9a8a");
                if (!r.compilou)
                {
                    LinhaPeep(r.erroCompilacao, "ff9a8a");
                    LinhaPeep(RoteiroPeep.Errado, "8b83a3");
                }
                else
                {
                    if (r.log.Count == 0) LinhaPeep(RoteiroPeep.SemSaida, "8b83a3");
                    // Depois do primeiro vazamento, a cópia antiga responde mais do que o código manda.
                    if (peepArquivo.nome == RoteiroPeep.Assistente && estado.Vazamentos > 0) LinhaPeep(RoteiroPeep.RespostaDela, "8fd6f2");
                    else LinhaPeep(RoteiroPeep.Certo, "a5d98a");
                }
            }
            Canvas.ForceUpdateCanvases();
            rolagemPeepConsole.verticalNormalizedPosition = 0f;
        }
    }
}
