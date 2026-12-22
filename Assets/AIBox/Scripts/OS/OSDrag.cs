using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AIBox
{
    /// <summary>
    /// Dragging an element of the notebook screen (window by its bar, desktop icon) with uGUI's
    /// native interfaces. Also tells a single click from a double click (the EventSystem's own clickCount).
    ///
    /// The canvas is in the 3D world: the mouse position is converted to the plane of the target's parent with
    /// ScreenPointToLocalPointInRectangle and the event camera, otherwise the drag "slips".
    /// </summary>
    public class OSDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        /// <summary>What moves (the whole window, when this component is on the title bar).</summary>
        public RectTransform target;
        /// <summary>Returns false to block dragging right now (e.g. maximized window).</summary>
        public Func<bool> canDrag;
        public Action onRing, onDoubleClick, onStart;
        /// <summary>Called on release, with the final position (top left corner, in notebook screen pixels).</summary>
        public Action<Vector2> onDrop;
        /// <summary>How much of the target has to stay visible inside the parent (px).</summary>
        public float margin = 40f;

        RectTransform parent;
        Vector2 targetStart, mouseStart;
        bool dragging;

        public bool Dragging => dragging;

        void Awake()
        {
            if (target == null) target = (RectTransform)transform;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || target == null) return;
            if (canDrag != null && !canDrag()) return;
            parent = target.parent as RectTransform;
            if (parent == null || !LocalPoint(e, out mouseStart)) return;
            targetStart = target.anchoredPosition;
            dragging = true;
            onStart?.Invoke();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || !LocalPoint(e, out var now)) return;
            Vector2 p = targetStart + (now - mouseStart);
            // Positions use the top left corner (UIKit.PlaceAt): x grows to the right, y downward (negative).
            Vector2 size = target.rect.size, area = parent.rect.size;
            p.x = Mathf.Clamp(p.x, -size.x + margin, area.x - margin);
            p.y = Mathf.Clamp(p.y, -area.y + margin * 0.5f, 0f);
            target.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)); // whole pixel: no blur
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            onDrop?.Invoke(new Vector2(target.anchoredPosition.x, -target.anchoredPosition.y));
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || dragging || e.dragging) return;
            onRing?.Invoke();
            if (e.clickCount >= 2) onDoubleClick?.Invoke();
        }

        bool LocalPoint(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera ?? e.enterEventCamera, out local);
    }

    /// <summary>Resize corner of the window. Keeps a minimum size and tells the window about each change.</summary>
    public class OSResize : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform target;
        public Vector2 minimum = new Vector2(320f, 220f);
        public Action onChange;
        Vector2 sizeStart, mouseStart;
        RectTransform parent;
        bool active;

        public void OnBeginDrag(PointerEventData e)
        {
            if (target == null) return;
            parent = target.parent as RectTransform;
            active = parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out mouseStart);
            sizeStart = target.sizeDelta;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!active || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var now)) return;
            Vector2 d = now - mouseStart;
            // Does not pass the right/bottom edge of the desktop.
            float maxWidth = parent.rect.width - target.anchoredPosition.x, maxHeight = parent.rect.height + target.anchoredPosition.y;
            float l = Mathf.Clamp(sizeStart.x + d.x, minimum.x, Mathf.Max(minimum.x, maxWidth));
            float a = Mathf.Clamp(sizeStart.y - d.y, minimum.y, Mathf.Max(minimum.y, maxHeight));
            target.sizeDelta = new Vector2(Mathf.Round(l), Mathf.Round(a));
            onChange?.Invoke();
        }

        public void OnEndDrag(PointerEventData e) => active = false;
    }

    /// <summary>Click (any mouse button) on an element without a Button, such as the wallpaper.</summary>
    public class OSClick : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData> onClick;
        public void OnPointerClick(PointerEventData e) => onClick?.Invoke(e);
    }
}
