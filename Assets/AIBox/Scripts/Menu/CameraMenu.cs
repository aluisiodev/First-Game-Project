using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Câmera do menu: segura a câmera principal (a cabeça do jogador) num plano fixo de cinema,
    /// com um olhar bem sutil que segue o mouse, e faz a viagem até os olhos do protagonista.
    /// Não cria câmera nova: só escreve a pose da câmera que já existe, depois do controle do jogador.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraMenu : MonoBehaviour
    {
        [Tooltip("A câmera principal (cabeça do jogador).")]
        public Transform cabeca;
        [Tooltip("Objeto vazio com a pose do menu. Mova no editor para ajustar o enquadramento.")]
        public Transform vista;
        [Tooltip("Campo de visão vertical no menu (graus).")]
        public float campoDeVisao = 60f;
        [Tooltip("Quanto o olhar gira seguindo o mouse (graus para os lados, graus para cima/baixo).")]
        public Vector2 olharMaximo = new Vector2(4f, 2.5f);
        [Tooltip("Rapidez com que o olhar alcança o mouse (menor = mais preguiçoso).")]
        public float suavidade = 2.5f;
        [Tooltip("Respiração: deslocamento vertical em metros.")]
        public float respiracao = 0.004f;

        public bool Ativa { get; private set; }
        public bool Viajando { get; private set; }

        Camera cam;
        float campoDoJogo;
        Vector2 olhar;
        Vector3 origemPos, destinoPos;
        Quaternion origemRot, destinoRot;
        float origemCampo, destinoCampo;
        float inicioViagem, duracaoViagem;
        Action aoChegar;
        Transform vistaDe;
        float inicioTroca, duracaoTroca, campoDe, campoPara;

        /// <summary>Coloca a câmera no plano do menu.</summary>
        public void Mostrar()
        {
            if (cabeca == null || vista == null) return;
            cam = cabeca.GetComponent<Camera>();
            if (cam != null)
            {
                campoDoJogo = cam.fieldOfView;
                cam.fieldOfView = campoDeVisao;
            }
            olhar = AlvoDoOlhar();
            Ativa = true;
            Viajando = false;
            AplicarPoseDoMenu();
        }

        /// <summary>
        /// Desliza do plano atual para outro plano do menu (da porta até o CRT, por exemplo), sem parar o olhar com o mouse.
        /// </summary>
        public void TrocarVista(Transform nova, float duracao, float novoCampo)
        {
            if (!Ativa || nova == null) { if (nova != null) vista = nova; return; }
            vistaDe = vista;
            vista = nova;
            campoDe = cam != null ? cam.fieldOfView : campoDeVisao;
            campoPara = novoCampo;
            inicioTroca = Time.time;
            duracaoTroca = Mathf.Max(0.05f, duracao);
        }

        /// <summary>Viaja do plano do menu até a pose dada (em coordenadas do mundo) e avisa na chegada.</summary>
        public void IrAte(Vector3 posicao, Quaternion rotacao, float duracao, Action chegou)
        {
            if (!Ativa || cabeca == null) { chegou?.Invoke(); return; }
            origemPos = cabeca.position;
            origemRot = cabeca.rotation;
            origemCampo = cam != null ? cam.fieldOfView : campoDeVisao;
            destinoPos = posicao;
            destinoRot = rotacao;
            destinoCampo = campoDoJogo > 1f ? campoDoJogo : origemCampo;
            inicioViagem = Time.time;
            duracaoViagem = Mathf.Max(0.05f, duracao);
            aoChegar = chegou;
            Viajando = true;
        }

        /// <summary>Solta a câmera na hora (sem viagem) e devolve o campo de visão do jogo.</summary>
        public void Soltar()
        {
            if (!Ativa) return;
            Ativa = false;
            Viajando = false;
            aoChegar = null;
            if (cam != null && campoDoJogo > 1f) cam.fieldOfView = campoDoJogo;
        }

        void LateUpdate()
        {
            if (!Ativa || cabeca == null) return;

            if (Viajando)
            {
                float t = Mathf.Clamp01((Time.time - inicioViagem) / duracaoViagem);
                float s = t * t * (3f - 2f * t); // ease in-out
                cabeca.SetPositionAndRotation(Vector3.Lerp(origemPos, destinoPos, s), Quaternion.Slerp(origemRot, destinoRot, s));
                if (cam != null) cam.fieldOfView = Mathf.Lerp(origemCampo, destinoCampo, s);
                if (t >= 1f)
                {
                    var acao = aoChegar;
                    Soltar();
                    acao?.Invoke();
                }
                return;
            }

            float k = 1f - Mathf.Exp(-suavidade * Time.unscaledDeltaTime);
            olhar = Vector2.Lerp(olhar, AlvoDoOlhar(), k);
            AplicarPoseDoMenu();
        }

        void AplicarPoseDoMenu()
        {
            Vector3 basePos = vista.position;
            Quaternion baseRot = vista.rotation;
            if (vistaDe != null)
            {
                float t = Mathf.Clamp01((Time.time - inicioTroca) / duracaoTroca);
                float s = t * t * (3f - 2f * t);
                basePos = Vector3.Lerp(vistaDe.position, vista.position, s);
                baseRot = Quaternion.Slerp(vistaDe.rotation, vista.rotation, s);
                if (cam != null) cam.fieldOfView = Mathf.Lerp(campoDe, campoPara, s);
                if (t >= 1f) vistaDe = null;
            }
            Quaternion rot = baseRot * Quaternion.Euler(-olhar.y, olhar.x, 0f);
            Vector3 pos = basePos + Vector3.up * (Mathf.Sin(Time.time * 1.3f) * respiracao);
            cabeca.SetPositionAndRotation(pos, rot);
        }

        /// <summary>Posição do mouse na tela (-1 a 1) virada em graus de olhar.</summary>
        Vector2 AlvoDoOlhar()
        {
            var mouse = Mouse.current;
            if (mouse == null || Screen.width <= 0 || Screen.height <= 0) return Vector2.zero;
            Vector2 p = mouse.position.ReadValue();
            float x = Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f);
            float y = Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f);
            return new Vector2(x * olharMaximo.x, y * olharMaximo.y);
        }
    }
}
