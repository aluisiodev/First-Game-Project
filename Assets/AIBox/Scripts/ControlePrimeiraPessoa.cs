using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Controle simples em primeira pessoa (protótipo).
    /// WASD anda, mouse olha, Shift corre, Esc solta o mouse, clique prende de novo.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControlePrimeiraPessoa : MonoBehaviour
    {
        public Transform cabeca;
        public float velocidade = 2.0f;
        public float multiplicadorCorrida = 1.6f;
        [Tooltip("Graus por pixel de movimento do mouse.")]
        public float sensibilidade = 0.1f;
        public float alcanceMira = 2.5f;

        CharacterController controlador;
        float inclinacao;
        float velocidadeVertical;
        Interagivel alvo;
        GUIStyle estiloRotulo, estiloAjuda;

        void Start()
        {
            controlador = GetComponent<CharacterController>();
            if (cabeca == null && Camera.main != null) cabeca = Camera.main.transform;
            PrenderCursor(true);
        }

        static void PrenderCursor(bool prender)
        {
            Cursor.lockState = prender ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !prender;
        }

        void Update()
        {
            var teclado = Keyboard.current;
            var mouse = Mouse.current;
            if (teclado == null || mouse == null) return;

            if (teclado.escapeKey.wasPressedThisFrame) PrenderCursor(false);
            if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) PrenderCursor(true);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue() * sensibilidade;
                transform.Rotate(0f, delta.x, 0f);
                inclinacao = Mathf.Clamp(inclinacao - delta.y, -85f, 85f);
                if (cabeca != null) cabeca.localEulerAngles = new Vector3(inclinacao, 0f, 0f);
            }

            Vector2 entrada = Vector2.zero;
            if (teclado.wKey.isPressed) entrada.y += 1f;
            if (teclado.sKey.isPressed) entrada.y -= 1f;
            if (teclado.dKey.isPressed) entrada.x += 1f;
            if (teclado.aKey.isPressed) entrada.x -= 1f;

            Vector3 direcao = transform.forward * entrada.y + transform.right * entrada.x;
            if (direcao.sqrMagnitude > 1f) direcao.Normalize();
            float rapidez = teclado.leftShiftKey.isPressed ? velocidade * multiplicadorCorrida : velocidade;

            if (controlador.isGrounded && velocidadeVertical < 0f) velocidadeVertical = -1f;
            velocidadeVertical += Physics.gravity.y * Time.deltaTime;

            controlador.Move((direcao * rapidez + Vector3.up * velocidadeVertical) * Time.deltaTime);

            alvo = null;
            if (cabeca != null && Physics.Raycast(cabeca.position, cabeca.forward, out RaycastHit acerto, alcanceMira,
                    ~0, QueryTriggerInteraction.Collide))
            {
                alvo = acerto.collider.GetComponentInParent<Interagivel>();
            }
        }

        void OnGUI()
        {
            if (estiloRotulo == null)
            {
                estiloRotulo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
                estiloRotulo.normal.textColor = Color.white;
                estiloAjuda = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                estiloAjuda.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            }

            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (alvo != null)
                GUI.Label(new Rect(0f, cy + 24f, Screen.width, 30f), alvo.nome, estiloRotulo);

            GUI.Label(new Rect(12f, 10f, 700f, 24f),
                "WASD andar  ·  Mouse olhar  ·  Shift correr  ·  N dia/noite  ·  Esc soltar o mouse", estiloAjuda);
        }
    }
}
