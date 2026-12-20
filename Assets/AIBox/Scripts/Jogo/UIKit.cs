using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>Ajudantes para montar interface (uGUI) por código. Só métodos estáticos, sem estado.</summary>
    public static class UIKit
    {
        public static Color Cor(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Font FonteNormal() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Font fontePixel, fonteTerminal, fonteMenu, fonteTextos;

        // Fontes escolhidas (2026-12-19): notebook = Pixelify Sans; terminal da IA e menu = Workbench;
        // textos na tela (HUD, pensamentos, abertura) = DotGothic16. Todas SIL OFL, em Resources/Fontes.
        // Se o arquivo não estiver lá, cai na fonte anterior (o jogo não quebra).

        /// <summary>Workbench: terminal da IA e menu do CRT.</summary>
        public static Font FonteMenu()
        {
            if (fonteMenu == null) fonteMenu = Resources.Load<Font>("Fontes/Workbench-Cheia");
            return fonteMenu != null ? fonteMenu : FonteTerminal();
        }

        /// <summary>DotGothic16: textos por cima da imagem (relógio, status, pensamentos, abertura).</summary>
        public static Font FonteTextos()
        {
            if (fonteTextos == null) fonteTextos = Resources.Load<Font>("Fontes/DotGothic16-Regular");
            return fonteTextos != null ? fonteTextos : FonteNormal();
        }

        /// <summary>Pixelify Sans (OFL): a fonte da interface do aluOS, a mesma do portfólio. Em Resources/Fontes.</summary>
        public static Font FontePixel()
        {
            if (fontePixel == null) fontePixel = Resources.Load<Font>("Fontes/PixelifySans-Regular");
            return fontePixel != null ? fontePixel : FonteNormal();
        }

        /// <summary>VT323 (OFL): monoespaçada de terminal, para código, console e o PC velho.</summary>
        public static Font FonteTerminal()
        {
            if (fonteTerminal == null) fonteTerminal = Resources.Load<Font>("Fontes/VT323-Regular");
            return fonteTerminal != null ? fonteTerminal : FonteMono(16);
        }

        /// <summary>Relevo de janela antiga (estilo XP do aluOS): borda clara em cima/esquerda, escura embaixo/direita.</summary>
        public static void Relevo(Graphic g, bool afundado = false, float espessura = 2f)
        {
            Color claro = Color.white, escuro = Cor("6d6852");
            var s1 = g.gameObject.AddComponent<Shadow>();
            s1.effectColor = afundado ? claro : escuro;
            s1.effectDistance = new Vector2(espessura, -espessura);
            var s2 = g.gameObject.AddComponent<Shadow>();
            s2.effectColor = afundado ? escuro : claro;
            s2.effectDistance = new Vector2(-espessura, espessura);
        }

        static readonly System.Text.RegularExpressions.Regex corRica =
            new System.Text.RegularExpressions.Regex("<color=#([0-9a-fA-F]{6})>");

        /// <summary>Escurece as cores claras de um texto rico (falas pensadas para fundo escuro, mostradas em fundo claro).</summary>
        public static string Legivel(string rico)
        {
            if (string.IsNullOrEmpty(rico)) return rico;
            return corRica.Replace(rico, m =>
            {
                var c = Cor(m.Groups[1].Value);
                float luz = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                if (luz < 0.5f) return m.Value;
                float k = 0.42f / luz;
                return "<color=#" + ColorUtility.ToHtmlStringRGB(new Color(c.r * k, c.g * k, c.b * k)) + ">";
            });
        }

        /// <summary>Fonte monoespaçada do sistema (Consolas no Windows). Crie uma vez e guarde.</summary>
        public static Font FonteMono(int tamanho = 16)
        {
            var f = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New", "DejaVu Sans Mono" }, tamanho);
            return f != null ? f : FonteNormal();
        }

        public static void GarantirEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static readonly System.Collections.Generic.Dictionary<int, Sprite> arredondados = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>Sprite fatiado (9-slice) com cantos arredondados em degraus de pixel. Gerado uma vez por raio.</summary>
        public static Sprite SpriteArredondado(int raio)
        {
            if (arredondados.TryGetValue(raio, out var s) && s != null) return s;
            int lado = raio * 2 + 2;
            var tex = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Arredondado_" + raio };
            var px = new Color32[lado * lado];
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float cx = x < raio ? raio - 0.5f : (x >= lado - raio ? lado - raio - 0.5f : x);
                    float cy = y < raio ? raio - 0.5f : (y >= lado - raio ? lado - raio - 0.5f : y);
                    float dx = x - cx, dy = y - cy;
                    bool dentro = dx * dx + dy * dy <= (raio - 0.25f) * (raio - 0.25f) + 0.01f || (x >= raio && x < lado - raio) || (y >= raio && y < lado - raio);
                    px[y * lado + x] = dentro ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            s = Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(raio, raio, raio, raio));
            arredondados[raio] = s;
            return s;
        }

        /// <summary>Cantos arredondados numa Image (o painel continua com a mesma cor).</summary>
        public static Image Arredondar(Component alvo, int raio)
        {
            var img = alvo.GetComponent<Image>();
            if (img == null || raio <= 0) return img;
            img.sprite = SpriteArredondado(raio);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        /// <summary>Sombra dura, sem desfoque (6 px para baixo e para a direita, preto 20%).</summary>
        public static void SombraDura(Component alvo, float distancia = 6f, float alfa = 0.2f)
        {
            var g = alvo.GetComponent<Graphic>();
            if (g == null) return;
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, alfa);
            s.effectDistance = new Vector2(distancia, -distancia);
            s.useGraphicAlpha = false;
        }

        public static RectTransform CriarCanvas(string nome, int ordem, out GameObject raiz)
        {
            raiz = new GameObject(nome, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = raiz.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ordem;
            var escala = raiz.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1280f, 720f);
            escala.matchWidthOrHeight = 0.5f;
            return (RectTransform)raiz.transform;
        }

        public static RectTransform Painel(RectTransform pai, string nome, Color cor)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pai, false);
            go.layer = pai.gameObject.layer;
            var img = go.GetComponent<Image>();
            img.color = cor;
            Esticar(rt);
            return rt;
        }

        public static RawImage Imagem(RectTransform pai, string nome, Texture tex)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pai, false);
            go.layer = pai.gameObject.layer;
            Esticar(rt);
            var img = go.GetComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }

        public static void Esticar(RectTransform rt) => Ancorar(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static void Ancorar(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        /// <summary>Posição absoluta em pixels de referência: (x, y) a partir do canto superior esquerdo do pai.</summary>
        public static RectTransform Posicionar(RectTransform rt, float x, float y, float largura, float altura)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(largura, altura);
            return rt;
        }

        public static void Centro(RectTransform rt, float largura, float altura)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(largura, altura);
            rt.anchoredPosition = Vector2.zero;
        }

        public static Text Texto(RectTransform pai, Font fonte, string conteudo, int tamanho, Color cor, TextAnchor alinhamento)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var t = go.GetComponent<Text>();
            t.rectTransform.SetParent(pai, false);
            go.layer = pai.gameObject.layer;
            Esticar(t.rectTransform);
            t.font = fonte;
            t.fontSize = tamanho;
            t.color = cor;
            t.alignment = alinhamento;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.text = conteudo;
            return t;
        }

        public static Button Botao(RectTransform pai, Font fonte, string rotulo, UnityEngine.Events.UnityAction aoClicar,
            Color cor, Color corTexto, int tamanho = 15)
        {
            var fundo = Painel(pai, "Botao", cor);
            var b = fundo.gameObject.AddComponent<Button>();
            var cores = b.colors;
            cores.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            cores.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            cores.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = cores;
            if (aoClicar != null) b.onClick.AddListener(aoClicar);
            var t = Texto(fundo, fonte, rotulo, tamanho, corTexto, TextAnchor.MiddleCenter);
            Ancorar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 2), new Vector2(-8, -2));
            return b;
        }

        public static InputField Campo(RectTransform pai, Font fonte, string dica, bool variasLinhas, int tamanho,
            Color fundoCor, Color corTexto, Color corDica, Color corCursor)
        {
            var fundo = Painel(pai, "Campo", fundoCor);
            var campo = fundo.gameObject.AddComponent<InputField>();
            var ancora = variasLinhas ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            var texto = Texto(fundo, fonte, "", tamanho, corTexto, ancora);
            texto.supportRichText = false;
            texto.verticalOverflow = VerticalWrapMode.Truncate;
            Ancorar(texto.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-10, -6));
            var placeholder = Texto(fundo, fonte, dica, tamanho, corDica, ancora);
            placeholder.fontStyle = FontStyle.Italic;
            Ancorar(placeholder.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-10, -6));
            campo.textComponent = texto;
            campo.placeholder = placeholder;
            campo.lineType = variasLinhas ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            campo.caretColor = corCursor;
            campo.customCaretColor = true;
            campo.selectionColor = new Color(corCursor.r, corCursor.g, corCursor.b, 0.35f);
            return campo;
        }

        /// <summary>Área rolável com uma coluna (VerticalLayoutGroup) dentro. Devolve o conteúdo.</summary>
        public static ScrollRect Rolagem(RectTransform pai, Color fundoCor, out RectTransform conteudo, int espaco = 8)
        {
            var area = Painel(pai, "Rolagem", fundoCor);
            var rolagem = area.gameObject.AddComponent<ScrollRect>();
            var janela = Painel(area, "Viewport", new Color(0f, 0f, 0f, 0f));
            janela.gameObject.AddComponent<RectMask2D>();

            var go = new GameObject("Conteudo", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            conteudo = (RectTransform)go.transform;
            conteudo.SetParent(janela, false);
            go.layer = janela.gameObject.layer;
            conteudo.anchorMin = new Vector2(0, 1);
            conteudo.anchorMax = new Vector2(1, 1);
            conteudo.pivot = new Vector2(0.5f, 1f);
            conteudo.offsetMin = conteudo.offsetMax = Vector2.zero;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = espaco;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            rolagem.viewport = janela;
            rolagem.content = conteudo;
            rolagem.horizontal = false;
            rolagem.vertical = true;
            rolagem.movementType = ScrollRect.MovementType.Clamped;
            rolagem.scrollSensitivity = 25f;

            // Barra fina à direita: só aparece quando o texto não cabe (avisa que dá para rolar).
            var barra = new GameObject("Barra", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            var rb = (RectTransform)barra.transform;
            rb.SetParent(area, false);
            barra.layer = area.gameObject.layer;
            rb.anchorMin = new Vector2(1f, 0f);
            rb.anchorMax = new Vector2(1f, 1f);
            rb.pivot = new Vector2(1f, 0.5f);
            rb.offsetMin = new Vector2(-7f, 3f);
            rb.offsetMax = new Vector2(-2f, -3f);
            barra.GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f, 0.12f);
            var alca = new GameObject("Alca", typeof(RectTransform), typeof(Image));
            var ra = (RectTransform)alca.transform;
            ra.SetParent(rb, false);
            alca.layer = rb.gameObject.layer;
            ra.offsetMin = ra.offsetMax = Vector2.zero;
            var imagemAlca = alca.GetComponent<Image>();
            imagemAlca.color = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            var sb = barra.GetComponent<Scrollbar>();
            sb.handleRect = ra;
            sb.targetGraphic = imagemAlca;
            sb.direction = Scrollbar.Direction.BottomToTop;
            rolagem.verticalScrollbar = sb;
            rolagem.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return rolagem;
        }

        /// <summary>Linha de texto que se ajusta à altura dentro de uma Rolagem.</summary>
        public static Text Linha(RectTransform conteudo, Font fonte, string texto, int tamanho, Color cor)
        {
            var t = Texto(conteudo, fonte, texto, tamanho, cor, TextAnchor.UpperLeft);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static void LimparFilhos(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Object.Destroy(t.GetChild(i).gameObject);
                else Object.DestroyImmediate(t.GetChild(i).gameObject); // prévia das telas no editor
            }
        }

        /// <summary>Camada das telas no mundo (notebook, PC dela). A câmera nítida desenha só ela quando o jogador está sentado.</summary>
        public const int CamadaTelas = 5; // "UI"

        public static void DefinirCamada(GameObject raiz, int camada)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
        }

        /// <summary>
        /// Leva um canvas (feito para a tela, 1280x720 de referência) para dentro de um modelo: fica colado na frente do quad
        /// da tela, do tamanho dele. largura/altura = área útil (em pixels de referência) que deve caber no vidro.
        /// </summary>
        public static void PorNoMundo(GameObject raiz, Transform quadTela, float largura, float altura, float afastar = 0.0015f)
        {
            var canvas = raiz.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = EfeitoPixel.CameraParaCliques();
            var escalador = raiz.GetComponent<CanvasScaler>();
            if (escalador != null) escalador.dynamicPixelsPerUnit = 2.5f; // letra mais definida quando a câmera chega perto
            var rt = (RectTransform)raiz.transform;
            rt.SetParent(quadTela.parent, false);
            rt.SetPositionAndRotation(quadTela.position - quadTela.forward * afastar, quadTela.rotation);
            rt.sizeDelta = new Vector2(largura, altura);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Vector3 vidro = quadTela.lossyScale;
            Vector3 pai = quadTela.parent != null ? quadTela.parent.lossyScale : Vector3.one;
            float escala = Mathf.Min(vidro.x / largura, vidro.y / altura) / Mathf.Max(0.0001f, pai.x);
            rt.localScale = new Vector3(escala, escala, escala);
            DefinirCamada(raiz, CamadaTelas);
            if (!raiz.TryGetComponent(out ManterCamada _)) raiz.AddComponent<ManterCamada>();
        }

        /// <summary>Prévia no editor: nada disso vai para a cena salva nem aparece na hierarquia.</summary>
        public static void MarcarPrevia(GameObject raiz)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
        }

        /// <summary>Prévia no editor: escurece o vidro atrás do canvas sem mexer no material (asset).</summary>
        public static void ApagarVidro(Renderer r, bool apagar)
        {
            if (r == null) return;
            if (!apagar) { r.SetPropertyBlock(null); return; }
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.035f));
            b.SetTexture("_BaseMap", Texture2D.blackTexture);
            b.SetTexture("_MainTex", Texture2D.blackTexture);
            r.SetPropertyBlock(b);
        }

        public static void Descartar(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        public static bool EnterApertado()
        {
            var t = UnityEngine.InputSystem.Keyboard.current;
            return t != null && (t.enterKey.isPressed || t.numpadEnterKey.isPressed);
        }
    }

    /// <summary>Peças criadas depois (cursor do campo de texto, linhas novas) herdam a camada da tela no mundo.</summary>
    public class ManterCamada : MonoBehaviour
    {
        float proxima;

        void LateUpdate()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 0.2f;
            int camada = gameObject.layer;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.gameObject.layer != camada) t.gameObject.layer = camada;
        }
    }
}
