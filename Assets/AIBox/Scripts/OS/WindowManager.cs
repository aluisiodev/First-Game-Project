using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Window manager of the notebook OS (plain class, one per notebook; not a singleton).
    /// Opens in cascade (like aluOS), focuses (brings to the front and paints the bar), minimizes, maximizes and closes.
    /// The taskbar listens to the Changed event to redraw itself.
    /// </summary>
    public class WindowManager
    {
        /// <summary>Layer where the windows live (the size of the desktop, without the taskbar).</summary>
        public RectTransform Layer { get; }
        public event Action Changed;

        readonly Dictionary<string, OSWindow> windows = new Dictionary<string, OSWindow>();
        readonly List<string> openOrder = new List<string>(); // order of the buttons on the taskbar
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        int cascade;

        public string Focused { get; private set; }
        /// <summary>The notebook screen element that got the last click (to close menus when clicking outside).</summary>
        public GameObject LastTarget { get; private set; }
        /// <summary>True in the frame of a click on the notebook screen.</summary>
        public bool NewClick { get; private set; }
        public IReadOnlyList<string> OpenWindows => openOrder;

        /// <summary>Strip on the left (icon column) that the cascade avoids when opening a window.</summary>
        public float LeftMargin;

        public WindowManager(RectTransform layer) { Layer = layer; }

        /// <summary>Changes the id of a created window (before it is opened).</summary>
        public void Rename(string oldName, string newItem)
        {
            if (!windows.TryGetValue(oldName, out var j)) return;
            windows.Remove(oldName);
            j.ReplaceId(newItem);
            windows[newItem] = j;
        }

        public OSWindow Create(Font font, string id, string title, float baseWidth, float baseHeight, float scale)
        {
            var j = OSWindow.Create(this, font, id, title, baseWidth, baseHeight, scale);
            windows[id] = j;
            return j;
        }

        public OSWindow Window(string id) => id != null && windows.TryGetValue(id, out var j) ? j : null;
        public bool Visible(string id) { var j = Window(id); return j != null && j.IsOpen && !j.Minimized; }

        /// <summary>Opens (or restores) and focuses. The first opening is placed in cascade, centered in the area.</summary>
        public void Open(string id)
        {
            var j = Window(id);
            if (j == null) return;
            if (!j.IsOpen)
            {
                j.IsOpen = true;
                openOrder.Add(id);
                if (!j.Maximized)
                {
                    Vector2 area = Layer.rect.size, size = j.Root.sizeDelta;
                    float off = (cascade++ % 5) * 26f;
                    float free = area.x - LeftMargin;
                    float x = Mathf.Max(6f, LeftMargin + (free - size.x) * 0.5f - 40f + off);
                    float y = Mathf.Max(6f, (area.y - size.y) * 0.5f - 30f + off);
                    if (x + size.x > area.x) x = Mathf.Max(0f, area.x - size.x);
                    if (y + size.y > area.y) y = Mathf.Max(0f, area.y - size.y);
                    j.Root.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
                }
            }
            j.Minimized = false;
            j.Root.gameObject.SetActive(true);
            j.onOpen?.Invoke();
            Focus(id);
        }

        public void Focus(string id)
        {
            var j = Window(id);
            if (j == null || !j.IsOpen) return;
            j.Root.SetAsLastSibling();
            Focused = id;
            foreach (var kv in windows) kv.Value.MarkFocus(kv.Key == id);
            Changed?.Invoke();
        }

        public void Minimize(string id)
        {
            var j = Window(id);
            if (j == null || !j.IsOpen) return;
            j.Minimized = true;
            j.Root.gameObject.SetActive(false);
            if (Focused == id) FocusNext();
            Changed?.Invoke();
        }

        public void Close(string id)
        {
            var j = Window(id);
            if (j == null || !j.IsOpen) return;
            if (j.canClose != null && !j.canClose()) return;
            j.IsOpen = false;
            j.Minimized = false;
            j.Root.gameObject.SetActive(false);
            openOrder.Remove(id);
            if (Focused == id) FocusNext();
            Changed?.Invoke();
        }

        public void ToggleMaximize(string id)
        {
            var j = Window(id);
            if (j == null) return;
            j.Maximize(!j.Maximized, Layer.rect.size);
            Focus(id);
        }

        /// <summary>Window button on the taskbar: restores, focuses or minimizes (as in Windows/aluOS).</summary>
        public void TaskbarClick(string id)
        {
            var j = Window(id);
            if (j == null) return;
            if (j.Minimized) Open(id);
            else if (Focused == id) Minimize(id);
            else Focus(id);
        }

        /// <summary>Focuses the visible window closest to the front (after closing/minimizing the focused one).</summary>
        void FocusNext()
        {
            Focused = null;
            for (int i = Layer.childCount - 1; i >= 0; i--)
            {
                var j = Layer.GetChild(i).GetComponent<OSWindow>();
                if (j != null && j.IsOpen && !j.Minimized) { Focus(j.Id); return; }
            }
            foreach (var kv in windows) kv.Value.MarkFocus(false);
        }

        /// <summary>
        /// Every frame: a click anywhere in a window (button, field, text) brings it to the front.
        /// Done by raycast because the buttons consume PointerDown and the window would not get it.
        /// Returns true if the click landed on a window.
        /// </summary>
        public bool ReadClicks()
        {
            NewClick = false;
            var mouse = Mouse.current;
            if (mouse == null || EventSystem.current == null) return false;
            if (!mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.wasPressedThisFrame) return false;
            var data = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
            hits.Clear();
            EventSystem.current.RaycastAll(data, hits);
            LastTarget = null;
            foreach (var a in hits)
                if (a.gameObject.transform.IsChildOf(Layer.parent)) { LastTarget = a.gameObject; break; }
            NewClick = LastTarget != null;
            if (LastTarget == null) return false;
            var j = LastTarget.GetComponentInParent<OSWindow>();
            if (j == null || !windows.ContainsKey(j.Id)) return false;
            if (Focused != j.Id) Focus(j.Id);
            return true;
        }
    }
}
