using System;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Start menu: Start, "DEV mode: off/on" and Quit. With DEV mode off (default) the tickets are puzzles;
    /// when on, they become JavaScript programming tasks. Also applies the game's own cursor.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Tooltip("Game cursor (PNG with a transparent background, imported as Cursor). Can be replaced by your own art.")]
        public Texture2D cursor;
        public Vector2 cursorTip = new Vector2(1f, 1f);
        [Tooltip("The real menu is on the CRT (DiegeticMenu): this window does not show up, only the cursor and the start action.")]
        public bool diegetic;

        GameObject root;
        Font font;
        Text devLabel, devDescription;
        Image devBackground;
        bool devMode;
        Action<bool> onStart, interceptor;

        public bool IsOpen => root != null && root.activeSelf;

        /// <summary>Replaces what the Start button does (the diegetic menu takes the camera to the player first).</summary>
        public void Intercept(Action<bool> action) => interceptor = action;

        public void ApplyCursor()
        {
            if (cursor != null) Cursor.SetCursor(cursor, cursorTip, CursorMode.Auto);
        }

        public void Show(Action<bool> begin)
        {
            onStart = begin;
            if (diegetic)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                ApplyCursor();
                return;
            }
            if (root == null) Build();
            root.SetActive(true);
            UIKit.EnsureEventSystem();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ApplyCursor();
            RefreshDev();
        }

        void Build()
        {
            font = UIKit.NormalFont();
            var r = UIKit.CreateCanvas("UI_Menu", 300, out root);
            UIKit.AddPanel(r, "Background", UIKit.Hex("06080c"));

            // Very light scanlines, so it does not look like a modern app screen.
            var lines = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Menu_Scanlines" };
            lines.SetPixels32(new[] { new Color32(255, 255, 255, 6), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
            lines.Apply(false);
            var img = UIKit.AddPicture(r, "Scanlines", lines);
            img.uvRect = new Rect(0f, 0f, 1f, 240f);
            img.raycastTarget = false;

            var title = UIKit.AddText(r, font, "A.I. BOX", 76, UIKit.Hex("dfe6ea"), TextAnchor.LowerCenter);
            title.fontStyle = FontStyle.Bold;
            UIKit.Anchor(title.rectTransform, new Vector2(0f, 0.66f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero);
            var sub = UIKit.AddText(r, font, "protótipo  ·  3 noites  ·  a caixa está no quarto ao lado", 17, UIKit.Hex("6b7d94"), TextAnchor.UpperCenter);
            UIKit.Anchor(sub.rectTransform, new Vector2(0f, 0.6f), new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero);

            var column = new GameObject("Buttons", typeof(RectTransform));
            var c = (RectTransform)column.transform;
            c.SetParent(r, false);
            UIKit.PlaceCenter(c, 360f, 260f);
            c.anchoredPosition = new Vector2(0f, -70f);

            var begin = UIKit.AddButton(c, font, "Começar", Begin, UIKit.Hex("2f4a32"), UIKit.Hex("dfe6ea"), 22);
            UIKit.PlaceAt((RectTransform)begin.transform, 0f, 0f, 360f, 56f);

            var dev = UIKit.AddButton(c, font, "", ToggleDev, UIKit.Hex("1b2433"), UIKit.Hex("dfe6ea"), 18);
            UIKit.PlaceAt((RectTransform)dev.transform, 0f, 70f, 360f, 46f);
            devLabel = dev.GetComponentInChildren<Text>();
            devBackground = dev.GetComponent<Image>();
            devDescription = UIKit.AddText(c, font, "", 14, UIKit.Hex("8a96a8"), TextAnchor.UpperCenter);
            UIKit.PlaceAt(devDescription.rectTransform, -60f, 122f, 480f, 40f);

            var exit = UIKit.AddButton(c, font, "Sair", Exit, UIKit.Hex("2a1d1d"), UIKit.Hex("b9ad9b"), 17);
            UIKit.PlaceAt((RectTransform)exit.transform, 80f, 176f, 200f, 42f);

            var hint = UIKit.AddText(r, font, "WASD andar  ·  mouse olhar  ·  E usar  ·  Shift correr  ·  Esc sair de uma tela", 14, UIKit.Hex("4a5466"), TextAnchor.MiddleCenter);
            UIKit.Anchor(hint.rectTransform, new Vector2(0f, 0.03f), new Vector2(1f, 0.08f), Vector2.zero, Vector2.zero);
        }

        void RefreshDev()
        {
            if (devLabel == null) return;
            devLabel.text = devMode ? "DEV mode: <b>on</b>" : "DEV mode: <b>off</b>";
            devLabel.color = devMode ? UIKit.Hex("e8b04a") : UIKit.Hex("dfe6ea");
            devBackground.color = devMode ? UIKit.Hex("3a2f1b") : UIKit.Hex("1b2433");
            devDescription.text = devMode
                ? "Chamados são tarefas de programação (JavaScript que compila de verdade)."
                : "Chamados são puzzles do dia a dia de quem trabalha de casa.";
        }

        void ToggleDev()
        {
            devMode = !devMode;
            RefreshDev();
        }

        void Begin()
        {
            if (root != null) root.SetActive(false);
            var action = interceptor ?? onStart;
            onStart = null;
            interceptor = null;
            action?.Invoke(devMode);
        }

        static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
