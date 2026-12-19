using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Controle em primeira pessoa (protótipo).
    /// WASD anda, mouse olha, Shift corre, E usa o objeto na mira, Esc sai do foco / solta o mouse.
    /// "Foco" = a câmera vai até um ponto de vista do objeto (TV, notebook) e o jogador para de andar.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControlePrimeiraPessoa : MonoBehaviour
    {
        public Transform cabeca;
        [Tooltip("Altura dos olhos em metros (1,45 ≈ pessoa de 1,58 m).")]
        public float alturaOlhos = 1.45f;
        public float velocidade = 1.8f;
        public float multiplicadorCorrida = 1.6f;
        [Tooltip("Graus por pixel de movimento do mouse.")]
        public float sensibilidade = 0.1f;
        public float alcanceMira = 2.2f;
        [Tooltip("Rapidez da câmera indo/voltando do foco.")]
        public float rapidezFoco = 7f;
        [Tooltip("Para travar o jogador durante telas de texto e no fim de jogo.")]
        public EstadoJogo estado;

        CharacterController controlador;
        float inclinacao;
        float velocidadeVertical;
        Interagivel alvo;
        GUIStyle estiloRotulo, estiloAcao, estiloAjuda, estiloDica;
        int framesIgnorarMouse;

        Interagivel focado;
        Transform pontoFoco;
        bool voltandoDoFoco;
        int quadroInicioFoco;
        bool estavaBloqueado;

        /// <summary>Verdadeiro enquanto a câmera está num objeto (ou voltando dele). Outros scripts usam para ignorar teclas.</summary>
        public bool EmFoco => focado != null || voltandoDoFoco;
        public Interagivel Focado => focado;
        /// <summary>Quadro em que o foco começou (para o mesmo E não entrar e sair de uma vez).</summary>
        public int QuadroInicioFoco => quadroInicioFoco;

        void Start()
        {
            controlador = GetComponent<CharacterController>();
            if (cabeca == null && Camera.main != null) cabeca = Camera.main.transform;
            if (cabeca != null) cabeca.localPosition = new Vector3(0f, alturaOlhos, 0f);
            PrenderCursor(true);
        }

        void PrenderCursor(bool prender)
        {
            Cursor.lockState = prender ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !prender;
            // Ao prender, o cursor "pula" para o centro e o mouse acusa um movimento enorme. Ignora esses quadros.
            if (prender) framesIgnorarMouse = 3;
        }

        /// <summary>Leva a câmera até o ponto de vista do objeto.</summary>
        public void Focar(Interagivel quem, Transform ponto, bool soltarMouse)
        {
            focado = quem;
            pontoFoco = ponto;
            voltandoDoFoco = false;
            quadroInicioFoco = Time.frameCount;
            alvo = null;
            if (soltarMouse) PrenderCursor(false);
        }

        /// <summary>Muda o ponto de vista sem sair do foco (ex.: aproximar de uma das telas da mesa).</summary>
        public void TrocarPontoFoco(Transform ponto)
        {
            if (focado != null && ponto != null) pontoFoco = ponto;
        }

        /// <summary>Leva o jogador a um ponto (acordar na cama, etc.).</summary>
        public void Teleportar(Transform ponto)
        {
            if (ponto == null) return;
            if (focado != null) SairDoFoco();
            voltandoDoFoco = false;
            if (controlador == null) controlador = GetComponent<CharacterController>();
            controlador.enabled = false;
            transform.SetPositionAndRotation(ponto.position, Quaternion.Euler(0f, ponto.eulerAngles.y, 0f));
            controlador.enabled = true;
            inclinacao = 0f;
            velocidadeVertical = 0f;
            if (cabeca != null)
            {
                cabeca.localPosition = new Vector3(0f, alturaOlhos, 0f);
                cabeca.localEulerAngles = Vector3.zero;
            }
        }

        public void SairDoFoco()
        {
            if (focado == null) return;
            var quem = focado;
            focado = null;
            pontoFoco = null;
            voltandoDoFoco = true;
            PrenderCursor(true);
            quem.AoSairDoFoco();
        }

        void Update()
        {
            var teclado = Keyboard.current;
            var mouse = Mouse.current;
            if (teclado == null || mouse == null) return;

            bool bloqueado = estado != null && estado.Bloqueado;
            if (bloqueado)
            {
                estavaBloqueado = true;
                alvo = null;
                return;
            }
            if (estavaBloqueado)
            {
                estavaBloqueado = false;
                if (focado == null) PrenderCursor(true);
            }

            if (focado != null)
            {
                if (teclado.escapeKey.wasPressedThisFrame && focado.PodeSairDoFoco) SairDoFoco();
                return; // parado enquanto olha a TV / usa o notebook
            }
            if (voltandoDoFoco) return;

            bool estavaPreso = Cursor.lockState == CursorLockMode.Locked;
            if (teclado.escapeKey.wasPressedThisFrame) PrenderCursor(false);
            if (mouse.leftButton.wasPressedThisFrame && !estavaPreso) PrenderCursor(true);

            if (framesIgnorarMouse > 0)
            {
                framesIgnorarMouse--;
            }
            else if (Cursor.lockState == CursorLockMode.Locked)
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

            bool usar = teclado.eKey.wasPressedThisFrame || (estavaPreso && mouse.leftButton.wasPressedThisFrame);
            if (usar && alvo != null && alvo.Acao != null) alvo.Interagir(this);
        }

        void LateUpdate()
        {
            if (cabeca == null) return;
            float t = 1f - Mathf.Exp(-rapidezFoco * Time.deltaTime);

            if (focado != null && pontoFoco != null)
            {
                cabeca.SetPositionAndRotation(
                    Vector3.Lerp(cabeca.position, pontoFoco.position, t),
                    Quaternion.Slerp(cabeca.rotation, pontoFoco.rotation, t));
            }
            else if (voltandoDoFoco)
            {
                Vector3 posFinal = transform.TransformPoint(new Vector3(0f, alturaOlhos, 0f));
                Quaternion rotFinal = transform.rotation * Quaternion.Euler(inclinacao, 0f, 0f);
                cabeca.SetPositionAndRotation(
                    Vector3.Lerp(cabeca.position, posFinal, t),
                    Quaternion.Slerp(cabeca.rotation, rotFinal, t));
                if ((cabeca.position - posFinal).sqrMagnitude < 0.0001f && Quaternion.Angle(cabeca.rotation, rotFinal) < 0.5f)
                {
                    cabeca.localPosition = new Vector3(0f, alturaOlhos, 0f);
                    cabeca.localEulerAngles = new Vector3(inclinacao, 0f, 0f);
                    voltandoDoFoco = false;
                }
            }
        }

        void OnGUI()
        {
            if (estiloRotulo == null)
            {
                estiloRotulo = new GUIStyle(GUI.skin.label) { font = UIKit.FonteTextos(), alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                estiloRotulo.normal.textColor = Color.white;
                estiloAcao = new GUIStyle(estiloRotulo) { fontSize = 15 };
                estiloAcao.normal.textColor = new Color(0.91f, 0.69f, 0.29f);
                estiloAjuda = new GUIStyle(GUI.skin.label) { font = UIKit.FonteTextos(), fontSize = 13 };
                estiloAjuda.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
                estiloDica = new GUIStyle(estiloRotulo) { fontSize = 14 };
                estiloDica.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            }

            // Escala a interface pela altura da tela (720 p = 1x), para o texto ter o mesmo tamanho em qualquer resolução.
            float escala = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));
            float largura = Screen.width / escala, altura = Screen.height / escala;
            float cx = largura * 0.5f, cy = altura * 0.5f;

            if (estado != null && estado.Bloqueado) return;
            if (focado != null)
            {
                if (!string.IsNullOrEmpty(focado.DicaFoco))
                    GUI.Label(new Rect(0f, altura - 40f, largura, 30f), focado.DicaFoco, estiloDica);
                return;
            }
            if (voltandoDoFoco) return;

            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (alvo != null)
            {
                GUI.Label(new Rect(0f, cy + 20f, largura, 26f), alvo.NomeExibido, estiloRotulo);
                if (alvo.Acao != null)
                    GUI.Label(new Rect(0f, cy + 44f, largura, 22f), "[E] " + alvo.Acao, estiloAcao);
            }

            GUI.Label(new Rect(12f, altura - 26f, largura - 24f, 22f),
                "WASD andar · Mouse olhar · Shift correr · E usar · Esc soltar o mouse · P efeito · [ ] resolução · teste: F8 +1 hora, F9 fim do dia",
                estiloAjuda);
        }
    }
}
