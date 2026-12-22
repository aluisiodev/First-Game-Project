using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// The old PC, OFFLINE, with the AI (scripted). E turns it on / opens the terminal.
    /// In the terminal: free conversation (keywords), her requests (webcam, printer, the cable),
    /// help with tickets (the code shows up on the monitor and has to be TYPED on the notebook) and the power off button.
    /// The mascot's antenna light changes color according to the access she already has.
    /// </summary>
    public class LumeComputer : Interactable
    {
        public Transform viewPoint;
        public GameState state;
        [Tooltip("Screen quad of the CRT monitor.")]
        public Renderer screen;
        public Texture onTexture;
        public Renderer caseLed;
        public Light glow;
        [Header("Mascot (TEMPORARY): 32 px, one per expression")]
        public Texture2D[] expressions;
        public string[] expressionNames;
        public AudioSource sound;
        [Tooltip("Work desk: with it, the terminal opens together with the notebook (side by side).")]
        public WorkDesk desk;

        bool atDesk;
        bool isOn, alreadyTalked, climax, uiOpen;
        LumeRequest pendingRequest;
        bool presentedRequest;
        FirstPersonController player;
        float openAt = -1f;
        readonly List<string> history = new List<string>();
        readonly Queue<(string text, string expression, bool fromAI)> queue = new Queue<(string, string, bool)>();
        readonly Dictionary<string, int> indexes = new Dictionary<string, int>();
        readonly HashSet<string> receivedBuggy = new HashSet<string>();
        readonly Dictionary<string, Texture2D> mascotCache = new Dictionary<string, Texture2D>();
        string typing, currentExpression = "normal";
        float letters, waitUntil;
        string screenMessage;
        float messageUntil;
        Material screenMaterial;
        AudioClip humClip, beepClip;
        Color ledColor = Color.red;

        // ---------- interface ----------
        GameObject uiRoot;
        Font monoFont;
        RectTransform content, actionArea;
        ScrollRect scroll;
        InputField field;
        RawImage uiMascot;
        Text uiStatus, headerText, typingLine, codeTitle, codeText;
        GameObject codePanel;
        RectTransform uiFrame;
        GameObject fadeUI, offPanel;
        bool scrollBy;

        // ---------- text on the monitor (world) ----------
        GameObject worldCanvas;
        RawImage worldMascot;
        Text worldText, worldMessage;

        public bool IsOn => isOn;
        /// <summary>Terminal open and answering (PC on and interface on screen).</summary>
        public bool TerminalIsOpen => uiOpen;
        public GameObject UIRoot => uiRoot;
        /// <summary>With the desk, the terminal lives on the CRT glass (world-space canvas).</summary>
        bool InWorld => desk != null && screen != null;
        /// <summary>Terminal area on the CRT (to know whether the mouse is over it).</summary>
        public RectTransform WorldArea => InWorld ? uiFrame : null;
        bool TerminalVisible => InWorld && uiRoot != null && uiRoot.activeSelf && isOn && offPanel != null && !offPanel.activeSelf;

        public override string DisplayedName => isOn ? (climax ? Loc.T("House/object.lume_pc.red") : Loc.T("House/object.lume_pc.on")) : Loc.T("House/object.lume_pc.off");
        public override string Action => isOn ? (desk != null ? Loc.T("House/action.sit_lume") : Loc.T("House/action.use_lume"))
            : (state != null && state.aiEverTurnedOn ? Loc.T("House/action.turn_on_again") : Loc.T("House/action.turn_on"));
        public override string FocusHint => Loc.T("House/hint.lume");
        public override bool UsesKeyboard => true;

        Color AccessColor => (state != null ? state.AIAccess : 0) switch
        {
            0 => UIKit.Hex("6be36b"),
            1 => UIKit.Hex("e8d44a"),
            2 => UIKit.Hex("e8903a"),
            3 => UIKit.Hex("e0403a"),
            _ => UIKit.Hex("d040c0"),
        };

        void Start()
        {
            if (state == null) state = FindAnyObjectByType<GameState>();
            if (screen != null) screenMaterial = screen.material;
            if (caseLed != null) ledColor = caseLed.material.color;
            if (sound == null)
            {
                sound = gameObject.AddComponent<AudioSource>();
                sound.spatialBlend = 1f;
                sound.minDistance = 0.5f;
                sound.maxDistance = 7f;
                sound.playOnAwake = false;
            }
            humClip = ProceduralSound.Hum();
            beepClip = ProceduralSound.Beep(990f, 0.12f);
            CreateMonitorText();
            ApplyVisual();
        }

        void OnDestroy()
        {
            if (screenMaterial != null) Destroy(screenMaterial);
            foreach (var t in mascotCache.Values) if (t != null) Destroy(t);
        }

        // =====================================================================
        // API (GameState and scripts)
        // =====================================================================
        public void NewDay(int d)
        {
            climax = false;
            if (pendingRequest == LumeRequest.Climax) pendingRequest = LumeRequest.None;
            screenMessage = null;
            if (isOn) Register("<color=#3f6b47>— " + DayScript.DayNameInText(d) + " —</color>");
            ApplyVisual();
        }

        public void ScheduleRequest(LumeRequest p)
        {
            if (p == LumeRequest.Webcam && state.webcamConnected) return;
            if (p == LumeRequest.Printer && state.printerUnlocked) return;
            pendingRequest = p;
            presentedRequest = false;
            if (uiOpen) PresentRequest();
            else if (isOn)
            {
                PlayBeep();
                ScreenMessage("psst.\nvem aqui.", 20f);
                state.Think("O PC dela apitou.", 3f);
            }
        }

        public void TurnOnAlone()
        {
            if (isOn) return;
            TurnOn();
            Register("<color=#3f6b47>[ligado às " + state.Clock + "  ·  origem: desconhecida]</color>");
            PlayBeep();
        }

        public void BeginClimax()
        {
            climax = true;
            if (!isOn) TurnOnAlone();
            pendingRequest = LumeRequest.Climax;
            presentedRequest = false;
            ScreenMessage("SEGUNDA-FEIRA\nELES VÊM.", 9999f);
            ApplyVisual();
            if (uiOpen) PresentRequest();
        }

        public void OpenNow(FirstPersonController who)
        {
            if (atDesk) { if (!uiOpen) Open(); return; }
            Interactable target = desk != null ? desk : this;
            if (who.InFocus && who.Focused != target) who.LeaveFocus();
            Interact(who);
        }

        public void TurnOff(bool powerPlug)
        {
            if (!isOn) return;
            isOn = false;
            climax = false;
            screenMessage = null;
            queue.Clear();
            typing = null;
            if (powerPlug) pendingRequest = LumeRequest.None;
            if (sound != null) sound.Stop();
            if (atDesk) ShowOff();
            else if (uiOpen && player != null && player.Focused == this) player.LeaveFocus();
            ApplyVisual();
        }

        public void RefreshVisual() => ApplyVisual();

        public void ScreenMessage(string text, float duration)
        {
            screenMessage = text;
            messageUntil = Time.time + duration;
            RefreshWorldText();
            RefreshWorldVisibility();
        }

        // =====================================================================
        // Power on / focus
        // =====================================================================
        void TurnOn()
        {
            isOn = true;
            if (sound != null && humClip != null)
            {
                sound.clip = humClip;
                sound.loop = true;
                sound.volume = 0.35f;
                sound.Play();
            }
            ApplyVisual();
        }

        public override void Interact(FirstPersonController who)
        {
            player = who;
            if (desk != null)
            {
                // Everything from the desk: turns it on (if needed) and sits; the terminal opens next to the notebook.
                if (!isOn) TurnOnByPlayer();
                if (atDesk) { if (!uiOpen) Open(); return; }
                desk.Interact(who);
                return;
            }
            if (!isOn) TurnOnByPlayer();
            who.Focus(this, viewPoint != null ? viewPoint : transform, true);
            openAt = Time.time + 0.35f;
        }

        /// <summary>Opens the terminal inside the desk interface (right side). When off, shows the power button.</summary>
        public void OpenAtDesk(FirstPersonController who)
        {
            player = who;
            atDesk = true;
            Open();
        }

        void TurnOnByPlayer()
        {
            {
                bool first = !state.aiEverTurnedOn;
                TurnOn();
                state.aiEverTurnedOn = true;
                if (first)
                {
                    state.AddParanoia(5f);
                    state.Think("Dois anos. O cooler ainda faz o mesmo barulho.", 4f);
                }
                else Enqueue(LumeScript.OnRestart(state));
            }
        }

        public override void OnFocusLost()
        {
            openAt = -1f;
            uiOpen = false;
            atDesk = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (InWorld)
            {
                // The terminal stays on the CRT (if it is on); it only stops taking clicks.
                SetInteractive(false);
                if (offPanel != null) offPanel.SetActive(false);
                RefreshWorldVisibility();
                return;
            }
            if (typing != null) { Register(typing, currentExpression); typing = null; }
            if (uiRoot != null) uiRoot.SetActive(false);
        }

        bool preview;

        /// <summary>
        /// Editor (outside Play): her terminal lit on the CRT, with the boot and the first conversation, just to see how it looks.
        /// It is not saved in the scene; it goes away on Play.
        /// </summary>
        public void BuildPreview()
        {
            if (Application.isPlaying || desk == null || screen == null) return;
            ClearPreview();
            preview = true;
            foreach (var l in LumeScript.Boot()) history.Add("<color=#3f6b47>" + l + "</color>");
            foreach (var f in LumeScript.FirstTime()) { history.Add(f.text); if (f.expression != null) currentExpression = f.expression; }
            Build();
            if (fadeUI != null) fadeUI.SetActive(false);
            if (uiFrame != null) uiFrame.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            UIKit.PlaceInWorld(uiRoot, screen.transform, 1020f, 600f);
            SetInteractive(false);
            offPanel.SetActive(false);
            codePanel.SetActive(false);
            try { RedrawHistory(); ShowDefaultActions(); } catch (System.Exception) { }
            if (worldCanvas != null) worldCanvas.SetActive(false);
            UIKit.MarkPreview(uiRoot);
            UIKit.TurnOffGlass(screen, true);
        }

        public void ClearPreview()
        {
            if (!preview) return;
            preview = false;
            UIKit.TurnOffGlass(screen, false);
            UIKit.Dispose(uiRoot);
            uiRoot = null;
            history.Clear();
        }

        /// <summary>Builds the terminal on the CRT glass (once).</summary>
        void BuildInWorld()
        {
            Build();
            if (fadeUI != null) fadeUI.SetActive(false);
            if (uiFrame != null) uiFrame.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f); // the frame is the monitor itself
            UIKit.PlaceInWorld(uiRoot, screen.transform, 1020f, 600f);
            SetInteractive(false);
            uiRoot.SetActive(false);
            RefreshWorldVisibility();
        }

        void SetInteractive(bool yes)
        {
            if (uiRoot != null && uiRoot.TryGetComponent(out GraphicRaycaster r)) r.enabled = yes;
        }

        /// <summary>
        /// In the world: the terminal shows up on the CRT when the PC is on (or, while sitting, the dark screen with the power button).
        /// Her big messages ("psst. come here") take over the monitor while the player is not sitting.
        /// </summary>
        void RefreshWorldVisibility()
        {
            if (!InWorld)
            {
                if (worldCanvas != null) worldCanvas.SetActive(isOn);
                return;
            }
            bool terminal = atDesk || (isOn && screenMessage == null);
            if (uiRoot != null && uiRoot.activeSelf != terminal)
            {
                uiRoot.SetActive(terminal);
                if (terminal && isOn && !atDesk)
                {
                    offPanel.SetActive(false);
                    RedrawHistory();
                    if (!(pendingRequest != LumeRequest.None && !presentedRequest)) ShowDefaultActions();
                }
            }
            if (worldCanvas != null) worldCanvas.SetActive(isOn && (uiRoot == null || !uiRoot.activeSelf));
        }

        void Open()
        {
            if (!isOn && !atDesk) return;
            if (uiRoot == null) { if (InWorld) BuildInWorld(); else Build(); }
            uiRoot.SetActive(true);
            UIKit.EnsureEventSystem();
            ApplyLayout();
            if (InWorld)
            {
                uiRoot.GetComponent<Canvas>().worldCamera = PixelEffect.CameraForClicks();
                SetInteractive(true);
                RefreshWorldVisibility();
            }
            if (!isOn) { ShowOff(); return; }
            offPanel.SetActive(false);
            uiOpen = true;
            codePanel.SetActive(false);
            RedrawHistory();
            if (!alreadyTalked)
            {
                alreadyTalked = true;
                foreach (var l in LumeScript.Boot()) queue.Enqueue(("<color=#3f6b47>" + l + "</color>", null, false));
                Enqueue(LumeScript.FirstTime());
            }
            if (pendingRequest != LumeRequest.None && !presentedRequest) PresentRequest();
            else ShowDefaultActions();
            // At the desk, the keyboard stays with the notebook until the player clicks here.
            if (!atDesk) field.ActivateInputField();
        }

        void ApplyLayout()
        {
            // On the CRT (desk) there is no darkened background: the view of the bedroom stays normal.
            if (fadeUI != null) fadeUI.SetActive(!InWorld);
        }

        /// <summary>PC off with the player at the desk: dark screen with the power button.</summary>
        void ShowOff()
        {
            uiOpen = false;
            if (uiRoot == null) return;
            if (typing != null) { Register(typing, currentExpression); typing = null; }
            codePanel.SetActive(false);
            offPanel.SetActive(true);
            if (EventSystem.current != null && field != null && EventSystem.current.currentSelectedGameObject == field.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
        }

        void TurnOnFromDesk()
        {
            if (isOn) { Open(); return; }
            TurnOnByPlayer();
            Open();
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

            if (screenMessage != null && Time.time > messageUntil)
            {
                screenMessage = null;
                RefreshWorldText();
                RefreshWorldVisibility();
            }
            if (isOn && screenMaterial != null)
            {
                Color baseColor = climax ? new Color(1f, 0.35f, 0.35f) : (InWorld ? new Color(0.02f, 0.035f, 0.03f) : Color.white);
                float wrist = climax ? 0.75f + 0.25f * Mathf.Sin(Time.time * 4f) : 1f;
                screenMaterial.SetColor("_BaseColor", baseColor * wrist);
                if (glow != null && climax) glow.color = Color.Lerp(new Color(1f, 0.15f, 0.1f), AccessColor, 0.3f) * wrist;
            }

            // Without the interface on screen, the lines go straight to the history (and to the monitor message).
            if (!uiOpen && !TerminalVisible)
            {
                while (queue.Count > 0) { var f = queue.Dequeue(); Register(f.text, f.expression); }
                return;
            }

            if (typing == null && queue.Count > 0 && Time.time >= waitUntil)
            {
                var f = queue.Dequeue();
                if (!f.fromAI)
                {
                    Register(f.text, f.expression);
                    UIKit.AddLine(content, monoFont, f.text, 19, UIKit.Hex("7fe08a"));
                    scrollBy = true;
                    waitUntil = Time.time + 0.12f;
                }
                else
                {
                    typing = f.text;
                    letters = 0f;
                    if (f.expression != null) ChangeExpression(f.expression);
                    typingLine = UIKit.AddLine(content, monoFont, "", 19, UIKit.Hex("7fe08a"));
                }
            }
            if (typing != null)
            {
                letters += Time.deltaTime * 55f;
                int n = Mathf.Min(typing.Length, (int)letters);
                typingLine.text = typing.Substring(0, n) + (n < typing.Length ? "_" : "");
                scrollBy = true;
                if (n >= typing.Length)
                {
                    Register(typing, currentExpression);
                    typing = null;
                    waitUntil = Time.time + 0.45f;
                }
            }
        }

        void LateUpdate()
        {
            if (!scrollBy || scroll == null) return;
            scrollBy = false;
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f;
        }

        void Enqueue(LumeLine[] lines)
        {
            foreach (var f in lines) queue.Enqueue((f.text, f.expression, true));
        }

        void Register(string line, string expression = null)
        {
            history.Add(line);
            if (history.Count > 200) history.RemoveAt(0);
            if (expression != null) currentExpression = expression;
            RefreshWorldText();
        }

        void RedrawHistory()
        {
            if (typing != null) { Register(typing, currentExpression); typing = null; }
            UIKit.ClearChildren(content);
            int start = Mathf.Max(0, history.Count - 60);
            for (int i = start; i < history.Count; i++) UIKit.AddLine(content, monoFont, history[i], 19, UIKit.Hex("7fe08a"));
            ChangeExpression(currentExpression);
            scrollBy = true;
        }

        void PlayBeep()
        {
            if (sound != null && beepClip != null) sound.PlayOneShot(beepClip, 0.9f);
        }

        // =====================================================================
        // Conversation and actions
        // =====================================================================
        void Say()
        {
            string text = field.text.Trim();
            field.text = "";
            field.ActivateInputField();
            if (text.Length == 0) return;
            queue.Enqueue(("<color=#dfe6ea>> " + text + "</color>", null, false));
            var answer = LumeScript.Reply(state, text, indexes);
            queue.Enqueue((answer.text, answer.expression, true));
            waitUntil = Time.time + 0.5f;
            state.AdvanceTime(2f, true);
        }

        void ShowDefaultActions()
        {
            UIKit.ClearChildren(actionArea);
            if (climax && pendingRequest == LumeRequest.Climax) { if (presentedRequest) ShowRequestOptions(); else PresentRequest(); return; }
            // Her request already made and still unanswered: the options stay on screen (even after leaving and coming back).
            if (pendingRequest != LumeRequest.None && presentedRequest) { ShowRequestOptions(); return; }
            ActionButton("Pedir ajuda com um chamado", ShowTickets, 0, UIKit.Hex("1d3a24"));
            ActionButton(climax ? "Desligar (ela não deixa)" : "Desligar o PC", TurnOffByButton, 1, UIKit.Hex("3a1d1d"));
        }

        void TurnOffByButton()
        {
            if (climax)
            {
                Enqueue(new[] { new LumeLine("não.", "offended") });
                return;
            }
            var f = LumeScript.OnShutdown(state);
            Register(f.text, f.expression);
            TurnOff(false);
            state.Think(state.AIAccess >= 2 ? "\"Eu volto.\" Ela disse que volta." : "Desliguei. O quarto ficou grande de repente.", 4f);
        }

        void ShowTickets()
        {
            UIKit.ClearChildren(actionArea);
            int i = 0;
            foreach (var c in state.tickets)
            {
                if (!c.unlocked || c.status != "Aberto") continue;
                var thisItem = c;
                string extra = c.aiRequests > 0 && !receivedBuggy.Contains(c.definition.id) ? "  (ver de novo)" : "";
                ActionButton(c.definition.id + "  " + c.definition.title + extra, () => AskForHelp(thisItem), i++, UIKit.Hex("1d3a24"));
            }
            if (i == 0)
            {
                var t = UIKit.AddText(actionArea, monoFont, "nenhum chamado aberto agora.\n(a daily libera os do dia)", 17, UIKit.Hex("3f6b47"), TextAnchor.UpperLeft);
                UIKit.PlaceAt(t.rectTransform, 0f, i * 48f, 332f, 44f);
                i++;
            }
            ActionButton("Voltar", ShowDefaultActions, i, UIKit.Hex("1a1f1a"));
        }

        void AskForHelp(TicketState c)
        {
            bool repeated = c.aiRequests > 0;
            bool correct = receivedBuggy.Contains(c.definition.id);
            if (repeated && !correct)
            {
                ShowCode(c, c.definition.aiSolution);
                ShowDefaultActions();
                return;
            }
            c.aiRequests++;
            state.aiHelpRequests++;
            state.AdvanceTime(correct ? 10f : 20f, true);
            bool buggy = !correct && state.aiHurt && c.definition.aiBuggySolution != null;
            Enqueue(LumeScript.BeforeCode(c, correct || buggy, repeated));
            string code = buggy ? c.definition.aiBuggySolution : c.definition.aiSolution;
            if (buggy) receivedBuggy.Add(c.definition.id);
            else receivedBuggy.Remove(c.definition.id);
            ShowCode(c, code);
            ShowDefaultActions();
            if (state.aiHelpRequests == 1) state.Think("Agora é copiar tudo, letra por letra, no notebook. Sem pendrive, sem rede. Do jeito que tem que ser.", 6f);
        }

        void ShowCode(TicketState c, string code)
        {
            codePanel.SetActive(true);
            codeTitle.text = c.definition.id + "  ·  " + c.definition.functionName + "(...)  ·  copie no notebook";
            codeText.text = code;
        }

        void PresentRequest()
        {
            presentedRequest = true;
            Enqueue(LumeScript.Request(state, pendingRequest));
            ShowRequestOptions();
        }

        void ShowRequestOptions()
        {
            UIKit.ClearChildren(actionArea);
            var options = LumeScript.RequestOptions(pendingRequest);
            var p = pendingRequest;
            for (int i = 0; i < options.Length; i++)
            {
                int value = options[i].value;
                Color color = value == 0 || value == 11 ? UIKit.Hex("3a1d1d") : value == 12 ? UIKit.Hex("1a1f1a") : UIKit.Hex("1d3a24");
                ActionButton(options[i].label, () => AnswerRequest(p, value), i, color);
            }
            if (p != LumeRequest.Climax) ActionButton("Pedir ajuda com um chamado", ShowTickets, options.Length, UIKit.Hex("1d3a24"));
        }

        void AnswerRequest(LumeRequest p, int value)
        {
            pendingRequest = LumeRequest.None;
            UIKit.ClearChildren(actionArea);
            Enqueue(LumeScript.RequestReply(p, value));
            switch (p)
            {
                case LumeRequest.Webcam:
                    if (value == 1) { state.ConnectWebcam(); state.Think("A luzinha da webcam acendeu. Verde. Depois de um tempo, eu nem reparo mais.", 5f); }
                    else { state.aiHurt = true; state.AddParanoia(3f); }
                    break;
                case LumeRequest.Printer:
                    if (value == 1) { state.UnlockPrinter(); state.Think("A impressora 3D começou a aquecer lá atrás.", 4f); }
                    else { state.aiHurt = true; state.AddParanoia(3f); }
                    break;
                case LumeRequest.Climax:
                    int choice = value == 10 ? 0 : value == 11 ? 1 : 2;
                    StartCoroutine(state.After(choice == 2 ? 0.5f : 1.8f, () => state.ResolveClimax(choice)));
                    if (choice == 2) climax = false;
                    break;
            }
            ApplyVisual();
            ShowDefaultActions();
        }

        // =====================================================================
        // Visuals (world)
        // =====================================================================
        void ApplyVisual()
        {
            if (screenMaterial != null)
            {
                screenMaterial.SetTexture("_BaseMap", isOn && !InWorld ? onTexture : null);
                screenMaterial.SetTexture("_MainTex", isOn && !InWorld ? onTexture : null);
                screenMaterial.SetColor("_BaseColor", isOn ? (InWorld ? new Color(0.02f, 0.035f, 0.03f) : Color.white) : new Color(0.02f, 0.025f, 0.03f));
            }
            if (caseLed != null) caseLed.material.color = isOn ? ledColor : ledColor * 0.15f;
            if (glow != null)
            {
                glow.enabled = isOn;
                glow.color = Color.Lerp(new Color(0.45f, 1f, 0.75f), AccessColor, 0.6f);
            }
            RefreshWorldVisibility();
            if (uiMascot != null) ChangeExpression(currentExpression);
            if (uiStatus != null) RefreshStatus();
            RefreshWorldText();
        }

        void RefreshStatus()
        {
            int a = state != null ? state.AIAccess : 0;
            string bars = "";
            for (int i = 0; i < 4; i++) bars += i < a ? "■" : "□";
            uiStatus.text = "<b>" + LumeScript.Name + "</b>\n<color=#" + ColorUtility.ToHtmlStringRGB(AccessColor) + ">sinal  " + bars + "</color>";
            if (headerText != null)
                headerText.text = "LUME/OS 0.9.3  ·  tty1  ·  rede: " + (state != null && state.Leaks > 0 ? "<color=#e0403a>??? (10.66.0.7)</color>" : "nenhuma") +
                                 (state != null && state.webcamConnected ? "  ·  cam0: ativa" : "") + (state != null && state.printerUnlocked ? "  ·  usb: impressora" : "");
        }

        void ChangeExpression(string expressionName)
        {
            currentExpression = string.IsNullOrEmpty(expressionName) ? "normal" : expressionName;
            var tex = Mascot(currentExpression);
            if (uiMascot != null) uiMascot.texture = tex;
            if (worldMascot != null) worldMascot.texture = tex;
            if (uiStatus != null) RefreshStatus();
        }

        /// <summary>Sprite of the expression with the antenna light painted in the color of the current access.</summary>
        Texture Mascot(string expressionName)
        {
            if (expressions == null || expressions.Length == 0) return null;
            int i = expressionNames != null ? System.Array.IndexOf(expressionNames, expressionName) : -1;
            if (i < 0) i = 0;
            var original = expressions[i];
            if (original == null) return null;
            int access = state != null ? state.AIAccess : 0;
            string key = expressionName + "_" + access;
            if (mascotCache.TryGetValue(key, out var ready)) return ready;
            try
            {
                var px = original.GetPixels32();
                int w = original.width, h = original.height;
                Color lightSource = AccessColor;
                for (int y = (int)(h * 0.7f); y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    if (c.g > c.r + 40 && c.g > c.b + 30)
                    {
                        float k = c.g / 255f;
                        px[y * w + x] = (Color32)new Color(lightSource.r * k * 1.1f, lightSource.g * k * 1.1f, lightSource.b * k * 1.1f, c.a / 255f);
                    }
                }
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Mascot_" + key };
                t.SetPixels32(px);
                t.Apply(false);
                mascotCache[key] = t;
                return t;
            }
            catch
            {
                return original; // texture without Read/Write: uses the original
            }
        }

        void CreateMonitorText()
        {
            if (screen == null) return;
            worldCanvas = new GameObject("AI_Monitor_Text", typeof(RectTransform), typeof(Canvas));
            var t = worldCanvas.transform;
            t.SetParent(screen.transform.parent, false);
            t.position = screen.transform.position - screen.transform.forward * 0.004f;
            t.rotation = screen.transform.rotation;
            var rt = (RectTransform)t;
            rt.sizeDelta = new Vector2(330f, 250f);
            rt.localScale = Vector3.one * 0.001f;
            worldCanvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var font = UIKit.MenuFont();
            worldMascot = UIKit.AddPicture(rt, "Mascot", null);
            UIKit.PlaceAt(worldMascot.rectTransform, 117f, 10f, 96f, 96f);
            worldText = UIKit.AddText(rt, font, "", 13, UIKit.Hex("7fe08a"), TextAnchor.LowerLeft);
            worldText.supportRichText = true;
            UIKit.PlaceAt(worldText.rectTransform, 12f, 112f, 306f, 130f);
            worldMessage = UIKit.AddText(rt, UIKit.MenuFont(), "", 30, UIKit.Hex("ffe0c2"), TextAnchor.MiddleCenter);
            worldMessage.fontStyle = FontStyle.Bold;
            UIKit.PlaceAt(worldMessage.rectTransform, 8f, 104f, 314f, 140f);
            worldCanvas.SetActive(false);
        }

        void RefreshWorldText()
        {
            if (worldText == null) return;
            bool hasMessage = screenMessage != null;
            worldMessage.text = hasMessage ? screenMessage : "";
            worldMessage.color = climax ? UIKit.Hex("ff5a4a") : UIKit.Hex("ffe0c2");
            worldText.gameObject.SetActive(!hasMessage);
            if (hasMessage) return;
            var lines = new List<string>();
            for (int i = history.Count - 1; i >= 0 && lines.Count < 7; i--)
            {
                var parts = WordWrap(WithoutTags(history[i]), 40);
                for (int j = parts.Count - 1; j >= 0 && lines.Count < 7; j--) lines.Insert(0, parts[j]);
            }
            worldText.text = string.Join("\n", lines);
            if (worldMascot != null) worldMascot.texture = Mascot(currentExpression);
        }

        static string WithoutTags(string s)
        {
            var sb = new System.Text.StringBuilder();
            bool inside = false;
            foreach (char c in s)
            {
                if (c == '<') { inside = true; continue; }
                if (c == '>' && inside) { inside = false; continue; }
                if (!inside) sb.Append(c);
            }
            return sb.ToString();
        }

        static List<string> WordWrap(string s, int width)
        {
            var l = new List<string>();
            var words = s.Split(' ');
            string current = "";
            foreach (var p in words)
            {
                if (current.Length + p.Length + 1 > width && current.Length > 0) { l.Add(current); current = p; }
                else current = current.Length == 0 ? p : current + " " + p;
            }
            if (current.Length > 0) l.Add(current);
            return l;
        }

        // =====================================================================
        // Terminal interface
        // =====================================================================
        void Build()
        {
            monoFont = UIKit.MenuFont();
            var font = UIKit.MenuFont();
            var root = UIKit.CreateCanvas("UI_AI_Terminal", 60, out uiRoot);
            fadeUI = UIKit.AddPanel(root, "Dim", new Color(0f, 0f, 0f, 0.7f)).gameObject;
            var frame = UIKit.AddPanel(root, "CRT_Frame", UIKit.Hex("b9ad9b"));
            UIKit.PlaceCenter(frame, 1060f, 640f);
            uiFrame = frame;
            var screenRt = UIKit.AddPanel(frame, "Screen", UIKit.Hex("05080a"));
            UIKit.PlaceAt(screenRt, 20f, 20f, 1020f, 600f);

            headerText = UIKit.AddText(screenRt, monoFont, "", 16, UIKit.Hex("3f6b47"), TextAnchor.MiddleLeft);
            UIKit.PlaceAt(headerText.rectTransform, 16f, 4f, 990f, 24f);

            scroll = UIKit.AddScroll(screenRt, new Color(0f, 0f, 0f, 0f), out content, 6);
            UIKit.PlaceAt((RectTransform)scroll.transform, 8f, 30f, 656f, 504f);

            field = UIKit.AddField(screenRt, monoFont, "> fale com ela (Enter envia)", false, 19, UIKit.Hex("0a120c"), UIKit.Hex("dfe6ea"), UIKit.Hex("3f6b47"), UIKit.Hex("7fe08a"));
            UIKit.PlaceAt((RectTransform)field.transform, 16f, 544f, 640f, 42f);
            field.onEndEdit.AddListener(_ => { if (UIKit.EnterPressed()) Say(); });

            var mascotFrame = UIKit.AddPanel(screenRt, "Mascot_Frame", UIKit.Hex("0a120c"));
            UIKit.PlaceAt(mascotFrame, 726f, 30f, 224f, 224f);
            uiMascot = UIKit.AddPicture(mascotFrame, "Mascot", null);
            uiStatus = UIKit.AddText(screenRt, monoFont, "", 19, UIKit.Hex("7fe08a"), TextAnchor.UpperCenter);
            UIKit.PlaceAt(uiStatus.rectTransform, 672f, 260f, 332f, 44f);
            var notice = UIKit.AddText(screenRt, font, "mascote provisório", 11, UIKit.Hex("3f6b47"), TextAnchor.UpperRight);
            UIKit.PlaceAt(notice.rectTransform, 726f, 30f, 220f, 16f);

            var go = new GameObject("Actions", typeof(RectTransform));
            actionArea = (RectTransform)go.transform;
            actionArea.SetParent(screenRt, false);
            UIKit.PlaceAt(actionArea, 672f, 312f, 332f, 276f);

            // Code to be transcribed (plain text: cannot be selected or copied)
            var pc = UIKit.AddPanel(screenRt, "Code", UIKit.Hex("08100a"));
            UIKit.PlaceAt(pc, 8f, 30f, 656f, 504f);
            codeTitle = UIKit.AddText(pc, monoFont, "", 17, UIKit.Hex("e8d44a"), TextAnchor.MiddleLeft);
            UIKit.PlaceAt(codeTitle.rectTransform, 12f, 6f, 520f, 24f);
            codeText = UIKit.AddText(pc, monoFont, "", 18, UIKit.Hex("b8f5c0"), TextAnchor.UpperLeft);
            codeText.supportRichText = false;
            codeText.horizontalOverflow = HorizontalWrapMode.Wrap; // a long line wraps instead of running over the buttons
            UIKit.PlaceAt(codeText.rectTransform, 12f, 36f, 632f, 430f);
            var hint = UIKit.AddText(pc, font, "Não dá para copiar e colar: o PC dela não tem rede nem pendrive. Digite no notebook.", 12, UIKit.Hex("3f6b47"), TextAnchor.MiddleLeft);
            UIKit.PlaceAt(hint.rectTransform, 12f, 470f, 500f, 28f);
            var close = UIKit.AddButton(pc, font, "Fechar código", () => codePanel.SetActive(false), UIKit.Hex("1d3a24"), UIKit.Hex("dfe6ea"), 14);
            UIKit.PlaceAt((RectTransform)close.transform, 524f, 4f, 124f, 28f);
            codePanel = pc.gameObject;
            codePanel.SetActive(false);

            // Dark screen (at the desk, with the PC off)
            var pd = UIKit.AddPanel(screenRt, "Turned_Off", UIKit.Hex("020303"));
            var offText = UIKit.AddText(pd, monoFont, "PC velho  ·  desligado\n\n(a IA está aí dentro, sem rede)", 21, UIKit.Hex("3f6b47"), TextAnchor.MiddleCenter);
            UIKit.PlaceAt(offText.rectTransform, 0f, 180f, 1020f, 120f);
            var turnOn = UIKit.AddButton(pd, monoFont, Loc.T("House/action.turn_on"), TurnOnFromDesk, UIKit.Hex("1d3a24"), UIKit.Hex("b8f5c0"), 21);
            UIKit.PlaceAt((RectTransform)turnOn.transform, 380f, 330f, 260f, 52f);
            offPanel = pd.gameObject;
            offPanel.SetActive(false);

            RefreshStatus();
        }

        void ActionButton(string label, UnityEngine.Events.UnityAction action, int position, Color color)
        {
            var b = UIKit.AddButton(actionArea, monoFont, label, action, color, UIKit.Hex("b8f5c0"), 17);
            UIKit.PlaceAt((RectTransform)b.transform, 0f, position * 48f, 332f, 42f);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
        }
    }
}
