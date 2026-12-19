using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Objeto que o jogador pode mirar. Mostra o nome; as classes filhas (TV, notebook...) acrescentam uma ação com E.
    /// </summary>
    public class Interagivel : MonoBehaviour
    {
        [Tooltip("Texto mostrado quando o jogador mira no objeto.")]
        public string nome = "Objeto";

        /// <summary>Nome mostrado na mira (pode mudar com o estado: "PC velho (desligado)").</summary>
        public virtual string NomeExibido => nome;

        /// <summary>Verdadeiro quando o objeto em foco recebe digitação (teclas do jogo ficam desligadas).</summary>
        public virtual bool UsaTeclado => false;

        /// <summary>Falso enquanto o objeto não deixa sair (ex.: no meio de uma chamada).</summary>
        public virtual bool PodeSairDoFoco => true;

        /// <summary>Texto da ação (ex.: "Ver TV"). Nulo = só mostra o nome.</summary>
        public virtual string Acao => null;

        /// <summary>Dica mostrada embaixo da tela enquanto o jogador está "focado" neste objeto.</summary>
        public virtual string DicaFoco => "Esc: sair";

        /// <summary>Chamado quando o jogador aperta E (ou clica) mirando aqui.</summary>
        public virtual void Interagir(ControlePrimeiraPessoa jogador) { }

        /// <summary>Chamado quando o jogador sai do foco (Esc).</summary>
        public virtual void AoSairDoFoco() { }
    }
}
