using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>Helpers to build interfaces (uGUI) by code. Static methods only, no state.</summary>
    public static class UIKit
    {
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Font NormalFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Font pixelFont, terminalFont, menuFont, textFont;

        // Chosen fonts (2026-12-19): notebook = Pixelify Sans; AI terminal and menu = Workbench;
        // on-screen texts (HUD, thoughts, opening) = DotGothic16. All SIL OFL, in Resources/Fonts.
        // If the file is missing, it falls back to the previous font (the game does not break).

        /// <summary>Workbench: AI terminal and CRT menu.</summary>
        public static Font MenuFont()
        {
            if (menuFont == null) menuFont = Resources.Load<Font>("Fonts/Workbench-Full");
            return menuFont != null ? menuFont : TerminalFont();
        }

        /// <summary>DotGothic16: texts on top of the image (clock, status, thoughts, opening).</summary>
        public static Font TextFont()
        {
            if (textFont == null) textFont = Resources.Load<Font>("Fonts/DotGothic16-Regular");
            return textFont != null ? textFont : NormalFont();
        }

        /// <summary>Pixelify Sans (OFL): the aluOS interface font, the same as in the portfolio. In Resources/Fonts.</summary>
        public static Font PixelFont()
        {
            if (pixelFont == null) pixelFont = Resources.Load<Font>("Fonts/PixelifySans-Regular");
            return pixelFont != null ? pixelFont : NormalFont();
        }

        /// <summary>VT323 (OFL): monospaced terminal font, for code, console and the old PC.</summary>
        public static Font TerminalFont()
        {
            if (terminalFont == null) terminalFont = Resources.Load<Font>("Fonts/VT323-Regular");
            return terminalFont != null ? terminalFont : MonoFont(16);
        }

        /// <summary>Old window bevel (aluOS's XP style): light border at the top/left, dark at the bottom/right.</summary>
        public static void Bevel(Graphic g, bool sunken = false, float thickness = 2f)
        {
            Color light = Color.white, dark = Hex("6d6852");
            var s1 = g.gameObject.AddComponent<Shadow>();
            s1.effectColor = sunken ? light : dark;
            s1.effectDistance = new Vector2(thickness, -thickness);
            var s2 = g.gameObject.AddComponent<Shadow>();
            s2.effectColor = sunken ? dark : light;
            s2.effectDistance = new Vector2(-thickness, thickness);
        }

        static readonly System.Text.RegularExpressions.Regex richColor =
            new System.Text.RegularExpressions.Regex("<color=#([0-9a-fA-F]{6})>");

        /// <summary>Darkens the light colors of a rich text (lines meant for a dark background, shown on a light one).</summary>
        public static string Readable(string richText)
        {
            if (string.IsNullOrEmpty(richText)) return richText;
            return richColor.Replace(richText, m =>
            {
                var c = Hex(m.Groups[1].Value);
                float lightSource = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                if (lightSource < 0.5f) return m.Value;
                float k = 0.42f / lightSource;
                return "<color=#" + ColorUtility.ToHtmlStringRGB(new Color(c.r * k, c.g * k, c.b * k)) + ">";
            });
        }

        /// <summary>System monospaced font (Consolas on Windows). Create it once and keep it.</summary>
        public static Font MonoFont(int size = 16)
        {
            var f = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New", "DejaVu Sans Mono" }, size);
            return f != null ? f : NormalFont();
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static readonly System.Collections.Generic.Dictionary<int, Sprite> rounded = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>Sliced sprite (9-slice) with corners rounded in pixel steps. Generated once per radius.</summary>
        public static Sprite RoundedSprite(int radius)
        {
            if (rounded.TryGetValue(radius, out var s) && s != null) return s;
            int side = radius * 2 + 2;
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Rounded_" + radius };
            var px = new Color32[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float cx = x < radius ? radius - 0.5f : (x >= side - radius ? side - radius - 0.5f : x);
                    float cy = y < radius ? radius - 0.5f : (y >= side - radius ? side - radius - 0.5f : y);
                    float dx = x - cx, dy = y - cy;
                    bool inside = dx * dx + dy * dy <= (radius - 0.25f) * (radius - 0.25f) + 0.01f || (x >= radius && x < side - radius) || (y >= radius && y < side - radius);
                    px[y * side + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            s = Sprite.Create(tex, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            rounded[radius] = s;
            return s;
        }

        /// <summary>Rounded corners on an Image (the panel keeps the same color).</summary>
        public static Image Round(Component target, int radius)
        {
            var img = target.GetComponent<Image>();
            if (img == null || radius <= 0) return img;
            img.sprite = RoundedSprite(radius);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        /// <summary>Hard shadow, no blur (6 px down and to the right, 20% black).</summary>
        public static void HardShadow(Component target, float distance = 6f, float alpha = 0.2f)
        {
            var g = target.GetComponent<Graphic>();
            if (g == null) return;
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, alpha);
            s.effectDistance = new Vector2(distance, -distance);
            s.useGraphicAlpha = false;
        }

        public static RectTransform CreateCanvas(string name, int order, out GameObject root)
        {
            root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scale = root.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280f, 720f);
            scale.matchWidthOrHeight = 0.5f;
            return (RectTransform)root.transform;
        }

        public static RectTransform AddPanel(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var img = go.GetComponent<Image>();
            img.color = color;
            Stretch(rt);
            return rt;
        }

        public static RawImage AddPicture(RectTransform parent, string name, Texture tex)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            Stretch(rt);
            var img = go.GetComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }

        public static void Stretch(RectTransform rt) => Anchor(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        /// <summary>Absolute position in reference pixels: (x, y) from the parent's top left corner.</summary>
        public static RectTransform PlaceAt(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        public static void PlaceCenter(RectTransform rt, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
        }

        public static Text AddText(RectTransform parent, Font font, string content, int size, Color color, TextAnchor alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var t = go.GetComponent<Text>();
            t.rectTransform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            Stretch(t.rectTransform);
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.text = content;
            return t;
        }

        public static Button AddButton(RectTransform parent, Font font, string label, UnityEngine.Events.UnityAction onClick,
            Color color, Color textColor, int size = 15)
        {
            var background = AddPanel(parent, "Button", color);
            var b = background.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(onClick);
            var t = AddText(background, font, label, size, textColor, TextAnchor.MiddleCenter);
            Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 2), new Vector2(-8, -2));
            return b;
        }

        public static InputField AddField(RectTransform parent, Font font, string hint, bool multiline, int size,
            Color backgroundTint, Color textColor, Color hintColor, Color cursorColor)
        {
            var background = AddPanel(parent, "Field", backgroundTint);
            var field = background.gameObject.AddComponent<InputField>();
            var anchor = multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            var text = AddText(background, font, "", size, textColor, anchor);
            text.supportRichText = false;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Anchor(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-10, -6));
            var placeholder = AddText(background, font, hint, size, hintColor, anchor);
            placeholder.fontStyle = FontStyle.Italic;
            Anchor(placeholder.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-10, -6));
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            field.caretColor = cursorColor;
            field.customCaretColor = true;
            field.selectionColor = new Color(cursorColor.r, cursorColor.g, cursorColor.b, 0.35f);
            return field;
        }

        /// <summary>Scrollable area with one column (VerticalLayoutGroup) inside. Returns the content.</summary>
        public static ScrollRect AddScroll(RectTransform parent, Color backgroundTint, out RectTransform content, int space = 8)
        {
            var area = AddPanel(parent, "Scroll", backgroundTint);
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            var window = AddPanel(area, "Viewport", new Color(0f, 0f, 0f, 0f));
            window.gameObject.AddComponent<RectMask2D>();

            var go = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content = (RectTransform)go.transform;
            content.SetParent(window, false);
            go.layer = window.gameObject.layer;
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = space;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 25f;

            // Thin bar on the right: only shows up when the text does not fit (tells the player it can scroll).
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            var rb = (RectTransform)bar.transform;
            rb.SetParent(area, false);
            bar.layer = area.gameObject.layer;
            rb.anchorMin = new Vector2(1f, 0f);
            rb.anchorMax = new Vector2(1f, 1f);
            rb.pivot = new Vector2(1f, 0.5f);
            rb.offsetMin = new Vector2(-7f, 3f);
            rb.offsetMax = new Vector2(-2f, -3f);
            bar.GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f, 0.12f);
            var handle = new GameObject("Resize_Handle", typeof(RectTransform), typeof(Image));
            var ra = (RectTransform)handle.transform;
            ra.SetParent(rb, false);
            handle.layer = rb.gameObject.layer;
            ra.offsetMin = ra.offsetMax = Vector2.zero;
            var handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            var sb = bar.GetComponent<Scrollbar>();
            sb.handleRect = ra;
            sb.targetGraphic = handleImage;
            sb.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        /// <summary>Text line that adjusts its height inside a scroll area.</summary>
        public static Text AddLine(RectTransform content, Font font, string text, int size, Color color)
        {
            var t = AddText(content, font, text, size, color, TextAnchor.UpperLeft);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Object.Destroy(t.GetChild(i).gameObject);
                else Object.DestroyImmediate(t.GetChild(i).gameObject); // screen preview in the editor
            }
        }

        /// <summary>Layer of the world-space screens (notebook, her PC). The sharp camera draws only this one while the player sits.</summary>
        public const int ScreensLayer = 5; // "UI"

        public static void SetLayer(GameObject root, int layer)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>
        /// Takes a canvas (made for the screen, 1280x720 reference) into a model: it sits right in front of the screen
        /// quad, with the same size. width/height = usable area (in reference pixels) that has to fit the glass.
        /// </summary>
        public static void PlaceInWorld(GameObject root, Transform screenQuad, float width, float height, float pushBack = 0.0015f)
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = PixelEffect.CameraForClicks();
            var scaler = root.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.dynamicPixelsPerUnit = 2.5f; // sharper letters when the camera gets close
            var rt = (RectTransform)root.transform;
            rt.SetParent(screenQuad.parent, false);
            rt.SetPositionAndRotation(screenQuad.position - screenQuad.forward * pushBack, screenQuad.rotation);
            rt.sizeDelta = new Vector2(width, height);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Vector3 glass = screenQuad.lossyScale;
            Vector3 parent = screenQuad.parent != null ? screenQuad.parent.lossyScale : Vector3.one;
            float scale = Mathf.Min(glass.x / width, glass.y / height) / Mathf.Max(0.0001f, parent.x);
            rt.localScale = new Vector3(scale, scale, scale);
            SetLayer(root, ScreensLayer);
            if (!root.TryGetComponent(out KeepLayer _)) root.AddComponent<KeepLayer>();
        }

        /// <summary>Editor preview: none of this goes into the saved scene or shows up in the hierarchy.</summary>
        public static void MarkPreview(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
        }

        /// <summary>Editor preview: darkens the glass behind the canvas without touching the material (asset).</summary>
        public static void TurnOffGlass(Renderer r, bool erase)
        {
            if (r == null) return;
            if (!erase) { r.SetPropertyBlock(null); return; }
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.035f));
            b.SetTexture("_BaseMap", Texture2D.blackTexture);
            b.SetTexture("_MainTex", Texture2D.blackTexture);
            r.SetPropertyBlock(b);
        }

        public static void Dispose(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        public static bool EnterPressed()
        {
            var t = UnityEngine.InputSystem.Keyboard.current;
            return t != null && (t.enterKey.isPressed || t.numpadEnterKey.isPressed);
        }
    }

    /// <summary>Pieces created later (text field cursor, new lines) inherit the layer of the world-space screen.</summary>
    public class KeepLayer : MonoBehaviour
    {
        float next;

        void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.2f;
            int layer = gameObject.layer;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.gameObject.layer != layer) t.gameObject.layer = layer;
        }
    }
}
