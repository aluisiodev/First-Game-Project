using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Selection in a list of items on the CRT: arrows (or W/S) move, left/right (or A/D) change a value,
    /// Enter/Space confirm, Esc goes back.
    /// Mouse over selects and a click confirms. Disabled items are skipped.
    /// Plain class (not a component): its user is ComputerScreen, which calls ReadKeyboard() in its Update.
    /// </summary>
    public class MenuNavigation
    {
        public class Item
        {
            public string label;
            public bool enabledItem = true;
            public string description;
            public Button button;
            public Image background;
            public Text text;
        }

        /// <summary>An item was confirmed (index in the current list).</summary>
        public event Action<int> OnConfirm;
        /// <summary>The selection changed (to play the key click and swap the description).</summary>
        public event Action<int> OnSelect;
        /// <summary>Esc pressed.</summary>
        public event Action OnReturn;
        /// <summary>Left (-1) or right (+1) on the selected item: changes its value (the language).</summary>
        public event Action<int> OnAdjust;

        public Color textColor = new Color(0.79f, 0.76f, 0.69f);
        public Color fadedColor = new Color(0.36f, 0.35f, 0.32f);
        public Color selectedBackgroundColor = new Color(0.79f, 0.76f, 0.69f);
        public Color selectedTextColor = new Color(0.03f, 0.04f, 0.04f);

        readonly List<Item> items = new List<Item>();
        public int Selected { get; private set; } = -1;
        public IReadOnlyList<Item> Items => items;
        public bool Active { get; set; } = true;

        /// <summary>Swaps the list (one per page) and selects the first enabled item.</summary>
        public void Set(List<Item> newOnes)
        {
            items.Clear();
            items.AddRange(newOnes);
            for (int i = 0; i < items.Count; i++)
            {
                int index = i;
                var it = items[i];
                if (it.button == null) continue;
                it.button.onClick.RemoveAllListeners();
                // No EventSystem navigation or selection: otherwise Enter would confirm twice (here and in uGUI's Submit).
                it.button.navigation = new Navigation { mode = Navigation.Mode.None };
                it.button.onClick.AddListener(() =>
                {
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                    Select(index, false);
                    Confirm();
                });
                // Mouse over selects (EventTrigger is uGUI's native way to listen to PointerEnter).
                var trigger = it.button.GetComponent<EventTrigger>() ?? it.button.gameObject.AddComponent<EventTrigger>();
                trigger.triggers.Clear();
                var input = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                input.callback.AddListener(_ => { if (items.Count > index && items[index].enabledItem) Select(index, true); });
                trigger.triggers.Add(input);
            }
            Selected = -1;
            int first = items.FindIndex(x => x.enabledItem);
            Select(first < 0 ? 0 : first, false);
        }

        public void Select(int index, bool notify = true)
        {
            if (items.Count == 0) return;
            index = Mathf.Clamp(index, 0, items.Count - 1);
            bool changed = index != Selected;
            Selected = index;
            Redraw();
            if (changed && notify) OnSelect?.Invoke(index);
        }

        /// <summary>Moves in the list (+1 down, -1 up), skipping disabled items and wrapping around.</summary>
        public void Move(int step)
        {
            if (items.Count == 0) return;
            int i = Selected;
            for (int n = 0; n < items.Count; n++)
            {
                i = (i + step + items.Count) % items.Count;
                if (items[i].enabledItem) { Select(i); return; }
            }
        }

        public void Confirm()
        {
            if (Selected < 0 || Selected >= items.Count || !items[Selected].enabledItem) return;
            OnConfirm?.Invoke(Selected);
        }

        /// <summary>Updates label, ">" indicator and the inverted strip of the selected item.</summary>
        public void Redraw()
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                bool selected = i == Selected;
                if (it.text != null)
                {
                    it.text.text = (selected ? "> " : "  ") + it.label;
                    it.text.color = !it.enabledItem ? fadedColor : selected ? selectedTextColor : textColor;
                }
                if (it.background != null) it.background.color = selected && it.enabledItem ? selectedBackgroundColor : new Color(0f, 0f, 0f, 0f);
                if (it.button != null) it.button.interactable = it.enabledItem;
            }
        }

        /// <summary>Reads the keyboard (Input System). Call once per frame.</summary>
        public void ReadKeyboard()
        {
            if (!Active || !Application.isFocused) return; // in the editor, keys from other programs also arrive
            var t = Keyboard.current;
            if (t == null) return;
            if (t.downArrowKey.wasPressedThisFrame || t.sKey.wasPressedThisFrame) Move(+1);
            else if (t.upArrowKey.wasPressedThisFrame || t.wKey.wasPressedThisFrame) Move(-1);
            else if (t.enterKey.wasPressedThisFrame || t.numpadEnterKey.wasPressedThisFrame || t.spaceKey.wasPressedThisFrame) Confirm();
            else if (t.leftArrowKey.wasPressedThisFrame || t.aKey.wasPressedThisFrame) OnAdjust?.Invoke(-1);
            else if (t.rightArrowKey.wasPressedThisFrame || t.dKey.wasPressedThisFrame) OnAdjust?.Invoke(+1);
            else if (t.escapeKey.wasPressedThisFrame) OnReturn?.Invoke();
        }
    }
}
