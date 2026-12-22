using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// What shows up inside the CRT in the menu: the boot text, the menu with its options, and the Settings
    /// and Credits pages. It is a world-space canvas stuck to the monitor glass (like the AI terminal),
    /// drawn by the sharp camera. Decides nothing about the game: it reports the choice through OnChoose.
    /// </summary>
    public class ComputerScreen : MonoBehaviour
    {
        public enum Option { NewGame, Continue, Settings, Credits, DevMode, TurnOff }
        enum Page { Dark, Boot, Menu, Info }

        [Tooltip("CRT glass (the screen quad). The canvas sits right in front of it.")]
        public Renderer glass;
        [Tooltip("Monitor sound: key clicks and confirmation.")]
        public AudioSource sound;
        [Tooltip("Text lines that fit in the boot before it scrolls.")]
        public int bootLines = 17;

        /// <summary>The player chose an option of the main menu.</summary>
        public event Action<Option> OnChoose;

        public MenuNavigation Navigation { get; } = new MenuNavigation();
        public bool ShowingMenu => page == Page.Menu;

        // Reference size of the canvas (4:3, like the CRT glass).
        const float Width = 800f, Height = 600f;
        static readonly Color Phosphor = new Color(0.79f, 0.76f, 0.69f);
        static readonly Color Faded = new Color(0.42f, 0.41f, 0.37f);
        static readonly Color Background = new Color(0.027f, 0.035f, 0.04f);

        GameObject root;
        GraphicRaycaster raycaster;
        Font font;
        RectTransform bootPage, menuPage, infoPage;
        Text bootText, logo, description, infoTitle, infoBody;
        Image curtain;
        readonly List<string> boot = new List<string>();
        readonly List<MenuNavigation.Item> menuItems = new List<MenuNavigation.Item>();
        readonly List<MenuNavigation.Item> infoItems = new List<MenuNavigation.Item>();
        MenuNavigation.Item devItem, continueItem;
        Page page = Page.Dark;
        float lockedUntil;
        AudioClip keyClip, confirmClip;

        // =====================================================================
        // API
        // =====================================================================

        /// <summary>Screen lit and empty, ready for the boot.</summary>
        public void ShowBoot()
        {
            Build();
            root.SetActive(true);
            curtain.color = new Color(0f, 0f, 0f, 0f);
            boot.Clear();
            bootText.text = "";
            logo.gameObject.SetActive(false);
            Switch(Page.Boot);
        }

        /// <summary>Adds a line to the boot (scrolls when it passes the limit).</summary>
        public void WriteBoot(string line)
        {
            boot.Add(line);
            while (boot.Count > bootLines) boot.RemoveAt(0);
            bootText.text = string.Join("\n", boot);
        }

        /// <summary>Replaces the last line of the boot (memory count, loading dots).</summary>
        public void ReplaceLastLine(string line)
        {
            if (boot.Count == 0) { WriteBoot(line); return; }
            boot[boot.Count - 1] = line;
            bootText.text = string.Join("\n", boot);
        }

        public void ShowLogo(string text)
        {
            bootText.text = "";
            logo.text = text;
            logo.gameObject.SetActive(true);
        }

        /// <summary>Main menu. Continue is only enabled with a saved game (phase 4).</summary>
        public void ShowMenu(bool dev, bool hasSave)
        {
            Build();
            root.SetActive(true);
            continueItem.enabledItem = hasSave;
            RefreshDev(dev);
            Navigation.Set(menuItems);
            Switch(Page.Menu);
            RefreshDescription(Navigation.Selected);
            lockedUntil = Time.unscaledTime + 0.25f;
        }

        public void RefreshDev(bool dev)
        {
            devItem.label = dev ? "DEV MODE: ON" : "DEV MODE: OFF";
            devItem.description = dev
                ? "Chamados viram tarefas de programação em JavaScript (compila de verdade)."
                : "Chamados são puzzles do dia a dia de quem trabalha de casa. ENTER liga o modo dev.";
            Navigation.Redraw();
            RefreshDescription(Navigation.Selected);
        }

        /// <summary>Hides the menu: the image darkens and the canvas turns off. Tells when it ends.</summary>
        public void TurnOff(float duration, Action finished = null)
        {
            if (root == null || !root.activeSelf) { finished?.Invoke(); return; }
            Navigation.Active = false;
            if (raycaster != null) raycaster.enabled = false;
            StartCoroutine(Darken(duration, finished));
        }

        /// <summary>Turns off at once (the game was started some other way).</summary>
        public void Erase()
        {
            StopAllCoroutines();
            page = Page.Dark;
            if (root != null) root.SetActive(false);
        }

        // =====================================================================
        // Loop
        // =====================================================================
        void Update()
        {
            if (page == Page.Menu || page == Page.Info) Navigation.ReadKeyboard();
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root);
        }

        // =====================================================================
        // Choices
        // =====================================================================
        void Confirmed(int index)
        {
            // The click that skipped the boot must not land on a menu item that has just shown up.
            if (Time.unscaledTime < lockedUntil) return;
            Play(confirmClip);
            if (page == Page.Info) { BackToMenu(); return; }
            var op = (Option)index;
            switch (op)
            {
                case Option.Settings:
                    ShowInfo("CONFIGURAÇÕES",
                        "ÁUDIO ........ volume por grupo\n" +
                        "VÍDEO ........ resolução, tela cheia, pixelização\n" +
                        "CONTROLES .... sensibilidade do mouse\n\n" +
                        "<color=#6b6a5e>Em construção: chega com o salvamento.</color>");
                    break;
                case Option.Credits:
                    ShowInfo("CRÉDITOS",
                        "A.I. BOX  ·  protótipo\n\n" +
                        "Ideia e direção ......... Aluísio\n" +
                        "Motor ................... Unity 6 (URP)\n" +
                        "Fontes .................. Workbench, DotGothic16,\n" +
                        "                          Pixelify Sans e VT323 (SIL OFL)\n" +
                        "Sons .................... gerados em código\n\n" +
                        "<color=#6b6a5e>Feito só com ferramentas gratuitas.</color>");
                    break;
                default:
                    OnChoose?.Invoke(op);
                    break;
            }
        }

        void Returned()
        {
            if (page == Page.Info) { Play(keyClip); BackToMenu(); }
        }

        void BackToMenu()
        {
            Navigation.Set(menuItems);
            Navigation.Select(menuItems.IndexOf(lastInfo), false);
            Switch(Page.Menu);
            RefreshDescription(Navigation.Selected);
        }

        MenuNavigation.Item lastInfo;

        void ShowInfo(string title, string body)
        {
            lastInfo = Navigation.Selected >= 0 && Navigation.Selected < menuItems.Count ? menuItems[Navigation.Selected] : null;
            infoTitle.text = title;
            infoBody.text = body;
            Navigation.Set(infoItems);
            Switch(Page.Info);
        }

        void SelectionChanged(int index)
        {
            Play(keyClip);
            if (page == Page.Menu) RefreshDescription(index);
        }

        void RefreshDescription(int index)
        {
            if (description == null) return;
            if (index < 0 || index >= menuItems.Count) { description.text = ""; return; }
            var it = menuItems[index];
            description.text = it.description ?? "";
        }

        void Switch(Page p)
        {
            page = p;
            bootPage.gameObject.SetActive(p == Page.Boot);
            menuPage.gameObject.SetActive(p == Page.Menu);
            infoPage.gameObject.SetActive(p == Page.Info);
            bool interactive = p == Page.Menu || p == Page.Info;
            Navigation.Active = interactive;
            if (raycaster != null)
            {
                raycaster.enabled = interactive;
                root.GetComponent<Canvas>().worldCamera = PixelEffect.CameraForClicks();
            }
            if (interactive) UIKit.EnsureEventSystem();
        }

        void Play(AudioClip c)
        {
            if (sound != null && c != null) sound.PlayOneShot(c, 0.7f);
        }

        IEnumerator Darken(float duration, Action finished)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                curtain.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / Mathf.Max(0.01f, duration)));
                yield return null;
            }
            page = Page.Dark;
            root.SetActive(false);
            finished?.Invoke();
        }

        // =====================================================================
        // Building (uGUI by code, like the other screens)
        // =====================================================================
        void Build()
        {
            if (root != null) return;
            font = UIKit.MenuFont();
            keyClip = ProceduralSound.KeyPress();
            confirmClip = ProceduralSound.Beep(1200f, 0.05f);
            Navigation.OnConfirm += Confirmed;
            Navigation.OnSelect += SelectionChanged;
            Navigation.OnReturn += Returned;

            var r = UIKit.CreateCanvas("UI_CRT_Menu", 70, out root);
            raycaster = root.GetComponent<GraphicRaycaster>();
            UIKit.AddPanel(r, "Background", Background);

            // Boot: running text in the corner, and the logo in the middle when the POST ends.
            bootPage = Group(r, "Page_Boot");
            bootText = UIKit.AddText(bootPage, font, "", 27, Phosphor, TextAnchor.UpperLeft);
            UIKit.Anchor(bootText.rectTransform, Vector2.zero, Vector2.one, new Vector2(34, 30), new Vector2(-30, -26));
            bootText.verticalOverflow = VerticalWrapMode.Overflow;
            logo = UIKit.AddText(bootPage, font, "", 30, Phosphor, TextAnchor.MiddleCenter);
            logo.verticalOverflow = VerticalWrapMode.Overflow;

            // Main menu
            menuPage = Group(r, "Page_Menu");
            var title = UIKit.AddText(menuPage, font, "A.I. BOX", 92, Phosphor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(title.rectTransform, 70f, 30f, 660f, 96f);
            var sub = UIKit.AddText(menuPage, font, "BOX/BIOS 2.07  ·  inicialização", 24, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(sub.rectTransform, 74f, 118f, 660f, 30f);
            var line = UIKit.AddPanel(menuPage, "Row", Faded);
            UIKit.PlaceAt(line, 72f, 156f, 656f, 2f);

            string[] labels = { "NOVO JOGO", "CONTINUAR", "CONFIGURAÇÕES", "CRÉDITOS", "DEV MODE: OFF", "DESLIGAR" };
            string[] descriptions =
            {
                "Começa a primeira noite.",
                "Nenhum progresso salvo neste computador.",
                "Áudio, vídeo e controles.",
                "Quem fez e com o quê.",
                "",
                "Desliga o computador e fecha o jogo.",
            };
            for (int i = 0; i < labels.Length; i++)
            {
                var it = CreateItem(menuPage, labels[i], 72f, 178f + i * 46f, 440f);
                it.description = descriptions[i];
                menuItems.Add(it);
            }
            continueItem = menuItems[(int)Option.Continue];
            devItem = menuItems[(int)Option.DevMode];

            description = UIKit.AddText(menuPage, font, "", 24, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(description.rectTransform, 74f, 466f, 650f, 60f);
            var hint = UIKit.AddText(menuPage, font, "SETAS escolhem   ENTER confirma   ESC volta", 22, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(hint.rectTransform, 74f, 540f, 650f, 28f);

            // Text page (Settings, Credits) with a single item: BACK.
            infoPage = Group(r, "Page_Info");
            infoTitle = UIKit.AddText(infoPage, font, "", 56, Phosphor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(infoTitle.rectTransform, 70f, 40f, 660f, 64f);
            var infoLine = UIKit.AddPanel(infoPage, "Row", Faded);
            UIKit.PlaceAt(infoLine, 72f, 112f, 656f, 2f);
            infoBody = UIKit.AddText(infoPage, font, "", 26, Phosphor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(infoBody.rectTransform, 74f, 134f, 660f, 340f);
            infoItems.Add(CreateItem(infoPage, "VOLTAR", 72f, 500f, 220f));

            // Very light scanlines (no VHS, no chromatic aberration) and the curtain used to fade out.
            var lines = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "CRT_Scanlines" };
            lines.SetPixels32(new[] { new Color32(0, 0, 0, 34), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
            lines.Apply(false);
            var scanlines = UIKit.AddPicture(r, "Sweep", lines);
            scanlines.uvRect = new Rect(0f, 0f, 1f, Height / 3f);
            scanlines.raycastTarget = false;
            curtain = UIKit.AddPanel(r, "Curtain", new Color(0f, 0f, 0f, 0f)).GetComponent<Image>();
            curtain.raycastTarget = false;

            UIKit.PlaceInWorld(root, glass.transform, Width, Height, 0.003f);
            root.SetActive(false);
        }

        MenuNavigation.Item CreateItem(RectTransform parent, string label, float x, float y, float width)
        {
            var b = UIKit.AddButton(parent, font, label, null, new Color(0f, 0f, 0f, 0f), Phosphor, 34);
            var rt = (RectTransform)b.transform;
            UIKit.PlaceAt(rt, x, y, width, 42f);
            // The inverted strip already marks the selection: no default button highlight.
            var colors = b.colors;
            colors.highlightedColor = colors.normalColor = colors.selectedColor = colors.pressedColor = Color.white;
            colors.disabledColor = Color.white;
            b.colors = colors;
            var text = b.GetComponentInChildren<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            UIKit.Anchor(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-6, 0));
            return new MenuNavigation.Item { label = label, button = b, background = b.GetComponent<Image>(), text = text };
        }

        static RectTransform Group(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UIKit.Stretch(rt);
            return rt;
        }
    }
}
