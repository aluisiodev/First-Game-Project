using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Notebook OS with the "Dead Aero" look (aluOS port): wallpaper, draggable desktop icons,
    /// windows that move/resize/minimize (WindowManager), taskbar with
    /// Start, shortcuts, buttons of the open windows, Air, VPN and the game time; Start menu, right-click
    /// menu, Trash, Weather badge and the call notice.
    ///
    /// Screen layers (1040x620), from back to front:
    ///   Wallpaper → Weather badge → Icons → Windows (1040x580) → Overlay (phone, notice) → Taskbar → Menus.
    /// </summary>
    public partial class WorkNotebook
    {
        const float ScreenWidth = 1040f, ScreenHeight = 620f, TaskbarHeight = 40f;
        const float IconStep = 84f, IconWidth = 76f;

        static Texture2D photoTexture;

        WindowManager windowManager;
        RectTransform screenRoot, iconLayer, overlayLayer, taskButtons, startMenu, contextMenu;
        Button startButton;
        GameObject phone;
        Text weatherBadge, airChip;
        Image airChipBackground;
        int weatherDay = -1;
        GameObject pigeonBadge, concordBadge;
        Text pigeonBadgeText, concordBadgeText;
        GameObject notification;
        Text notificationText;
        bool notificationDismissed;

        class DesktopIcon
        {
            public string name;
            public RectTransform rt;
            public Image selection;
            public bool goesToTrash;
            public System.Action open;
        }
        readonly List<DesktopIcon> icons = new List<DesktopIcon>();
        readonly List<DesktopIcon> inTrash = new List<DesktopIcon>();
        DesktopIcon trashIcon, selectedIcon;
        RectTransform trashList;

        // =====================================================================
        // Building
        // =====================================================================

        /// <summary>
        /// Builds the desktop background and the Concord window. Returns the Concord content (1040x566),
        /// where WorkNotebook puts the lock, call and work screens.
        /// </summary>
        RectTransform BuildDesktop(RectTransform screen)
        {
            screenRoot = screen;
            longFont = UIKit.TextFont();
            clockFont = UIKit.MenuFont();
            icons.Clear();
            inTrash.Clear();
            selectedIcon = null;

            var wall = UIKit.AddPicture(screen, "Wallpaper", AeroTheme.Wallpaper());
            wall.raycastTarget = true; // clicking the background does not go through the screen
            wall.gameObject.AddComponent<OSClick>().onClick = WallClick;

            BuildWeatherBadge(screen);
            iconLayer = Layer(screen, "Icons", 0f, ScreenWidth, ScreenHeight - TaskbarHeight);
            var windows = Layer(screen, "Windows", 0f, ScreenWidth, ScreenHeight - TaskbarHeight);
            windowManager = new WindowManager(windows) { LeftMargin = IconStep + 8f };
            windowManager.Changed += RedrawTaskbar;
            overlayLayer = Layer(screen, "Overlay", 0f, ScreenWidth, ScreenHeight - TaskbarHeight);

            var concord = NewWindow(App.Concord, "Concord  ·  equipe-produto", 1040f, 566f, AppScale, out var area);
            concord.canClose = () => !(state != null && state.callInProgress); // the daily does not wait
            return area;
        }

        /// <summary>After the Concord screens: the other apps, icons, taskbar, menus and notice.</summary>
        void BuildPantheonApps()
        {
            BuildPantheonBrowser(); // PigeonMail is a site inside the browser
            BuildFoldersWindow();
            BuildPeep();
            BuildTerminal(); // after Folders: uses the same FileSystem
            BuildTrash();
            BuildPhone();
            BuildIcons();
            BuildNotification(overlayLayer);
            BuildTaskbar(screenRoot);
            BuildStartMenu(screenRoot);
            BuildContextMenu(screenRoot);
            weatherDay = -1;
            RefreshPantheon();
        }

        static RectTransform Layer(RectTransform parent, string name, float y, float l, float a)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UIKit.PlaceAt(rt, 0f, y, l, a);
            return rt;
        }

        /// <summary>Creates an app window (closed) and returns where to draw its content, at the base size.</summary>
        OSWindow NewWindow(App app, string title, float baseWidth, float baseHeight, float scale, out RectTransform content)
        {
            var j = windowManager.Create(font, app.ToString(), title, baseWidth, baseHeight, scale);
            content = j.Content;
            return j;
        }

        // ---------------------------------------------------------------- Weather badge
        void BuildWeatherBadge(RectTransform screen)
        {
            var badge = UIKit.AddPanel(screen, "Weather_Badge", Color.white);
            UIKit.PlaceAt(badge, ScreenWidth - 268f, 10f, 256f, 30f);
            AeroTheme.Dress(badge, AeroTheme.GradientStrip("f4fbfd", "d4ecf4"));
            badge.GetComponent<Image>().raycastTarget = false;
            var border = UIKit.AddPanel(screen, "Badge_Border", AeroTheme.Border);
            border.SetSiblingIndex(badge.GetSiblingIndex());
            UIKit.PlaceAt(border, ScreenWidth - 269f, 9f, 258f, 32f);
            border.GetComponent<Image>().raycastTarget = false;
            weatherBadge = UIKit.AddText(badge, font, "", 14, AeroTheme.Ink, TextAnchor.MiddleCenter);
        }

        static int TemperatureOfDay(int day) => WeatherScript.OfDay(day).max;

        void RefreshWeather(int day)
        {
            var air = PantheonScript.AirOfDay(day);
            weatherBadge.text = "Clima <b>" + TemperatureOfDay(day) + "°</b>  ·  Ar <color=#a12a1e><b>" + air.index + "</b></color>  ·  " + air.summary;
            airChip.text = "<b>Ar " + air.index + "</b>";
        }

        // =====================================================================
        // Desktop icons (drag, select, double click opens, Trash)
        // =====================================================================
        void BuildIcons()
        {
            NewIcon("Concord", "balloon", "7a5af5", false, () => OpenApp(App.Concord));
            NewIcon("PomboMail", "letter", "3689e6", false, () => OpenApp(App.PigeonMail));
            NewIcon("Kez(i)avana", "globe", "2ea7a0", false, () => OpenApp(App.Browser));
            NewIcon("Pedido Já", "phone", "e8574a", false, OpenPhone);
            NewIcon("Terminal", "terminal", "0c1a1f", false, () => OpenApp(App.Terminal));
            NewIcon("Peep Studio", "peep", "6b4fa8", false, () => OpenApp(App.Peep));
            foreach (var p in PantheonScript.Folders)
            {
                if (p == "Pedido Já") continue;
                string name = p;
                NewIcon(name, "folder", name == "nao_abrir" ? "b9b4c9" : "f2c94c", true, () => OpenFolder(name));
            }
            trashIcon = NewIcon("Lixeira", "trash", "8fa3ad", false, () => windowManager.Open("Lixeira"));
            ArrangeIcons();
        }

        DesktopIcon NewIcon(string name, string drawing, string colorHex, bool goesToTrash, System.Action open)
        {
            var rt = UIKit.AddPanel(iconLayer, "Icon_" + name, new Color(1f, 1f, 1f, 0f)); // transparent, but takes the click
            UIKit.PlaceAt(rt, 0f, 0f, IconWidth, 76f);
            var icon = new DesktopIcon { name = name, rt = rt, goesToTrash = goesToTrash, open = open };
            var selected = UIKit.AddPanel(rt, "Selection", new Color(0.84f, 0.94f, 0.97f, 0.55f));
            selected.GetComponent<Image>().raycastTarget = false;
            icon.selection = selected.GetComponent<Image>();
            icon.selection.enabled = false;
            var drawingRt = Layer(rt, "Drawing", 4f, 40f, 40f);
            drawingRt.anchoredPosition = new Vector2((IconWidth - 40f) * 0.5f, -4f);
            DrawIcon(drawingRt, drawing, colorHex);
            var label = UIKit.AddText(rt, font, name, 13, UIKit.Hex("0b2a3a"), TextAnchor.UpperCenter);
            UIKit.PlaceAt(label.rectTransform, -4f, 46f, IconWidth + 8f, 30f);
            var glow = label.gameObject.AddComponent<Shadow>();
            glow.effectColor = new Color(1f, 1f, 1f, 0.75f);
            glow.effectDistance = new Vector2(1f, -1f);

            var drag = rt.gameObject.AddComponent<OSDrag>();
            drag.margin = 30f;
            drag.onStart = () => Select(icon);
            drag.onRing = () => Select(icon);
            drag.onDoubleClick = () => { Select(icon); icon.open?.Invoke(); };
            drag.onDrop = _ => IconDropped(icon);
            icons.Add(icon);
            return icon;
        }

        void Select(DesktopIcon icon)
        {
            selectedIcon = icon;
            foreach (var i in icons) i.selection.enabled = i == icon;
        }

        /// <summary>Puts the icons on the grid (columns from top to bottom, starting on the left), as in aluOS.</summary>
        void ArrangeIcons()
        {
            int perColumn = Mathf.Max(1, Mathf.FloorToInt((ScreenHeight - TaskbarHeight - 8f) / IconStep));
            int n = 0;
            foreach (var i in icons)
            {
                if (!i.rt.gameObject.activeSelf) continue;
                if (i == trashIcon)
                {
                    // The Trash stays in the bottom right corner, as in the Dead Aero prototype.
                    i.rt.anchoredPosition = new Vector2(ScreenWidth - IconWidth - 8f, -(ScreenHeight - TaskbarHeight - 84f));
                    continue;
                }
                i.rt.anchoredPosition = new Vector2(8f + (n / perColumn) * IconStep, -(8f + (n % perColumn) * IconStep));
                n++;
            }
        }

        void IconDropped(DesktopIcon icon)
        {
            if (icon == trashIcon || trashIcon == null) return;
            var a = icon.rt.anchoredPosition;
            var l = trashIcon.rt.anchoredPosition;
            bool overlapping = Mathf.Abs(a.x - l.x) < IconWidth * 0.6f && Mathf.Abs(a.y - l.y) < 60f;
            if (!overlapping) return;
            if (!icon.goesToTrash)
            {
                // Apps do not go to the Trash: the icon goes back beside it.
                icon.rt.anchoredPosition = l + new Vector2(IconStep, 0f);
                return;
            }
            icon.rt.gameObject.SetActive(false);
            inTrash.Add(icon);
            if (selectedIcon == icon) selectedIcon = null;
            RefreshTrash();
        }

        // ---------------------------------------------------------------- icon drawings (40x40, in pixels)
        void DrawIcon(RectTransform parent, string drawing, string colorHex)
        {
            // App and folder icons are the same as in aluOS (PixelIcon, 16x16 at scale 2).
            string aluOSIcon = drawing switch
            {
                "folder" => colorHex == "b9b4c9" ? "folder_gray" : "folder",
                "letter" => "pigeon",
                "globe" => "kez",
                "balloon" => "concord",
                "trash" => "trash",
                "terminal" => "terminal",
                "peep" => "peep",
                _ => null,
            };
            var tex = aluOSIcon != null ? PixelIcon.GetTexture(aluOSIcon) : null;
            if (tex != null)
            {
                var img = UIKit.AddPicture(parent, "Icon_" + aluOSIcon, tex);
                UIKit.PlaceAt(img.rectTransform, 4f, 4f, 32f, 32f);
                return;
            }
            Color c = UIKit.Hex(colorHex), white = Color.white;
            switch (drawing)
            {
                case "folder":
                    PartName(parent, 2f, 4f, 16f, 6f, c * 0.85f + new Color(0, 0, 0, 0.15f), 0);
                    PartName(parent, 0f, 8f, 40f, 30f, AeroTheme.Border * 0.9f, 0);
                    PartName(parent, 1f, 9f, 38f, 28f, c, 0);
                    PartName(parent, 1f, 9f, 38f, 2f, Color.Lerp(c, white, 0.6f), 0);
                    break;
                case "letter":
                    PartName(parent, 0f, 7f, 40f, 28f, AeroTheme.Border, 0);
                    PartName(parent, 1f, 8f, 38f, 26f, c, 0);
                    PartName(parent, 6f, 13f, 28f, 3f, white, 0);
                    PartName(parent, 6f, 19f, 18f, 3f, white, 0);
                    break;
                case "balloon":
                    PartName(parent, 0f, 4f, 40f, 26f, AeroTheme.Border, 0);
                    PartName(parent, 1f, 5f, 38f, 24f, c, 0);
                    PartName(parent, 6f, 29f, 8f, 7f, c, 0);
                    PartName(parent, 7f, 12f, 26f, 3f, white, 0);
                    PartName(parent, 7f, 18f, 16f, 3f, white, 0);
                    break;
                case "globe":
                    PartName(parent, 4f, 4f, 32f, 32f, AeroTheme.Border, 6);
                    PartName(parent, 5f, 5f, 30f, 30f, c, 6);
                    PartName(parent, 5f, 19f, 30f, 2f, white, 0);
                    PartName(parent, 19f, 5f, 2f, 30f, white, 0);
                    PartName(parent, 9f, 9f, 6f, 4f, Color.Lerp(c, white, 0.5f), 0);
                    break;
                case "phone":
                    PartName(parent, 4f, 2f, 32f, 36f, UIKit.Hex("7a1d14"), 0);
                    PartName(parent, 5f, 3f, 30f, 34f, c, 0);
                    var p = UIKit.AddText(parent, clockFont, "<b>P</b>", 22, white, TextAnchor.MiddleCenter);
                    UIKit.PlaceAt(p.rectTransform, 5f, 3f, 30f, 30f);
                    break;
                case "trash":
                    PartName(parent, 6f, 6f, 28f, 4f, AeroTheme.Border, 0);
                    PartName(parent, 15f, 3f, 10f, 3f, AeroTheme.Border, 0);
                    PartName(parent, 8f, 10f, 24f, 28f, AeroTheme.Border, 0);
                    PartName(parent, 9f, 11f, 22f, 26f, c, 0);
                    for (int i = 0; i < 3; i++) PartName(parent, 13f + i * 6f, 14f, 2f, 20f, Color.Lerp(c, white, 0.55f), 0);
                    break;
            }
        }

        // =====================================================================
        // Trash
        // =====================================================================
        void BuildTrash()
        {
            NewWindow(App.None, "Lixeira", 420f, 260f, 1f, out var c);
            // The window is created with the id "None": renamed in the window manager.
            windowManager.Rename(App.None.ToString(), "Lixeira");
            var go = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup));
            trashList = (RectTransform)go.transform;
            trashList.SetParent(c, false);
            UIKit.PlaceAt(trashList, 12f, 12f, 396f, 236f);
            var vl = go.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 6f;
            vl.childControlHeight = vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            RefreshTrash();
        }

        void RefreshTrash()
        {
            if (trashList == null) return;
            UIKit.ClearChildren(trashList);
            int files = system != null ? system.trash.Count : 0;
            if (inTrash.Count == 0 && files == 0)
            {
                var empty = UIKit.AddLine(trashList, font, "<color=#5c7480>A Lixeira está vazia.\nArraste uma pasta da área de trabalho até a Lixeira,\nou use Excluir no explorador.</color>", 14, AeroTheme.Ink);
                empty.alignment = TextAnchor.UpperLeft;
                return;
            }
            foreach (var icon in inTrash)
            {
                var item = icon;
                TrashLine(item.name + "  <color=#5c7480>(atalho)</color>", () => Restore(item));
            }
            if (system == null) return;
            foreach (var node in system.trash)
            {
                var item = node;
                TrashLine(item.name, () => RestoreFile(item));
            }
        }

        void TrashLine(string label, UnityEngine.Events.UnityAction restore)
        {
            var line = UIKit.AddPanel(trashList, "Item", AeroTheme.Selection);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            var t = UIKit.AddText(line, font, label, 14, AeroTheme.Ink, TextAnchor.MiddleLeft);
            UIKit.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-104, 0));
            var b = AeroTheme.AddButton(line, font, "Restaurar", restore, 13);
            UIKit.PlaceAt((RectTransform)b.transform, 302f, 3f, 88f, 24f);
        }

        void Restore(DesktopIcon icon)
        {
            inTrash.Remove(icon);
            icon.rt.gameObject.SetActive(true);
            ArrangeIcons();
            RefreshTrash();
        }

        // =====================================================================
        // Taskbar
        // =====================================================================
        void BuildTaskbar(RectTransform screen)
        {
            var bar = UIKit.AddPanel(screen, "Taskbar", Color.white);
            UIKit.PlaceAt(bar, 0f, ScreenHeight - TaskbarHeight, ScreenWidth, TaskbarHeight);
            AeroTheme.Dress(bar, AeroTheme.Taskbar);
            var line = UIKit.AddPanel(bar, "Glow", new Color(1f, 1f, 1f, 0.7f));
            UIKit.PlaceAt(line, 0f, 0f, ScreenWidth, 1f);
            line.GetComponent<Image>().raycastTarget = false;

            startButton = AeroTheme.AddButton(bar, font, "<b>Iniciar</b>", ToggleStartMenu, 15, AeroTheme.GreenButton, UIKit.Hex("123d12"));
            UIKit.PlaceAt((RectTransform)startButton.transform, 6f, 6f, 92f, 28f);

            // shortcuts (the name is invisible: the automated test finds the button by it)
            float x = 108f;
            Shortcut(bar, ref x, "Concord", "balloon", "7a5af5", () => OpenApp(App.Concord), out concordBadge, out concordBadgeText);
            Shortcut(bar, ref x, "PomboMail", "letter", "3689e6", () => OpenApp(App.PigeonMail), out pigeonBadge, out pigeonBadgeText);
            Shortcut(bar, ref x, "Kez(i)avana", "globe", "2ea7a0", () => OpenApp(App.Browser), out _, out _);
            Shortcut(bar, ref x, "Pastas", "folder", "f2c94c", () => OpenApp(App.Folders), out _, out _);
            Shortcut(bar, ref x, "Terminal", "terminal", "0c1a1f", () => OpenApp(App.Terminal), out _, out _);
            Shortcut(bar, ref x, "Pedido Já", "phone", "e8574a", OpenPhone, out _, out _);
            var separator = UIKit.AddPanel(bar, "Separator", new Color(1f, 1f, 1f, 0.5f));
            UIKit.PlaceAt(separator, x + 2f, 8f, 1f, 24f);

            taskButtons = Layer(bar, "Open_Windows", 0f, 0f, TaskbarHeight);
            UIKit.PlaceAt(taskButtons, x + 10f, 0f, 760f - x, TaskbarHeight);

            // tray: Air, VPN and the game time
            var airBackground = UIKit.AddPanel(bar, "Air_Chip", Color.white);
            UIKit.PlaceAt(airBackground, 774f, 8f, 70f, 24f);
            airChipBackground = AeroTheme.Dress(airBackground, AeroTheme.GradientStrip("fdecea", "f6c9c2"));
            airChip = UIKit.AddText(airBackground, font, "", 13, UIKit.Hex("a12a1e"), TextAnchor.MiddleCenter);
            var vpn = UIKit.AddPanel(bar, "VPN_Chip", Color.white);
            UIKit.PlaceAt(vpn, 850f, 8f, 112f, 24f);
            AeroTheme.Dress(vpn, AeroTheme.GradientStrip("d7f0f8", "b5dcea"));
            UIKit.AddText(vpn, font, "VPN Vértice <color=#2e9d4a>●</color>", 13, UIKit.Hex("1d4f91"), TextAnchor.MiddleCenter);
            clockText = UIKit.AddText(bar, clockFont, "", 15, Color.white, TextAnchor.MiddleCenter);
            UIKit.PlaceAt(clockText.rectTransform, 966f, 0f, 70f, TaskbarHeight);
            var shadow = clockText.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0.2f, 0.3f, 0.6f);
            shadow.effectDistance = new Vector2(1f, -1f);
            RedrawTaskbar();
        }

        void Shortcut(RectTransform bar, ref float x, string name, string drawing, string colorHex, UnityEngine.Events.UnityAction action, out GameObject badge, out Text badgeText)
        {
            var rt = UIKit.AddPanel(bar, "Shortcut_" + name, new Color(1f, 1f, 1f, 0f));
            UIKit.PlaceAt(rt, x, 4f, 32f, 32f);
            var b = rt.gameObject.AddComponent<Button>();
            b.onClick.AddListener(action);
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.35f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.55f);
            b.colors = colors;
            // Name (invisible), the first text of the shortcut: the automated test finds the button by it.
            var label = UIKit.AddText(rt, font, name, 1, new Color(0f, 0f, 0f, 0f), TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            var d = Layer(rt, "Drawing", 0f, 40f, 40f);
            d.localScale = new Vector3(0.7f, 0.7f, 1f);
            d.anchoredPosition = new Vector2(2f, -2f);
            DrawIcon(d, drawing, colorHex);
            var bd = UIKit.AddPanel(rt, "Badge", UIKit.Hex("e5484d"));
            UIKit.PlaceAt(bd, 20f, -2f, 16f, 14f);
            bd.GetComponent<Image>().raycastTarget = false;
            badgeText = UIKit.AddText(bd, font, "", 10, Color.white, TextAnchor.MiddleCenter);
            badge = bd.gameObject;
            badge.SetActive(false);
            x += 36f;
        }

        /// <summary>One button per open window (in the order they were opened); the focused one looks "pressed".</summary>
        void RedrawTaskbar()
        {
            if (taskButtons == null) return;
            UIKit.ClearChildren(taskButtons);
            var openCount = windowManager.OpenWindows;
            float width = openCount.Count == 0 ? 0f : Mathf.Min(150f, (taskButtons.rect.width - 4f * openCount.Count) / openCount.Count);
            for (int i = 0; i < openCount.Count; i++)
            {
                string id = openCount[i];
                var j = windowManager.Window(id);
                bool focused = windowManager.Focused == id && !j.Minimized;
                var b = AeroTheme.AddButton(taskButtons, font, j.Title, () => windowManager.TaskbarClick(id), 13,
                    focused ? AeroTheme.GradientStrip("a9d6ea", "6fb3d3") : AeroTheme.LightButton);
                UIKit.PlaceAt((RectTransform)b.transform, i * (width + 4f), 6f, width, 28f);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                if (j.Minimized) t.color = AeroTheme.Faded;
                // Empty text as the first text: the automated test does not mistake this button for the app shortcut.
                var empty = UIKit.AddText((RectTransform)b.transform, font, "", 1, Color.clear, TextAnchor.MiddleCenter);
                empty.transform.SetAsFirstSibling();
            }
        }

        // =====================================================================
        // Start menu and right-click menu
        // =====================================================================
        void BuildStartMenu(RectTransform screen)
        {
            startMenu = UIKit.AddPanel(screen, "Start_Menu", AeroTheme.Border);
            UIKit.PlaceAt(startMenu, 4f, ScreenHeight - TaskbarHeight - 410f, 262f, 408f);
            UIKit.HardShadow(startMenu, 5f, 0.3f);
            var glass = UIKit.AddPanel(startMenu, "Glass", AeroTheme.Body);
            UIKit.Anchor(glass, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            var topBar = UIKit.AddPanel(glass, "Header", Color.white);
            UIKit.PlaceAt(topBar, 0f, 0f, 260f, 44f);
            AeroTheme.Dress(topBar, AeroTheme.ActiveBar);
            var who = UIKit.AddText(topBar, font, "<b>voce@casa</b>\n<color=#5c7480>0 contatos online</color>", 13, AeroTheme.Ink, TextAnchor.MiddleLeft);
            UIKit.Anchor(who.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-8, 0));

            (string name, string drawing, string color, System.Action action)[] items =
            {
                ("Concord", "balloon", "7a5af5", () => OpenApp(App.Concord)),
                ("PomboMail", "letter", "3689e6", () => OpenApp(App.PigeonMail)),
                ("Kez(i)avana", "globe", "2ea7a0", () => OpenApp(App.Browser)),
                ("Pastas", "folder", "f2c94c", () => OpenApp(App.Folders)),
                ("Terminal", "terminal", "0c1a1f", () => OpenApp(App.Terminal)),
                ("Peep Studio", "peep", "6b4fa8", () => OpenApp(App.Peep)),
                ("Pedido Já", "phone", "e8574a", OpenPhone),
                ("Lixeira", "trash", "8fa3ad", () => windowManager.Open("Lixeira")),
            };
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var b = UIKit.AddButton(glass, font, item.name, () => { CloseMenus(); item.action(); }, AeroTheme.Body, AeroTheme.Ink, 15);
                UIKit.PlaceAt((RectTransform)b.transform, 4f, 50f + i * 38f, 252f, 36f);
                var itemText = b.GetComponentInChildren<Text>();
                itemText.alignment = TextAnchor.MiddleLeft;
                UIKit.Anchor(itemText.rectTransform, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-6, 0));
                var colors = b.colors;
                colors.highlightedColor = AeroTheme.Selection;
                b.colors = colors;
                var d = Layer((RectTransform)b.transform, "Drawing", 0f, 40f, 40f);
                d.localScale = new Vector3(0.65f, 0.65f, 1f);
                d.anchoredPosition = new Vector2(8f, -5f);
                DrawIcon(d, item.drawing, item.color);
            }
            var turnOff = UIKit.AddButton(glass, font, "Desligar  <color=#8b6a64>(bloqueado pela TI)</color>", null, UIKit.Hex("f3e4e1"), UIKit.Hex("a12a1e"), 13);
            UIKit.PlaceAt((RectTransform)turnOff.transform, 4f, 362f, 252f, 38f);
            turnOff.interactable = false;
            startMenu.gameObject.SetActive(false);
        }

        void BuildContextMenu(RectTransform screen)
        {
            contextMenu = UIKit.AddPanel(screen, "Context_Menu", AeroTheme.Border);
            UIKit.PlaceAt(contextMenu, 0f, 0f, 212f, 132f);
            UIKit.HardShadow(contextMenu, 4f, 0.3f);
            var glass = UIKit.AddPanel(contextMenu, "Glass", AeroTheme.Body);
            UIKit.Anchor(glass, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            (string label, System.Action action)[] items =
            {
                ("Organizar ícones", ArrangeIcons),
                ("Abrir Pastas", () => OpenApp(App.Folders)),
                ("Abrir Kez(i)avana", () => OpenApp(App.Browser)),
            };
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var b = UIKit.AddButton(glass, font, item.label, () => { CloseMenus(); item.action(); }, AeroTheme.Body, AeroTheme.Ink, 14);
                UIKit.PlaceAt((RectTransform)b.transform, 3f, 3f + i * 30f, 204f, 28f);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                var colors = b.colors;
                colors.highlightedColor = AeroTheme.Selection;
                b.colors = colors;
            }
            var customize = UIKit.AddButton(glass, font, "Personalizar  <color=#8b9aa3>(TI)</color>", null, AeroTheme.Body, AeroTheme.Faded, 14);
            UIKit.PlaceAt((RectTransform)customize.transform, 3f, 97f, 204f, 28f);
            customize.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            customize.interactable = false;
            contextMenu.gameObject.SetActive(false);
        }

        void ToggleStartMenu()
        {
            bool open = !startMenu.gameObject.activeSelf;
            CloseMenus();
            startMenu.gameObject.SetActive(open);
            if (open) startMenu.SetAsLastSibling();
        }

        void CloseMenus()
        {
            if (startMenu != null) startMenu.gameObject.SetActive(false);
            if (contextMenu != null) contextMenu.gameObject.SetActive(false);
        }

        /// <summary>Click on the wallpaper: left clears the selection; right opens the menu where it was clicked.</summary>
        void WallClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) { Select(null); CloseMenus(); return; }
            if (e.button != PointerEventData.InputButton.Right) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(screenRoot, e.position, e.pressEventCamera ?? e.enterEventCamera, out var local)) return;
            // local is relative to the screen center; converts to "from the top left corner".
            float x = local.x + screenRoot.rect.width * 0.5f, y = screenRoot.rect.height * 0.5f - local.y;
            CloseMenus();
            x = Mathf.Min(x, ScreenWidth - contextMenu.rect.width - 4f);
            y = Mathf.Min(y, ScreenHeight - TaskbarHeight - contextMenu.rect.height - 4f);
            contextMenu.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            contextMenu.gameObject.SetActive(true);
            contextMenu.SetAsLastSibling();
        }

        /// <summary>
        /// For WorkDesk: with the notebook up close, the right button on the screen belongs to the OS (menu),
        /// not to the camera.
        /// </summary>
        public bool UsesRightButton(Vector2 screenPos)
        {
            var cam = PixelEffect.CameraForClicks();
            return uiRoot != null && uiRoot.activeSelf && isOpen && cam != null && WorldArea != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(WorldArea, screenPos, cam);
        }

        // =====================================================================
        // Call notice (in the corner, above the taskbar)
        // =====================================================================
        void BuildNotification(RectTransform layer)
        {
            var card = UIKit.AddPanel(layer, "Notification", AeroTheme.Border);
            UIKit.PlaceAt(card, ScreenWidth - 330f, ScreenHeight - TaskbarHeight - 110f, 320f, 102f);
            UIKit.HardShadow(card, 5f, 0.3f);
            var glass = UIKit.AddPanel(card, "Glass", AeroTheme.Body);
            UIKit.Anchor(glass, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            var topBar = UIKit.AddPanel(glass, "Header", Color.white);
            UIKit.PlaceAt(topBar, 0f, 0f, 318f, 24f);
            AeroTheme.Dress(topBar, AeroTheme.ActiveBar);
            UIKit.AddText(topBar, font, "   <b>Concord</b>", 13, AeroTheme.Ink, TextAnchor.MiddleLeft);
            notificationText = UIKit.AddText(glass, font, "", 16, AeroTheme.Ink, TextAnchor.UpperLeft);
            UIKit.PlaceAt(notificationText.rectTransform, 14f, 32f, 290f, 24f);
            var answer = AeroTheme.AddButton(glass, font, "<b>Atender</b>", () => { OpenApp(App.Concord); StartCall(); }, 14, AeroTheme.GreenButton, UIKit.Hex("123d12"));
            UIKit.PlaceAt((RectTransform)answer.transform, 14f, 64f, 140f, 28f);
            var after = AeroTheme.AddButton(glass, font, "Depois", () => { notificationDismissed = true; notification.SetActive(false); }, 14);
            UIKit.PlaceAt((RectTransform)after.transform, 164f, 64f, 140f, 28f);
            notification = card.gameObject;
            notification.SetActive(false);
        }

        // =====================================================================
        // Opening and closing apps
        // =====================================================================
        void OpenApp(App app) => OpenApp(app, true);

        void OpenApp(App app, bool prepare)
        {
            CloseMenus();
            if (app == App.Phone) { phone.SetActive(true); phone.transform.SetAsLastSibling(); }
            else if (app == App.PigeonMail) windowManager.Open(App.Browser.ToString()); // PigeonMail is a site
            else windowManager.Open(app.ToString());
            if (!prepare) return;
            switch (app)
            {
                case App.PigeonMail: OpenSite(SiteScript.SitePigeon, false); break;
                case App.Browser: if (addressField != null) Go(currentAddress ?? HomeAddress, false); break;
                case App.Folders: JumpTo(currentFolder ?? system.Root); break;
                case App.Phone: OpenPhone(); break;
                case App.Terminal: terminalNeedsFocus = true; break;
                case App.Peep: PreparePeep(); break;
                case App.Concord:
                    if (CurrentScreen() == 3 && tab == 0) { unread = 0; RefreshTabs(); }
                    break;
            }
        }

        void CloseApp(App app)
        {
            if (app == App.Phone) { if (phone != null) phone.SetActive(false); return; }
            windowManager.Close(app.ToString());
        }

        bool ConcordInFront => windowManager != null && windowManager.Focused == App.Concord.ToString() && windowManager.Visible(App.Concord.ToString());

        /// <summary>Called by RefreshScreen: the call opens Concord; the ringing shows the notice.</summary>
        void RefreshPantheonScreen(int t)
        {
            if (windowManager == null) return;
            if (t == 2 && !ConcordInFront) OpenApp(App.Concord, false);
            if (!ringing) notificationDismissed = false;
        }

        /// <summary>Every frame: clicks (focus, closing menus), clock, weather, badges and the call notice.</summary>
        void RefreshPantheon()
        {
            if (windowManager == null || state == null) return;
            windowManager.ReadClicks();
            RefreshTerminal();
            RefreshPeep();
            if (windowManager.NewClick)
            {
                var target = windowManager.LastTarget.transform;
                bool inMenu = (startMenu != null && target.IsChildOf(startMenu)) || (contextMenu != null && target.IsChildOf(contextMenu)) ||
                              (startButton != null && target.IsChildOf(startButton.transform));
                if (!inMenu) CloseMenus();
            }
            clockText.text = state.Clock;
            if (weatherDay != state.day)
            {
                weatherDay = state.day;
                RefreshWeather(state.day);
            }
            int emails = UnreadEmails();
            pigeonBadge.SetActive(emails > 0);
            pigeonBadgeText.text = emails.ToString();
            concordBadge.SetActive(unread > 0);
            concordBadgeText.text = unread > 9 ? "9+" : unread.ToString();
            bool show = ringing && !notificationDismissed && !ConcordInFront;
            if (notification.activeSelf != show)
            {
                notification.SetActive(show);
                if (show)
                {
                    notification.transform.SetAsLastSibling();
                    notificationText.text = "<b>" + CallScript.OfDay(state, state.day).who + "</b> está chamando";
                }
            }
        }
    }
}
