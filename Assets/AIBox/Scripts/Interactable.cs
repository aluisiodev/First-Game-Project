using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Object the player can aim at. Shows its name; the child classes (TV, notebook...) add an action with E.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [Tooltip("Text shown when the player aims at the object.")]
        public string displayName = "Objeto";

        /// <summary>Name shown when aimed at (can change with the state: "Old PC (off)").</summary>
        public virtual string DisplayedName => displayName;

        /// <summary>True when the focused object takes typing (the game keys are disabled).</summary>
        public virtual bool UsesKeyboard => false;

        /// <summary>False while the object does not let the player leave (e.g. in the middle of a call).</summary>
        public virtual bool CanLeaveFocus => true;

        /// <summary>Text of the action (e.g. "Watch TV"). Null = only shows the name.</summary>
        public virtual string Action => null;

        /// <summary>Hint shown at the bottom of the screen while the player is "focused" on this object.</summary>
        public virtual string FocusHint => "Esc: sair";

        /// <summary>Called when the player presses E (or clicks) while aiming here.</summary>
        public virtual void Interact(FirstPersonController player) { }

        /// <summary>Called when the player leaves the focus (Esc).</summary>
        public virtual void OnFocusLost() { }
    }
}
