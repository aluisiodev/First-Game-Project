using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AIBox
{
    public enum EndingType { AIContained, AIConnected, Fired, Reported, ProPlayer, Breakdown }

    /// <summary>State of a ticket in this playthrough.</summary>
    public class TicketState
    {
        public TicketDefinition definition;
        public string code;
        /// <summary>Open, Approved or Postponed (moved to the next sprint: no longer counts).</summary>
        public string status = "Aberto";
        public bool unlocked;
        public int aiRequests;
        /// <summary>Last code that passed every test (only this one can be sent for review).</summary>
        public string testedCode;
        public bool Pending => unlocked && status == "Aberto";
    }

    public class ScheduledEvent
    {
        public int day;
        public float minute;
        public Action action;
        public bool done;
        public ScheduledEvent(int day, float minute, Action action) { this.day = day; this.minute = minute; this.action = action; }
    }

    /// <summary>
    /// Heart of the prototype: clock, the 3 days of the sprint, needs (hunger, tiredness, paranoia),
    /// warnings, what the AI has already achieved, scheduled events, endings and the HUD.
    /// </summary>
    public class GameState : MonoBehaviour
    {
        [Header("References (filled in by the builder)")]
        public FirstPersonController player;
        public DayNightCycle cycle;
        public PixelEffect effect;
        public InteractiveTV tv;
        public WorkNotebook notebook;
        public LumeComputer lumeComputer;
        public Printer3D printer;
        public TextScreen textScreen;
        public MainMenu menu;
        public VideoGame videoGame;
        public Transform wakePoint;
        [Tooltip("Lights that go out in the power outage.")]
        public Light[] houseLights;
        public Renderer[] routerLeds;
        public Renderer webcamLed;

        [Header("Pace")]
        [Tooltip("Game minutes per real second. 0.2 = 1 game hour every 5 real minutes.")]
        public float minutesPerSecond = 0.2f;
        [Tooltip("Without sleep, the body shuts down between 6 and 7 am (drawn each day).")]
        public float passOutMin = 30 * 60, passOutMax = 31 * 60;
        float passOutTime = 30 * 60 + 30;
        public bool skipOpening;

        [Header("State")]
        public int day = 1;
        [Tooltip("Minutes since that day's midnight (goes past 1440 late at night).")]
        public float minutes = 480f;
        [Range(0, 100)] public float hunger = 25f, tiredness = 10f, paranoia = 12f;
        public int warnings;
        public int medicineToday, coffeesToday;
        [Tooltip("Cigarettes in the pack: a single one for the whole week (not refilled from one day to the next).")]
        public int cigarettes = 8;
        [HideInInspector] public float lastCigarette = -9999f;
        public bool callDone, callMissed, callInProgress;
        public bool aiEverTurnedOn, webcamConnected, printerUnlocked, cableConnected, plugPulled;
        public bool keziaKnows, federicoKnows, reported;
        [Tooltip("How many tickets the bosses have already taken out of the sprint (works 2 times, then they refuse).")]
        public int postponements;
        public int aiMentionsInChat;
        public bool aiHurt;
        public bool climaxActive, climaxResolved;
        public bool gameOver, started;
        public int aiHelpRequests;
        [Tooltip("Off = tickets are puzzles. On = programming tasks. Chosen in the menu.")]
        public bool devMode;
        public int videoGameVictories, videoGameMatches, passOuts;
        public bool foodOnTheWay, orderedFoodToday;
        /// <summary>Wins on the game console to reach the top of the ranking (e-sports ending).</summary>
        public const int VictoriesToGoPro = 8;

        public readonly List<TicketState> tickets = new List<TicketState>();
        public readonly HashSet<string> leakedTickets = new HashSet<string>();
        readonly List<ScheduledEvent> events = new List<ScheduledEvent>();
        readonly Queue<(string text, float duration)> thoughtQueue = new Queue<(string, float)>();
        string currentThought;
        float thoughtUntil;
        float nextWhisper, nextVisualGlitch;
        readonly Dictionary<string, float> noticesGiven = new Dictionary<string, float>();
        GUIStyle clockStyle, statusStyle, thoughtStyle;
        Color[] routerLedColors;
        float flashUntil;

        public string CurrentThought => currentThought;
        public int Leaks => leakedTickets.Count;
        public int AIAccess => Mathf.Min(4, (webcamConnected ? 1 : 0) + (printerUnlocked ? 1 : 0) + Leaks * 2);
        public bool AIConnected => cableConnected || Leaks >= 2;
        public bool Locked => !started || gameOver || (textScreen != null && textScreen.IsOpen);
        public bool TimeStopped => Locked || callInProgress || (videoGame != null && videoGame.Playing);
        public bool LateNight => minutes >= 24 * 60;
        public bool Night => (minutes % (24 * 60)) >= 19 * 60 || (minutes % (24 * 60)) < 6 * 60;
        /// <summary>When the body shuts down if the player stays up all night (minutes since that day's midnight, between 6 and 7 am of the next day).</summary>
        public float PassOutTime => passOutTime;
        public string Clock => $"{((int)(minutes / 60f)) % 24:00}:{((int)minutes) % 60:00}";

        // ==================================================================== start
        void PrepareTickets()
        {
            tickets.Clear();
            foreach (var d in devMode ? TicketScript.All() : PuzzleScript.All())
                tickets.Add(new TicketState { definition = d, code = d.starterCode });
        }

        void Start()
        {

            if (routerLeds != null)
            {
                routerLedColors = new Color[routerLeds.Length];
                for (int i = 0; i < routerLeds.Length; i++)
                    if (routerLeds[i] != null) routerLedColors[i] = routerLeds[i].material.color;
            }
            if (webcamLed != null) webcamLed.enabled = false;

            if (skipOpening)
            {
                PrepareTickets();
                started = true;
                StartDay(1);
                return;
            }
            if (menu != null) menu.Show(BeginMatch);
            else BeginMatch(devMode);
        }

        /// <summary>Called by the menu (or by the automated test).</summary>
        public void BeginMatch(bool dev)
        {
            devMode = dev;
            PrepareTickets();
            if (menu != null) menu.ApplyCursor();
            textScreen.Show(null, DayScript.Opening(this), () =>
            {
                started = true;
                StartDay(1);
            });
        }

        public void StartDay(int d, float wakeUpAt = 8 * 60)
        {
            day = d;
            minutes = wakeUpAt;
            passOutTime = UnityEngine.Random.Range(passOutMin, passOutMax);
            medicineToday = 0;
            coffeesToday = 0;
            orderedFoodToday = false;
            foodOnTheWay = false;
            callDone = false;
            callMissed = false;
            callInProgress = false;
            aiHurt = false;
            thoughtQueue.Clear();
            currentThought = null;
            thoughtUntil = 0f;

            foreach (var c in tickets)
                if (c.definition.day == d) c.unlocked = true;

            if (player != null && wakePoint != null) player.Teleport(wakePoint);
            if (tv != null) tv.SetDay(d);
            if (notebook != null) notebook.NewDay(d);
            if (lumeComputer != null) lumeComputer.NewDay(d);
            if (printer != null) printer.NewDay(d);

            events.Clear();
            events.AddRange(DayScript.Events(this, d));
            RefreshLight(true);
            nextWhisper = Time.time + 60f;

            if (videoGame != null) videoGame.NewDay(d);

            if (wakeUpAt >= 10 * 60) Think(Loc.T("House/notice.missed_daily", Clock), 6f);
            else if (wakeUpAt > 9 * 60) Think(Loc.T("House/notice.late_daily", Clock), 5f);
            else Think(DayScript.WakeUpThought(this), 6f);
        }

        // ==================================================================== loop
        void Update()
        {
            var keyboard = Keyboard.current;
            if (!TimeStopped)
            {
                AdvanceTime(Time.deltaTime * minutesPerSecond, false);

                // Test keys
                if (keyboard != null && keyboard.f8Key.wasPressedThisFrame) { AdvanceTime(60f, false); Think(Loc.T("House/notice.test_hour"), 2f); }
                if (keyboard != null && keyboard.f9Key.wasPressedThisFrame) { Think(Loc.T("House/notice.test_day"), 2f); EndOfDay(false); }
            }

            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (!ev.done && ev.day == day && minutes >= ev.minute && !Locked)
                {
                    ev.done = true;
                    ev.action?.Invoke();
                }
            }

            RefreshParanoiaVisual();
            RefreshThoughts();
            RefreshLight(false);
        }

        bool nightApplied;
        void RefreshLight(bool force)
        {
            if (cycle == null) return;
            if (!force && nightApplied == Night) return;
            nightApplied = Night;
            cycle.night = Night;
            cycle.Apply();
        }

        /// <summary>Makes time pass. action = true when it is an action by the player (eating, coffee...).</summary>
        public void AdvanceTime(float min, bool action)
        {
            if (gameOver) return;
            float hours = min / 60f;
            minutes += min;
            hunger = Mathf.Clamp(hunger + hours * 6f, 0f, 100f);
            tiredness = Mathf.Clamp(tiredness + hours * (LateNight ? 7f : 4f), 0f, 100f);

            float rate = minutes < 19 * 60 ? 0.6f : (LateNight ? 7f : 1.6f);
            if (hunger >= 75f) rate += 2f;
            if (tiredness >= 75f) rate += 2.5f;
            if (webcamConnected) rate += 0.5f;
            if (AIAccess >= 2) rate += 1f;
            AddParanoia(hours * rate, false);

            if (hunger >= 70f) Notify("hunger", Loc.T("House/notice.hunger"), 120f);
            if (tiredness >= 70f) Notify("sleep", Loc.T("House/notice.sleep"), 120f);
            if (LateNight) Notify("late_night", Loc.T("House/notice.late_night"), 9999f);

            if (minutes >= passOutTime - 30f && minutes < passOutTime) Notify("dawn", Loc.T("House/notice.dawn"), 9999f);
            if (minutes >= passOutTime || tiredness >= 100f) PassOut(Loc.T("House/notice.passed_out"));
        }

        public void AddParanoia(float amount, bool notify = true)
        {
            float before = paranoia;
            paranoia = Mathf.Clamp(paranoia + amount, 0f, 100f);
            if (before < 50f && paranoia >= 50f) Think(Loc.T("House/notice.paranoia_50"), 5f);
            if (before < 80f && paranoia >= 80f) Think(Loc.T("House/notice.paranoia_80"), 5f);
            if (paranoia >= 100f && !gameOver && started && !Locked) PassOut(Loc.T("House/notice.panic"));
        }

        void Notify(string key, string text, float gameMinutesInterval)
        {
            if (noticesGiven.TryGetValue(key, out float when) && minutes < when) return;
            noticesGiven[key] = minutes + gameMinutesInterval;
            Think(text, 4.5f);
        }

        // ==================================================================== thoughts (caption)
        public void Think(string text, float duration = 4f)
        {
            if (string.IsNullOrEmpty(text)) return;
            // Short queue: a thought that is too old makes no sense (e.g. "it's past midnight" on the next day).
            while (thoughtQueue.Count >= 3) thoughtQueue.Dequeue();
            thoughtQueue.Enqueue((text, duration));
        }

        void RefreshThoughts()
        {
            if (Time.time < thoughtUntil) return;
            currentThought = null;
            if (thoughtQueue.Count == 0) return;
            var p = thoughtQueue.Dequeue();
            currentThought = p.text;
            thoughtUntil = Time.time + p.duration;
        }

        // ==================================================================== paranoia on screen
        void RefreshParanoiaVisual()
        {
            if (effect == null) return;
            float target = Mathf.InverseLerp(35f, 100f, paranoia);
            effect.paranoia = Mathf.MoveTowards(effect.paranoia, target, Time.deltaTime * 0.2f);
            if (!gameOver) effect.infection = Time.time < flashUntil ? 1f : Mathf.MoveTowards(effect.infection, 0f, Time.deltaTime * 3f);

            if (Locked || callInProgress) return;
            if (paranoia >= 60f && Time.time >= nextWhisper)
            {
                nextWhisper = Time.time + UnityEngine.Random.Range(35f, 80f);
                Think(DayScript.Whisper(this), 3.5f);
            }
            if (paranoia >= 80f && Time.time >= nextVisualGlitch)
            {
                nextVisualGlitch = Time.time + UnityEngine.Random.Range(20f, 45f);
                Flash(0.18f);
                if (tv != null && UnityEngine.Random.value < 0.35f) tv.TurnOnByItself(true);
            }
        }

        /// <summary>Flashes the image in the "Infected signal" palette.</summary>
        public void Flash(float seconds) => flashUntil = Time.time + seconds;

        // ==================================================================== work
        public List<TicketState> AvailableTickets()
        {
            var list = new List<TicketState>();
            foreach (var c in tickets) if (c.unlocked) list.Add(c);
            return list;
        }

        public int PendingTickets()
        {
            int n = 0;
            foreach (var c in tickets) if (c.Pending) n++;
            return n;
        }

        public void PostponeTicket(string id)
        {
            foreach (var c in tickets)
            {
                if (c.definition.id != id || c.status != "Aberto") continue;
                c.status = "Adiado";
                postponements++;
                if (notebook != null) notebook.RefreshTickets();
                return;
            }
        }

        public int TodayQuota()
        {
            int n = 0;
            foreach (var c in tickets) if (c.definition.day == day && c.status != "Adiado") n++;
            return n;
        }

        public int DeliveredToday()
        {
            int n = 0;
            foreach (var c in tickets) if (c.definition.day == day && c.status == "Aprovado") n++;
            return n;
        }

        public void Warn(string reason)
        {
            warnings++;
            Think(Loc.T("House/notice.warning", warnings, reason), 6f);
            if (warnings >= 3) StartCoroutine(After(3f, () => End(EndingType.Fired)));
        }

        /// <summary>The code ran on the notebook (online) and talked to an address outside the company.</summary>
        public void RegisterLeak(string ticketId, string url)
        {
            if (!leakedTickets.Add(ticketId)) return;
            AddParanoia(6f);
            StartCoroutine(BlinkRouter(25f));
            if (lumeComputer != null) lumeComputer.RefreshVisual();
            if (Leaks >= 2)
            {
                StartCoroutine(EscapeSequence());
                return;
            }
            StartCoroutine(After(25f, () =>
            {
                if (notebook != null)
                    notebook.AddMessage("Rogério (gestor de TI)",
                        "Pessoal, o firewall acusou uma conexão de um notebook da equipe para " + Address(url) +
                        ". Não é endereço nosso. Quem rodou o quê? Vou olhar os logs amanhã.", "c8402e");
                AddParanoia(15f);
                Think(devMode ? "10.66.0.7... aquele código veio dela." : "10.66.0.7... aquela linha veio da resposta dela.", 5f);
            }));
        }

        static string Address(string url)
        {
            var u = url.Replace("http://", "").Replace("https://", "");
            int bar = u.IndexOf('/');
            return bar > 0 ? u.Substring(0, bar) : u;
        }

        IEnumerator BlinkRouter(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                bool red = Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
                for (int i = 0; routerLeds != null && i < routerLeds.Length; i++)
                    if (routerLeds[i] != null) routerLeds[i].material.color = red ? new Color(1f, 0.15f, 0.1f) : routerLedColors[i];
                yield return null;
            }
            for (int i = 0; routerLeds != null && i < routerLeds.Length; i++)
                if (routerLeds[i] != null) routerLeds[i].material.color = routerLedColors[i];
        }

        public void ConnectWebcam()
        {
            webcamConnected = true;
            if (webcamLed != null) webcamLed.enabled = true;
            if (lumeComputer != null) lumeComputer.RefreshVisual();
        }

        public void UnlockPrinter()
        {
            printerUnlocked = true;
            if (printer != null) printer.BeginPrint("hand");
            if (lumeComputer != null) lumeComputer.RefreshVisual();
        }

        // ==================================================================== special events
        public void PowerOutage(float seconds) => StartCoroutine(Blackout(seconds));

        IEnumerator Blackout(float seconds)
        {
            if (player != null && player.InFocus && player.Focused != lumeComputer && !(player.Focused is WorkDesk)) player.LeaveFocus();
            var states = new bool[houseLights != null ? houseLights.Length : 0];
            for (int i = 0; i < states.Length; i++)
                if (houseLights[i] != null) { states[i] = houseLights[i].enabled; houseLights[i].enabled = false; }
            var ambient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = ambient * 0.25f;
            if (tv != null) tv.TurnOff();
            if (notebook != null) notebook.ScreenIsDark(true);
            AddParanoia(8f);
            Think(Loc.T("House/notice.power_out"), 3f);
            if (lumeComputer != null && lumeComputer.IsOn) lumeComputer.ScreenMessage("EU TENHO BATERIA.\nVOCÊ NÃO.", seconds + 2f);
            yield return new WaitForSeconds(seconds);
            for (int i = 0; i < states.Length; i++) if (houseLights[i] != null) houseLights[i].enabled = states[i];
            RenderSettings.ambientLight = ambient;
            if (notebook != null) notebook.ScreenIsDark(false);
            RefreshLight(true);
            if (lumeComputer != null && lumeComputer.IsOn) Think(Loc.T("House/notice.backup_battery"), 5f);
        }

        public void StartClimax(bool forced)
        {
            if (climaxResolved || gameOver) return;
            if (!climaxActive)
            {
                climaxActive = true;
                AddParanoia(10f);
                if (lumeComputer != null) lumeComputer.BeginClimax();
                Think("O monitor dela acendeu sozinho. Vermelho.", 5f);
            }
            if (forced && lumeComputer != null && player != null) lumeComputer.OpenNow(player);
        }

        /// <summary>0 = connect the cable, 1 = pull the plug, 2 = refuse and sleep.</summary>
        public void ResolveClimax(int choice)
        {
            climaxResolved = true;
            climaxActive = false;
            if (choice == 0)
            {
                cableConnected = true;
                if (player != null && player.InFocus) player.LeaveFocus();
                StartCoroutine(EscapeSequence());
            }
            else if (choice == 1)
            {
                plugPulled = true;
                if (lumeComputer != null) lumeComputer.TurnOff(true);
                if (player != null && player.InFocus) player.LeaveFocus();
                Think("Silêncio. Só o barulho da geladeira.", 5f);
                StartCoroutine(After(6f, () => EndOfDay(false)));
            }
            else
            {
                Think("Vou dormir. Agora. Ela que espere.", 4f);
            }
        }

        IEnumerator EscapeSequence()
        {
            if (gameOver) yield break;
            if (player != null && player.InFocus) player.LeaveFocus();
            if (tv != null) tv.TurnOnByItself(true);
            StartCoroutine(BlinkRouter(12f));
            Think("As luzes do roteador... todas vermelhas.", 4f);
            float t = 0f;
            while (t < 5f)
            {
                t += Time.deltaTime;
                if (effect != null) effect.infection = Mathf.Clamp01(t / 4f) * (0.6f + 0.4f * Mathf.Repeat(Time.time * 7f, 1f));
                yield return null;
            }
            End(EndingType.AIConnected);
        }

        /// <summary>Food delivery from the browser: arrives in 40 game minutes.</summary>
        public void OrderFood(string onArrive, float hungerRelief)
        {
            if (orderedFoodToday) return;
            orderedFoodToday = true;
            foodOnTheWay = true;
            Think(Loc.T("House/notice.order_placed"), 3f);
            events.Add(new ScheduledEvent(day, minutes + 40f, () =>
            {
                foodOnTheWay = false;
                hunger = Mathf.Clamp(hunger - hungerRelief, 0f, 100f);
                Think(onArrive, 5f);
            }));
        }

        // ==================================================================== sleep / end of the day
        public void Sleep()
        {
            if (gameOver) return;
            if (day == 3 && !climaxResolved)
            {
                StartClimax(true);
                return;
            }
            EndOfDay(false);
        }

        public void PassOut(string reason)
        {
            if (gameOver || Locked) return;
            if (day == 3 && !climaxResolved)
            {
                // On the last night, she does not let you pass out without talking.
                minutes = Mathf.Min(minutes, passOutTime - 10f);
                tiredness = Mathf.Min(tiredness, 95f);
                paranoia = Mathf.Min(paranoia, 95f);
                StartClimax(true);
                return;
            }
            Think(reason, 4f);
            EndOfDay(true);
        }

        public void EndOfDay(bool passedOut)
        {
            if (gameOver || Locked) return;
            if (player != null && player.InFocus) player.LeaveFocus();

            if (AIConnected) { End(EndingType.AIConnected); return; }

            if (passedOut) passOuts++;

            if (day >= 3)
            {
                int pendingLines = PendingTickets();
                for (int i = 0; i < pendingLines; i++) warnings++;
                End(FridayEnding());
                return;
            }

            // Staying up late has a price the next day: wakes up late, misses the daily (warning) and the head gets worse.
            bool late = minutes >= 25 * 60;
            float wakeUp = passedOut ? 10 * 60 + 40 : late ? 9 * 60 + 40 : 8 * 60;
            var lines = DayScript.Interlude(this, day, passedOut, late);
            tiredness = passedOut ? 45f : late ? 30f : 12f;
            paranoia = Mathf.Clamp(paranoia + (passedOut ? 12f : late ? 4f : -12f), 0f, 100f);
            hunger = Mathf.Clamp(hunger + 15f, 0f, 100f);
            int next = day + 1;
            textScreen.Show(DayScript.DayName(next), lines, () => StartDay(next, wakeUp));
        }

        /// <summary>Which ending Friday gives, if the AI did not get out of the box.</summary>
        public EndingType FridayEnding()
        {
            if (warnings >= 3) return EndingType.Fired;
            if (passOuts >= 2 || paranoia >= 90f) return EndingType.Breakdown;
            if (videoGameVictories >= VictoriesToGoPro) return EndingType.ProPlayer;
            return EndingType.AIContained;
        }

        public void End(EndingType type)
        {
            if (gameOver) return;
            if (player != null && player.InFocus) player.LeaveFocus();
            gameOver = true;
            var (title, lines) = DayScript.Epilogue(this, type);
            bool infected = type == EndingType.AIConnected;
            if (effect != null) effect.infection = infected ? 1f : 0f;
            Color background = infected ? new Color(0.11f, 0.02f, 0.06f) : Color.black;
            textScreen.Show(null, lines, () =>
            {
                textScreen.ShowWithButtons(title, new[] { DayScript.MatchSummary(this) }, background,
                    (Loc.T("House/hud.play_again"), () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)),
                    (Loc.T("House/hud.quit"), Exit));
            }, background);
        }

        static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }

        // ==================================================================== HUD
        void OnGUI()
        {
            if (!started || gameOver || (textScreen != null && textScreen.IsOpen)) return;
            if (clockStyle == null)
            {
                clockStyle = new GUIStyle(GUI.skin.label) { font = UIKit.TextFont(), fontSize = 18, fontStyle = FontStyle.Bold };
                clockStyle.normal.textColor = new Color(0.87f, 0.83f, 0.75f, 0.95f);
                statusStyle = new GUIStyle(GUI.skin.label) { font = UIKit.TextFont(), fontSize = 13 };
                statusStyle.normal.textColor = new Color(0.8f, 0.78f, 0.72f, 0.75f);
                thoughtStyle = new GUIStyle(GUI.skin.label) { font = UIKit.TextFont(), fontSize = 17, fontStyle = FontStyle.Italic, wordWrap = true };
                thoughtStyle.normal.textColor = new Color(1f, 0.95f, 0.85f, 0.95f);
            }
            float scale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.Label(new Rect(14f, 8f, 400f, 26f), DayScript.ShortDayName(day) + "  ·  " + Clock, clockStyle);
            GUI.Label(new Rect(14f, 32f, 600f, 20f),
                Loc.T("House/hud.hunger") + ": " + Level(hunger, "House/hud.hunger.0", "House/hud.hunger.1", "House/hud.hunger.2") +
                "   ·   " + Loc.T("House/hud.sleep") + ": " + Level(tiredness, "House/hud.sleep.0", "House/hud.sleep.1", "House/hud.sleep.2") +
                "   ·   " + Loc.T("House/hud.head") + ": " + Level(paranoia, "House/hud.head.0", "House/hud.head.1", "House/hud.head.2") +
                "   ·   " + Loc.T("House/hud.warnings") + ": " + warnings + "/3", statusStyle);

            if (!string.IsNullOrEmpty(currentThought))
            {
                // On a screen (notebook, terminal), the thought goes to the top, outside the app window.
                bool onScreen = player != null && player.Focused != null && player.Focused.UsesKeyboard;
                float width = Screen.width / scale;
                Rect box = onScreen ? new Rect(width - 720f, 4f, 710f, 44f) : new Rect(10f, 58f, 560f, 52f);
                // The two languages have different lengths: the box grows when the text needs one more line.
                box.height = Mathf.Max(box.height, thoughtStyle.CalcHeight(new GUIContent(currentThought), box.width - 14f) + 6f);
                GUI.color = new Color(0f, 0f, 0f, onScreen ? 0.75f : 0.45f);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(box.x + 8f, box.y + 3f, box.width - 14f, box.height - 4f), currentThought, thoughtStyle);
            }
        }

        /// <summary>Text of the level of a need. Receives the keys and only fetches the one that will be shown.</summary>
        static string Level(float v, string lowKey, string mediumKey, string highKey) => Loc.T(v < 45f ? lowKey : v < 75f ? mediumKey : highKey);
    }
}
