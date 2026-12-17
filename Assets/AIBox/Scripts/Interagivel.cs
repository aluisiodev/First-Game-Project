using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Marca um objeto que o jogador pode mirar. Por enquanto só mostra o nome na tela.
    /// </summary>
    public class Interagivel : MonoBehaviour
    {
        [Tooltip("Texto mostrado quando o jogador mira no objeto.")]
        public string nome = "Objeto";
    }
}
