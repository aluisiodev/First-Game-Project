using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Alterna entre dia e noite (tecla N). Protótipo: só luz, céu e neblina.
    /// Depois, cada fase vai ganhar a sua paleta (VHS lavado de dia, Noite azul à noite).
    /// </summary>
    public class CicloDiaNoite : MonoBehaviour
    {
        public Light sol;
        [Tooltip("Luzes que só acendem à noite (luminária, etc.).")]
        public Light[] luzesNoite;
        public Camera cameraJogador;
        public bool noite;

        public Color corSolDia = new Color(1f, 0.92f, 0.8f);
        public float intensidadeSolDia = 2.2f;
        public Color corLua = new Color(0.5f, 0.6f, 0.95f);
        public float intensidadeLua = 0.25f;

        public Color ambienteDia = new Color(0.40f, 0.39f, 0.38f);
        public Color ambienteNoite = new Color(0.035f, 0.045f, 0.08f);
        public Color ceuDia = new Color(0.66f, 0.74f, 0.82f);
        public Color ceuNoite = new Color(0.025f, 0.035f, 0.07f);

        void Start() => Aplicar();

        void Update()
        {
            var teclado = Keyboard.current;
            if (teclado != null && teclado.nKey.wasPressedThisFrame)
            {
                noite = !noite;
                Aplicar();
            }
        }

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

            RenderSettings.ambientLight = noite ? ambienteNoite : ambienteDia;
            Color ceu = noite ? ceuNoite : ceuDia;
            RenderSettings.fogColor = ceu;
            if (cameraJogador != null) cameraJogador.backgroundColor = ceu;
        }
    }
}
