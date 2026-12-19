using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// O que aparece dentro do CRT no menu: o texto do boot, o menu com as opções, e as páginas de
    /// Configurações e Créditos. É um canvas no mundo colado no vidro do monitor (como o terminal da IA),
    /// desenhado pela câmera nítida. Não decide nada do jogo: avisa a escolha pelo evento AoEscolher.
    /// </summary>
    public class TelaComputador : MonoBehaviour
    {
        public enum Opcao { NovoJogo, Continuar, Configuracoes, Creditos, DevMode, Desligar }
        enum Pagina { Apagada, Boot, Menu, Info }

        [Tooltip("Vidro do CRT (o quad da tela). O canvas é colado na frente dele.")]
        public Renderer vidro;
        [Tooltip("Som do monitor: cliques das teclas e confirmação.")]
        public AudioSource som;
        [Tooltip("Linhas de texto que cabem no boot antes de rolar.")]
        public int linhasBoot = 17;

        /// <summary>O jogador escolheu uma opção do menu principal.</summary>
        public event Action<Opcao> AoEscolher;

        public NavegacaoMenu Navegacao { get; } = new NavegacaoMenu();
        public bool MostrandoMenu => pagina == Pagina.Menu;

        // Medidas de referência do canvas (4:3, como o vidro do CRT).
        const float Largura = 800f, Altura = 600f;
        static readonly Color Fosforo = new Color(0.79f, 0.76f, 0.69f);
        static readonly Color Apagado = new Color(0.42f, 0.41f, 0.37f);
        static readonly Color Fundo = new Color(0.027f, 0.035f, 0.04f);

        GameObject raiz;
        GraphicRaycaster raycaster;
        Font fonte;
        RectTransform paginaBoot, paginaMenu, paginaInfo;
        Text textoBoot, logo, descricao, tituloInfo, corpoInfo;
        Image cortina;
        readonly List<string> boot = new List<string>();
        readonly List<NavegacaoMenu.Item> itensMenu = new List<NavegacaoMenu.Item>();
        readonly List<NavegacaoMenu.Item> itensInfo = new List<NavegacaoMenu.Item>();
        NavegacaoMenu.Item itemDev, itemContinuar;
        Pagina pagina = Pagina.Apagada;
        float bloqueioAte;
        AudioClip clipTecla, clipConfirma;

        // =====================================================================
        // API
        // =====================================================================

        /// <summary>Tela acesa e vazia, pronta para o boot.</summary>
        public void MostrarBoot()
        {
            Montar();
            raiz.SetActive(true);
            cortina.color = new Color(0f, 0f, 0f, 0f);
            boot.Clear();
            textoBoot.text = "";
            logo.gameObject.SetActive(false);
            Trocar(Pagina.Boot);
        }

        /// <summary>Acrescenta uma linha no boot (rola quando passa do limite).</summary>
        public void EscreverBoot(string linha)
        {
            boot.Add(linha);
            while (boot.Count > linhasBoot) boot.RemoveAt(0);
            textoBoot.text = string.Join("\n", boot);
        }

        /// <summary>Troca a última linha do boot (contagem de memória, pontinhos de carregamento).</summary>
        public void TrocarUltimaLinha(string linha)
        {
            if (boot.Count == 0) { EscreverBoot(linha); return; }
            boot[boot.Count - 1] = linha;
            textoBoot.text = string.Join("\n", boot);
        }

        public void MostrarLogo(string texto)
        {
            textoBoot.text = "";
            logo.text = texto;
            logo.gameObject.SetActive(true);
        }

        /// <summary>Menu principal. Continuar só habilita com partida salva (fase 4).</summary>
        public void MostrarMenu(bool dev, bool temSalvamento)
        {
            Montar();
            raiz.SetActive(true);
            itemContinuar.habilitado = temSalvamento;
            AtualizarDev(dev);
            Navegacao.Definir(itensMenu);
            Trocar(Pagina.Menu);
            AtualizarDescricao(Navegacao.Selecionado);
            bloqueioAte = Time.unscaledTime + 0.25f;
        }

        public void AtualizarDev(bool dev)
        {
            itemDev.rotulo = dev ? "DEV MODE: ON" : "DEV MODE: OFF";
            itemDev.descricao = dev
                ? "Chamados viram tarefas de programação em JavaScript (compila de verdade)."
                : "Chamados são puzzles do dia a dia de quem trabalha de casa. ENTER liga o modo dev.";
            Navegacao.Redesenhar();
            AtualizarDescricao(Navegacao.Selecionado);
        }

        /// <summary>Some com o menu: a imagem escurece e o canvas desliga. Avisa no fim.</summary>
        public void Desligar(float duracao, Action terminou = null)
        {
            if (raiz == null || !raiz.activeSelf) { terminou?.Invoke(); return; }
            Navegacao.Ativa = false;
            if (raycaster != null) raycaster.enabled = false;
            StartCoroutine(Escurecer(duracao, terminou));
        }

        /// <summary>Desliga na hora (a partida começou por outro caminho).</summary>
        public void Apagar()
        {
            StopAllCoroutines();
            pagina = Pagina.Apagada;
            if (raiz != null) raiz.SetActive(false);
        }

        // =====================================================================
        // Laço
        // =====================================================================
        void Update()
        {
            if (pagina == Pagina.Menu || pagina == Pagina.Info) Navegacao.LerTeclado();
        }

        void OnDestroy()
        {
            if (raiz != null) Destroy(raiz);
        }

        // =====================================================================
        // Escolhas
        // =====================================================================
        void Confirmou(int indice)
        {
            // O clique que pulou o boot não pode cair direto num item do menu que acabou de aparecer.
            if (Time.unscaledTime < bloqueioAte) return;
            Tocar(clipConfirma);
            if (pagina == Pagina.Info) { VoltarAoMenu(); return; }
            var op = (Opcao)indice;
            switch (op)
            {
                case Opcao.Configuracoes:
                    MostrarInfo("CONFIGURAÇÕES",
                        "ÁUDIO ........ volume por grupo\n" +
                        "VÍDEO ........ resolução, tela cheia, pixelização\n" +
                        "CONTROLES .... sensibilidade do mouse\n\n" +
                        "<color=#6b6a5e>Em construção: chega com o salvamento.</color>");
                    break;
                case Opcao.Creditos:
                    MostrarInfo("CRÉDITOS",
                        "A.I. BOX  ·  protótipo\n\n" +
                        "Ideia e direção ......... Aluísio\n" +
                        "Motor ................... Unity 6 (URP)\n" +
                        "Fontes .................. Workbench, DotGothic16,\n" +
                        "                          Pixelify Sans e VT323 (SIL OFL)\n" +
                        "Sons .................... gerados em código\n\n" +
                        "<color=#6b6a5e>Feito só com ferramentas gratuitas.</color>");
                    break;
                default:
                    AoEscolher?.Invoke(op);
                    break;
            }
        }

        void Voltou()
        {
            if (pagina == Pagina.Info) { Tocar(clipTecla); VoltarAoMenu(); }
        }

        void VoltarAoMenu()
        {
            Navegacao.Definir(itensMenu);
            Navegacao.Selecionar(itensMenu.IndexOf(ultimoInfo), false);
            Trocar(Pagina.Menu);
            AtualizarDescricao(Navegacao.Selecionado);
        }

        NavegacaoMenu.Item ultimoInfo;

        void MostrarInfo(string titulo, string corpo)
        {
            ultimoInfo = Navegacao.Selecionado >= 0 && Navegacao.Selecionado < itensMenu.Count ? itensMenu[Navegacao.Selecionado] : null;
            tituloInfo.text = titulo;
            corpoInfo.text = corpo;
            Navegacao.Definir(itensInfo);
            Trocar(Pagina.Info);
        }

        void Selecionou(int indice)
        {
            Tocar(clipTecla);
            if (pagina == Pagina.Menu) AtualizarDescricao(indice);
        }

        void AtualizarDescricao(int indice)
        {
            if (descricao == null) return;
            if (indice < 0 || indice >= itensMenu.Count) { descricao.text = ""; return; }
            var it = itensMenu[indice];
            descricao.text = it.descricao ?? "";
        }

        void Trocar(Pagina p)
        {
            pagina = p;
            paginaBoot.gameObject.SetActive(p == Pagina.Boot);
            paginaMenu.gameObject.SetActive(p == Pagina.Menu);
            paginaInfo.gameObject.SetActive(p == Pagina.Info);
            bool interativa = p == Pagina.Menu || p == Pagina.Info;
            Navegacao.Ativa = interativa;
            if (raycaster != null)
            {
                raycaster.enabled = interativa;
                raiz.GetComponent<Canvas>().worldCamera = EfeitoPixel.CameraParaCliques();
            }
            if (interativa) UIKit.GarantirEventSystem();
        }

        void Tocar(AudioClip c)
        {
            if (som != null && c != null) som.PlayOneShot(c, 0.7f);
        }

        IEnumerator Escurecer(float duracao, Action terminou)
        {
            float t = 0f;
            while (t < duracao)
            {
                t += Time.deltaTime;
                cortina.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / Mathf.Max(0.01f, duracao)));
                yield return null;
            }
            pagina = Pagina.Apagada;
            raiz.SetActive(false);
            terminou?.Invoke();
        }

        // =====================================================================
        // Montagem (uGUI por código, como o resto das telas)
        // =====================================================================
        void Montar()
        {
            if (raiz != null) return;
            fonte = UIKit.FonteMenu();
            clipTecla = SomProcedural.Tecla();
            clipConfirma = SomProcedural.Bip(1200f, 0.05f);
            Navegacao.AoConfirmar += Confirmou;
            Navegacao.AoSelecionar += Selecionou;
            Navegacao.AoVoltar += Voltou;

            var r = UIKit.CriarCanvas("UI_CRT_Menu", 70, out raiz);
            raycaster = raiz.GetComponent<GraphicRaycaster>();
            UIKit.Painel(r, "Fundo", Fundo);

            // Boot: texto corrido no canto, e o logo no meio quando o POST termina.
            paginaBoot = Grupo(r, "Pagina_Boot");
            textoBoot = UIKit.Texto(paginaBoot, fonte, "", 27, Fosforo, TextAnchor.UpperLeft);
            UIKit.Ancorar(textoBoot.rectTransform, Vector2.zero, Vector2.one, new Vector2(34, 30), new Vector2(-30, -26));
            textoBoot.verticalOverflow = VerticalWrapMode.Overflow;
            logo = UIKit.Texto(paginaBoot, fonte, "", 30, Fosforo, TextAnchor.MiddleCenter);
            logo.verticalOverflow = VerticalWrapMode.Overflow;

            // Menu principal
            paginaMenu = Grupo(r, "Pagina_Menu");
            var titulo = UIKit.Texto(paginaMenu, fonte, "A.I. BOX", 92, Fosforo, TextAnchor.UpperLeft);
            UIKit.Posicionar(titulo.rectTransform, 70f, 30f, 660f, 96f);
            var sub = UIKit.Texto(paginaMenu, fonte, "BOX/BIOS 2.07  ·  inicialização", 24, Apagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(sub.rectTransform, 74f, 118f, 660f, 30f);
            var linha = UIKit.Painel(paginaMenu, "Linha", Apagado);
            UIKit.Posicionar(linha, 72f, 156f, 656f, 2f);

            string[] rotulos = { "NOVO JOGO", "CONTINUAR", "CONFIGURAÇÕES", "CRÉDITOS", "DEV MODE: OFF", "DESLIGAR" };
            string[] descricoes =
            {
                "Começa a primeira noite.",
                "Nenhum progresso salvo neste computador.",
                "Áudio, vídeo e controles.",
                "Quem fez e com o quê.",
                "",
                "Desliga o computador e fecha o jogo.",
            };
            for (int i = 0; i < rotulos.Length; i++)
            {
                var it = CriarItem(paginaMenu, rotulos[i], 72f, 178f + i * 46f, 440f);
                it.descricao = descricoes[i];
                itensMenu.Add(it);
            }
            itemContinuar = itensMenu[(int)Opcao.Continuar];
            itemDev = itensMenu[(int)Opcao.DevMode];

            descricao = UIKit.Texto(paginaMenu, fonte, "", 24, Apagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(descricao.rectTransform, 74f, 466f, 650f, 60f);
            var dica = UIKit.Texto(paginaMenu, fonte, "SETAS escolhem   ENTER confirma   ESC volta", 22, Apagado, TextAnchor.UpperLeft);
            UIKit.Posicionar(dica.rectTransform, 74f, 540f, 650f, 28f);

            // Página de texto (Configurações, Créditos) com um único item: VOLTAR.
            paginaInfo = Grupo(r, "Pagina_Info");
            tituloInfo = UIKit.Texto(paginaInfo, fonte, "", 56, Fosforo, TextAnchor.UpperLeft);
            UIKit.Posicionar(tituloInfo.rectTransform, 70f, 40f, 660f, 64f);
            var linhaInfo = UIKit.Painel(paginaInfo, "Linha", Apagado);
            UIKit.Posicionar(linhaInfo, 72f, 112f, 656f, 2f);
            corpoInfo = UIKit.Texto(paginaInfo, fonte, "", 26, Fosforo, TextAnchor.UpperLeft);
            UIKit.Posicionar(corpoInfo.rectTransform, 74f, 134f, 660f, 340f);
            itensInfo.Add(CriarItem(paginaInfo, "VOLTAR", 72f, 500f, 220f));

            // Linhas de varredura bem leves (sem VHS, sem aberração cromática) e a cortina para apagar.
            var linhas = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "CRT_Linhas" };
            linhas.SetPixels32(new[] { new Color32(0, 0, 0, 34), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
            linhas.Apply(false);
            var varredura = UIKit.Imagem(r, "Varredura", linhas);
            varredura.uvRect = new Rect(0f, 0f, 1f, Altura / 3f);
            varredura.raycastTarget = false;
            cortina = UIKit.Painel(r, "Cortina", new Color(0f, 0f, 0f, 0f)).GetComponent<Image>();
            cortina.raycastTarget = false;

            UIKit.PorNoMundo(raiz, vidro.transform, Largura, Altura, 0.003f);
            raiz.SetActive(false);
        }

        NavegacaoMenu.Item CriarItem(RectTransform pai, string rotulo, float x, float y, float largura)
        {
            var b = UIKit.Botao(pai, fonte, rotulo, null, new Color(0f, 0f, 0f, 0f), Fosforo, 34);
            var rt = (RectTransform)b.transform;
            UIKit.Posicionar(rt, x, y, largura, 42f);
            // A faixa invertida já marca a seleção: sem o clarear padrão do botão.
            var cores = b.colors;
            cores.highlightedColor = cores.normalColor = cores.selectedColor = cores.pressedColor = Color.white;
            cores.disabledColor = Color.white;
            b.colors = cores;
            var texto = b.GetComponentInChildren<Text>();
            texto.alignment = TextAnchor.MiddleLeft;
            UIKit.Ancorar(texto.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-6, 0));
            return new NavegacaoMenu.Item { rotulo = rotulo, botao = b, fundo = b.GetComponent<Image>(), texto = texto };
        }

        static RectTransform Grupo(RectTransform pai, string nome)
        {
            var go = new GameObject(nome, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pai, false);
            UIKit.Esticar(rt);
            return rt;
        }
    }
}
