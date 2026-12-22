using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Work notebook (ONLINE), with the "Pantheon" OS (desktop, taskbar, windows; see WorkNotebook.Desktop.cs).
    /// The work app is Concord (the company calls the server "Ponte"):
    /// 1) before the daily: waiting screen; 2) the daily: video call with ONE coworker (Papers, Please style);
    /// 3) after the daily: team chat, tickets (puzzles in normal mode; really compiled JavaScript in DEV mode),
    ///    the company assistant (which refuses) and a browser with made-up sites.
    /// </summary>
    public partial class WorkNotebook : Interactable
    {
        public Transform viewPoint;
        public GameState state;
        [Tooltip("Time for the camera to arrive before the app opens.")]
        public float openDelay = 0.35f;
        [Header("Call portraits (TEMPORARY)")]
        public Texture keziaPortrait;
        public Texture federicoPortrait;
        public Texture ivoPortrait;
        [Tooltip("Same portraits with the mouth open: they alternate while the person speaks in the call.")]
        public Texture keziaTalkingPortrait, federicoTalkingPortrait, ivoTalkingPortrait;
        [Tooltip("Notebook screen in the scene (blinks when the call rings, goes dark without network).")]
        public Renderer worldScreen;
        public AudioSource sound;
        [Tooltip("Work desk: with it, the notebook opens together with the AI terminal (side by side).")]
        public WorkDesk desk;

        // ---------- colors: "Pantheon" OS (light and clean, inspired by elementary OS) ----------
        Color backgroundColor => UIKit.Hex("ffffff");
        Color windowColor => UIKit.Hex("fafafa");
        Color sidebarColor => UIKit.Hex("eef0f3");
        Color buttonColor => UIKit.Hex("ffffff");
        Color textColor => UIKit.Hex("333333");
        Color fadedColor => UIKit.Hex("7e8087");
        Color highlightColor => UIKit.Hex("3689e6");
        Color greenColor => UIKit.Hex("d1f0b9");
        Color redColor => UIKit.Hex("fbd3cf");
        Color mainColor => UIKit.Hex("d4e6fb");
        Color consoleColor => UIKit.Hex("cfe8d0");

        FirstPersonController player;
        float openAt = -1f;
        bool isOpen, atDesk;
        RectTransform uiWindow;
        GameObject fadeUI;

        // ---------- data (exists even without the interface built) ----------
        readonly List<ChatMessage> chat = new List<ChatMessage>();
        readonly List<ChatMessage> assistant = new List<ChatMessage>();
        readonly List<(float when, ChatMessage m, bool fromAssistant)> scheduledReplies = new List<(float, ChatMessage, bool)>();
        int chatDrawn, assistantDrawn, unread, replyIndex, assistantIndex;
        bool ringing, noNetwork;
        int tab;
        TicketState currentTicket;
        readonly JSCompiler compiler = new JSCompiler();
        AudioClip ringClip, chimeClip;

        // ---------- call ----------
        Call call;
        DialogueNode currentNode;
        string currentLine = "";
        float letters;
        bool optionsShown, ending;
        float callStart;
        readonly List<DialogueOption> visibleOptions = new List<DialogueOption>();

        // ---------- interface ----------
        GameObject uiRoot;
        Font font, monoFont;
        Text clockText;
        GameObject lockScreen, ringingScreen, callScreen, workScreen, noNetworkScreen;
        RawImage ringingPortrait, callPortrait, videoLines;
        Text ringingName, recText, nameTag, captionName, caption;
        RectTransform transcriptContent, optionArea;
        ScrollRect transcriptScroll;
        GameObject chatPanel, ticketsPanel, assistantPanel;
        Image chatTabBackground, ticketsTabBackground, assistantTabBackground;
        Text chatTabLabel, sprintText;
        RectTransform chatContent, assistantContent, consoleContent, descriptionContent, ticketTabs;
        ScrollRect chatScroll, assistantScroll, consoleScroll, descriptionScroll;
        InputField chatField, assistantField, codeField;
        KeepOnEscape codeGuard; // Esc leaves the desk without erasing the typed code
        Text ticketTitle, ticketInfo, ticketDescription, ticketNotice;
        Button compileButton, sendButton;
        GameObject ticketDetail;
        Text noTicket;
        RectTransform puzzlePanel;
        Text compileButtonLabel;
        readonly List<Text> puzzleOptions = new List<Text>();
        // browser
        GameObject browserPanel;
        Text siteAddress;
        RectTransform siteContent, siteActions;
        ScrollRect siteScroll;
        int site;
        readonly List<(string label, System.Action action)> siteActionList = new List<(string, System.Action)>();
        bool scrollNextFrame, scrollTranscript;

        Material screenMaterial;
        Color originalScreenColor = Color.white;

        public override string DisplayedName => ringing ? Loc.T("House/object.notebook.ringing") : base.DisplayedName;
        public override string Action => ringing ? Loc.T("House/action.answer") : (desk != null ? Loc.T("House/action.sit_notebook") : Loc.T("House/action.use_notebook"));
        public bool IsOpen => isOpen;
        public GameObject UIRoot => uiRoot;
        /// <summary>With the desk, the app lives on the model's screen (world-space canvas) and is always visible.</summary>
        bool InWorld => desk != null && worldScreen != null;
        /// <summary>App area on the model's screen (to know whether the mouse is over it).</summary>
        public RectTransform WorldArea => InWorld ? uiWindow : null;
        public override string FocusHint => state != null && state.callInProgress ? Loc.T("House/hint.call") : Loc.T("House/hint.notebook");
        public override bool UsesKeyboard => true;
        public override bool CanLeaveFocus => state == null || !state.callInProgress;

        void Start()
        {
            if (state == null) state = FindAnyObjectByType<GameState>();
            if (worldScreen != null)
            {
                screenMaterial = worldScreen.material;
                originalScreenColor = screenMaterial.HasProperty("_BaseColor") ? screenMaterial.GetColor("_BaseColor") : Color.white;
            }
            if (sound == null)
            {
                sound = gameObject.AddComponent<AudioSource>();
                sound.spatialBlend = 1f;
                sound.minDistance = 0.6f;
                sound.maxDistance = 9f;
                sound.playOnAwake = false;
            }
            ringClip = ProceduralSound.Ring();
            chimeClip = ProceduralSound.Chime();
            assistant.Add(new ChatMessage("Assistente Corporativo",
                "Olá! Sou o assistente licenciado da sua empresa (versão regulada, nível 2). Como posso ajudar dentro dos limites permitidos?", ChatScript.SystemColor));
        }

        void OnDestroy()
        {
            if (screenMaterial != null) Destroy(screenMaterial);
        }

        // =====================================================================
        // API used by GameState and by the scripts
        // =====================================================================
        public void NewDay(int d)
        {
            ringing = false;
            noNetwork = false;
            call = null;
            currentNode = null;
            ending = false;
            currentTicket = null;
            if (sound != null) sound.Stop();
            chat.Add(new ChatMessage("—", DayScript.DayName(d).ToUpperInvariant() + "  ·  SPRINT 14, DIA " + d + " DE 3", ChatScript.SystemColor));
            if (uiRoot != null)
            {
                BuildTicketTabs();
                RefreshTicketDetail();
                RefreshScreen();
            }
        }

        public void Play()
        {
            if (state != null && (state.callDone || state.callMissed)) return;
            ringing = true;
            if (sound != null && ringClip != null)
            {
                sound.clip = ringClip;
                sound.loop = true;
                sound.Play();
            }
            if (uiRoot != null) RefreshScreen();
        }

        public void MissCall()
        {
            if (state == null || state.callDone || state.callMissed || state.callInProgress) return;
            ringing = false;
            if (sound != null) sound.Stop();
            state.callMissed = true;
            state.Warn(Loc.T("House/notice.warning.missed"));
            var m = ChatScript.MissedCall(state.day);
            AddMessage(m.author, m.text, m.color);
            if (uiRoot != null) RefreshScreen();
        }

        public void AddMessage(string author, string text, string colorHex)
        {
            chat.Add(new ChatMessage(author, text, colorHex));
            if (!(isOpen && tab == 0 && CurrentScreen() == 3)) unread++;
            if (sound != null && !ringing && chimeClip != null) sound.PlayOneShot(chimeClip, 0.8f);
            RefreshTabs();
        }

        public void ScreenIsDark(bool dark)
        {
            noNetwork = dark;
            if (uiRoot != null) RefreshScreen();
        }

        public void RefreshTickets()
        {
            if (uiRoot == null) return;
            BuildTicketTabs();
            RefreshTicketDetail();
            RefreshSprint();
        }

        // =====================================================================
        // Focus
        // =====================================================================
        public override void Interact(FirstPersonController who)
        {
            player = who;
            if (desk != null) { desk.Interact(who); return; }
            who.Focus(this, viewPoint != null ? viewPoint : transform, true);
            openAt = Time.time + openDelay;
        }

        /// <summary>Opens the notebook inside the desk interface (left side).</summary>
        public void OpenAtDesk(FirstPersonController who)
        {
            player = who;
            atDesk = true;
            Open();
        }

        public override void OnFocusLost()
        {
            openAt = -1f;
            isOpen = false;
            atDesk = false;
            StoreCode();
            if (uiRoot != null)
            {
                if (InWorld) SetInteractive(false); // still shows up on the notebook screen
                else uiRoot.SetActive(false);
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Builds the app on the notebook screen (once). It is always there; it only takes clicks while the player sits.</summary>
        bool preview;

        /// <summary>
        /// Editor (outside Play): draws the app on the model's screen with the day 1 chat, just to see how it looks.
        /// It is not saved in the scene; it goes away on Play (the game builds its own).
        /// </summary>
        public void BuildPreview()
        {
            if (Application.isPlaying || desk == null || worldScreen == null) return;
            ClearPreview();
            preview = true;
            chat.Add(new ChatMessage("—", "QUARTA-FEIRA  ·  SPRINT 14, DIA 1 DE 3", ChatScript.SystemColor));
            try
            {
                var e = state != null ? state : FindAnyObjectByType<GameState>();
                chat.AddRange(ChatScript.AfterCall(e, 1));
            }
            catch (System.Exception) { }
            Build();
            if (fadeUI != null) fadeUI.SetActive(false);
            UIKit.PlaceInWorld(uiRoot, worldScreen.transform, 1040f, 620f);
            SetInteractive(false);
            lockScreen.SetActive(false);
            ringingScreen.SetActive(false);
            callScreen.SetActive(false);
            noNetworkScreen.SetActive(false);
            workScreen.SetActive(true);
            try { ShowTab(0); } catch (System.Exception) { }
            OpenApp(App.Concord);
            if (clockText != null) clockText.text = "quarta-feira  ·  09:58";
            DrawNewMessages();
            UIKit.MarkPreview(uiRoot);
            UIKit.TurnOffGlass(worldScreen, true);
        }

        public void ClearPreview()
        {
            if (!preview) return;
            preview = false;
            UIKit.TurnOffGlass(worldScreen, false);
            UIKit.Dispose(uiRoot);
            uiRoot = null;
            chat.Clear();
            chatDrawn = 0;
            assistantDrawn = 0;
        }

        void BuildInWorld()
        {
            Build();
            if (fadeUI != null) fadeUI.SetActive(false);
            UIKit.PlaceInWorld(uiRoot, worldScreen.transform, 1040f, 620f);
            SetInteractive(false);
            RefreshScreen();
        }

        void SetInteractive(bool yes)
        {
            if (uiRoot != null && uiRoot.TryGetComponent(out GraphicRaycaster r)) r.enabled = yes;
        }

        void Open()
        {
            if (uiRoot == null) { if (InWorld) BuildInWorld(); else Build(); }
            uiRoot.SetActive(true);
            isOpen = true;
            UIKit.EnsureEventSystem();
            if (InWorld)
            {
                var canvas = uiRoot.GetComponent<Canvas>();
                canvas.worldCamera = PixelEffect.CameraForClicks();
                SetInteractive(true);
            }
            RefreshScreen();
        }

        // =====================================================================
        // Loop
        // =====================================================================
        void Update()
        {
            if (uiRoot == null && InWorld && state != null && Time.frameCount > 2) BuildInWorld();
            if (openAt > 0f && Time.time >= openAt)
            {
                openAt = -1f;
                Open();
            }

            for (int i = scheduledReplies.Count - 1; i >= 0; i--)
            {
                if (Time.time < scheduledReplies[i].when) continue;
                var a = scheduledReplies[i];
                scheduledReplies.RemoveAt(i);
                if (a.fromAssistant) assistant.Add(a.m);
                else AddMessage(a.m.author, a.m.text, a.m.color);
            }

            RefreshWorldScreen();
            if (uiRoot == null || !uiRoot.activeSelf) return;


            RefreshPantheon();
            DrawNewMessages();
            if (callScreen.activeSelf) RefreshCall();
        }

        void LateUpdate()
        {
            if (uiRoot == null || !uiRoot.activeSelf) return;
            if (scrollNextFrame)
            {
                scrollNextFrame = false;
                Canvas.ForceUpdateCanvases();
                chatScroll.verticalNormalizedPosition = 0f;
                assistantScroll.verticalNormalizedPosition = 0f;
                consoleScroll.verticalNormalizedPosition = 1f;
            }
            if (scrollTranscript)
            {
                scrollTranscript = false;
                Canvas.ForceUpdateCanvases();
                transcriptScroll.verticalNormalizedPosition = 0f;
            }
        }

        /// <summary>Screen off (the CRT menu turns this on while it is open).</summary>
        public bool sleepMode;

        void RefreshWorldScreen()
        {
            if (uiRoot != null && InWorld && uiRoot.activeSelf == sleepMode) uiRoot.SetActive(!sleepMode);
            if (screenMaterial == null) return;
            Color c = originalScreenColor;
            if (sleepMode) c = new Color(0.02f, 0.025f, 0.03f);
            else if (noNetwork) c = originalScreenColor * 0.15f;
            else if (ringing) c = Mathf.Repeat(Time.time, 1f) < 0.5f ? originalScreenColor * 1.8f : originalScreenColor * 0.5f;
            c.a = 1f;
            screenMaterial.SetColor("_BaseColor", c);
        }

        /// <summary>0 lock, 1 ringing, 2 call, 3 work.</summary>
        int CurrentScreen()
        {
            if (preview || state == null) return 3;
            if (call != null) return 2;
            if (ringing) return 1;
            if (!state.callDone && !state.callMissed) return 0;
            return 3;
        }

        void RefreshScreen()
        {
            if (uiRoot == null) return;
            int t = CurrentScreen();
            lockScreen.SetActive(t == 0);
            ringingScreen.SetActive(t == 1);
            callScreen.SetActive(t == 2);
            workScreen.SetActive(t == 3);
            noNetworkScreen.SetActive(noNetwork && t != 2);
            if (t == 1 && state != null)
            {
                var c = CallScript.OfDay(state, state.day);
                ringingPortrait.texture = Portrait(c.portraitKey);
                ringingName.text = UIKit.Readable("<b>" + c.who + "</b>\n<color=#" + c.colorHex + ">" + c.role + "</color>\n\n" + c.subject);
            }
            if (t == 3)
            {
                ShowTab(tab);
                RefreshSprint();
            }
            RefreshPantheonScreen(t);
        }

        Texture Portrait(string key, bool speaking = false) => key switch
        {
            "kezia" => speaking && keziaTalkingPortrait != null ? keziaTalkingPortrait : keziaPortrait,
            "federico" => speaking && federicoTalkingPortrait != null ? federicoTalkingPortrait : federicoPortrait,
            _ => speaking && ivoTalkingPortrait != null ? ivoTalkingPortrait : ivoPortrait,
        };

        // =====================================================================
        // Call (Papers, Please style)
        // =====================================================================
        void StartCall()
        {
            if (state == null || state.callDone || state.callMissed) return;
            ringing = false;
            if (sound != null) sound.Stop();
            call = CallScript.OfDay(state, state.day);
            state.callInProgress = true;
            callStart = Time.time;
            ending = false;
            UIKit.ClearChildren(transcriptContent);
            UIKit.AddLine(transcriptContent, monoFont, "TRANSCRIÇÃO  ·  " + call.subject.ToUpperInvariant() + "  ·  " + state.Clock, 16, UIKit.Hex("6b6157"));
            callPortrait.texture = Portrait(call.portraitKey);
            nameTag.text = call.who.ToUpperInvariant() + "  ·  " + call.role.ToUpperInvariant();
            captionName.text = call.who.ToUpperInvariant();
            captionName.color = UIKit.Hex(call.colorHex);
            JumpTo(call.start);
            RefreshScreen();
        }

        void JumpTo(string id)
        {
            if (!call.nodes.TryGetValue(id, out currentNode))
            {
                EndCall();
                return;
            }
            currentNode.onEnter?.Invoke();
            currentLine = currentNode.line != null ? currentNode.line() : "";
            letters = 0f;
            optionsShown = false;
            UIKit.ClearChildren(optionArea);
            UIKit.AddLine(transcriptContent, monoFont, call.who.Split(' ')[0].ToUpperInvariant() + ": " + currentLine, 17, UIKit.Hex("2a2622"));
            scrollTranscript = true;
        }

        void RefreshCall()
        {
            if (call == null) return;
            float seconds = Time.time - callStart;
            bool blink = Mathf.Repeat(Time.time, 1f) < 0.6f;
            recText.text = (blink ? "<color=#c62828>●</color>" : "  ") + " REC   " + ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00");
            if (videoLines != null) videoLines.uvRect = new Rect(0f, Time.time * 0.6f, 1f, 110f);

            if (ending) return;
            if (letters < currentLine.Length)
            {
                // Mouth moving while the line shows up (opens and closes every ~0.12 s, with a pause on the spaces).
                int i = Mathf.Min(currentLine.Length - 1, (int)letters);
                bool open = currentLine[i] != ' ' && Mathf.Repeat(Time.time, 0.24f) < 0.12f;
                callPortrait.texture = Portrait(call.portraitKey, open);
                letters += Time.deltaTime * 42f;
                caption.text = currentLine.Substring(0, Mathf.Min(currentLine.Length, (int)letters));
                var m = Mouse.current;
                var t = Keyboard.current;
                if ((m != null && m.rightButton.wasPressedThisFrame) || (t != null && t.spaceKey.wasPressedThisFrame)) letters = currentLine.Length;
                return;
            }
            caption.text = currentLine;
            callPortrait.texture = Portrait(call.portraitKey);
            if (!optionsShown) ShowOptions();

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (TextFieldInUse()) return; // typing in her terminal, next to it: numbers do not pick an answer
            for (int i = 0; i < visibleOptions.Count && i < 5; i++)
            {
                var keyboardKey = i switch { 0 => keyboard.digit1Key, 1 => keyboard.digit2Key, 2 => keyboard.digit3Key, 3 => keyboard.digit4Key, _ => keyboard.digit5Key };
                if (keyboardKey.wasPressedThisFrame) { Choose(visibleOptions[i]); return; }
            }
        }

        static bool TextFieldInUse()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out InputField field) && field.isFocused;
        }

        void ShowOptions()
        {
            optionsShown = true;
            visibleOptions.Clear();
            UIKit.ClearChildren(optionArea);
            if (currentNode.options != null)
                foreach (var o in currentNode.options) if (o.Visible) visibleOptions.Add(o);
            if (visibleOptions.Count == 0) visibleOptions.Add(new DialogueOption("Encerrar chamada", null));
            for (int i = 0; i < visibleOptions.Count; i++)
            {
                var o = visibleOptions[i];
                var b = UIKit.AddButton(optionArea, font, (i + 1) + ".  " + o.text, () => Choose(o), buttonColor, textColor, 16);
                UIKit.PlaceAt((RectTransform)b.transform, 0f, i * 54f, 540f, 46f);
                var label = b.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                UIKit.Anchor(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 2), new Vector2(-10, -2));
            }
            Bevels(optionArea);
        }

        void Choose(DialogueOption o)
        {
            if (ending || call == null) return;
            UIKit.ClearChildren(optionArea);
            visibleOptions.Clear();
            if (o.text != "Encerrar chamada")
                UIKit.AddLine(transcriptContent, monoFont, "VOCÊ: " + o.text, 17, UIKit.Hex("3b5874"));
            scrollTranscript = true;
            o.effect?.Invoke();
            if (o.next == null) EndCall();
            else JumpTo(o.next);
        }

        void EndCall()
        {
            if (ending) return;
            ending = true;
            caption.text = "<color=#6b7d94>[ chamada encerrada ]</color>";
            UIKit.AddLine(transcriptContent, monoFont, "— fim da chamada —", 16, UIKit.Hex("6b6157"));
            scrollTranscript = true;
            Invoke(nameof(FinishCall), 1.4f);
        }

        void FinishCall()
        {
            if (state == null) return;
            int day = state.day;
            call = null;
            currentNode = null;
            ending = false;
            state.callInProgress = false;
            state.callDone = true;
            state.AdvanceTime(20f, true);

            if (state.reported)
            {
                RefreshScreen();
                StartCoroutine(state.After(1.5f, () => state.End(EndingType.Reported)));
                return;
            }

            var msgs = ChatScript.AfterCall(state, day);
            for (int i = 0; i < msgs.Count; i++) scheduledReplies.Add((Time.time + 0.8f + i * 1.6f, msgs[i], false));
            tab = 0;
            RefreshScreen();
            state.Think(state.TodayQuota() == 1 ? "Chat e chamados liberados. Um chamado para hoje." : "Chat e chamados liberados. Bora.", 4f);
        }

        // =====================================================================
        // Work: tabs
        // =====================================================================
        void ShowTab(int which)
        {
            if (which == 1) StoreCode();
            tab = which;
            chatPanel.SetActive(which == 0);
            ticketsPanel.SetActive(which == 1);
            assistantPanel.SetActive(which == 2);
            chatTabBackground.color = which == 0 ? buttonColor : sidebarColor;
            ticketsTabBackground.color = which == 1 ? buttonColor : sidebarColor;
            assistantTabBackground.color = which == 2 ? buttonColor : sidebarColor;
            if (which == 0) unread = 0;
            RefreshTabs();
            if (which == 1)
            {
                if (currentTicket == null || !currentTicket.unlocked)
                {
                    currentTicket = null;
                    foreach (var c in state.tickets)
                        if (c.unlocked && c.status == "Aberto") { currentTicket = c; break; }
                }
                BuildTicketTabs();
                RefreshTicketDetail();
            }
            scrollNextFrame = true;
        }

        void RefreshTabs()
        {
            if (chatTabLabel == null) return;
            chatTabLabel.text = "# Chat da equipe" + (unread > 0 ? "  <color=#b26a00>(" + unread + ")</color>" : "");
        }

        void RefreshSprint()
        {
            if (sprintText == null || state == null) return;
            sprintText.text =
                "SPRINT 14  ·  dia " + state.day + " de 3\nFecha: sexta-feira\n\n" +
                "Entregues hoje: " + state.DeliveredToday() + " / " + state.TodayQuota() + "\n" +
                "Abertos na sprint: " + state.PendingTickets() + "\n" +
                "Advertências: " + state.warnings + " / 3\n\n" +
                "<color=#6b7d94>Chamado aberto no fechamento\nvira advertência.</color>";
        }

        // ---------------- chat ----------------
        void DrawNewMessages()
        {
            while (chatDrawn < chat.Count) Message(chatContent, chat[chatDrawn++]);
            while (assistantDrawn < assistant.Count) Message(assistantContent, assistant[assistantDrawn++]);
        }

        void Message(RectTransform content, ChatMessage m)
        {
            string text = m.author == "—"
                ? "<color=#" + m.color + ">———  " + m.text + "  ———</color>"
                : "<b><color=#" + m.color + ">" + m.author + "</color></b>   " + m.text;
            UIKit.AddLine(content, font, UIKit.Readable(text), 16, textColor);
            scrollNextFrame = true;
        }

        void SendChat()
        {
            string text = chatField.text.Trim();
            if (text.Length == 0) return;
            chat.Add(new ChatMessage("Você", text, "dfe6ea"));
            chatField.text = "";
            chatField.ActivateInputField();

            if (ChatScript.TalksAboutOwnAI(text))
            {
                state.aiMentionsInChat++;
                bool second = state.aiMentionsInChat >= 2;
                scheduledReplies.Add((Time.time + 2f, ChatScript.AINotice(second), false));
                state.AddParanoia(second ? 6f : 10f);
                if (second) StartCoroutine(state.After(2.2f, () => state.Warn(Loc.T("House/notice.warning.chat"))));
                else state.Think("Burro. O canal é monitorado.", 4f);
                return;
            }
            if (ChatScript.AsksToPostpone(text))
            {
                var answer = ChatScript.PostponeReply(state, out string postponed);
                scheduledReplies.Add((Time.time + Random.Range(1.5f, 3f), answer, false));
                if (postponed != null) StartCoroutine(state.After(1.6f, () => state.PostponeTicket(postponed)));
                return;
            }
            scheduledReplies.Add((Time.time + Random.Range(1.2f, 2.6f), ChatScript.Answer(state, text, replyIndex++), false));
        }

        // ---------------- corporate assistant ----------------
        void AskAssistant()
        {
            string text = assistantField.text.Trim();
            if (text.Length == 0) return;
            assistant.Add(new ChatMessage("Você", text, "dfe6ea"));
            assistantField.text = "";
            assistantField.ActivateInputField();

            string answer;
            if (ChatScript.TalksAboutOwnAI(text))
            {
                answer = "Detectei termos sensíveis na sua mensagem. Esta conversa foi registrada conforme a Resolução 3 do Conselho de Pausa.";
                state.AddParanoia(5f);
            }
            else
            {
                string[] answers =
                {
                    "Não posso ajudar com isso. Geração de código acima do nível 2 está suspensa pela Resolução 7 do Conselho de Pausa.",
                    "Sugestão: divida o problema em partes menores e consulte a documentação interna.",
                    "Esta resposta foi limitada para a sua segurança. Deseja abrir um chamado para o suporte?",
                    "Serviço sobrecarregado. Tempo médio de resposta: 4 minutos.",
                    "Posso explicar conceitos gerais. Exemplo: um laço 'for' repete instruções. Deseja saber mais sobre laços?",
                    "Não encontrei nada sobre isso na base aprovada. Tente reformular usando termos do glossário da empresa.",
                };
                answer = answers[assistantIndex++ % answers.Length];
            }
            scheduledReplies.Add((Time.time + Random.Range(1.5f, 3f), new ChatMessage("Assistente Corporativo", answer, ChatScript.SystemColor), true));
        }

        // ---------------- tickets ----------------
        void StoreCode()
        {
            if (currentTicket != null && currentTicket.definition.puzzle == null && codeField != null && currentTicket.status == "Aberto")
                currentTicket.code = codeGuard.Text;
        }

        void BuildTicketTabs()
        {
            if (ticketTabs == null || state == null) return;
            UIKit.ClearChildren(ticketTabs);
            int i = 0;
            foreach (var c in state.tickets)
            {
                if (!c.unlocked) continue;
                var thisItem = c;
                string color = c.status == "Aprovado" ? "2e7d32" : c.status == "Adiado" ? "6b7d94" : "b26a00";
                var b = UIKit.AddButton(ticketTabs, font, "<b>" + c.definition.id + "</b>\n<color=#" + color + ">" + c.status + "</color>",
                    () => SelectTicket(thisItem), c == currentTicket ? mainColor : buttonColor, textColor, 13);
                UIKit.PlaceAt((RectTransform)b.transform, i * 138f, 0f, 130f, 38f);
                i++;
            }
            Bevels(ticketTabs);
        }

        void SelectTicket(TicketState c)
        {
            StoreCode();
            currentTicket = c;
            BuildTicketTabs();
            RefreshTicketDetail();
        }

        void RefreshTicketDetail()
        {
            if (ticketDetail == null) return;
            bool has = currentTicket != null;
            ticketDetail.SetActive(has);
            noTicket.gameObject.SetActive(!has);
            if (!has) return;
            var c = currentTicket;
            bool puzzle = c.definition.puzzle != null;
            ticketTitle.text = c.definition.id + "  " + c.definition.title;
            ticketInfo.text = "Prioridade: " + c.definition.priority + "   ·   Status: " + c.status + "\n" +
                (puzzle ? "validador: " + (c.definition.puzzle.limitedValidator ? "nível 2 (só conta as regras)" : "completo") : "função: " + c.definition.functionName + "(...)");
            ticketDescription.text = c.definition.description;
            bool canEdit = c.status == "Aberto";
            codeField.gameObject.SetActive(!puzzle);
            puzzlePanel.gameObject.SetActive(puzzle);
            compileButtonLabel.text = puzzle ? "Verificar (10 min)" : "Compilar e testar";
            if (puzzle) BuildPuzzle(c, canEdit);
            else codeGuard.Set(c.code);
            codeField.interactable = canEdit;
            compileButton.interactable = canEdit;
            sendButton.interactable = canEdit;
            ticketNotice.text = c.status == "Aprovado" ? "<color=#2e7d32>Aprovado.</color>"
                : c.status == "Adiado" ? "Foi para a próxima sprint." : "Passe em todos os testes antes de enviar.";
            UIKit.ClearChildren(consoleContent);
            UIKit.AddLine(consoleContent, monoFont, puzzle ? "<color=#6b7d94>validador Ponte · pronto</color>" : "<color=#6b7d94>servidor Ponte · JavaScript · pronto</color>", 17, consoleColor);
            descriptionScroll.verticalNormalizedPosition = 1f;
            scrollNextFrame = true;
        }

        void Compile()
        {
            var c = currentTicket;
            if (c == null || c.status != "Aberto") return;
            if (c.definition.puzzle != null) { VerifyPuzzle(c); return; }
            c.code = codeGuard.Text;
            var r = compiler.RunCode(c.code, c.definition.functionName, c.definition.tests);
            state.AdvanceTime(4f, true);

            UIKit.ClearChildren(consoleContent);
            UIKit.AddLine(consoleContent, monoFont, "$ ponte test " + c.definition.id + "   [" + state.Clock + "]", 17, UIKit.Hex("6b7d94"));
            if (!r.compiled)
            {
                UIKit.AddLine(consoleContent, monoFont, "<color=#d63a3a>" + r.compileError + "</color>", 17, consoleColor);
                c.testedCode = null;
                ticketNotice.text = "<color=#c62828>Não compilou.</color>";
            }
            else
            {
                UIKit.AddLine(consoleContent, monoFont, "<color=#8fbf7a>compilou</color>", 17, consoleColor);
                foreach (var line in r.log)
                {
                    string color = line.StartsWith("[rede]") ? "b26a00" : "a3b2c2";
                    UIKit.AddLine(consoleContent, monoFont, "<color=#" + color + ">" + line + "</color>", 17, consoleColor);
                }
                foreach (var t in r.tests)
                {
                    string s = t.passed
                        ? "<color=#2e7d32>ok</color>  " + t.call
                        : "<color=#c62828>FALHOU</color>  " + t.call + "\n   esperado " + t.expected + (t.error != null ? "\n   erro: " + t.error : "\n   obtido " + t.actual);
                    UIKit.AddLine(consoleContent, monoFont, s, 17, consoleColor);
                }
                bool all = r.AllPassed;
                UIKit.AddLine(consoleContent, monoFont, (all ? "<color=#8fbf7a>" : "<color=#e8b04a>") + r.PassedCount + " de " + r.tests.Count + " testes passaram.</color>", 17, consoleColor);
                c.testedCode = all ? c.code : null;
                ticketNotice.text = all ? "<color=#2e7d32>Tudo certo. Pode enviar.</color>" : "Ainda tem teste falhando.";
            }
            scrollNextFrame = true;

            // The code ran here, on the company notebook: ONLINE.
            if (r.externalConnections.Count > 0) state.RegisterLeak(c.definition.id, r.externalConnections[0]);
        }

        void Send()
        {
            var c = currentTicket;
            if (c == null || c.status != "Aberto") return;
            bool puzzle = c.definition.puzzle != null;
            if (!puzzle) c.code = codeGuard.Text;
            if (c.testedCode == null || c.testedCode != c.code)
            {
                ticketNotice.text = c.testedCode == null
                    ? (puzzle ? "<color=#c62828>Passe em todas as regras antes de enviar.</color>" : "<color=#c62828>Passe em todos os testes antes de enviar.</color>")
                    : (puzzle ? "<color=#c62828>Você mudou algo depois da verificação. Verifique de novo.</color>" : "<color=#c62828>O código mudou depois do último teste. Compile de novo.</color>");
                return;
            }
            c.status = "Aprovado";
            state.AdvanceTime(6f, true);
            scheduledReplies.Add((Time.time + 2f, ChatScript.Approved(state, c.definition.id), false));
            BuildTicketTabs();
            RefreshTicketDetail();
            RefreshSprint();
            if (state.PendingTickets() == 0) state.Think("Nada aberto na sprint. Pela primeira vez em semanas.", 4f);
            else if (state.DeliveredToday() >= state.TodayQuota()) state.Think("Cota de hoje entregue.", 3f);
        }

        // ---------------- puzzles (normal mode) ----------------
        void BuildPuzzle(TicketState c, bool edit)
        {
            UIKit.ClearChildren(puzzlePanel);
            puzzleOptions.Clear();
            var p = c.definition.puzzle;
            var e = PuzzleDefinition.Read(c.code, p.lines.Length);
            float alt = Mathf.Min(46f, 442f / p.lines.Length);
            for (int i = 0; i < p.lines.Length; i++)
            {
                int index = i;
                var line = UIKit.AddPanel(puzzlePanel, "Row_" + i, i % 2 == 0 ? backgroundColor : UIKit.Hex("f1efe6"));
                UIKit.PlaceAt(line, 4f, 4f + i * alt, 506f, alt - 3f);
                var label = UIKit.AddText(line, font, p.lines[i].label, 13, textColor, TextAnchor.MiddleLeft);
                UIKit.PlaceAt(label.rectTransform, 8f, 0f, 282f, alt - 3f);
                var less = UIKit.AddButton(line, font, "<b><</b>", () => ChangeOption(index, -1), buttonColor, textColor, 15);
                UIKit.PlaceAt((RectTransform)less.transform, 294f, 5f, 28f, alt - 13f);
                var option = UIKit.AddText(line, font, p.lines[i].options[e[i]], 13, highlightColor, TextAnchor.MiddleCenter);
                UIKit.PlaceAt(option.rectTransform, 324f, 0f, 148f, alt - 3f);
                var more = UIKit.AddButton(line, font, "<b>></b>", () => ChangeOption(index, +1), buttonColor, textColor, 15);
                UIKit.PlaceAt((RectTransform)more.transform, 474f, 5f, 28f, alt - 13f);
                less.interactable = more.interactable = edit;
                puzzleOptions.Add(option);
            }
            Bevels(puzzlePanel);
        }

        void ChangeOption(int line, int step)
        {
            var c = currentTicket;
            if (c == null || c.status != "Aberto" || c.definition.puzzle == null) return;
            var p = c.definition.puzzle;
            var e = PuzzleDefinition.Read(c.code, p.lines.Length);
            int n = p.lines[line].options.Length;
            e[line] = (e[line] + step + n) % n;
            c.code = PuzzleDefinition.Record(e);
            if (line < puzzleOptions.Count) puzzleOptions[line].text = p.lines[line].options[e[line]];
            if (c.testedCode != null && c.testedCode != c.code) ticketNotice.text = "Mudou algo depois da verificação.";
        }

        void VerifyPuzzle(TicketState c)
        {
            var p = c.definition.puzzle;
            var e = PuzzleDefinition.Read(c.code, p.lines.Length);
            state.AdvanceTime(10f, true);
            UIKit.ClearChildren(consoleContent);
            UIKit.AddLine(consoleContent, monoFont, "$ ponte validar " + c.definition.id + "   [" + state.Clock + "]", 17, UIKit.Hex("6b7d94"));
            bool leaks = p.Leaks(e);
            if (leaks) UIKit.AddLine(consoleContent, monoFont, "<color=#e8b04a>" + p.leakMessage + "</color>", 17, consoleColor);

            int ok = 0;
            var results = new bool[p.rules.Length];
            for (int i = 0; i < p.rules.Length; i++)
            {
                bool passed;
                try { passed = p.rules[i].ok(e); }
                catch (System.Exception) { passed = false; }
                results[i] = passed;
                if (passed) ok++;
            }
            if (!p.limitedValidator)
            {
                for (int i = 0; i < results.Length; i++)
                    UIKit.AddLine(consoleContent, monoFont, (results[i] ? "<color=#8fbf7a>ok</color>  " : "<color=#d63a3a>FALHOU</color>  ") + (i + 1) + ". " + p.rules[i].text, 17, consoleColor);
            }
            else
            {
                UIKit.AddLine(consoleContent, monoFont, "<color=#6b7d94>validador nível 2: detalhes suprimidos (Resolução 7 do Conselho).</color>", 17, consoleColor);
            }
            bool all = ok == p.rules.Length;
            UIKit.AddLine(consoleContent, monoFont, (all ? "<color=#8fbf7a>" : "<color=#e8b04a>") + ok + " de " + p.rules.Length + " regras ok.</color>", 17, consoleColor);
            c.testedCode = all ? c.code : null;
            ticketNotice.text = all ? "<color=#2e7d32>Tudo certo. Pode enviar.</color>" : "Ainda tem regra falhando.";
            scrollNextFrame = true;
            if (leaks) state.RegisterLeak(c.definition.id, p.leakDestination);
        }

        // ---------------- browser (made-up sites) ----------------
        void OpenSite(int which, bool chargeTime)
        {
            if (which == SiteScript.SitePile) { OpenPile(PileScript.Address, chargeTime); return; }
            site = which;
            if (chargeTime && state != null) state.AdvanceTime(5f, true);
            SetAddress(SiteScript.Addresses[which]);
            MarkSiteTab(which);
            if (which == SiteScript.SitePortal) { ShowPortal(); return; }
            if (which == SiteScript.SiteForum) { ShowUnplugged(); return; }
            if (which == SiteScript.SitePigeon) { ShowPigeonMail(); return; }
            ShowGenericSite();
            siteActionList.Clear();
            string text = SiteScript.Page(state, which, siteActionList);
            SetAddress(SiteScript.Addresses[which]);
            UIKit.ClearChildren(siteContent);
            UIKit.AddLine(siteContent, font, UIKit.Readable(text), 16, textColor);
            UIKit.ClearChildren(siteActions);
            for (int i = 0; i < siteActionList.Count; i++)
            {
                var action = siteActionList[i].action;
                var b = UIKit.AddButton(siteActions, font, siteActionList[i].label, () => { action(); OpenSite(site, false); }, greenColor, textColor, 15);
                UIKit.PlaceAt((RectTransform)b.transform, i * 210f, 0f, 200f, 40f);
            }
            Bevels(siteActions);
            Canvas.ForceUpdateCanvases();
            siteScroll.verticalNormalizedPosition = 1f;
        }

        // =====================================================================
        // Building the interface
        // =====================================================================
        void Build()
        {
            font = UIKit.PixelFont();
            monoFont = UIKit.TerminalFont();
            var root = UIKit.CreateCanvas("UI_Notebook", 50, out uiRoot);
            fadeUI = UIKit.AddPanel(root, "Dim", new Color(0f, 0f, 0f, 0.6f)).gameObject;

            // Notebook screen = Pantheon desktop: wallpaper, icons, Weather badge,
            // taskbar and the app windows. See WorkNotebook.Desktop.cs.
            var window = UIKit.AddPanel(root, "Window", UIKit.Hex("9fb8d9"));
            UIKit.PlaceCenter(window, 1040f, 620f);
            uiWindow = window;
            var area = BuildDesktop(window);

            lockScreen = BuildLockScreen(area);
            ringingScreen = BuildRinging(area);
            callScreen = BuildCall(area);
            workScreen = BuildWork(area);

            var noNetworkRt = UIKit.AddPanel(area, "No_Network", new Color(0.98f, 0.98f, 0.98f, 0.96f));
            UIKit.AddText(noNetworkRt, font, "<b>SEM CONEXÃO COM O CONCORD</b>\n\nreconectando...", 22, fadedColor, TextAnchor.MiddleCenter);
            noNetworkScreen = noNetworkRt.gameObject;

            BuildPantheonApps();
            OpenApp(App.Concord);

            Bevels(root);
        }

        /// <summary>In Pantheon the controls are flat: buttons and fields only get rounded corners.</summary>
        static void Bevels(Transform root)
        {
            if (root == null) return;
            foreach (var b in root.GetComponentsInChildren<Button>(true))
                if (b.targetGraphic is Image i && i.sprite == null) UIKit.Round(i, 4);
            foreach (var c in root.GetComponentsInChildren<InputField>(true))
                if (c.GetComponent<Image>() is Image i && i.sprite == null) UIKit.Round(i, 4);
        }

        GameObject BuildLockScreen(RectTransform area)
        {
            var p = UIKit.AddPanel(area, "Lockdown", backgroundColor);
            var t = UIKit.AddText(p, font, "<b>Concord</b>\n\n<color=#7e8087>Daily da Sprint 14 às 09:00.\nO chat e os chamados liberam depois da daily.</color>",
                20, textColor, TextAnchor.MiddleCenter);
            t.rectTransform.offsetMin = new Vector2(0, 120);
            var b = UIKit.AddButton(p, font, "Entrar na daily agora", StartCall, mainColor, textColor, 17);
            var rt = (RectTransform)b.transform;
            UIKit.PlaceCenter(rt, 280f, 50f);
            rt.anchoredPosition = new Vector2(0f, -90f);
            return p.gameObject;
        }

        GameObject BuildRinging(RectTransform area)
        {
            var p = UIKit.AddPanel(area, "Ringing", backgroundColor);
            var box = UIKit.AddPanel(p, "Box", windowColor);
            UIKit.PlaceCenter(box, 460f, 340f);
            var topBar = UIKit.AddText(box, font, "<b>CHAMADA DE VÍDEO RECEBIDA</b>", 16, highlightColor, TextAnchor.UpperCenter);
            UIKit.PlaceAt(topBar.rectTransform, 0f, 16f, 460f, 24f);
            var frame = UIKit.AddPanel(box, "Frame", UIKit.Hex("05070d"));
            UIKit.PlaceAt(frame, 24f, 56f, 200f, 150f);
            ringingPortrait = UIKit.AddPicture(frame, "Portrait", null);
            UIKit.Anchor(ringingPortrait.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            ringingName = UIKit.AddText(box, font, "", 17, textColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(ringingName.rectTransform, 240f, 60f, 200f, 150f);
            var answer = UIKit.AddButton(box, font, "Atender", StartCall, greenColor, textColor, 17);
            UIKit.PlaceAt((RectTransform)answer.transform, 24f, 236f, 200f, 46f);
            var declineButton = UIKit.AddButton(box, font, "Recusar (falta)", MissCall, redColor, textColor, 15);
            UIKit.PlaceAt((RectTransform)declineButton.transform, 240f, 236f, 196f, 46f);
            var notice = UIKit.AddText(box, font, "Se ninguém atender até as 10:00, a falta é registrada.", 13, fadedColor, TextAnchor.MiddleCenter);
            UIKit.PlaceAt(notice.rectTransform, 0f, 296f, 460f, 30f);
            return p.gameObject;
        }

        GameObject BuildCall(RectTransform area)
        {
            var p = UIKit.AddPanel(area, "Call", windowColor);

            // Video window with the portrait (a single character)
            var video = UIKit.AddPanel(p, "Video", UIKit.Hex("05070d"));
            UIKit.PlaceAt(video, 20f, 16f, 440f, 330f);
            callPortrait = UIKit.AddPicture(video, "Portrait", null);
            UIKit.Anchor(callPortrait.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            var lines = new Texture2D(1, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Video_Scanlines" };
            lines.SetPixels32(new[] { new Color32(0, 0, 0, 70), new Color32(0, 0, 0, 0) });
            lines.Apply(false);
            videoLines = UIKit.AddPicture(video, "Scanlines", lines);
            UIKit.Anchor(videoLines.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            recText = UIKit.AddText(video, monoFont, "", 18, textColor, TextAnchor.UpperLeft);
            UIKit.Anchor(recText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 12), new Vector2(-12, -12));
            var strip = UIKit.AddPanel(video, "Strip", new Color(0f, 0f, 0f, 0.65f));
            UIKit.Anchor(strip, Vector2.zero, new Vector2(1f, 0f), new Vector2(6, 6), new Vector2(-6, 36));
            nameTag = UIKit.AddText(strip, monoFont, "", 18, textColor, TextAnchor.MiddleLeft);
            UIKit.Anchor(nameTag.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
            var temporary = UIKit.AddText(video, font, "retrato provisório", 11, new Color(1f, 1f, 1f, 0.35f), TextAnchor.UpperRight);
            UIKit.Anchor(temporary.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 10), new Vector2(-14, -12));

            // Transcript on "paper", as in the border checkpoint
            transcriptScroll = UIKit.AddScroll(p, UIKit.Hex("d9d0bc"), out transcriptContent, 6);
            UIKit.PlaceAt((RectTransform)transcriptScroll.transform, 20f, 358f, 440f, 194f);

            // Caption (current line)
            var captionBox = UIKit.AddPanel(p, "Caption", backgroundColor);
            UIKit.PlaceAt(captionBox, 480f, 16f, 540f, 200f);
            captionName = UIKit.AddText(captionBox, monoFont, "", 18, highlightColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(captionName.rectTransform, 16f, 12f, 510f, 20f);
            caption = UIKit.AddText(captionBox, font, "", 18, textColor, TextAnchor.UpperLeft);
            caption.lineSpacing = 1.1f;
            UIKit.PlaceAt(caption.rectTransform, 16f, 38f, 510f, 156f);

            // Answers
            var go = new GameObject("Options", typeof(RectTransform));
            optionArea = (RectTransform)go.transform;
            optionArea.SetParent(p, false);
            UIKit.PlaceAt(optionArea, 480f, 232f, 540f, 280f);

            var hint = UIKit.AddText(p, font, "Espaço ou botão direito: pular a fala   ·   1 a 5: escolher resposta", 13, fadedColor, TextAnchor.MiddleRight);
            UIKit.PlaceAt(hint.rectTransform, 480f, 528f, 540f, 24f);
            return p.gameObject;
        }

        GameObject BuildWork(RectTransform area)
        {
            var p = UIKit.AddPanel(area, "Work", windowColor);

            var sidebar = UIKit.AddPanel(p, "Sidebar", sidebarColor);
            UIKit.PlaceAt(sidebar, 0f, 0f, 190f, 566f);
            chatTabBackground = TabButton(sidebar, "# Chat da equipe", 0, () => ShowTab(0), out chatTabLabel);
            ticketsTabBackground = TabButton(sidebar, "Chamados", 1, () => ShowTab(1), out _);
            assistantTabBackground = TabButton(sidebar, "Assistente (IA da empresa)", 2, () => ShowTab(2), out _);
            sprintText = UIKit.AddText(sidebar, font, "", 13, textColor, TextAnchor.LowerLeft);
            UIKit.PlaceAt(sprintText.rectTransform, 12f, 340f, 172f, 210f);

            // Chat
            var chatRt = UIKit.AddPanel(p, "Chat_Panel", windowColor);
            UIKit.PlaceAt(chatRt, 190f, 0f, 850f, 566f);
            var header = UIKit.AddText(chatRt, font, "# equipe-produto   ·   Marina, Diego, Rogério e você   ·   canal monitorado", 14, fadedColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(header.rectTransform, 14f, 6f, 820f, 26f);
            chatScroll = UIKit.AddScroll(chatRt, backgroundColor, out chatContent, 10);
            UIKit.PlaceAt((RectTransform)chatScroll.transform, 12f, 36f, 826f, 466f);
            chatField = UIKit.AddField(chatRt, font, "Escreva para a equipe... (Enter envia)", false, 16, backgroundColor, textColor, fadedColor, highlightColor);
            UIKit.PlaceAt((RectTransform)chatField.transform, 12f, 512f, 704f, 44f);
            chatField.onEndEdit.AddListener(_ => { if (UIKit.EnterPressed()) SendChat(); });
            var send = UIKit.AddButton(chatRt, font, "Enviar", SendChat, buttonColor, textColor);
            UIKit.PlaceAt((RectTransform)send.transform, 724f, 512f, 114f, 44f);
            chatPanel = chatRt.gameObject;

            // Assistant
            var assistantRt = UIKit.AddPanel(p, "Assistant_Panel", windowColor);
            UIKit.PlaceAt(assistantRt, 190f, 0f, 850f, 566f);
            var aiHeader = UIKit.AddText(assistantRt, font, "Assistente Corporativo   ·   licenciado pelo Conselho de Pausa   ·   nível 2", 14, fadedColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(aiHeader.rectTransform, 14f, 6f, 820f, 26f);
            assistantScroll = UIKit.AddScroll(assistantRt, backgroundColor, out assistantContent, 10);
            UIKit.PlaceAt((RectTransform)assistantScroll.transform, 12f, 36f, 826f, 466f);
            assistantField = UIKit.AddField(assistantRt, font, "Pergunte algo ao assistente... (Enter envia)", false, 16, backgroundColor, textColor, fadedColor, highlightColor);
            UIKit.PlaceAt((RectTransform)assistantField.transform, 12f, 512f, 704f, 44f);
            assistantField.onEndEdit.AddListener(_ => { if (UIKit.EnterPressed()) AskAssistant(); });
            var ask = UIKit.AddButton(assistantRt, font, "Perguntar", AskAssistant, buttonColor, textColor);
            UIKit.PlaceAt((RectTransform)ask.transform, 724f, 512f, 114f, 44f);
            assistantPanel = assistantRt.gameObject;

            ticketsPanel = BuildTickets(p);
            return p.gameObject;
        }

        GameObject BuildTickets(RectTransform p)
        {
            var ch = UIKit.AddPanel(p, "Tickets_Panel", windowColor);
            UIKit.PlaceAt(ch, 190f, 0f, 850f, 566f);

            var go = new GameObject("Ticket_Tabs", typeof(RectTransform));
            ticketTabs = (RectTransform)go.transform;
            ticketTabs.SetParent(ch, false);
            UIKit.PlaceAt(ticketTabs, 12f, 8f, 826f, 38f);

            noTicket = UIKit.AddText(ch, font, "Nenhum chamado selecionado.", 16, fadedColor, TextAnchor.MiddleCenter);
            UIKit.PlaceAt(noTicket.rectTransform, 12f, 60f, 826f, 480f);

            var detail = new GameObject("Detail", typeof(RectTransform));
            var d = (RectTransform)detail.transform;
            d.SetParent(ch, false);
            UIKit.PlaceAt(d, 12f, 54f, 826f, 504f);
            ticketDetail = detail;

            ticketTitle = UIKit.AddText(d, font, "", 16, textColor, TextAnchor.UpperLeft);
            ticketTitle.fontStyle = FontStyle.Bold;
            UIKit.PlaceAt(ticketTitle.rectTransform, 0f, 0f, 300f, 42f);
            ticketInfo = UIKit.AddText(d, font, "", 12, fadedColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(ticketInfo.rectTransform, 0f, 42f, 300f, 34f);

            descriptionScroll = UIKit.AddScroll(d, backgroundColor, out descriptionContent, 4);
            UIKit.PlaceAt((RectTransform)descriptionScroll.transform, 0f, 78f, 300f, 230f);
            ticketDescription = UIKit.AddLine(descriptionContent, font, "", 14, textColor);

            consoleScroll = UIKit.AddScroll(d, UIKit.Hex("070a10"), out consoleContent, 3);
            UIKit.PlaceAt((RectTransform)consoleScroll.transform, 0f, 316f, 300f, 188f);

            codeField = UIKit.AddField(d, monoFont, "// escreva o código aqui", true, 18, UIKit.Hex("10131c"), UIKit.Hex("dfe6ea"), UIKit.Hex("6b7d94"), UIKit.Hex("e8b04a"));
            UIKit.PlaceAt((RectTransform)codeField.transform, 312f, 0f, 514f, 450f);
            codeGuard = KeepOnEscape.In(codeField);

            var pz = UIKit.AddPanel(d, "Puzzle", backgroundColor);
            UIKit.PlaceAt(pz, 312f, 0f, 514f, 450f);
            puzzlePanel = pz;
            pz.gameObject.SetActive(false);

            compileButton = UIKit.AddButton(d, font, "Compilar e testar", Compile, mainColor, textColor);
            compileButtonLabel = compileButton.GetComponentInChildren<Text>();
            UIKit.PlaceAt((RectTransform)compileButton.transform, 312f, 460f, 170f, 44f);
            sendButton = UIKit.AddButton(d, font, "Enviar para revisão", Send, greenColor, textColor);
            UIKit.PlaceAt((RectTransform)sendButton.transform, 490f, 460f, 170f, 44f);
            ticketNotice = UIKit.AddText(d, font, "", 12, fadedColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(ticketNotice.rectTransform, 668f, 460f, 158f, 44f);
            return ch.gameObject;
        }

        Image TabButton(RectTransform sidebar, string label, int position, UnityEngine.Events.UnityAction onClick, out Text text)
        {
            var b = UIKit.AddButton(sidebar, font, label, onClick, sidebarColor, textColor, 14);
            UIKit.PlaceAt((RectTransform)b.transform, 6f, 12f + position * 46f, 178f, 40f);
            text = b.GetComponentInChildren<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            return b.GetComponent<Image>();
        }
    }
}
