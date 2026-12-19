using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Coisa do prédio fora do apartamento (elevador, escada, porta do vizinho...): só gera um pensamento.
    /// Um texto por dia (o último se repete); paranoia opcional.
    /// </summary>
    public class ObjetoDoPredio : Interagivel
    {
        public EstadoJogo estado;
        public string acao = "Olhar";
        [TextArea] public string[] pensamentosPorDia;
        public float paranoia;

        public override string Acao => acao;

        public override void Interagir(ControlePrimeiraPessoa jogador)
        {
            if (estado == null) estado = FindAnyObjectByType<EstadoJogo>();
            if (estado == null || pensamentosPorDia == null || pensamentosPorDia.Length == 0) return;
            int i = Mathf.Clamp(estado.dia - 1, 0, pensamentosPorDia.Length - 1);
            if (paranoia > 0f) estado.AdicionarParanoia(paranoia, false);
            estado.Pensar(pensamentosPorDia[i], 4.5f);
        }
    }
}
