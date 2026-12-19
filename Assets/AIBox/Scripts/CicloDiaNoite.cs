using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Luz de dia ou de noite (quem decide é o relógio do EstadoJogo). Protótipo: só luz, céu e neblina.
    /// Depois, cada fase vai ganhar a sua paleta (VHS lavado de dia, Noite azul à noite).
    /// </summary>
    public class CicloDiaNoite : MonoBehaviour
    {
        public Light sol;
        [Tooltip("Luzes que só acendem à noite (luminária, etc.).")]
        public Light[] luzesNoite;
        [Tooltip("Luzes que só ficam acesas de dia (claridade do céu pela janela, etc.).")]
        public Light[] luzesDia;
        [Tooltip("Objetos que só aparecem à noite (janelas acesas da cidade, etc.).")]
        public GameObject[] objetosNoite;
        [Tooltip("Brilho das telas (IA, notebook, TV). De dia ficam mais fracos, à noite dominam o quarto.")]
        public Light[] brilhosTela;
        public float[] intensidadesBrilho;
        [Range(0f, 1f)] public float fatorBrilhoDia = 0.25f;
        public Camera cameraJogador;
        [Tooltip("Troca a paleta do efeito de pixel junto com o dia/noite.")]
        public EfeitoPixel efeitoPixel;
        [Tooltip("Para não trocar dia/noite enquanto o jogador digita no notebook.")]
        public ControlePrimeiraPessoa jogador;
        public bool noite;

        public Color corSolDia = new Color(1f, 0.92f, 0.8f);
        public float intensidadeSolDia = 3.0f;
        public Color corLua = new Color(0.5f, 0.6f, 0.95f);
        public float intensidadeLua = 0.25f;

        public Color ambienteDia = new Color(0.34f, 0.35f, 0.37f);
        public Color ambienteNoite = new Color(0.035f, 0.045f, 0.08f);
        public Color ceuDia = new Color(0.66f, 0.74f, 0.82f);
        public Color ceuNoite = new Color(0.025f, 0.035f, 0.07f);

        void Start() => Aplicar();

        public void Aplicar()
        {
            if (sol != null)
            {
                sol.color = noite ? corLua : corSolDia;
                sol.intensity = noite ? intensidadeLua : intensidadeSolDia;
            }

            if (luzesNoite != null)
                foreach (var luz in luzesNoite)
                    if (luz != null) luz.enabled = noite;

            if (luzesDia != null)
                foreach (var luz in luzesDia)
                    if (luz != null) luz.enabled = !noite;

            if (objetosNoite != null)
                foreach (var objeto in objetosNoite)
                    if (objeto != null) objeto.SetActive(noite);

            if (brilhosTela != null && intensidadesBrilho != null)
                for (int i = 0; i < brilhosTela.Length && i < intensidadesBrilho.Length; i++)
                    if (brilhosTela[i] != null)
                        brilhosTela[i].intensity = intensidadesBrilho[i] * (noite ? 1f : fatorBrilhoDia);

            RenderSettings.ambientLight = noite ? ambienteNoite : ambienteDia;
            Color ceu = noite ? ceuNoite : ceuDia;
            RenderSettings.fogColor = ceu;
            if (cameraJogador != null) cameraJogador.backgroundColor = ceu;
            if (efeitoPixel != null) efeitoPixel.DefinirPaleta(noite ? EfeitoPixel.Paleta.Noite : EfeitoPixel.Paleta.Dia);
        }
    }
}
