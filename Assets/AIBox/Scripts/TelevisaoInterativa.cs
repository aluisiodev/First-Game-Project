using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// TV de tubo: E para sentar e assistir; setas (ou A / D) trocam de canal; E ou Esc para sair.
    /// Canais com textura nula viram chuvisco. O último "canal" é a TV desligada.
    /// </summary>
    public class TelevisaoInterativa : Interagivel
    {
        public Renderer tela;
        public Transform pontoVista;
        public Light brilho;
        public Texture[] canais;
        public string[] nomesCanais;
        [Tooltip("Imagem do Jornal 24H em cada dia (vai para o canal 1).")]
        public Texture[] jornalPorDia;
        public EstadoJogo estado;
        public int canal;

        Material materialTela;
        Texture2D chuvisco;
        Color32[] pixelsChuvisco;
        float proximoChuvisco;
        ControlePrimeiraPessoa jogador;
        float mostrarCanalAte;
        GUIStyle estiloCanal;

        public override string Acao => "Ver TV";
        public override string DicaFoco => "Setas ou A / D: trocar canal   ·   E ou Esc: levantar";

        bool Desligada => canal >= Total - 1;

        /// <summary>Começo de cada dia: jornal do dia no canal 1 e a TV desligada.</summary>
        public void DefinirDia(int d)
        {
            if (jornalPorDia != null && canais != null && canais.Length > 0 && d - 1 < jornalPorDia.Length && jornalPorDia[d - 1] != null)
                canais[0] = jornalPorDia[d - 1];
            canal = Total - 1;
            MostrarCanal();
        }

        /// <summary>A TV liga sozinha: no chuvisco ou no canal do governo.</summary>
        public void LigarSozinha(bool noChuvisco)
        {
            int alvo = 1;
            if (noChuvisco && canais != null)
                for (int i = 0; i < canais.Length; i++) if (canais[i] == null) { alvo = i; break; }
            canal = Mathf.Clamp(alvo, 0, Total - 2);
            MostrarCanal();
        }

        Texture externa;

        /// <summary>O videogame usa a TV: mostra a imagem dele até PararExterno().</summary>
        public void MostrarExterno(Texture t)
        {
            externa = t;
            MostrarCanal();
        }

        public void PararExterno()
        {
            externa = null;
            MostrarCanal();
        }

        public void Desligar()
        {
            externa = null;
            canal = Total - 1;
            MostrarCanal();
        }

        string Legenda()
        {
            if (Desligada) return null;
            if (canal == 0) return estado != null ? RoteiroDias.Manchete(estado.dia) : null;
            if (canal == 1) return "Conselho de Pausa de IA, Resolução 7: uso de IA não licenciada é crime. Denuncie: 0800-PAUSA.";
            return "(chiado)";
        }
        int Total => (canais != null ? canais.Length : 0) + 1; // + "desligada"

        void Start()
        {
            if (tela != null) materialTela = tela.material; // cópia só desta TV
            chuvisco = new Texture2D(64, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Chuvisco" };
            pixelsChuvisco = new Color32[64 * 48];
            MostrarCanal();
        }

        void OnDestroy()
        {
            if (chuvisco != null) Destroy(chuvisco);
            if (materialTela != null) Destroy(materialTela);
        }

        public override void Interagir(ControlePrimeiraPessoa quem)
        {
            jogador = quem;
            quem.Focar(this, pontoVista != null ? pontoVista : transform, false);
            mostrarCanalAte = Time.time + 2f;
        }

        public override void AoSairDoFoco() { }

        void Update()
        {
            bool focada = jogador != null && jogador.Focado == this;
            var teclado = Keyboard.current;
            if (focada && teclado != null)
            {
                if (teclado.rightArrowKey.wasPressedThisFrame || teclado.dKey.wasPressedThisFrame) Trocar(+1);
                if (teclado.leftArrowKey.wasPressedThisFrame || teclado.aKey.wasPressedThisFrame) Trocar(-1);
                if (teclado.eKey.wasPressedThisFrame && Time.frameCount != jogador.QuadroInicioFoco) jogador.SairDoFoco();
            }

            if (!Desligada && canais[canal] == null && Time.time >= proximoChuvisco)
            {
                proximoChuvisco = Time.time + 0.06f;
                for (int i = 0; i < pixelsChuvisco.Length; i++)
                {
                    byte v = (byte)Random.Range(20, 235);
                    pixelsChuvisco[i] = new Color32(v, v, v, 255);
                }
                chuvisco.SetPixels32(pixelsChuvisco);
                chuvisco.Apply(false);
            }
        }

        void Trocar(int passo)
        {
            canal = (canal + passo + Total) % Total;
            mostrarCanalAte = Time.time + 2f;
            MostrarCanal();
        }

        void MostrarCanal()
        {
            if (materialTela == null) return;
            if (externa != null)
            {
                materialTela.SetTexture("_BaseMap", externa);
                materialTela.SetTexture("_MainTex", externa);
                if (brilho != null) brilho.enabled = true;
                return;
            }
            Texture tex = Desligada ? Texture2D.blackTexture : (canais[canal] != null ? canais[canal] : chuvisco);
            materialTela.SetTexture("_BaseMap", tex);
            materialTela.SetTexture("_MainTex", tex);
            if (brilho != null) brilho.enabled = !Desligada;
        }

        GUIStyle estiloLegenda;

        void OnGUI()
        {
            if (jogador == null || jogador.Focado != this) return;
            string legenda = Legenda();
            if (!string.IsNullOrEmpty(legenda))
            {
                if (estiloLegenda == null)
                {
                    estiloLegenda = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                    estiloLegenda.normal.textColor = new Color(1f, 0.97f, 0.9f);
                }
                float esc = Mathf.Max(0.5f, Screen.height / 720f);
                GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1f));
                float largura = Screen.width / esc, altura = Screen.height / esc;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(largura * 0.15f, altura - 120f, largura * 0.7f, 64f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(largura * 0.15f + 12f, altura - 118f, largura * 0.7f - 24f, 60f), legenda, estiloLegenda);
            }
            if (Time.time > mostrarCanalAte) return;
            if (estiloCanal == null)
            {
                estiloCanal = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                estiloCanal.normal.textColor = new Color(0.55f, 1f, 0.55f);
            }
            float escala = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));
            string texto = Desligada ? "DESLIGADA" :
                $"CANAL {canal + 1}  {(nomesCanais != null && canal < nomesCanais.Length ? nomesCanais[canal] : "")}";
            GUI.Label(new Rect(30f, 60f, 700f, 32f), texto, estiloCanal);
        }
    }
}
