using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Pixelização: a câmera do jogador desenha numa imagem pequena (ex.: 480 x 270), que é ampliada
    /// sem suavizar para a tela inteira e passa por um shader que troca cada cor pela mais próxima da paleta,
    /// com dither 4x4. Dia = "VHS lavado", noite = "Noite azul", momento especial = "Sinal infectado".
    /// Teclas (protótipo): P alterna pixel+paleta / paleta suave / só pixel / desligado; [ e ] mudam a resolução.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class EfeitoPixel : MonoBehaviour
    {
        public enum Modo { PixelComPaleta, PaletaSuave, SoPixel, Desligado }
        public enum Paleta { Dia, Noite, SinalInfectado }

        public Shader shader;
        public Modo modo = Modo.PaletaSuave; // decidido em 2026-12-17: paleta suave deixa as texturas de foto aparecerem
        [Tooltip("Altura da imagem em pixels grandes. 270 = cada pixel vira 4x4 numa tela 1080p.")]
        public int alturaPixels = 270;
        public int[] alturasDisponiveis = { 180, 225, 270, 360 };
        [Range(0f, 0.3f)] public float forcaDither = 0.08f;
        public Paleta paletaAtual = Paleta.Dia;
        [Header("Estado da cabeça (EstadoJogo controla)")]
        [Range(0f, 1f)] public float paranoia;
        [Tooltip("Mistura com a paleta Sinal infectado (flashes e final B).")]
        [Range(0f, 1f)] public float infeccao;

        public Color[] paletaDia = Hex("141210", "2a2622", "47403a", "6b6157", "938778", "b9ad9b", "ddd3c0", "8a2f2a", "3b5874", "5d6b3e");
        public Color[] paletaNoite = Hex("05070d", "0e1420", "1b2433", "2c3a4f", "46566e", "6b7d94", "a3b2c2", "dfe6ea", "c8402e", "e8b04a");
        public Color[] paletaSinalInfectado = Hex("07040a", "1c0b1a", "3a0f2a", "651237", "9b1b3a", "d63a3a", "ff7b54", "ffe0c2");

        Camera cam;
        ControlePrimeiraPessoa jogador;
        RenderTexture rt;
        Material material;
        GameObject tela;
        Camera camTela, camNitida;
        static EfeitoPixel instancia;
        const int CamadaImagem = 2; // "Ignore Raycast": só a câmera da imagem pixelada desenha esse canvas

        /// <summary>
        /// Câmera que desenha direto no monitor, no mesmo lugar da câmera do jogador. Serve de câmera de eventos para as
        /// telas no mundo (a câmera do jogador desenha numa textura pequena, então não serve para mirar o mouse).
        /// </summary>
        public static Camera CameraParaCliques()
        {
            if (instancia != null && instancia.camNitida != null) return instancia.camNitida;
            return Camera.main;
        }
        RawImage imagem;
        int larguraRT, alturaRT, telaLargura, telaAltura;
        float avisoAte;
        string aviso;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            instancia = this;
            jogador = GetComponentInParent<ControlePrimeiraPessoa>();
            if (shader == null) shader = Shader.Find("AIBox/PaletaPixel");
            material = CriarMaterial(paletaAtual);
            CriarTela();
            Atualizar(true);
        }

        void OnDisable()
        {
            if (cam != null) cam.targetTexture = null;
            if (tela != null) Destroy(tela);
            if (camNitida != null) Destroy(camNitida.gameObject);
            if (cam != null) cam.cullingMask = ~0;
            if (instancia == this) instancia = null;
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
            if (material != null) Destroy(material);
        }

        void CriarTela()
        {
            tela = new GameObject("Tela_Pixelada");
            // Alguma câmera precisa desenhar no monitor; esta só limpa de preto. A imagem vem do canvas.
            camTela = tela.AddComponent<Camera>();
            camTela.cullingMask = 1 << CamadaImagem;
            camTela.clearFlags = CameraClearFlags.SolidColor;
            camTela.backgroundColor = Color.black;
            camTela.depth = cam.depth + 10;

            // A imagem pixelada é desenhada pela câmera (e não por cima de tudo), para a câmera nítida poder desenhar depois.
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(tela.transform, false);
            canvas.gameObject.layer = CamadaImagem;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camTela;
            canvas.planeDistance = 1f;

            imagem = new GameObject("Imagem", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            imagem.transform.SetParent(canvas.transform, false);
            imagem.gameObject.layer = CamadaImagem;
            var r = imagem.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            imagem.raycastTarget = false;
            imagem.material = material;

            // Sentado à mesa: as telas do notebook e do PC dela (camada UI) saem nítidas, por cima da imagem pixelada.
            var goNitida = new GameObject("Camera_Telas_Nitidas");
            goNitida.transform.SetParent(cam.transform, false);
            camNitida = goNitida.AddComponent<Camera>();
            camNitida.clearFlags = CameraClearFlags.Depth;
            camNitida.cullingMask = 0;
            camNitida.depth = camTela.depth + 1;
            camNitida.enabled = false;
            // URP: câmera "overlay" empilhada na câmera da imagem pixelada (desenha por cima, sem limpar a cor).
            var dadosNitida = camNitida.GetUniversalAdditionalCameraData();
            dadosNitida.renderType = CameraRenderType.Overlay;
            dadosNitida.renderShadows = false;
            camTela.GetUniversalAdditionalCameraData().cameraStack.Add(camNitida);
        }

        [Tooltip("Liga a câmera nítida das telas mesmo sem o jogador sentado (o menu diegético usa no CRT).")]
        public bool forcarTelasNitidas;

        bool TelasNitidas() => forcarTelasNitidas || (jogador != null && jogador.Focado is MesaTrabalho mesa && mesa.Sentado);

        void Update()
        {
            var teclado = Keyboard.current;
            bool podeTeclar = jogador == null || !jogador.EmFoco || jogador.Focado == null || !jogador.Focado.UsaTeclado;
            if (teclado != null && podeTeclar)
            {
                if (teclado.pKey.wasPressedThisFrame)
                {
                    modo = (Modo)(((int)modo + 1) % 4);
                    Avisar(modo switch
                    {
                        Modo.PixelComPaleta => "Pixel + paleta",
                        Modo.PaletaSuave => "Pixel + paleta suave",
                        Modo.SoPixel => "Só pixel (sem paleta)",
                        _ => "Efeito desligado",
                    });
                }
                if (teclado.rightBracketKey.wasPressedThisFrame) MudarResolucao(+1);
                if (teclado.leftBracketKey.wasPressedThisFrame) MudarResolucao(-1);
            }
            Atualizar(false);
        }

        void MudarResolucao(int passo)
        {
            int i = System.Array.IndexOf(alturasDisponiveis, alturaPixels);
            if (i < 0) i = 0;
            i = Mathf.Clamp(i + passo, 0, alturasDisponiveis.Length - 1);
            alturaPixels = alturasDisponiveis[i];
            Avisar("Resolução: " + Mathf.RoundToInt(alturaPixels * (float)Screen.width / Screen.height) + " x " + alturaPixels);
        }

        void Avisar(string texto)
        {
            aviso = texto;
            avisoAte = Time.unscaledTime + 2f;
        }

        void Atualizar(bool forcar)
        {
            bool ligado = modo != Modo.Desligado;
            tela.SetActive(ligado);
            bool nitidas = ligado && TelasNitidas();
            int mascaraTelas = 1 << UIKit.CamadaTelas;
            cam.cullingMask = ~(1 << CamadaImagem) & (nitidas ? ~mascaraTelas : ~0);
            if (camNitida != null)
            {
                camNitida.enabled = nitidas;
                camNitida.cullingMask = nitidas ? mascaraTelas : 0;
                camNitida.fieldOfView = cam.fieldOfView;
                camNitida.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.01f);
                camNitida.farClipPlane = 5f;
            }
            if (!ligado)
            {
                cam.targetTexture = null;
                return;
            }

            int altura = Mathf.Max(60, alturaPixels);
            int largura = Mathf.Max(80, Mathf.RoundToInt(altura * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (forcar || rt == null || largura != larguraRT || altura != alturaRT
                || Screen.width != telaLargura || Screen.height != telaAltura)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = new RenderTexture(largura, altura, 24, RenderTextureFormat.ARGB32)
                {
                    filterMode = FilterMode.Point,
                    antiAliasing = 1,
                    name = "Imagem_Pixelada"
                };
                rt.Create();
                larguraRT = largura;
                alturaRT = altura;
                telaLargura = Screen.width;
                telaAltura = Screen.height;
                imagem.texture = rt;
            }
            cam.targetTexture = rt;

            material.SetVector("_Resolucao", new Vector4(larguraRT, alturaRT, 0f, 0f));
            material.SetFloat("_UsarPaleta", ValorPaleta(modo));
            material.SetFloat("_ForcaDither", forcaDither);
            material.SetFloat("_Paranoia", paranoia);
            material.SetFloat("_Infeccao", infeccao);
        }

        public void DefinirPaleta(Paleta p)
        {
            paletaAtual = p;
            if (material != null) AplicarPaleta(material, p);
        }

        /// <summary>Material pronto para uma paleta. Também usado pela ferramenta de capturas.</summary>
        public Material CriarMaterial(Paleta p)
        {
            var sh = shader != null ? shader : Shader.Find("AIBox/PaletaPixel");
            var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            m.SetFloat("_ForcaDither", forcaDither);
            m.SetFloat("_UsarPaleta", ValorPaleta(modo));
            AplicarPaleta(m, p);
            var inf = new Vector4[16];
            int ni = Mathf.Min(16, paletaSinalInfectado != null ? paletaSinalInfectado.Length : 0);
            for (int i = 0; i < 16; i++)
            {
                Color c = i < ni ? paletaSinalInfectado[i] : Color.black;
                inf[i] = new Vector4(c.r, c.g, c.b, 1f);
            }
            m.SetVectorArray("_CoresInf", inf);
            m.SetFloat("_NumCoresInf", Mathf.Max(1, ni));
            return m;
        }

        /// <summary>Valor de _UsarPaleta no shader: 0 sem paleta, 1 paleta dura, 2 paleta suave.</summary>
        public static float ValorPaleta(Modo m) => m == Modo.PixelComPaleta ? 1f : m == Modo.PaletaSuave ? 2f : 0f;

        void AplicarPaleta(Material m, Paleta p)
        {
            Color[] cores = p == Paleta.Noite ? paletaNoite : p == Paleta.SinalInfectado ? paletaSinalInfectado : paletaDia;
            var vetores = new Vector4[16];
            int n = Mathf.Min(16, cores != null ? cores.Length : 0);
            for (int i = 0; i < 16; i++)
            {
                Color c = i < n ? cores[i] : Color.black;
                vetores[i] = new Vector4(c.r, c.g, c.b, 1f); // valores sRGB, como no seletor de cor
            }
            m.SetVectorArray("_Cores", vetores);
            m.SetFloat("_NumCores", Mathf.Max(1, n));
        }

        void OnGUI()
        {
            if (Time.unscaledTime > avisoAte || string.IsNullOrEmpty(aviso)) return;
            float escala = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));
            var estilo = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperRight };
            estilo.normal.textColor = new Color(0.91f, 0.69f, 0.29f);
            GUI.Label(new Rect(0f, 36f, Screen.width / escala - 14f, 24f), aviso, estilo);
        }

        static Color[] Hex(params string[] codigos)
        {
            var cores = new Color[codigos.Length];
            for (int i = 0; i < codigos.Length; i++)
                ColorUtility.TryParseHtmlString("#" + codigos[i], out cores[i]);
            return cores;
        }
    }
}
