using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Unity's InputField undoes everything that was typed when Esc is pressed. Here Esc means "leave the desk",
    /// so this component puts the text back on the next frame. To change the text by code, use Set.
    /// </summary>
    [RequireComponent(typeof(InputField))]
    public class KeepOnEscape : MonoBehaviour
    {
        InputField field;
        string last = "";
        bool giveBack;

        /// <summary>Adds the protection to a field (no Awake: the screen is built with closed windows and also outside Play).</summary>
        public static KeepOnEscape In(InputField field)
        {
            var g = field.gameObject.AddComponent<KeepOnEscape>();
            g.field = field;
            g.last = field.text;
            g.Listen();
            return g;
        }

        void Listen()
        {
            field.onValueChanged.AddListener(v =>
            {
                // wasCanceled is only on between Esc and the next focus: the only possible change there is the "undo".
                if (field.wasCanceled) giveBack = true;
                else last = v;
            });
        }

        public void Set(string text)
        {
            last = text ?? "";
            giveBack = false;
            field.SetTextWithoutNotify(last);
        }

        /// <summary>The typed text, even in the frame in which Esc undid the field.</summary>
        public string Text => last;

        void LateUpdate()
        {
            if (!giveBack) return;
            giveBack = false;
            field.SetTextWithoutNotify(last);
        }
    }
}
