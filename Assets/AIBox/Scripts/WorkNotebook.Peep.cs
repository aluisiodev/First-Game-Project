using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Peep Studio, the IDE of aluOS's purple duckling: list of .js files, editor with colors and line numbers, console.
    /// The files are the ones in FileSystem (what is edited here changes in the explorer and in the terminal).
    /// Runs with JSCompiler (Jint) only in DEV mode; in normal mode the license has expired (PeepUnlocked).
    /// </summary>
    public partial class WorkNotebook
    {
        const float PeepWidth = 780f, PeepHeight = 440f, PeepSidebar = 168f, PeepTop = 36f, PeepConsole = 116f, PeepFooter = 20f;
        const float PeepMargin = 40f, PeepCodeWidth = PeepWidth - PeepSidebar - PeepMargin - 12f;
        const int PeepLimit = 6000;

        OSNode peepFile;
        InputField peepField;
        KeepOnEscape peepGuard;
        Text peepNumbers, peepName, peepPosition;
        RectTransform peepList, peepConsole, peepNotice, peepCodeArea;
        LayoutElement peepHeightText;
        ScrollRect peepScroll, peepConsoleScroll;
        CanvasRenderer peepCursor;
        TextGenerator peepGenerator;
        int peepPreviousCursor = -1;
        bool peepNeedsFit;

        /// <summary>Who can run code. To unlock it in both modes, just return true here.</summary>
        bool PeepUnlocked => state != null && state.devMode;

        // =====================================================================
        // Building
        // =====================================================================
        void BuildPeep()
        {
            NewWindow(App.Peep, PeepScript.Title, PeepWidth, PeepHeight, 1f, out var c);
            Color background = UIKit.Hex("1b1726"), side = UIKit.Hex("241f33"), letter = UIKit.Hex("e6e1f2"), faded = UIKit.Hex("8b83a3");
            float halfHeight = PeepHeight - PeepTop - PeepConsole - PeepFooter;

            // header
            var topBar = UIKit.AddPanel(c, "Header", AeroTheme.Selection);
            UIKit.PlaceAt(topBar, 0f, 0f, PeepWidth, PeepTop);
            var run = AeroTheme.AddButton(topBar, font, PeepScript.Run, RunInPeep, 13, AeroTheme.GreenButton, UIKit.Hex("123d12"));
            UIKit.PlaceAt((RectTransform)run.transform, 8f, 6f, 116f, 24f);
            var newItem = AeroTheme.AddButton(topBar, font, PeepScript.NewFile, NewInPeep, 13);
            UIKit.PlaceAt((RectTransform)newItem.transform, 132f, 6f, 110f, 24f);
            peepName = UIKit.AddText(topBar, font, "", 13, AeroTheme.Ink, TextAnchor.MiddleRight);
            UIKit.PlaceAt(peepName.rectTransform, 260f, 0f, PeepWidth - 272f, PeepTop);

            // sidebar
            var sidebar = UIKit.AddPanel(c, "Sidebar", side);
            UIKit.PlaceAt(sidebar, 0f, PeepTop, PeepSidebar, PeepHeight - PeepTop - PeepFooter);
            var label = UIKit.AddText(sidebar, font, PeepScript.Files, 11, faded, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(label.rectTransform, 12f, 6f, 140f, 18f);
            peepList = Layer(sidebar, "List", 28f, PeepSidebar, PeepHeight - PeepTop - PeepFooter - 28f);

            // editor: an InputField as tall as the text inside a scroll area (so the mouse wheel and the bar work)
            peepScroll = UIKit.AddScroll(c, background, out var content, 0);
            peepCodeArea = (RectTransform)peepScroll.transform;
            UIKit.PlaceAt(peepCodeArea, PeepSidebar, PeepTop, PeepWidth - PeepSidebar, halfHeight);
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            var page = UIKit.AddPanel(content, "Door_Leaf", new Color(0f, 0f, 0f, 0f));
            peepHeightText = page.gameObject.AddComponent<LayoutElement>();
            peepNumbers = UIKit.AddText(page, monoFont, "", 17, UIKit.Hex("5f5778"), TextAnchor.UpperRight);
            peepNumbers.verticalOverflow = VerticalWrapMode.Overflow;
            UIKit.Anchor(peepNumbers.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(PeepMargin - 10f, -6f));
            peepField = UIKit.AddField(page, monoFont, "", true, 17, new Color(0f, 0f, 0f, 0f), letter, faded, UIKit.Hex("ffcf5a"));
            UIKit.Anchor((RectTransform)peepField.transform, Vector2.zero, Vector2.one, new Vector2(PeepMargin, 0f), Vector2.zero);
            var t = peepField.textComponent;
            UIKit.Anchor(t.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(PeepCodeWidth, -6f));
            t.gameObject.AddComponent<CodeHighlighter>();
            peepField.characterLimit = PeepLimit;
            peepGuard = KeepOnEscape.In(peepField);
            peepField.onValueChanged.AddListener(PeepChanged);

            // license notice (normal mode only)
            peepNotice = UIKit.AddPanel(c, "License", UIKit.Hex("f6d776"));
            UIKit.PlaceAt(peepNotice, PeepSidebar, PeepTop, PeepWidth - PeepSidebar, 24f);
            var titleTextShort = UIKit.AddText(peepNotice, font, PeepScript.License, 12, UIKit.Hex("5a4300"), TextAnchor.MiddleLeft);
            UIKit.Anchor(titleTextShort.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-8, 0));

            // console and footer
            peepConsoleScroll = UIKit.AddScroll(c, UIKit.Hex("120f1a"), out peepConsole, 0);
            UIKit.PlaceAt((RectTransform)peepConsoleScroll.transform, PeepSidebar, PeepTop + halfHeight, PeepWidth - PeepSidebar, PeepConsole);
            var footer = UIKit.AddPanel(c, "Baseboard", UIKit.Hex("6b4fa8"));
            UIKit.PlaceAt(footer, 0f, PeepHeight - PeepFooter, PeepWidth, PeepFooter);
            peepPosition = UIKit.AddText(footer, font, "", 11, Color.white, TextAnchor.MiddleRight);
            UIKit.Anchor(peepPosition.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-22, 0));

            peepFile = null;
            PeepLine(PeepScript.Ready, "8b83a3");
        }

        // =====================================================================
        // Files
        // =====================================================================

        /// <summary>Opens a .js file in Peep Studio (explorer, terminal or the IDE's list).</summary>
        void OpenInPeep(OSNode node)
        {
            OpenApp(App.Peep, false);
            LoadInPeep(node);
            PreparePeep();
        }

        /// <summary>When the window opens: license, updated list and some file on screen.</summary>
        void PreparePeep()
        {
            bool free = PeepUnlocked;
            peepNotice.gameObject.SetActive(!free);
            float drop = free ? 0f : 24f;
            UIKit.PlaceAt(peepCodeArea, PeepSidebar, PeepTop + drop, PeepWidth - PeepSidebar, PeepHeight - PeepTop - PeepConsole - PeepFooter - drop);

            var files = new List<OSNode>();
            JoinScripts(system.Root, files);
            if (peepFile == null || !files.Contains(peepFile)) LoadInPeep(files.Count > 0 ? files[0] : null); // went to the Trash
            UIKit.ClearChildren(peepList);
            for (int i = 0; i < files.Count; i++)
            {
                var node = files[i];
                bool current = node == peepFile;
                var b = UIKit.AddButton(peepList, font, node.name + "\n<size=10><color=#8b83a3>" + node.parent.name + "</color></size>",
                    () => { LoadInPeep(node); PreparePeep(); }, current ? UIKit.Hex("3a3154") : UIKit.Hex("241f33"), UIKit.Hex("e6e1f2"), 13);
                UIKit.PlaceAt((RectTransform)b.transform, 4f, i * 38f, PeepSidebar - 8f, 36f);
                var footerText = b.GetComponentInChildren<Text>();
                footerText.alignment = TextAnchor.MiddleLeft;
                UIKit.Anchor(footerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-4, 0));
            }
        }

        /// <summary>Every .js outside locked folders: unlocking nao_abrir makes one more show up.</summary>
        static void JoinScripts(OSNode folder, List<OSNode> list)
        {
            if (folder.Locked) return;
            foreach (var f in folder.children)
                if (f.folder) JoinScripts(f, list);
                else if (f.Extension == "js") list.Add(f);
        }

        void LoadInPeep(OSNode node)
        {
            peepFile = node;
            peepGuard.Set(node?.text ?? "");
            peepField.interactable = node != null;
            peepName.text = node != null ? node.Path.Replace(system.Root.Path, "~") : "";
            peepPreviousCursor = -1;
            peepPosition.text = PeepScript.Position(1, 1);
            peepNeedsFit = true;
            peepScroll.verticalNormalizedPosition = 1f;
        }

        void NewInPeep()
        {
            var folder = peepFile?.parent ?? system.Root.Child("Trabalho") ?? system.Root;
            int n = 1;
            while (folder.Child(PeepScript.NewPrefix + n + ".js") != null) n++;
            string name = PeepScript.NewPrefix + n + ".js";
            LoadInPeep(folder.Add(new OSNode { name = name, text = PeepScript.NewFileTemplate(name) }));
            PreparePeep();
            if (currentFolder == folder) JumpTo(folder); // the explorer shows the new file
        }

        void PeepChanged(string v)
        {
            if (peepField.wasCanceled || peepFile == null) return; // Esc: KeepOnEscape brings the text back
            if (v.IndexOf('\t') >= 0)
            {
                // Tab becomes two spaces (the font has no glyph for Tab)
                int cursor = peepField.caretPosition;
                v = v.Replace("\t", "  ");
                peepGuard.Set(v);
                peepField.caretPosition = cursor + 1;
            }
            peepFile.text = v;
            peepNeedsFit = true;
        }

        // =====================================================================
        // Loop: sheet height, line numbers, cursor always visible
        // =====================================================================
        void RefreshPeep()
        {
            if (peepField == null || !windowManager.Visible(App.Peep.ToString())) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f5Key.wasPressedThisFrame && windowManager.Focused == App.Peep.ToString()) RunInPeep();
            if (peepNeedsFit) { peepNeedsFit = false; FitPage(); }

            int cursor = peepField.isFocused ? peepField.caretPosition : -1;
            if (cursor >= 0 && cursor != peepPreviousCursor) ShowCursor(cursor);
            peepPreviousCursor = cursor;
            CropCursor();
        }

        void FitPage()
        {
            string text = peepField.text;
            var t = peepField.textComponent;
            peepGenerator ??= new TextGenerator();
            var settings = t.GetGenerationSettings(new Vector2(PeepCodeWidth, 100f));
            settings.generateOutOfBounds = true;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.richText = false;
            peepGenerator.Populate(text + " ", settings);

            // A long line wraps into two on screen, but only the first one gets a number.
            var sb = new StringBuilder();
            int number = 0;
            for (int i = 0; i < peepGenerator.lineCount; i++)
            {
                int start = peepGenerator.lines[i].startCharIdx;
                if (start == 0 || (start <= text.Length && text[start - 1] == '\n')) sb.Append(++number);
                sb.Append('\n');
            }
            peepNumbers.text = sb.ToString();
            // one spare line: the InputField cuts the text if the sheet only grows after the key press
            float height = HeightUpToLine(peepGenerator.lineCount) + 6f + LineHeight * 2f;
            peepHeightText.preferredHeight = Mathf.Max(height, peepCodeArea.rect.height);
            Canvas.ForceUpdateCanvases();
            peepField.ForceLabelUpdate();
        }

        float LineHeight => peepGenerator == null || peepGenerator.lineCount == 0 ? 17f : peepGenerator.lines[0].height / peepField.textComponent.pixelsPerUnit;

        /// <summary>Distance from the top of the text to the start of line i (i = total: to the end).</summary>
        float HeightUpToLine(int i)
        {
            if (peepGenerator == null || peepGenerator.lineCount == 0) return 0f;
            bool end = i >= peepGenerator.lineCount;
            float y = (peepGenerator.lines[0].topY - peepGenerator.lines[end ? peepGenerator.lineCount - 1 : i].topY) / peepField.textComponent.pixelsPerUnit;
            return end ? y + LineHeight : y;
        }

        void ShowCursor(int cursor)
        {
            string text = peepField.text;
            cursor = Mathf.Min(cursor, text.Length);
            int line = 1, opening = 0;
            for (int i = 0; i < cursor; i++) if (text[i] == '\n') { line++; opening = i + 1; }
            peepPosition.text = PeepScript.Position(line, cursor - opening + 1);

            if (peepGenerator == null) return;
            int visual = 0;
            while (visual + 1 < peepGenerator.lineCount && peepGenerator.lines[visual + 1].startCharIdx <= cursor) visual++;
            float y = 6f + HeightUpToLine(visual), window = peepCodeArea.rect.height, leftover = peepHeightText.preferredHeight - window;
            if (leftover <= 0f) return;
            float topBar = (1f - peepScroll.verticalNormalizedPosition) * leftover;
            if (y < topBar) topBar = y;
            else if (y + LineHeight > topBar + window) topBar = y + LineHeight - window;
            else return;
            peepScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(topBar / leftover);
        }

        /// <summary>The InputField's cursor and selection ignore the scroll mask: clips them to the code area.</summary>
        void CropCursor()
        {
            if (peepCursor == null)
            {
                foreach (var cr in peepField.GetComponentsInChildren<CanvasRenderer>(true))
                    if (cr.name.EndsWith("Input Caret")) peepCursor = cr;
                if (peepCursor == null) return;
            }
            var screen = peepField.textComponent.canvas.rootCanvas.transform;
            var corners = new Vector3[4];
            peepCodeArea.GetWorldCorners(corners);
            Vector2 a = screen.InverseTransformPoint(corners[0]), b = screen.InverseTransformPoint(corners[2]);
            peepCursor.EnableRectClipping(Rect.MinMaxRect(a.x, a.y, b.x, b.y));
        }

        // =====================================================================
        // Running
        // =====================================================================
        void PeepLine(string s, string color)
        {
            var t = UIKit.AddLine(peepConsole, monoFont, s, 16, UIKit.Hex(color));
            t.supportRichText = false; // the output of the player's code shows up as it is
        }

        /// <summary>What is written on the console (for the automated test).</summary>
        public string PeepOutput
        {
            get
            {
                var sb = new StringBuilder();
                foreach (var t in peepConsole.GetComponentsInChildren<Text>()) sb.Append(t.text).Append('\n');
                return sb.ToString();
            }
        }

        /// <summary>Runs the open file (button, F5 and automated test).</summary>
        public void RunInPeep()
        {
            if (peepFile == null) return;
            UIKit.ClearChildren(peepConsole);
            PeepLine(PeepScript.Running + peepFile.name, "8b83a3");
            if (!PeepUnlocked) PeepLine(PeepScript.ConsoleLicense, "f6d776");
            else
            {
                var r = compiler.Run(peepFile.text);
                foreach (var l in r.log) PeepLine(l, l.StartsWith("[rede]") ? "ffc27a" : "e6e1f2");
                if (r.log.Count >= JSCompiler.MaxLog) PeepLine(PeepScript.OutputTrimmed(JSCompiler.MaxLog), "8b83a3");
                foreach (var url in r.externalConnections) PeepLine(PeepScript.Connection(url), "ff9a8a");
                if (!r.compiled)
                {
                    PeepLine(r.compileError, "ff9a8a");
                    PeepLine(PeepScript.Wrong, "8b83a3");
                }
                else
                {
                    if (r.log.Count == 0) PeepLine(PeepScript.NoOutput, "8b83a3");
                    // After the first leak, the old copy answers more than the code tells it to.
                    if (peepFile.name == PeepScript.Assistant && state.Leaks > 0) PeepLine(PeepScript.HerReply, "8fd6f2");
                    else PeepLine(PeepScript.Right, "a5d98a");
                }
            }
            Canvas.ForceUpdateCanvases();
            peepConsoleScroll.verticalNormalizedPosition = 0f;
        }
    }
}
