using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Contents of the notebook apps: PigeonMail, Kez(i)avana (Portal Agora, desligados.net and the plain pages),
    /// Folders and the Pedido Já phone. The desktop, windows and taskbar are in WorkNotebook.Desktop.cs.
    /// </summary>
    public partial class WorkNotebook
    {
        enum App { None, Concord, PigeonMail, Browser, Folders, Phone, Terminal, Peep }

        // The big apps were designed at 1040x566 and open in the window scaled down to 78%
        // (maximizing the window gives back the full size, with bigger text).
        const float AppScale = 0.78f;

        Font longFont, clockFont;

        // PigeonMail
        string mailFolder = "Entrada";
        PantheonScript.Email openedEmail;
        readonly HashSet<string> readEmails = new HashSet<string>();
        readonly Dictionary<string, Image> mailFolderBackgrounds = new Dictionary<string, Image>();
        readonly Dictionary<string, Text> mailFolderLabels = new Dictionary<string, Text>();
        RectTransform emailList;
        ScrollRect emailListScroll, readingScroll;
        RectTransform readingContent;
        Text readingSubject, readingFrom;

        // Kez(i)avana
        readonly List<Image> siteTabBackgrounds = new List<Image>();
        readonly List<int> tabSites = new List<int>();
        GameObject pigeonPage;
        GameObject genericPage, portalPage, forumPage;
        Text portalDate, portalHeadline, portalText, portalCaption, portalMostRead;
        RectTransform feedForum;
        ScrollRect feedScroll;

        // Pedido Já (phone)
        RectTransform phoneContent, phoneActions;
        ScrollRect phoneScroll;

        /// <summary>"Photo" of the headline: orange-gray sky, buildings and the flooded avenue, in 132x34 pixels.</summary>
        static Texture2D HeadlinePhoto()
        {
            if (photoTexture != null) return photoTexture;
            const int L = 132, A = 34;
            photoTexture = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Portal_Photo" };
            var px = new Color[L * A];
            var random = new System.Random(31);
            var heights = new int[L];
            for (int x = 0; x < L;)
            {
                int width = random.Next(5, 13), h = random.Next(8, 22);
                for (int i = 0; i < width && x < L; i++, x++) heights[x] = h;
                x++;
            }
            for (int y = 0; y < A; y++)
                for (int x = 0; x < L; x++)
                {
                    Color c = Color.Lerp(UIKit.Hex("b9a08a"), UIKit.Hex("8c8f96"), y / (float)A);
                    int ground = A - 9;
                    if (y < ground && y >= ground - heights[x]) c = (x + y) % 5 == 0 && y < ground - 2 ? UIKit.Hex("d8c27a") : UIKit.Hex("4a4f5c");
                    if (y >= ground) c = (x + y * 3) % 7 == 0 ? UIKit.Hex("8a8152") : UIKit.Hex("6b6a4c"); // yellowish water
                    px[(A - 1 - y) * L + x] = c;
                }
            photoTexture.SetPixels(px);
            photoTexture.Apply(false);
            return photoTexture;
        }

        void FolderIcon(RectTransform parent, float x, float y, string colorHex)
        {
            Color c = UIKit.Hex(colorHex);
            var tab = UIKit.AddPanel(parent, "Tab", c * 0.85f + new Color(0, 0, 0, 0.15f));
            UIKit.PlaceAt(tab, x, y, 18f, 8f);
            tab.GetComponent<Image>().raycastTarget = false;
            var body = UIKit.AddPanel(parent, "Body", c);
            UIKit.PlaceAt(body, x, y + 5f, 44f, 34f);
            UIKit.Round(body, 3);
            UIKit.HardShadow(body, 2f, 0.18f);
            body.GetComponent<Image>().raycastTarget = false;
        }

        static void PartName(RectTransform parent, float x, float y, float l, float a, Color c, int radius)
        {
            var p = UIKit.AddPanel(parent, "Piece", c);
            UIKit.PlaceAt(p, x, y, l, a);
            if (radius > 0) UIKit.Round(p, radius);
            p.GetComponent<Image>().raycastTarget = false;
        }

        // =====================================================================
        // PigeonMail
        // =====================================================================
        void BuildPigeonMail()
        {
            // Browser page (below the tabs and the address): 1040x486.
            var c = UIKit.AddPanel(browserPanel.GetComponent<RectTransform>(), "Page_PigeonMail", backgroundColor);
            UIKit.PlaceAt(c, 0f, 80f, 1040f, 486f);
            pigeonPage = c.gameObject;
            pigeonPage.SetActive(false);

            var folders = UIKit.AddPanel(c, "Folders", sidebarColor);
            UIKit.PlaceAt(folders, 0f, 0f, 190f, 486f);
            var write = UIKit.AddButton(folders, font, "Escrever", null, highlightColor, Color.white, 15);
            UIKit.PlaceAt((RectTransform)write.transform, 12f, 12f, 166f, 38f);
            write.interactable = false; // company notebook: sending is disabled outside Concord
            mailFolderBackgrounds.Clear();
            mailFolderLabels.Clear();
            var names = PantheonScript.MailFolders;
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                var b = UIKit.AddButton(folders, font, name, () => ShowMailFolder(name), sidebarColor, textColor, 15);
                UIKit.PlaceAt((RectTransform)b.transform, 6f, 66f + i * 42f, 178f, 38f);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                mailFolderBackgrounds[name] = b.GetComponent<Image>();
                mailFolderLabels[name] = t;
            }

            emailListScroll = UIKit.AddScroll(c, backgroundColor, out emailList, 0);
            UIKit.PlaceAt((RectTransform)emailListScroll.transform, 190f, 0f, 330f, 486f);
            var divider = UIKit.AddPanel(c, "Divider", UIKit.Hex("e3e3e3"));
            UIKit.PlaceAt(divider, 520f, 0f, 1f, 486f);

            readingSubject = UIKit.AddText(c, font, "", 22, textColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(readingSubject.rectTransform, 540f, 18f, 480f, 60f);
            readingFrom = UIKit.AddText(c, font, "", 14, fadedColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(readingFrom.rectTransform, 540f, 80f, 480f, 22f);
            readingScroll = UIKit.AddScroll(c, windowColor, out readingContent, 6);
            UIKit.PlaceAt((RectTransform)readingScroll.transform, 530f, 110f, 500f, 366f);
        }

        void ShowPigeonMail()
        {
            ShowPage(pigeonPage);
            ShowMailFolder(mailFolder);
        }

        void ShowMailFolder(string folder)
        {
            mailFolder = folder;
            foreach (var kv in mailFolderBackgrounds) kv.Value.color = kv.Key == folder ? mainColor : sidebarColor;
            var emails = PantheonScript.Emails(state);
            foreach (var kv in mailFolderLabels)
            {
                int n = 0;
                foreach (var m in emails) if (m.folder == kv.Key && !readEmails.Contains(m.id) && kv.Key != "Enviados") n++;
                kv.Value.text = kv.Key + (n > 0 ? "   <color=#3689e6><b>" + n + "</b></color>" : "");
            }

            UIKit.ClearChildren(emailList);
            PantheonScript.Email first = null;
            foreach (var m in emails)
            {
                if (m.folder != folder) continue;
                if (first == null) first = m;
                var thisItem = m;
                bool newItem = !readEmails.Contains(m.id) && folder != "Enviados";
                var item = UIKit.AddButton(emailList, font, "", () => OpenEmail(thisItem), openedEmail == m ? mainColor : backgroundColor, textColor, 14);
                var le = item.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 74f;
                var t = item.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.UpperLeft;
                t.rectTransform.offsetMin = new Vector2(24, 6);
                t.rectTransform.offsetMax = new Vector2(-10, -8);
                t.text = (newItem ? "<b>" : "") + m.from + (newItem ? "</b>" : "") + "   <color=#7e8087>" + m.hour + "</color>\n" +
                         (newItem ? "<b>" : "") + m.subject + (newItem ? "</b>" : "") + "\n<color=#7e8087>" + Summary(m.body) + "</color>";
                if (newItem) PartName((RectTransform)item.transform, 8f, 12f, 8f, 8f, highlightColor, 4);
                var line = UIKit.AddPanel((RectTransform)item.transform, "Row", UIKit.Hex("ececec"));
                UIKit.Anchor(line, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f));
            }
            if (first == null) UIKit.AddLine(emailList, font, "\n   Nada nesta pasta.", 14, fadedColor);
            OpenEmail(openedEmail != null && openedEmail.folder == folder ? openedEmail : first, false);
            Canvas.ForceUpdateCanvases();
            emailListScroll.verticalNormalizedPosition = 1f;
        }

        static string Summary(string body)
        {
            string s = body.Replace("\n", " ");
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }

        void OpenEmail(PantheonScript.Email m) => OpenEmail(m, true);

        void OpenEmail(PantheonScript.Email m, bool redraw)
        {
            openedEmail = m;
            UIKit.ClearChildren(readingContent);
            if (m == null)
            {
                readingSubject.text = "";
                readingFrom.text = "";
                return;
            }
            bool wasNew = readEmails.Add(m.id);
            readingSubject.text = "<b>" + m.subject + "</b>";
            readingFrom.text = m.from + "  ·  " + m.hour;
            UIKit.AddLine(readingContent, longFont, m.body, 16, textColor).lineSpacing = 1.15f;
            Canvas.ForceUpdateCanvases();
            readingScroll.verticalNormalizedPosition = 1f;
            if (redraw && wasNew) ShowMailFolder(mailFolder);
        }

        int UnreadEmails()
        {
            int n = 0;
            foreach (var m in PantheonScript.Emails(state))
                if ((m.folder == "Entrada" || m.folder == "Trabalho") && !readEmails.Contains(m.id)) n++;
            return n;
        }

        // =====================================================================
        // Kez(i)avana (browser)
        // =====================================================================
        void BuildPantheonBrowser()
        {
            NewWindow(App.Browser, "Kez(i)avana", 1040f, 566f, AppScale, out var browser);
            browserPanel = browser.gameObject;

            siteTabBackgrounds.Clear();
            tabSites.Clear();
            var bookmarks = new List<string>(SiteScript.Bookmarks) { "PomboMail", "pileunderflow" };
            for (int i = 0; i < bookmarks.Count; i++)
            {
                int which = i < SiteScript.Bookmarks.Length ? i : i == SiteScript.Bookmarks.Length ? SiteScript.SitePigeon : SiteScript.SitePile;
                tabSites.Add(which);
                var b = UIKit.AddButton(browser, font, bookmarks[i], () => OpenSite(which, true), sidebarColor, textColor, 14);
                UIKit.PlaceAt((RectTransform)b.transform, 12f + i * 146f, 8f, 140f, 30f);
                UIKit.Round(b, 6);
                siteTabBackgrounds.Add(b.GetComponent<Image>());
            }
            BuildAddressBar(browser); // back, Home and the typeable address (WorkNotebook.Sites.cs)

            // Plain page (rich text + action buttons)
            var genericPanel = UIKit.AddPanel(browser, "Page_Generic", backgroundColor);
            UIKit.PlaceAt(genericPanel, 0f, 80f, 1040f, 486f);
            siteScroll = UIKit.AddScroll(genericPanel, backgroundColor, out siteContent, 6);
            UIKit.PlaceAt((RectTransform)siteScroll.transform, 12f, 4f, 1016f, 424f);
            var go = new GameObject("Site_Actions", typeof(RectTransform));
            siteActions = (RectTransform)go.transform;
            siteActions.SetParent(genericPanel, false);
            UIKit.PlaceAt(siteActions, 12f, 436f, 1016f, 40f);
            var notice = UIKit.AddText(genericPanel, font, "notebook da empresa: o acesso fica registrado", 11, fadedColor, TextAnchor.MiddleRight);
            UIKit.PlaceAt(notice.rectTransform, 620f, 440f, 408f, 30f);
            genericPage = genericPanel.gameObject;

            portalPage = BuildPortal(browser);
            forumPage = BuildUnplugged(browser);
            BuildPigeonMail();
            BuildNewPages(browser);
        }

        void MarkSiteTab(int which)
        {
            for (int i = 0; i < siteTabBackgrounds.Count; i++) siteTabBackgrounds[i].color = tabSites[i] == which ? backgroundColor : sidebarColor;
        }

        void ShowGenericSite()
        {
            ShowPage(genericPage);
        }

        // ---------------------------------------------------------------- Portal Agora
        GameObject BuildPortal(RectTransform browser)
        {
            var p = UIKit.AddPanel(browser, "Page_Portal", backgroundColor);
            UIKit.PlaceAt(p, 0f, 80f, 1040f, 486f);
            var topBar = UIKit.AddPanel(p, "Header", UIKit.Hex("b3261e"));
            UIKit.PlaceAt(topBar, 0f, 0f, 1040f, 50f);
            var logo = UIKit.AddText(topBar, font, "<b>PORTAL AGORA</b>", 28, Color.white, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(logo.rectTransform, 18f, 0f, 400f, 50f);
            portalDate = UIKit.AddText(topBar, font, "", 13, UIKit.Hex("fbd3cf"), TextAnchor.MiddleRight);
            UIKit.PlaceAt(portalDate.rectTransform, 600f, 0f, 420f, 50f);

            portalHeadline = UIKit.AddText(p, font, "", 21, textColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(portalHeadline.rectTransform, 18f, 60f, 660f, 56f);
            var photo = UIKit.AddPicture(p, "Photo", HeadlinePhoto());
            UIKit.PlaceAt(photo.rectTransform, 18f, 120f, 660f, 140f);
            portalCaption = UIKit.AddText(p, font, "", 11, fadedColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(portalCaption.rectTransform, 18f, 262f, 660f, 16f);
            portalText = UIKit.AddText(p, longFont, "", 14, textColor, TextAnchor.UpperLeft);
            portalText.lineSpacing = 1.1f;
            UIKit.PlaceAt(portalText.rectTransform, 18f, 284f, 660f, 140f);

            var more = UIKit.AddText(p, font, "<b>Mais lidas</b>", 16, UIKit.Hex("b3261e"), TextAnchor.UpperLeft);
            UIKit.PlaceAt(more.rectTransform, 706f, 62f, 316f, 22f);
            var stroke = UIKit.AddPanel(p, "Dash", UIKit.Hex("b3261e"));
            UIKit.PlaceAt(stroke, 706f, 86f, 316f, 2f);
            portalMostRead = UIKit.AddText(p, font, "", 14, textColor, TextAnchor.UpperLeft);
            portalMostRead.lineSpacing = 1.2f;
            UIKit.PlaceAt(portalMostRead.rectTransform, 706f, 96f, 316f, 320f);

            var ad = UIKit.AddPanel(p, "Council_Ad", UIKit.Hex("fdecea"));
            UIKit.PlaceAt(ad, 0f, 436f, 1040f, 50f);
            UIKit.AddText(ad, font, "<b>Viu algo suspeito?</b> Disque 0800-ANC-0000. Denunciar é proteger.", 15, UIKit.Hex("a12a1e"), TextAnchor.MiddleCenter);
            p.gameObject.SetActive(false);
            return p.gameObject;
        }

        void ShowPortal()
        {
            ShowPage(portalPage);
            int day = state != null ? state.day : 1;
            portalDate.text = DayScript.DayName(day).ToLowerInvariant() + "  ·  edição das " + (state != null ? state.Clock : "09:00");
            portalHeadline.text = "<b>" + DayScript.Headline(day) + "</b>";
            portalCaption.text = PantheonScript.Caption(day);
            // The body reuses the news page (without its first 4 lines: logo, date, blank line and headline).
            var lines = SiteScript.Page(state, SiteScript.SitePortal, siteActionList).Split('\n');
            portalText.text = UIKit.Readable(string.Join("\n", lines, Mathf.Min(4, lines.Length), Mathf.Max(0, lines.Length - 4)));
            var more = PantheonScript.MostRead(day);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < more.Length; i++) sb.Append("<color=#b3261e><b>" + (i + 1) + "</b></color>  " + more[i] + "\n\n");
            portalMostRead.text = sb.ToString();
        }

        // ---------------------------------------------------------------- desligados.net
        GameObject BuildUnplugged(RectTransform browser)
        {
            Color background = UIKit.Hex("111316"), card = UIKit.Hex("1b1e22"), green = UIKit.Hex("9be37a"), light = UIKit.Hex("e6e6e6"), gray = UIKit.Hex("8b9098");
            var p = UIKit.AddPanel(browser, "Page_Desligados", background);
            UIKit.PlaceAt(p, 0f, 80f, 1040f, 486f);

            var topBar = UIKit.AddPanel(p, "Header", card);
            UIKit.PlaceAt(topBar, 0f, 0f, 1040f, 44f);
            var logo = UIKit.AddText(topBar, font, "<b>desligados.net</b>", 20, green, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(logo.rectTransform, 16f, 0f, 220f, 44f);
            var search = UIKit.AddPanel(topBar, "Search", UIKit.Hex("26292e"));
            UIKit.PlaceAt(search, 250f, 8f, 420f, 28f);
            UIKit.Round(search, 14);
            UIKit.AddText(search, font, "   buscar em desligados", 13, gray, TextAnchor.MiddleLeft);
            var user = UIKit.AddText(topBar, font, "anon_22andar  ·  14 pts", 13, light, TextAnchor.MiddleRight);
            UIKit.PlaceAt(user.rectTransform, 700f, 0f, 324f, 44f);

            var sb = new System.Text.StringBuilder("<b>comunidades</b>\n\n");
            foreach (var c in PantheonScript.Communities)
                sb.Append(c == "d/todas" ? "<color=#9be37a><b>" + c + "</b></color>\n" : c + "\n");
            var list = UIKit.AddText(p, font, sb.ToString(), 14, gray, TextAnchor.UpperLeft);
            list.lineSpacing = 1.3f;
            UIKit.PlaceAt(list.rectTransform, 16f, 58f, 160f, 400f);

            feedScroll = UIKit.AddScroll(p, background, out feedForum, 8);
            UIKit.PlaceAt((RectTransform)feedScroll.transform, 186f, 54f, 540f, 426f);

            var over = UIKit.AddPanel(p, "Overlay", card);
            UIKit.PlaceAt(over, 740f, 54f, 286f, 92f);
            UIKit.Round(over, 6);
            var aboutText = UIKit.AddText(over, font, "<b>Sobre</b>\n<color=#8b9098>fórum de quem desligou a própria IA em 2029. moderado.</color>", 13, light, TextAnchor.UpperLeft);
            UIKit.Anchor(aboutText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 8), new Vector2(-10, -8));
            var rules = UIKit.AddPanel(p, "Rules", card);
            UIKit.PlaceAt(rules, 740f, 154f, 286f, 150f);
            UIKit.Round(rules, 6);
            var rulesText = UIKit.AddText(rules, font, "<b>Regras</b>\n<color=#8b9098>" + string.Join("\n", PantheonScript.Rules) + "</color>", 13, light, TextAnchor.UpperLeft);
            rulesText.lineSpacing = 1.2f;
            UIKit.Anchor(rulesText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 8), new Vector2(-10, -8));
            var ncbNotice = UIKit.AddPanel(p, "Council_Notice", UIKit.Hex("b3261e"));
            UIKit.PlaceAt(ncbNotice, 740f, 312f, 286f, 92f);
            UIKit.Round(ncbNotice, 6);
            var inside = UIKit.AddPanel(ncbNotice, "Background", UIKit.Hex("2a1513"));
            UIKit.Anchor(inside, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            UIKit.Round(inside, 5);
            var ncbText = UIKit.AddText(inside, font, "<b>Aviso da ANC</b>\nEste fórum é monitorado conforme a Lei 14.229. Conteúdo pode ser removido sem aviso.", 12, UIKit.Hex("f0b2a8"), TextAnchor.UpperLeft);
            UIKit.Anchor(ncbText.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-8, -6));

            p.gameObject.SetActive(false);
            return p.gameObject;
        }

        void ShowUnplugged()
        {
            ShowPage(forumPage);
            Color card = UIKit.Hex("1b1e22"), light = UIKit.Hex("e6e6e6");
            UIKit.ClearChildren(feedForum);
            foreach (var post in PantheonScript.Posts(state))
            {
                var c = UIKit.AddPanel(feedForum, "Post", card);
                UIKit.Round(c, 6);
                var le = c.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 104f;
                var votes = UIKit.AddText(c, longFont, "<color=#9be37a>^</color>\n<b>" + post.votes + "</b>\n<color=#8b9098>v</color>", 13, light, TextAnchor.UpperCenter);
                UIKit.PlaceAt(votes.rectTransform, 4f, 8f, 52f, 70f);
                string tag = post.tag == null ? "" :
                    post.tag == "removido" ? "   <color=#f0857a>[removido]</color>" : "   <color=#9be37a>[" + post.tag + "]</color>";
                var header = UIKit.AddText(c, font, "<color=#9be37a>" + post.community + "</color>  ·  por " + post.author + tag, 12, UIKit.Hex("8b9098"), TextAnchor.UpperLeft);
                UIKit.PlaceAt(header.rectTransform, 60f, 8f, 460f, 18f);
                var title = UIKit.AddText(c, font, "<b>" + post.title + "</b>", 16, light, TextAnchor.UpperLeft);
                UIKit.PlaceAt(title.rectTransform, 60f, 26f, 460f, 22f);
                var excerpt = UIKit.AddText(c, longFont, post.excerpt, 13, UIKit.Hex("b5b8bd"), TextAnchor.UpperLeft);
                UIKit.PlaceAt(excerpt.rectTransform, 60f, 50f, 460f, 34f);
                var footer = UIKit.AddText(c, font, post.comments == 0 ? "comentários fechados" : post.comments + " comentários", 11, UIKit.Hex("8b9098"), TextAnchor.UpperLeft);
                UIKit.PlaceAt(footer.rectTransform, 60f, 86f, 460f, 16f);
            }
            Canvas.ForceUpdateCanvases();
            feedScroll.verticalNormalizedPosition = 1f;
        }

        // =====================================================================
        // Pedido Já: the app opens on the phone. Until the 3D phone exists, it shows up as a device
        // drawn on top of the desktop (temporary).
        // =====================================================================
        void BuildPhone()
        {
            var body = UIKit.AddPanel(overlayLayer, "Phone_Window", UIKit.Hex("1c1c1e"));
            UIKit.PlaceAt(body, 384f, 40f, 272f, 508f);
            UIKit.Round(body, 24);
            UIKit.HardShadow(body);
            var screen = UIKit.AddPanel(body, "Screen", Color.white);
            UIKit.PlaceAt(screen, 10f, 14f, 252f, 480f);
            UIKit.Round(screen, 14);
            screen.gameObject.AddComponent<RectMask2D>();
            var topBar = UIKit.AddPanel(screen, "Header", UIKit.Hex("e8574a"));
            UIKit.PlaceAt(topBar, 0f, 0f, 252f, 48f);
            UIKit.AddText(topBar, font, "<b>Pedido Já</b>", 20, Color.white, TextAnchor.MiddleCenter);
            phoneScroll = UIKit.AddScroll(screen, Color.white, out phoneContent, 6);
            UIKit.PlaceAt((RectTransform)phoneScroll.transform, 8f, 54f, 236f, 290f);
            var go = new GameObject("Phone_Actions", typeof(RectTransform), typeof(VerticalLayoutGroup));
            phoneActions = (RectTransform)go.transform;
            phoneActions.SetParent(screen, false);
            UIKit.PlaceAt(phoneActions, 10f, 350f, 232f, 84f);
            var vl = go.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 6f;
            vl.childControlHeight = vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            var store = UIKit.AddButton(screen, font, "Guardar o celular", () => CloseApp(App.Phone), UIKit.Hex("eef0f3"), textColor, 14);
            UIKit.PlaceAt((RectTransform)store.transform, 10f, 440f, 232f, 32f);
            UIKit.Round(store, 6);
            phone = body.gameObject;
            body.gameObject.SetActive(false);
        }

        void OpenPhone()
        {
            OpenApp(App.Phone, false);
            var actions = new List<(string label, System.Action action)>();
            string text = SiteScript.Page(state, SiteScript.SiteDelivery, actions);
            var lines = text.Split('\n'); // without the logo (it is already at the top of the app)
            UIKit.ClearChildren(phoneContent);
            UIKit.AddLine(phoneContent, font, UIKit.Readable(string.Join("\n", lines, 1, lines.Length - 1)), 14, textColor);
            UIKit.ClearChildren(phoneActions);
            foreach (var a in actions)
            {
                var action = a.action;
                var b = UIKit.AddButton(phoneActions, font, a.label, () => { action(); OpenPhone(); }, UIKit.Hex("e8574a"), Color.white, 14);
                var le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 36f;
                UIKit.Round(b, 6);
            }
            Canvas.ForceUpdateCanvases();
            phoneScroll.verticalNormalizedPosition = 1f;
        }

    }
}

