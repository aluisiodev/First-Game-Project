using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// O InputField da Unity desfaz tudo o que foi digitado quando se aperta Esc. Aqui Esc é "levantar da mesa",
    /// então este componente devolve o texto no quadro seguinte. Para trocar o texto por código, use Definir.
    /// </summary>
    [RequireComponent(typeof(InputField))]
    public class GuardaNoEsc : MonoBehaviour
    {
        InputField campo;
        string ultimo = "";
        bool devolver;

        /// <summary>Põe a proteção num campo (sem Awake: a tela é montada com janelas fechadas e também fora do Play).</summary>
        public static GuardaNoEsc Em(InputField campo)
        {
            var g = campo.gameObject.AddComponent<GuardaNoEsc>();
            g.campo = campo;
            g.ultimo = campo.text;
            g.Escutar();
            return g;
        }

        void Escutar()
        {
            campo.onValueChanged.AddListener(v =>
            {
                // wasCanceled só fica ligado entre o Esc e o próximo foco: a única mudança possível aí é o "desfazer".
                if (campo.wasCanceled) devolver = true;
                else ultimo = v;
            });
        }

        public void Definir(string texto)
        {
            ultimo = texto ?? "";
            devolver = false;
            campo.SetTextWithoutNotify(ultimo);
        }

        /// <summary>O texto digitado, mesmo no quadro em que o Esc desfez o campo.</summary>
        public string Texto => ultimo;

        void LateUpdate()
        {
            if (!devolver) return;
            devolver = false;
            campo.SetTextWithoutNotify(ultimo);
        }
    }
}
