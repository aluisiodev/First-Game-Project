using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Só no editor, fora do Play: mostra o conteúdo do notebook e do terminal dela nas telas dos modelos,
    /// para dar para ver o resultado na Scene/Game sem rodar o jogo. Nada disso é salvo na cena.
    /// </summary>
    [ExecuteAlways]
    public class PreviaTelas : MonoBehaviour
    {
        public NotebookTrabalho notebook;
        public PCdaIA pcIA;
        [Tooltip("Desligue para ver as telas como ficam antes do jogo montar o conteúdo.")]
        public bool mostrar = true;

#if UNITY_EDITOR
        bool agendado;

        void OnEnable()
        {
            if (Application.isPlaying) return;
            Agendar();
        }

        void OnValidate()
        {
            if (Application.isPlaying) return;
            Agendar();
        }

        void Agendar()
        {
            if (agendado) return;
            agendado = true;
            // Montar UI durante OnEnable/OnValidate dá erro no editor: espera o próximo tique.
            UnityEditor.EditorApplication.delayCall += Montar;
        }

        void Montar()
        {
            agendado = false;
            if (this == null || Application.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!isActiveAndEnabled || !mostrar) { Limpar(); return; }
            if (notebook != null) notebook.MontarPrevia();
            if (pcIA != null) pcIA.MontarPrevia();
            UnityEditor.SceneView.RepaintAll();
        }

        void OnDisable() => Limpar();

        void Limpar()
        {
            if (Application.isPlaying) return;
            if (notebook != null) notebook.LimparPrevia();
            if (pcIA != null) pcIA.LimparPrevia();
        }
#endif
    }
}
