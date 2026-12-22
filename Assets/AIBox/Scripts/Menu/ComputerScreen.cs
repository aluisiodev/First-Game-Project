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
    /// The Settings page is the only place where the player changes the language.
    /// </summary>
    public class ComputerScreen : MonoBehaviour
    {
        public enum Option { NewGame, Continue, Settings, Credits, DevMode, TurnOff }
        enum Page { Dark, Boot, Menu, Settings, Credits }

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
        const string FadedTag = "#6b6a5e";
        // Entry of each option in the Menu table, in the order of the enum Option. The DEV MODE one depends on being on or off.
        static readonly string[] OptionKeys = { "new_game", "continue", "settings", "credits", "dev_off", "turn_off" };

        GameObject root;
        GraphicRaycaster raycaster;
        Font font;
        RectTransform bootPage, menuPage, infoPage;
        Text bootText, logo, subtitle, description, menuHint, infoTitle, infoBody, infoHint;
        Image curtain;
        readonly List<string> boot = new List<string>();
        readonly List<MenuNavigation.Item> menuItems = new List<MenuNavigation.Item>();
        readonly List<MenuNavigation.Item> settingsItems = new List<MenuNavigation.Item>();
        readonly List<MenuNavigation.Item> creditsItems = new List<MenuNavigation.Item>();
        MenuNavigation.Item devItem, continueItem, languageItem, backItem;
        bool devMode;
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
            devMode = dev;
            devItem.label = Loc.T(dev ? "Menu/dev_on" : "Menu/dev_off");
            devItem.description = Loc.T(dev ? "Menu/dev_on.help" : "Menu/dev_off.help");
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
            if (page == Page.Menu || InfoOpen) Navigation.ReadKeyboard();
        }

        void OnEnable() => Loc.LanguageChanged += LanguageChanged;
        void OnDisable() => Loc.LanguageChanged -= LanguageChanged;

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
            if (page == Page.Settings && settingsItems[index] == languageItem) { ChangeLanguage(+1); return; }
            if (InfoOpen) { BackToMenu(); return; }
            var op = (Option)index;
            switch (op)
            {
                case Option.Settings:
                    DrawSettings();
                    OpenInfo(Page.Settings, settingsItems);
                    break;
                case Option.Credits:
                    DrawCredits();
                    OpenInfo(Page.Credits, creditsItems);
                    break;
                default:
                    OnChoose?.Invoke(op);
                    break;
            }
        }

        void Returned()
        {
            if (InfoOpen) { Play(keyClip); BackToMenu(); }
        }

        /// <summary>Left or right on the language line.</summary>
        void Adjusted(int step)
        {
            if (page != Page.Settings || settingsItems[Navigation.Selected] != languageItem) return;
            Play(keyClip);
            ChangeLanguage(step);
        }

        void ChangeLanguage(int step) => Loc.StepLanguage(step);

        /// <summary>Unity swapped the language: every text of the CRT is written again.</summary>
        void LanguageChanged(Unity.Localization.Locale locale)
        {
            if (root == null) return;
            WriteTexts();
            if (page == Page.Settings) DrawSettings();
            if (page == Page.Credits) DrawCredits();
        }

        void BackToMenu()
        {
            Navigation.Set(menuItems);
            Navigation.Select(menuItems.IndexOf(lastInfo), false);
            Switch(Page.Menu);
            RefreshDescription(Navigation.Selected);
        }

        MenuNavigation.Item lastInfo;

        bool InfoOpen => page == Page.Settings || page == Page.Credits;

        void OpenInfo(Page p, List<MenuNavigation.Item> items)
        {
            lastInfo = Navigation.Selected >= 0 && Navigation.Selected < menuItems.Count ? menuItems[Navigation.Selected] : null;
            languageItem.button.gameObject.SetActive(p == Page.Settings);
            Navigation.Set(items);
            Switch(p);
        }

        /// <summary>Settings page: the language line (changes with left and right) and what is still to come.</summary>
        void DrawSettings()
        {
            languageItem.label = Loc.T("Menu/settings.language", Loc.LanguageName);
            infoTitle.text = Loc.T("Menu/settings");
            infoBody.text = Loc.T("Menu/settings.body") + "\n\n<color=" + FadedTag + ">" + Loc.T("Menu/settings.soon") + "</color>";
            UIKit.PlaceAt(infoBody.rectTransform, 74f, 200f, 660f, 274f); // below the language line
            infoHint.text = Loc.T("Menu/settings.hint");
            Navigation.Redraw();
        }

        void DrawCredits()
        {
            infoTitle.text = Loc.T("Menu/credits");
            infoBody.text = Loc.T("Menu/credits.body") + "\n\n<color=" + FadedTag + ">" + Loc.T("Menu/credits.footer") + "</color>";
            UIKit.PlaceAt(infoBody.rectTransform, 74f, 134f, 660f, 340f);
            infoHint.text = "";
        }

        /// <summary>Fixed texts of the CRT, in the current language.</summary>
        void WriteTexts()
        {
            subtitle.text = Loc.T("Menu/subtitle");
            menuHint.text = Loc.T("Menu/hint");
            for (int i = 0; i < menuItems.Count; i++)
            {
                if (menuItems[i] == devItem) continue;
                menuItems[i].label = Loc.T("Menu/" + OptionKeys[i]);
                menuItems[i].description = Loc.T("Menu/" + OptionKeys[i] + ".help");
            }
            backItem.label = Loc.T("Menu/back");
            RefreshDev(devMode);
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
            infoPage.gameObject.SetActive(InfoOpen);
            bool interactive = p == Page.Menu || InfoOpen;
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
            Navigation.OnAdjust += Adjusted;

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
            subtitle = UIKit.AddText(menuPage, font, "", 24, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(subtitle.rectTransform, 74f, 118f, 660f, 30f);
            var line = UIKit.AddPanel(menuPage, "Row", Faded);
            UIKit.PlaceAt(line, 72f, 156f, 656f, 2f);

            for (int i = 0; i < OptionKeys.Length; i++) menuItems.Add(CreateItem(menuPage, 72f, 178f + i * 46f, 440f));
            continueItem = menuItems[(int)Option.Continue];
            devItem = menuItems[(int)Option.DevMode];

            description = UIKit.AddText(menuPage, font, "", 24, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(description.rectTransform, 74f, 466f, 650f, 60f);
            menuHint = UIKit.AddText(menuPage, font, "", 22, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(menuHint.rectTransform, 74f, 540f, 650f, 28f);

            // Settings (language and BACK) and Credits (only BACK) share the same page.
            infoPage = Group(r, "Page_Info");
            infoTitle = UIKit.AddText(infoPage, font, "", 56, Phosphor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(infoTitle.rectTransform, 70f, 40f, 660f, 64f);
            var infoLine = UIKit.AddPanel(infoPage, "Row", Faded);
            UIKit.PlaceAt(infoLine, 72f, 112f, 656f, 2f);
            infoBody = UIKit.AddText(infoPage, font, "", 26, Phosphor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(infoBody.rectTransform, 74f, 134f, 660f, 340f);
            languageItem = CreateItem(infoPage, 72f, 134f, 560f);
            backItem = CreateItem(infoPage, 72f, 474f, 220f);
            settingsItems.Add(languageItem);
            settingsItems.Add(backItem);
            creditsItems.Add(backItem);
            infoHint = UIKit.AddText(infoPage, font, "", 22, Faded, TextAnchor.UpperLeft);
            UIKit.PlaceAt(infoHint.rectTransform, 74f, 540f, 650f, 28f);
            WriteTexts();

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

        MenuNavigation.Item CreateItem(RectTransform parent, float x, float y, float width)
        {
            var b = UIKit.AddButton(parent, font, "", null, new Color(0f, 0f, 0f, 0f), Phosphor, 34);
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
            return new MenuNavigation.Item { button = b, background = b.GetComponent<Image>(), text = text };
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
