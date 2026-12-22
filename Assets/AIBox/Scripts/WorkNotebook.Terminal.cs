using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Notebook terminal (like the one in aluOS): reads a line, runs the command and writes the answer.
    /// Uses the same FileSystem as the explorer, so unlocking a folder here also opens it there.
    /// Texts in TerminalScript. Arrows: history. Tab: completes. Enter: runs.
    /// </summary>
    public partial class WorkNotebook
    {
        const float TerminalWidth = 700f, TerminalHeight = 400f;
        const int MaxTerminalChars = 9000; // a uGUI Text handles 65 thousand vertices (4 per letter)
        const string HerAddress = "10.66.0.7";

        Text terminalOutput, terminalPrompt;
        ScrollRect terminalScroll;
        InputField terminalField;
        OSNode terminalFolder;
        readonly StringBuilder terminalText = new StringBuilder();
        readonly List<string> terminalHistory = new List<string>();
        int terminalPosition;
        bool terminalNeedsFocus, terminalCursorToEnd;

        static readonly string[] terminalCommands =
            { "ajuda", "ls", "cd", "cat", "pwd", "destrancar", "abrir", "ping", "vpn", "neofetch", "data", "limpar", "sair" };

        // =====================================================================
        // Building and loop
        // =====================================================================
        void BuildTerminal()
        {
            NewWindow(App.Terminal, "Terminal", TerminalWidth, TerminalHeight, 1f, out var c);
            Color background = UIKit.Hex("0c1a1f"), letter = UIKit.Hex("d5e6e0");
            terminalScroll = UIKit.AddScroll(c, background, out var content, 0);
            UIKit.PlaceAt((RectTransform)terminalScroll.transform, 0f, 0f, TerminalWidth, TerminalHeight - 32f);
            terminalOutput = UIKit.AddLine(content, monoFont, "", 17, letter);

            var line = UIKit.AddPanel(c, "Row", UIKit.Hex("10242b"));
            UIKit.PlaceAt(line, 0f, TerminalHeight - 32f, TerminalWidth, 32f);
            terminalPrompt = UIKit.AddText(line, monoFont, "", 17, UIKit.Hex("8fd6f2"), TextAnchor.MiddleLeft);
            terminalField = UIKit.AddField(line, monoFont, "", false, 17, new Color(0f, 0f, 0f, 0f), letter, letter, letter);
            UIKit.Anchor(terminalField.textComponent.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 1), new Vector2(-4, -1));
            terminalField.textComponent.verticalOverflow = VerticalWrapMode.Overflow;
            terminalField.onSubmit.AddListener(RunInTerminal);

            terminalFolder = system.Root;
            terminalText.Clear();
            Write(TerminalScript.Opening);
            RefreshPrompt();
        }

        /// <summary>Every frame: gives the focus back after Enter and reads arrows and Tab while typing.</summary>
        void RefreshTerminal()
        {
            if (terminalField == null || !windowManager.Visible(App.Terminal.ToString())) { terminalNeedsFocus = false; return; }
            if (terminalNeedsFocus) { terminalNeedsFocus = false; terminalField.ActivateInputField(); return; }
            if (terminalCursorToEnd) { terminalCursorToEnd = false; terminalField.MoveTextEnd(false); }
            var t = Keyboard.current;
            if (t == null || !terminalField.isFocused) return;
            if (t.upArrowKey.wasPressedThisFrame) MoveInHistory(-1);
            else if (t.downArrowKey.wasPressedThisFrame) MoveInHistory(1);
            else if (t.tabKey.wasPressedThisFrame) Complete();
        }

        void Write(string s)
        {
            terminalText.Append(s).Append('\n');
            // Cuts the oldest lines (colors never carry over from one line to the next).
            while (terminalText.Length > MaxTerminalChars)
            {
                int end = 0;
                while (end < terminalText.Length && terminalText[end] != '\n') end++;
                terminalText.Remove(0, Mathf.Min(end + 1, terminalText.Length));
            }
            terminalOutput.text = terminalText.ToString();
            Canvas.ForceUpdateCanvases();
            terminalScroll.verticalNormalizedPosition = 0f;
        }

        string Prompt => TerminalScript.UserName + ":" + terminalFolder.Path.Replace(system.Root.Path, "~") + "$";

        void RefreshPrompt()
        {
            terminalPrompt.text = Prompt;
            float l = terminalPrompt.preferredWidth + 6f;
            UIKit.PlaceAt(terminalPrompt.rectTransform, 12f, 0f, l, 32f);
            UIKit.PlaceAt((RectTransform)terminalField.transform, 12f + l, 0f, TerminalWidth - 24f - l, 32f);
        }

        void MoveInHistory(int step)
        {
            if (terminalHistory.Count == 0) return;
            terminalPosition = Mathf.Clamp(terminalPosition + step, 0, terminalHistory.Count);
            terminalField.text = terminalPosition < terminalHistory.Count ? terminalHistory[terminalPosition] : "";
            terminalCursorToEnd = true; // the arrow also moves the cursor: it goes to the end on the next frame
        }

        void Complete()
        {
            string line = terminalField.text;
            int cut = line.LastIndexOf(' ') + 1;
            string part = line.Substring(cut), folder = "";
            var options = new List<string>();
            if (cut == 0) options.AddRange(terminalCommands);
            else
            {
                int bar = part.LastIndexOf('/');
                if (bar >= 0) { folder = part.Substring(0, bar + 1); part = part.Substring(bar + 1); }
                var node = FindInTerminal(folder, out _);
                if (node != null && node.folder && !node.Locked) foreach (var f in node.children) options.Add(f.name + (f.folder ? "/" : ""));
            }
            options.RemoveAll(o => !o.StartsWith(part, System.StringComparison.OrdinalIgnoreCase));
            if (options.Count == 1)
            {
                terminalField.text = line.Substring(0, cut) + folder + options[0] + (cut == 0 ? " " : "");
                terminalCursorToEnd = true;
            }
            else if (options.Count > 1) Write(string.Join("  ", options));
        }

        // =====================================================================
        // Commands
        // =====================================================================

        /// <summary>Runs a line as if the player had typed it (also used by the automated test).</summary>
        public void RunInTerminal(string line)
        {
            line = (line ?? "").Trim();
            terminalField.text = "";
            terminalNeedsFocus = true;
            // What the player types must not become rich text: "<" vanishes from the screen and would break the colors.
            line = line.Replace("<", "").Replace(">", "");
            Write("<color=#8fd6f2>" + Prompt + "</color> " + line);
            if (line.Length == 0) return;
            if (terminalHistory.Count == 0 || terminalHistory[terminalHistory.Count - 1] != line) terminalHistory.Add(line);
            terminalPosition = terminalHistory.Count;

            var p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string a = p.Length > 1 ? p[1] : "", rest = string.Join(" ", p, 1, p.Length - 1);
            switch (p[0].ToLowerInvariant())
            {
                case "ajuda": case "help":
                    foreach (var (cmd, description) in TerminalScript.Help) Write(TerminalScript.HelpLine(cmd, description));
                    break;
                case "ls": case "dir": ListFiles(a); break;
                case "cd": Enter(a); break;
                case "cat": case "type": Show(a); break;
                case "pwd": Write(terminalFolder.Path); break;
                case "destrancar": case "unlock": UnlockInTerminal(p); break;
                case "abrir": case "open": OpenFromTerminal(rest); break;
                case "ping": Ping(a.ToLowerInvariant()); break;
                case "vpn": Write(a == "status" ? TerminalScript.Vpn : TerminalScript.VpnUsage); break;
                case "neofetch":
                    Write(TerminalScript.Neofetch(state != null ? state.Clock : "--:--", PantheonScript.AirOfDay(TerminalDay).index));
                    break;
                case "data": case "date": Write(TerminalScript.DateLine(DayScript.DayName(TerminalDay), state != null ? state.Clock : "--:--")); break;
                case "whoami": Write(TerminalScript.WhoAmI); break;
                case "echo": Write(rest); break;
                case "limpar": case "clear": case "cls": terminalText.Clear(); terminalOutput.text = ""; break;
                case "sair": case "exit": terminalNeedsFocus = false; CloseApp(App.Terminal); break;
                case "sudo": Write(TerminalScript.Sudo); break;
                case "rm": case "del": Write(TerminalScript.Rm); break;
                case "desligar": case "shutdown": Write(TerminalScript.TurnOff); break;
                case "cafe": case "café": Write(TerminalScript.Coffee); break;
                case "quack": Write(TerminalScript.Quack); break;
                case "hack": case "matrix": Write(TerminalScript.Hack); break;
                case "oi": case "ola": case "olá": Write(TerminalScript.Hello); break;
                default: Write(TerminalScript.Unknown(p[0])); break;
            }
        }

        int TerminalDay => state != null ? state.day : 1;

        /// <summary>Resolves ~, /, .. and relative paths. A locked folder in the middle of the path stops the search there.</summary>
        OSNode FindInTerminal(string path, out bool locked)
        {
            locked = false;
            var node = terminalFolder;
            string root = system.Root.Path;
            if (path.StartsWith("~")) { node = system.Root; path = path.Substring(1); }
            else if (path == root || path.StartsWith(root + "/")) { node = system.Root; path = path.Substring(root.Length); }
            else if (path.StartsWith("/")) return null;
            foreach (var part in path.Split('/'))
            {
                if (part.Length == 0 || part == ".") continue;
                if (part == "..") { node = node.parent ?? node; continue; }
                if (node.Locked) { locked = true; return node; }
                node = node.Child(part);
                if (node == null) return null;
            }
            return node;
        }

        void ListFiles(string target)
        {
            var node = FindInTerminal(target, out bool locked);
            if (node == null) { Write(TerminalScript.NotFound(target)); return; }
            if (locked || node.Locked) { Write(TerminalScript.Locked(node.name)); return; }
            if (!node.folder) { Write(node.name + "   " + node.Size); return; }
            if (node.children.Count == 0) { Write(TerminalScript.EmptyFolder); return; }
            foreach (var f in node.children)
                Write(f.folder ? TerminalScript.FolderName(f.name, f.Locked) : f.name.PadRight(32) + f.Size);
        }

        void Enter(string target)
        {
            var node = target.Length == 0 ? system.Root : FindInTerminal(target, out _);
            if (node == null) Write(TerminalScript.NotFound(target));
            else if (!node.folder) Write(TerminalScript.NotAFolder(target));
            else if (node.Locked) Write(TerminalScript.Locked(node.name));
            else { terminalFolder = node; RefreshPrompt(); }
        }

        void Show(string target)
        {
            var node = FindInTerminal(target, out bool locked);
            if (node == null) Write(TerminalScript.NotFound(target));
            else if (locked || node.Locked) Write(TerminalScript.Locked(node.name));
            else if (node.folder) Write(TerminalScript.IsFolder(target.Length == 0 ? "~" : target));
            else Write(node.text ?? TerminalScript.NoPreview(node.name));
        }

        void UnlockInTerminal(string[] p)
        {
            if (p.Length < 3) { Write(TerminalScript.UnlockUsage); return; }
            var node = FindInTerminal(p[1], out _);
            if (node == null) Write(TerminalScript.NotFound(p[1]));
            else if (!node.Locked) Write(TerminalScript.AlreadyOpen);
            else if (!system.Unlock(node, p[2])) Write(TerminalScript.WrongPassword);
            else
            {
                Write(TerminalScript.Unlocked(node.name));
                if (currentFolder == node) JumpTo(node); // the explorer was sitting on the password screen
            }
        }

        void OpenFromTerminal(string target)
        {
            if (target.Length == 0) { Write(TerminalScript.OpenUsage); return; }
            System.Action open = target.ToLowerInvariant() switch
            {
                "concord" => () => OpenApp(App.Concord),
                "pombomail" => () => OpenApp(App.PigeonMail),
                "kez" => () => OpenApp(App.Browser),
                "pastas" => () => OpenApp(App.Folders),
                "peep" => () => OpenApp(App.Peep),
                "pedido" => OpenPhone,
                _ => null,
            };
            if (open == null)
            {
                var node = FindInTerminal(target, out bool locked);
                if (node == null) { Write(TerminalScript.NotFound(target)); return; }
                if (locked) { Write(TerminalScript.Locked(node.name)); return; }
                if (node.folder) open = () => { OpenApp(App.Folders, false); JumpTo(node); }; // locked: the explorer asks for the password
                else open = () => OpenItem(node);
            }
            Write(TerminalScript.OpeningItem(target));
            terminalNeedsFocus = false; // the opened app stays in front
            open();
        }

        void Ping(string host)
        {
            if (host.Length == 0) { Write(TerminalScript.PingUsage); return; }
            if (host == HerAddress)
            {
                // Before the first leak there is nobody. After it, the one who answers is in the bedroom.
                bool onHerNetwork = state != null && state.Leaks > 0;
                for (int i = 1; i <= (onHerNetwork ? 4 : 3); i++) Write(onHerNetwork ? TerminalScript.PingClose(host, i) : TerminalScript.PingNoReply(i));
                Write(onHerNetwork ? TerminalScript.PingVeryClose : TerminalScript.PingNobody);
                return;
            }
            if (host == "localhost" || host == "127.0.0.1" || host == "172.16.4.17" || JSCompiler.CompanyHost.EndsWith("//" + host))
            {
                for (int i = 1; i <= 3; i++) Write(TerminalScript.PingReply(host, 11 + (i * 7) % 5, i));
                Write(TerminalScript.PingOk);
                return;
            }
            Write(TerminalScript.PingBlocked(host));
        }
    }
}
