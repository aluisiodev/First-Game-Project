using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// A porta do apartamento: abre para o corredor do 22º andar (cobertura).
    /// Abre de verdade, mas o protagonista não desce: o elevador e a escada só dão pensamentos.
    /// </summary>
    public class PortaDoApartamento : PortaInterativa
    {
        public EstadoJogo estado;
        int diaQueAbriu;

        public override string Acao => aberta ? "Fechar a porta" : "Abrir a porta (corredor do prédio)";

        public override void Interagir(ControlePrimeiraPessoa jogador)
        {
            base.Interagir(jogador);
            if (!aberta || estado == null || diaQueAbriu == estado.dia) return;
            diaQueAbriu = estado.dia;
            estado.Pensar(estado.dia switch
            {
                1 => "Faz 41 dias que eu não passo desta porta. O corredor tem cheiro de desinfetante.",
                2 => "Lá embaixo tem o Conselho, câmera em todo poste, gente. Aqui em cima tem ela.",
                _ => "Segunda-feira essa porta vai abrir pelo lado de fora.",
            }, 4.5f);
        }
    }
}
