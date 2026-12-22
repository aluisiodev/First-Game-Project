using System;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// A window of the notebook OS (Dead Aero): pixel border, glass bar with the title and the
    /// _ □ X buttons, body with the app content and the resize corner.
    ///
    /// Each app's content was designed at a base size (e.g. 1040x566). The window scales that content
    /// to fit the body: bigger (or maximized) window = bigger text. WindowManager opens, focuses and closes it.
    /// </summary>
    public class OSWindow : MonoBehaviour
    {
        public const float BarHeight = 28f, Border = 4f;

        public string Id { get; private set; }
        public string Title { get; private set; }
        public RectTransform Root { get; private set; }
        /// <summary>Where the app draws, at the base size (scaled to fit).</summary>
        public RectTransform Content { get; private set; }
        public bool IsOpen { get; internal set; }
        public bool Minimized { get; internal set; }
        public bool Maximized { get; private set; }
        /// <summary>If it returns false, the X does not close (e.g. Concord during the call).</summary>
        public Func<bool> canClose;
        /// <summary>Called when the window is opened (or restored from the taskbar), so the app can refresh.</summary>
        public Action onOpen;

        WindowManager windowManager;
        RectTransform body;
        Image bar;
        Text title;
        Vector2 contentBase;
        Vector2 posNormal, normalSize;

        /// <summary>
        /// Creates the window (closed). Base size of the content = baseWidth x baseHeight; the window starts with the content scaled by "scale".
        /// </summary>
        public static OSWindow Create(WindowManager g, Font font, string id, string title, float baseWidth, float baseHeight, float scale)
        {
            var root = UIKit.AddPanel(g.Layer, "Window_" + id, AeroTheme.Border);
            float l = Mathf.Round(baseWidth * scale + Border * 2f), a = Mathf.Round(baseHeight * scale + BarHeight + Border * 2f + 1f);
            UIKit.PlaceAt(root, 0f, 0f, l, a);
            UIKit.HardShadow(root, 5f, 0.3f);
            var j = root.gameObject.AddComponent<OSWindow>();
            j.windowManager = g;
            j.Id = id;
            j.Title = title;
            j.Root = root;
            j.contentBase = new Vector2(baseWidth, baseHeight);

            // glass: 1 px of white inside the blue border
            var glow = UIKit.AddPanel(root, "Glow", new Color(1f, 1f, 1f, 0.95f));
            UIKit.Anchor(glow, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            glow.GetComponent<Image>().raycastTarget = false;
            var glass = UIKit.AddPanel(root, "Glass", AeroTheme.Glass);
            UIKit.Anchor(glass, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            glass.GetComponent<Image>().raycastTarget = false;

            // title bar (drags the whole window)
            var b = UIKit.AddPanel(root, "Bar", Color.white);
            UIKit.Anchor(b, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(Border, -Border - BarHeight), new Vector2(-Border, -Border));
            j.bar = AeroTheme.Dress(b, AeroTheme.ActiveBar);
            j.title = UIKit.AddText(b, font, "<b>" + title + "</b>", 15, AeroTheme.Ink, TextAnchor.MiddleLeft);
            UIKit.Anchor(j.title.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-92, 0));
            var titleShadow = j.title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(1f, 1f, 1f, 0.7f);
            titleShadow.effectDistance = new Vector2(1f, -1f);
            var drag = b.gameObject.AddComponent<OSDrag>();
            drag.target = root;
            drag.canDrag = () => !j.Maximized;
            drag.onStart = () => g.Focus(id);
            drag.onDoubleClick = () => g.ToggleMaximize(id);

            j.BarButton(b, font, "_", "Minimize", 2, () => g.Minimize(id), AeroTheme.LightButton);
            j.BarButton(b, font, "□", "Maximize", 1, () => g.ToggleMaximize(id), AeroTheme.LightButton);
            j.BarButton(b, font, "X", "Close", 0, () => g.Close(id), AeroTheme.CloseButton);

            // body (clips the app content)
            j.body = UIKit.AddPanel(root, "Body", AeroTheme.Body);
            UIKit.Anchor(j.body, Vector2.zero, Vector2.one, new Vector2(Border, Border), new Vector2(-Border, -Border - BarHeight - 1f));
            j.body.gameObject.AddComponent<RectMask2D>();
            j.Content = UIKit.AddPanel(j.body, "Content", AeroTheme.Body);
            UIKit.PlaceAt(j.Content, 0f, 0f, baseWidth, baseHeight);

            // resize corner (three pixel steps)
            var corner = UIKit.AddPanel(root, "Resize", new Color(1f, 1f, 1f, 0f));
            corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
            corner.sizeDelta = new Vector2(16f, 16f);
            corner.anchoredPosition = Vector2.zero;
            for (int i = 0; i < 3; i++)
            {
                var d = UIKit.AddPanel(corner, "Step", AeroTheme.Border);
                d.anchorMin = d.anchorMax = d.pivot = new Vector2(1f, 0f);
                d.sizeDelta = new Vector2(3f + i * 4f, 2f);
                d.anchoredPosition = new Vector2(-3f, 3f + i * 4f);
                d.GetComponent<Image>().raycastTarget = false;
            }
            var resizer = corner.gameObject.AddComponent<OSResize>();
            resizer.target = root;
            resizer.minimum = new Vector2(Mathf.Min(320f, l), Mathf.Min(220f, a));
            resizer.onChange = j.Rescale;

            j.Rescale();
            root.gameObject.SetActive(false);
            return j;
        }

        void BarButton(RectTransform bar, Font font, string symbol, string name, int fromRight, UnityEngine.Events.UnityAction action, Sprite sprite)
        {
            var bt = AeroTheme.AddButton(bar, font, "<b>" + symbol + "</b>", action, 13, sprite, symbol == "X" ? Color.white : AeroTheme.Ink);
            var rt = (RectTransform)bt.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(24f, 20f);
            rt.anchoredPosition = new Vector2(-4f - fromRight * 28f, 0f);
            bt.name = "Button_" + name;
            var t = bt.GetComponentInChildren<Text>();
            UIKit.Stretch(t.rectTransform);
            if (symbol != "□") return;
            // The font does not have "□": the square is drawn in pixels (frame with a thicker top border).
            t.text = "";
            var q = UIKit.AddPanel(rt, "Square", AeroTheme.Ink);
            UIKit.PlaceCenter(q, 10f, 8f);
            q.GetComponent<Image>().raycastTarget = false;
            var innerPanel = UIKit.AddPanel(q, "Empty", new Color(0.93f, 0.97f, 0.99f, 1f));
            UIKit.Anchor(innerPanel, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -3));
            innerPanel.GetComponent<Image>().raycastTarget = false;
        }

        /// <summary>Recalculates the content scale to fit the body (after resizing or maximizing).</summary>
        public void Rescale()
        {
            if (body == null || Content == null) return;
            Vector2 c = body.rect.size;
            float e = Mathf.Max(0.2f, Mathf.Min(c.x / contentBase.x, c.y / contentBase.y));
            Content.localScale = new Vector3(e, e, 1f);
        }

        public void SetTitle(string newItem)
        {
            Title = newItem;
            title.text = "<b>" + newItem + "</b>";
        }

        internal void ReplaceId(string newItem)
        {
            Id = newItem;
            Root.name = "Window_" + newItem;
        }

        internal void MarkFocus(bool focus)
        {
            bar.sprite = focus ? AeroTheme.ActiveBar : AeroTheme.InactiveBar;
            title.color = focus ? AeroTheme.Ink : AeroTheme.Faded;
        }

        internal void Maximize(bool yes, Vector2 area)
        {
            if (yes == Maximized) return;
            if (yes)
            {
                posNormal = Root.anchoredPosition;
                normalSize = Root.sizeDelta;
                Root.anchoredPosition = Vector2.zero;
                Root.sizeDelta = area;
            }
            else
            {
                Root.anchoredPosition = posNormal;
                Root.sizeDelta = normalSize;
            }
            Maximized = yes;
            Rescale();
        }
    }
}
