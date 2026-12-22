using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// pileunderflow.com inside Kez(i)avana: list of questions, site search and the open question with its
    /// answer, example and comments. The texts are in PileScript. Addresses: "/" (list),
    /// "/busca?q=term" and "/p/number". Opening a question costs 5 minutes, like any page.
    /// </summary>
    public partial class WorkNotebook
    {
        static readonly Color PileLink = UIKit.Hex("1a4fd6"), PileMark = UIKit.Hex("d9622b"), PileGreen = UIKit.Hex("2f8f4e");

        GameObject pilePage;
        InputField pileSearchField;
        ScrollRect pileScroll;
        RectTransform pileContent;
        Text pileAccount;

        // =====================================================================
        // Building
        // =====================================================================
        GameObject BuildPile(RectTransform browser)
        {
            var p = NewPage(browser, "Page_Pile", UIKit.Hex("eef0f3"));
            var topBar = UIKit.AddPanel(p, "Header", Color.white);
            UIKit.PlaceAt(topBar, 0f, 0f, 1040f, 46f);
            var strip = UIKit.AddPanel(topBar, "Strip", PileMark);
            UIKit.PlaceAt(strip, 0f, 0f, 1040f, 3f);
            var ic = UIKit.AddPicture(topBar, "Icon", PixelIcon.GetTexture("pile"));
            UIKit.PlaceAt(ic.rectTransform, 14f, 8f, 32f, 32f);
            var logo = UIKit.AddText(topBar, font, PileScript.Logo, 22, textColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(logo.rectTransform, 54f, 3f, 190f, 43f);
            pileSearchField = UIKit.AddField(topBar, font, PileScript.SearchHint, false, 14, UIKit.Hex("eef0f3"), textColor, fadedColor, textColor);
            UIKit.PlaceAt((RectTransform)pileSearchField.transform, 250f, 10f, 510f, 28f);
            foreach (var g in new[] { pileSearchField.textComponent, (Text)pileSearchField.placeholder })
            {
                UIKit.Anchor(g.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 1), new Vector2(-12, -1));
                g.verticalOverflow = VerticalWrapMode.Overflow;
            }
            pileSearchField.onSubmit.AddListener(SearchPile);
            var ask = AeroTheme.AddButton(topBar, font, PileScript.AskButton, () => pileAccount.text = PileScript.NotEnoughPoints, 14);
            UIKit.PlaceAt((RectTransform)ask.transform, 888f, 9f, 140f, 30f);

            pileScroll = UIKit.AddScroll(p, UIKit.Hex("eef0f3"), out pileContent, 6);
            UIKit.PlaceAt((RectTransform)pileScroll.transform, 0f, 50f, 768f, 432f);

            PileBox(p, PileScript.Rule, 58f, 116f, UIKit.Hex("fff6e4"));
            PileBox(p, PileScript.AINotice, 182f, 96f, Color.white);
            pileAccount = PileBox(p, PileScript.Account, 286f, 122f, Color.white);
            return p.gameObject;
        }

        /// <summary>Text box of the right column.</summary>
        Text PileBox(RectTransform parent, string text, float y, float height, Color color)
        {
            var c = UIKit.AddPanel(parent, "Box", color);
            UIKit.PlaceAt(c, 776f, y, 252f, height);
            var t = UIKit.AddText(c, longFont, text, 13, textColor, TextAnchor.UpperLeft);
            t.lineSpacing = 1.15f;
            UIKit.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 6), new Vector2(-10, -10));
            return t;
        }

        // =====================================================================
        // Navigation
        // =====================================================================
        void OpenPile(string url, bool chargeTime)
        {
            site = SiteScript.SitePile;
            if (chargeTime && state != null) state.AdvanceTime(5f, true);
            SetAddress(url);
            MarkSiteTab(site);
            ShowPage(pilePage);
            pileAccount.text = PileScript.Account;
            UIKit.ClearChildren(pileContent);

            string rest = url.Substring(PileScript.Address.Length).Trim('/');
            const string searchPrefix = "busca?q=";
            string term = rest.StartsWith(searchPrefix, System.StringComparison.OrdinalIgnoreCase) ? rest.Substring(searchPrefix.Length) : "";
            pileSearchField.SetTextWithoutNotify(term);
            if (rest.StartsWith("p/", System.StringComparison.OrdinalIgnoreCase))
            {
                var question = int.TryParse(rest.Substring(2), out int id) ? PileScript.Find(state, id) : null;
                if (question != null) ShowQuestion(question);
                else UIKit.AddLine(pileContent, longFont, PileScript.DoesNotExist, 15, textColor);
            }
            else ListPile(term);

            Canvas.ForceUpdateCanvases();
            pileScroll.verticalNormalizedPosition = 1f;
        }

        void SearchPile(string term)
        {
            term = (term ?? "").Trim();
            Navigate(PileScript.Address + (term.Length > 0 ? "/busca?q=" + term : ""), false);
        }

        // =====================================================================
        // List
        // =====================================================================
        void ListPile(string term)
        {
            var words = WithoutAccents(term).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            int howMany = 0;
            foreach (var p in PileScript.Questions(state))
            {
                string target = WithoutAccents(SearchText(p));
                bool matches = true;
                foreach (var w in words) if (!target.Contains(w)) { matches = false; break; }
                if (!matches) continue;
                PileItem(p);
                howMany++;
            }
            if (howMany == 0) UIKit.AddLine(pileContent, longFont, PileScript.NothingFor(term), 15, textColor);
        }

        static string SearchText(PileQuestion p) => p.title + " " + p.body + " " + p.tags + " " + p.keys + " " + p.ticket;

        void PileItem(PileQuestion p)
        {
            bool suggested = p.ticket != null && state != null && p.day == state.day;
            var c = UIKit.AddPanel(pileContent, "Question_" + p.id, suggested ? UIKit.Hex("fff6e4") : Color.white);
            var le = c.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 102f;

            var votes = UIKit.AddText(c, longFont, "<b>" + p.votes + "</b>\nvotos", 12, fadedColor, TextAnchor.UpperCenter);
            UIKit.PlaceAt(votes.rectTransform, 4f, 8f, 64f, 44f);
            bool answered = p.answer != null;
            var badge = UIKit.AddPanel(c, "Replies", answered ? PileGreen : UIKit.Hex("dfe2e6"));
            UIKit.PlaceAt(badge, 8f, 58f, 56f, 20f);
            UIKit.AddText(badge, longFont, answered ? "1 resp." : "0 resp.", 11, answered ? Color.white : fadedColor, TextAnchor.MiddleCenter);

            var link = UIKit.AddButton(c, font, p.title, () => Navigate(p.Url, true), new Color(1f, 1f, 1f, 0f), PileLink, 17);
            UIKit.PlaceAt((RectTransform)link.transform, 70f, 6f, 660f, 24f);
            var title = link.GetComponentInChildren<Text>();
            title.alignment = TextAnchor.MiddleLeft;
            title.verticalOverflow = VerticalWrapMode.Overflow; // 24 px minus the margins do not fit the line, and Text cuts everything
            var excerpt = UIKit.AddText(c, longFont, p.body, 13, textColor, TextAnchor.UpperLeft);
            excerpt.name = "Excerpt";
            UIKit.PlaceAt(excerpt.rectTransform, 78f, 32f, 645f, 42f);
            var pe = UIKit.AddText(c, longFont, PileTags(p) + (suggested ? "   <color=#d9622b>" + PileScript.Suggested + "</color>" : ""), 12, fadedColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(pe.rectTransform, 78f, 78f, 440f, 20f);
            var author = UIKit.AddText(c, longFont, p.author, 12, fadedColor, TextAnchor.MiddleRight);
            UIKit.PlaceAt(author.rectTransform, 520f, 78f, 205f, 20f);
        }

        static string PileTags(PileQuestion p) => "<color=#2c6f8f>" + p.tags.Replace("  ", "  ·  ") + "</color>";

        // =====================================================================
        // Open question
        // =====================================================================
        void ShowQuestion(PileQuestion p)
        {
            ColumnButton(pileContent, "< " + PileScript.BackButton, () => Navigate(PileScript.Address, false), 210f);
            UIKit.AddLine(pileContent, font, "<b>" + p.title + "</b>", 21, textColor);
            UIKit.AddLine(pileContent, longFont, "por " + p.author + "  ·  vista " + p.views.ToString("N0", new System.Globalization.CultureInfo("pt-BR")) + " vezes  ·  " + PileTags(p), 12, fadedColor);
            if (p.notice != null)
            {
                var a = PileBlock(UIKit.Hex("f6d776"), 12);
                UIKit.AddLine(a, longFont, p.notice, 13, UIKit.Hex("5a4300"));
            }
            var question = PileBlock(Color.white, 70);
            PileVotes(question, p.votes);
            UIKit.AddLine(question, longFont, p.body, 15, textColor);

            if (p.answer != null)
            {
                var r = PileBlock(UIKit.Hex("f3faf4"), 70);
                PileVotes(r, p.answerVotes);
                UIKit.AddLine(r, font, "<b>" + PileScript.AcceptedAnswer + "</b>  ·  " + p.answerAuthor, 13, PileGreen);
                UIKit.AddLine(r, longFont, p.answer, 15, textColor);
                if (p.example != null) PileExample(r, p);
            }
            if (p.comments.Length == 0) return;
            var answerCard = PileBlock(Color.white, 70);
            foreach (var line in p.comments)
            {
                int cut = line.IndexOf(": ", System.StringComparison.Ordinal);
                UIKit.AddLine(answerCard, longFont, "<color=#1a4fd6>" + line.Substring(0, cut) + "</color>  " + line.Substring(cut + 2), 13, textColor);
            }
        }

        /// <summary>Box that grows with its content. The left margin keeps room for the votes.</summary>
        RectTransform PileBlock(Color color, int leftMargin, RectTransform parent = null)
        {
            var b = UIKit.AddPanel(parent != null ? parent : pileContent, "Block", color);
            var v = b.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(leftMargin, 12, 9, 9);
            v.spacing = 8;
            v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return b;
        }

        void PileVotes(RectTransform block, int votes)
        {
            var t = UIKit.AddText(block, longFont, "<b>" + votes + "</b>\n<size=11>votos</size>", 16, fadedColor, TextAnchor.UpperCenter);
            t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UIKit.PlaceAt(t.rectTransform, 4f, 7f, 62f, 48f);
            block.gameObject.AddComponent<LayoutElement>().minHeight = 58f; // one-line question: the votes do not leak out
        }

        void PileExample(RectTransform answer, PileQuestion p)
        {
            var background = PileBlock(UIKit.Hex("1b1726"), 12, answer);
            var t = UIKit.AddLine(background, monoFont, p.example, 17, UIKit.Hex("e6e1f2"));
            t.supportRichText = false; // "i < 3" in the code must not become a tag
            if (p.code) t.gameObject.AddComponent<CodeHighlighter>();
            if (p.output != null)
            {
                var s = UIKit.AddLine(background, monoFont, PileScript.Output + "\n" + p.output, 17, UIKit.Hex("8b83a3"));
                s.supportRichText = false;
            }
            if (p.code) ColumnButton(answer, PileScript.TestButton, () => CopyFromPile(p), 200f);
        }

        /// <summary>A fixed width button in a column that stretches its children: the row stretches, the button does not.</summary>
        void ColumnButton(RectTransform column, string label, UnityEngine.Events.UnityAction action, float width)
        {
            var line = new GameObject("Button_Row", typeof(RectTransform), typeof(LayoutElement));
            var rt = (RectTransform)line.transform;
            rt.SetParent(column, false);
            line.layer = column.gameObject.layer;
            line.GetComponent<LayoutElement>().minHeight = line.GetComponent<LayoutElement>().preferredHeight = 28f;
            var b = AeroTheme.AddButton(rt, font, label, action, 14);
            UIKit.PlaceAt((RectTransform)b.transform, 0f, 0f, width, 28f);
        }

        /// <summary>Copies the example to the Chamados folder and opens it in the IDE. If the copy already exists, opens the player's one untouched.</summary>
        void CopyFromPile(PileQuestion p)
        {
            var folder = system.Root.Child("Chamados") ?? system.Root;
            string name = PileScript.CopyFile(p);
            var node = folder.Child(name) ?? folder.Add(new OSNode { name = name, text = PileScript.CopyHeader(p) + p.example + "\n" });
            OpenInPeep(node);
            if (currentFolder == folder) JumpTo(folder);
        }
    }
}
