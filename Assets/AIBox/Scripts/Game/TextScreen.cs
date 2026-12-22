using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Black text screen, on top of everything: title, opening, events between nights, endings and game over.
    /// Lines appear one by one (typewriter). Click, Space or Enter move on.
    /// </summary>
    public class TextScreen : MonoBehaviour
    {
        GameObject root;
        Font font;
        Text title, body, hint;
        RectTransform buttonArea;
        Image background;

        string[] lines;
        int currentLineIndex;
        float letters;
        Action onFinish;
        bool showingButtons;
        float canAdvanceAt;

        public bool IsOpen => root != null && root.activeSelf;
        public float letterSpeed = 45f;

        void Build()
        {
            font = UIKit.TextFont();
            var r = UIKit.CreateCanvas("UI_TextScreen", 200, out root);
            background = UIKit.AddPanel(r, "Background", Color.black).GetComponent<Image>();

            title = UIKit.AddText(r, font, "", 44, UIKit.Hex("dfe6ea"), TextAnchor.LowerCenter);
            title.fontStyle = FontStyle.Bold;
            UIKit.Anchor(title.rectTransform, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.85f), Vector2.zero, Vector2.zero);

            body = UIKit.AddText(r, font, "", 22, UIKit.Hex("b9ad9b"), TextAnchor.UpperCenter);
            body.lineSpacing = 1.25f;
            UIKit.Anchor(body.rectTransform, new Vector2(0.14f, 0.18f), new Vector2(0.86f, 0.6f), Vector2.zero, Vector2.zero);

            hint = UIKit.AddText(r, font, "", 15, UIKit.Hex("6b6157"), TextAnchor.MiddleCenter);
            UIKit.Anchor(hint.rectTransform, new Vector2(0f, 0.04f), new Vector2(1f, 0.1f), Vector2.zero, Vector2.zero);

            var go = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            buttonArea = (RectTransform)go.transform;
            buttonArea.SetParent(r, false);
            UIKit.Anchor(buttonArea, new Vector2(0.3f, 0.08f), new Vector2(0.7f, 0.16f), Vector2.zero, Vector2.zero);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 20;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            h.childControlWidth = true;
            h.childControlHeight = true;
        }

        /// <summary>Shows lines in sequence; at the end calls onFinish and closes.</summary>
        public void Show(string titleText, string[] textLines, Action after, Color? backgroundColor = null)
        {
            if (root == null) Build();
            root.SetActive(true);
            UIKit.EnsureEventSystem();
            UIKit.ClearChildren(buttonArea);
            showingButtons = false;
            background.color = backgroundColor ?? Color.black;
            title.text = titleText ?? "";
            lines = textLines ?? new string[0];
            currentLineIndex = 0;
            letters = 0f;
            onFinish = after;
            body.text = "";
            hint.text = "";
            canAdvanceAt = Time.unscaledTime + 0.4f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Final screen with buttons (Restart / Quit).</summary>
        public void ShowWithButtons(string titleText, string[] textLines, Color? backgroundColor, params (string label, Action action)[] buttons)
        {
            Show(titleText, textLines, null, backgroundColor);
            currentLineIndex = lines.Length; // show everything at once
            body.text = string.Join("\n\n", lines);
            showingButtons = true;
            foreach (var b in buttons)
            {
                var action = b.action;
                UIKit.AddButton(buttonArea, font, b.label, () => action(), UIKit.Hex("2c3a4f"), UIKit.Hex("dfe6ea"), 18);
            }
        }

        /// <summary>Skips the whole text (used by the automated test). Does not close screens with buttons.</summary>
        public void Skip()
        {
            if (!IsOpen || showingButtons) return;
            currentLineIndex = lines != null ? lines.Length : 0;
            var after = onFinish;
            onFinish = null;
            Close();
            after?.Invoke();
        }

        public bool ShowingButtons => IsOpen && showingButtons;
        public string CurrentTitle => title != null ? title.text : "";

        public void Close()
        {
            if (root != null) root.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen || showingButtons || lines == null) return;

            if (currentLineIndex < lines.Length)
            {
                letters += Time.unscaledDeltaTime * letterSpeed;
                int first = Mathf.Max(0, currentLineIndex - 3); // at most 3 old lines on screen
                string previousOnes = currentLineIndex > first ? string.Join("\n\n", lines, first, currentLineIndex - first) + "\n\n" : "";
                string current = lines[currentLineIndex];
                int n = Mathf.Min(current.Length, (int)letters);
                body.text = previousOnes + current.Substring(0, n);
                hint.text = n >= current.Length ? "clique ou Espaço para continuar" : "";
            }

            if (!Advance() || Time.unscaledTime < canAdvanceAt) return;
            canAdvanceAt = Time.unscaledTime + 0.15f;

            if (currentLineIndex < lines.Length && (int)letters < lines[currentLineIndex].Length)
            {
                letters = lines[currentLineIndex].Length; // complete the line
                return;
            }
            currentLineIndex++;
            letters = 0f;
            if (currentLineIndex >= lines.Length)
            {
                var after = onFinish;
                onFinish = null;
                Close();
                after?.Invoke();
            }
        }

        static bool Advance()
        {
            var t = Keyboard.current;
            var m = Mouse.current;
            return (t != null && (t.spaceKey.wasPressedThisFrame || t.enterKey.wasPressedThisFrame || t.numpadEnterKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame);
        }
    }
}
