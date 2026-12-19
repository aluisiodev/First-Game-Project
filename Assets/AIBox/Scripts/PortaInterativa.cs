using UnityEngine;

namespace AIBox
{
    /// <summary>Porta com dobradiça: E abre e fecha.</summary>
    public class PortaInterativa : Interagivel
    {
        [Tooltip("Objeto girado (pivô na dobradiça). A folha da porta é filha dele.")]
        public Transform dobradica;
        public float anguloAberta = -100f;
        public bool aberta = true;
        public float grausPorSegundo = 240f;
        float angulo;

        public override string Acao => aberta ? "Fechar a porta" : "Abrir a porta";

        void Start()
        {
            angulo = aberta ? anguloAberta : 0f;
            Aplicar();
        }

        public override void Interagir(ControlePrimeiraPessoa jogador) => aberta = !aberta;

        void Update()
        {
            float alvo = aberta ? anguloAberta : 0f;
            if (Mathf.Approximately(angulo, alvo)) return;
            angulo = Mathf.MoveTowards(angulo, alvo, grausPorSegundo * Time.deltaTime);
            Aplicar();
        }

        void Aplicar()
        {
            if (dobradica != null) dobradica.localEulerAngles = new Vector3(0f, angulo, 0f);
        }
    }
}
