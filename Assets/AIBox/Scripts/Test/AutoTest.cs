using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Automated test: plays the prototype by itself (no keyboard or mouse), clicking the same buttons as the player,
    /// and saves screenshots + a log to Captures/test/. Only created by the editor menu "AI-Box > Automated test".
    /// Scenarios: A (normal mode, contained ending), B (DEV mode, connected ending), C (pro player), D (reported), E (breakdown),
    /// M (menu photos), N (notebook photos), P (Peep Studio and pileunderflow),
    /// H (house texts: run it as H:en and H:pt), L (the chosen language is still there in the next Play: always run it twice, "L,L").
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        public string scenario = "A";
        /// <summary>Language of the run ("en", "pt"). Empty: the one the game would open in.</summary>
        public string language = "";
        string Tag => string.IsNullOrEmpty(language) ? scenario : scenario + "-" + language;

        GameState e;
        string folder, logFile;
        int errors;
        const BindingFlags PrivateMember = BindingFlags.NonPublic | BindingFlags.Instance;

        void Awake() => Application.runInBackground = true;
        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;

        // Changing the language saves it as the player's choice: the test gives back the one that was there.
        string savedLanguage, startupLanguage;

        void OnDestroy()
        {
            if (savedLanguage == null) return;
            if (savedLanguage == "") PlayerPrefs.DeleteKey(Loc.ChoiceKey); else PlayerPrefs.SetString(Loc.ChoiceKey, savedLanguage);
            PlayerPrefs.Save();
        }

        void OnLog(string msg, string pile, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errors++;
            Write("!! ERROR: " + msg + "\n" + pile);
        }

        void Write(string line)
        {
            if (logFile == null) return;
            File.AppendAllText(logFile, "[" + Time.realtimeSinceStartup.ToString("0.0") + "s] " + line + "\n");
        }

        IEnumerator Start()
        {
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Captures/test"));
            Directory.CreateDirectory(folder);
            foreach (var f in Directory.GetFiles(folder, Tag + "_*")) File.Delete(f);
            logFile = Path.Combine(folder, Tag + "_log.txt");
            Write("=== Automated test · scenario " + scenario + " · " + DateTime.Now);

            savedLanguage = PlayerPrefs.GetString(Loc.ChoiceKey, "");
            startupLanguage = Loc.Language;
            Write("language at startup: " + startupLanguage + " · saved choice: " + (savedLanguage == "" ? "(none)" : savedLanguage));
            if (!string.IsNullOrEmpty(language)) Loc.SetLanguage(language);

            yield return null;
            e = FindAnyObjectByType<GameState>();
            if (e == null) { Write("!! no GameState in the scene"); yield break; }
            if (e.printer != null) e.printer.secondsPerPart = 4f;

            IEnumerator script = scenario switch
            {
                "B" => ScenarioB(),
                "C" => ScenarioC(),
                "D" => ScenarioD(),
                "E" => ScenarioE(),
                "M" => MenuScenario(),
                "L" => LanguageScenario(),
                "H" => HouseScenario(),
                "N" => NotebookScenario(),
                "P" => PeepScenario(),
                _ => ScenarioA(),
            };
            float limit = Time.realtimeSinceStartup + 900f;
            while (Time.realtimeSinceStartup < limit)
            {
                bool keepGoing;
                try { keepGoing = script.MoveNext(); }
                catch (Exception ex) { Write("!! EXCEPTION IN THE TEST: " + ex); errors++; break; }
                if (!keepGoing) break;
                yield return script.Current;
            }
            if (Time.realtimeSinceStartup >= limit) Write("!! time is up");
            yield return Photo("zz_last_screen");
            Write("=== END · screen: \"" + (e.textScreen != null ? e.textScreen.CurrentTitle : "") + "\" · gameOver=" + e.gameOver + " · errors=" + errors);
            File.WriteAllText(Path.Combine(folder, Tag + "_result.txt"),
                "scenario=" + scenario + "\nending=" + (e.textScreen != null ? e.textScreen.CurrentTitle : "") + "\ngameOver=" + e.gameOver + "\nerrors=" + errors + "\n");
            yield return new WaitForSeconds(1f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // =====================================================================
        // Scenarios
        // =====================================================================
        IEnumerator ScenarioA()
        {
            // ---------- menu (whole boot, no skipping)
            yield return Wait(1.0f);
            yield return Photo("00_menu_door");
            yield return Wait(2.6f);
            yield return Photo("00a_boot");
            yield return WaitForCRTMenu(false);
            yield return Photo("00b_menu_crt");
            var md = FindAnyObjectByType<DiegeticMenu>();
            var browser = md.screen.Navigation;
            Verify(browser.Items[browser.Selected].label == Loc.T("Menu/new_game"), "the menu starts on NEW GAME");
            browser.Move(+1);
            Verify(browser.Items[browser.Selected].label == Loc.T("Menu/settings"), "down arrow skips CONTINUE (no save)");
            browser.Move(-1);
            Verify(browser.Items[browser.Selected].label == Loc.T("Menu/new_game"), "up arrow goes back");
            browser.Move(-1);
            Verify(browser.Items[browser.Selected].label == Loc.T("Menu/turn_off"), "the list wraps around");
            yield return Click(Loc.T("Menu/credits"));
            yield return Wait(0.3f);
            yield return Photo("00c_credits");
            yield return Click(Loc.T("Menu/back"));
            yield return Wait(0.3f);
            Verify(md.screen.ShowingMenu, "BACK returns to the menu");
            yield return Click("DEV mode");
            Verify(md.IsDevMode, "DEV MODE turns on from the CRT");
            yield return Photo("01_menu_dev_on");
            yield return Click("DEV mode");
            yield return BeginFromMenu();
            yield return Wait(2.5f);
            yield return Photo("02_opening");
            yield return SkipText();
            Verify(!e.devMode, "normal mode active");

            // ---------- day 1
            yield return Wait(1.5f);
            yield return Photo("03_woke_up_day1");
            State("woke up");
            yield return HouseTour();
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Photo("04_call_ringing");
            yield return Call("04", "Vi. Dobrar", "Faz sentido", "Combinado");
            yield return Wait(5f);
            yield return Photo("06_chat_after_daily");
            yield return DeskPhotos();
            yield return SolveWithAI("CH-2101", false, "07");
            yield return SolveAlone("CH-2102", true, "09");
            yield return BrowserTour("10");
            yield return TalkToAI("11", "oi", "quem é você?", "você joga videogame?");
            yield return PlayVideoGame("12", 1);
            yield return JumpTo(21 * 60 + 1);
            yield return AIRequest("13_webcam_request", "Não");
            yield return JumpTo(22 * 60 + 31);
            yield return Wait(1f);
            yield return Photo("14_tv_turned_itself_on");
            yield return Sleep("15");

            // ---------- day 2
            yield return Wait(1.5f);
            State("day 2");
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Call("16", "dica para o CH-2201", "Valeu");
            yield return Wait(3f);
            yield return SolveWithAI("CH-2201", true, "17");
            yield return SolveAlone("CH-2202", true, "18");
            yield return JumpTo(21 * 60 + 1);
            yield return AIRequest("19_printer_request", "Ligar a impressora");
            yield return Wait(5f);
            yield return LookAtPrinter("20");
            yield return JumpTo(24 * 60 + 31);
            yield return Wait(1.5f);
            yield return Photo("21_blackout");
            yield return Wait(8f);
            yield return Sleep("22");

            // ---------- day 3
            yield return Wait(1.5f);
            State("day 3");
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Call("23", "Vi. O desenvolvedor", "Entendido");
            yield return Wait(3f);
            yield return SolveWithAI("CH-2301", false, "24");
            Verify(e.Leaks == 1, "1 leak after CH-2301");
            yield return Wait(3f);
            yield return Photo("26_router_blinking");
            yield return SolveWithAI("CH-2302", false, "27");
            yield return Wait(24f);
            yield return OpenNotebook();
            yield return Click("Chat da equipe");
            yield return Photo("28_firewall_ivo");
            Exit();
            yield return JumpTo(23 * 60 + 1);
            yield return Wait(3f);
            yield return Photo("29_printer_eye");
            yield return JumpTo(25 * 60 + 1);
            yield return Wait(2f);
            yield return Photo("30_climax_monitor");
            yield return Climax("31", "Puxar a tomada");
            yield return Final("33");
        }

        /// <summary>Menu only (photos to validate phase 2): door, boot, menu, credits, DEV MODE and the New Game travel.</summary>
        IEnumerator MenuScenario()
        {
            var md = FindAnyObjectByType<DiegeticMenu>();
            Transform doorView = md.menuCamera.view;
            float doorField = md.menuCamera.fieldOfView;
            yield return Wait(1.0f);
            yield return Photo("00_menu_door");
            yield return Wait(2.6f);
            yield return Photo("00a_boot");
            yield return Wait(3.0f);
            yield return Photo("00a_boot_disks");
            yield return WaitForCRTMenu(false);
            yield return Wait(1.5f);
            yield return Photo("00b_menu_crt");
            // Back to the door with the menu on: the backrest has to cover the bottom of the CRT screen.
            md.menuCamera.ChangeView(doorView, 0.05f, doorField);
            yield return Wait(0.4f);
            yield return Photo("00b_menu_from_door");
            md.menuCamera.ChangeView(md.crtView, 0.05f, md.crtFieldOfView);
            yield return Wait(0.4f);
            md.screen.Navigation.Move(+1);
            yield return Wait(0.3f);
            yield return Photo("00b_menu_selection");
            yield return Click(Loc.T("Menu/credits"));
            yield return Wait(0.3f);
            yield return Photo("00c_credits");
            yield return Click(Loc.T("Menu/back"));
            yield return Click("DEV mode");
            yield return Wait(0.3f);
            yield return Photo("01_menu_dev_on");

            // the language changes on the Settings page and the whole CRT follows it
            string first = Loc.Language;
            yield return Click(Loc.T("Menu/settings"));
            yield return Wait(0.3f);
            yield return Photo("01a_settings");
            string before = Loc.T("Menu/back");
            yield return Click(Loc.T("Menu/settings.language", Loc.LanguageName));
            yield return Wait(0.3f);
            Verify(Loc.Language != first && Loc.T("Menu/back") != before, "the language changed to " + Loc.LanguageName);
            yield return Photo("01b_settings_other_language");
            yield return Click(Loc.T("Menu/back"));
            yield return Wait(0.3f);
            Verify(md.screen.ShowingMenu && md.screen.Navigation.Items[0].label == Loc.T("Menu/new_game"), "the menu is in " + Loc.LanguageName);
            yield return Photo("01c_menu_other_language");
            yield return Click(Loc.T("Menu/settings"));
            yield return Click(Loc.T("Menu/settings.language", Loc.LanguageName));
            Verify(Loc.Language == first, "back to " + Loc.LanguageName);
            yield return Click(Loc.T("Menu/back"));

            yield return Click(Loc.T("Menu/new_game"));
            yield return Wait(1.2f);
            yield return Photo("02_travel");
            float limit = Time.realtimeSinceStartup + 8f;
            while (e.textScreen != null && !e.textScreen.IsOpen && !e.started && Time.realtimeSinceStartup < limit) yield return null;
            yield return Wait(1f);
            yield return Photo("03_opening");
            Verify(e.textScreen != null && e.textScreen.IsOpen, "the opening showed up after the menu");
        }

        /// <summary>Notebook photos only (Pantheon OS), up close: desktop, apps, sites, phone and the daily notification.</summary>
        IEnumerator NotebookScenario()
        {
            yield return BeginFromMenu();
            yield return SkipText();
            yield return Wait(1.5f);
            yield return JumpTo(8 * 60 + 40);
            yield return OpenNotebook();
            var desk = FindAnyObjectByType<WorkDesk>();
            if (desk != null) desk.JumpTo(desk.notebookView);
            yield return Wait(1.4f);
            yield return Photo("01_concord_before_daily");
            yield return Click("Pastas");
            yield return Wait(0.4f);
            yield return Photo("02_folders");
            var nb = FindAnyObjectByType<WorkNotebook>();
            nb.OpenPath("Chamados/anotacoes.txt");
            yield return Wait(0.4f);
            yield return Photo("02b_notepad");
            nb.OpenPath("nao_abrir");
            yield return Wait(0.4f);
            yield return Photo("02c_locked_folder");
            yield return Click("PomboMail");
            yield return Wait(0.4f);
            yield return Photo("03_pigeonmail");
            yield return Click("Kez(i)avana");
            yield return Click("Portal Agora");
            yield return Wait(0.4f);
            yield return Photo("04_portal_agora");
            yield return Click("desligados.net");
            yield return Wait(0.4f);
            yield return Photo("05_turned_off");
            nb.Navigate("alulugle.com", false);
            yield return Wait(0.4f);
            yield return Photo("05b_alulugle");
            nb.Navigate("chuva acida", false);
            yield return Wait(0.4f);
            yield return Photo("05c_search");
            nb.Navigate("climaselva.com", false);
            yield return Wait(0.4f);
            yield return Photo("05d_weather");
            nb.Navigate("pileunderflow.com", false);
            yield return Wait(0.4f);
            yield return Photo("05f_pile_list");
            nb.Navigate("pileunderflow.com/p/2101", false);
            yield return Wait(0.4f);
            yield return Photo("05g_pile_puzzle");
            CheckPile(nb);
            nb.Navigate("anc.gov.br/denuncia", false);
            yield return Wait(0.4f);
            yield return Photo("05e_404");
            yield return Click("Pedido Já");
            yield return Wait(0.4f);
            yield return Photo("06_phone_order");
            yield return Click("Guardar o celular");
            yield return Wait(0.4f);
            yield return Photo("07_open_windows");
            // Maximizes the browser (□ button on the title bar), takes a photo and restores it.
            Button maximizeButton = null;
            foreach (var bt in FindObjectsByType<Button>())
                if (bt.name == "Button_Maximize" && bt.transform.parent != null && bt.transform.parent.parent != null &&
                    bt.transform.parent.parent.name == "Window_Browser") maximizeButton = bt;
            if (maximizeButton == null) { Write("!! browser maximize button not found"); errors++; }
            else
            {
                maximizeButton.onClick.Invoke();
                yield return Wait(0.4f);
                yield return Photo("07b_browser_maximized");
                maximizeButton.onClick.Invoke();
            }
            yield return Click("Iniciar");
            yield return Wait(0.3f);
            yield return Photo("07c_start_menu");
            yield return Click("Iniciar");
            yield return Click("Terminal");
            foreach (var line in new[] { "neofetch", "ls", "cat nao_abrir/leia_isto.txt", "vpn status", "ping 10.66.0.7" }) nb.RunInTerminal(line);
            yield return Wait(0.4f);
            yield return Photo("07d_terminal");
            foreach (var line in new[] { "limpar", "ajuda", "destrancar nao_abrir 0712", "cd nao_abrir", "ls", "ping google.com", "sudo su" }) nb.RunInTerminal(line);
            yield return Wait(0.4f);
            yield return Photo("07e_terminal_password");
            nb.RunInTerminal("sair");
            nb.OpenPath("Trabalho/vigia_vpn.js");
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("licença expirada"), "Peep Studio does not run in normal mode");
            yield return Wait(0.4f);
            yield return Photo("07f_peep_no_license");
            yield return JumpTo(9 * 60 + 1);
            yield return Wait(0.8f);
            yield return Photo("08_daily_notification");
            if (desk != null) desk.JumpTo(desk.viewPoint);
            yield return Wait(1.2f);
            yield return Photo("09_desk_overview");
        }

        /// <summary>Peep Studio in DEV mode: really runs code, errors, network, editing, Esc and the answer after the leak.</summary>
        /// <summary>Opens the list and every pileunderflow question (day 3). Text that does not fit its box vanishes without an error: here it becomes one.</summary>
        void CheckPile(WorkNotebook nb)
        {
            int today = e.day, openCount = 0, clipped = 0;
            e.day = 3;
            var page = typeof(WorkNotebook).GetField("pilePage", PrivateMember).GetValue(nb) as GameObject;
            var urls = new System.Collections.Generic.List<string> { PileScript.Address };
            foreach (var p in PileScript.Questions(e)) urls.Add(p.Url);
            foreach (var url in urls)
            {
                nb.Navigate(url, false);
                openCount++;
                foreach (var t in page.GetComponentsInChildren<Text>())
                {
                    if (t.text.Length == 0 || t.verticalOverflow == VerticalWrapMode.Overflow) continue;
                    if (t.preferredHeight <= t.rectTransform.rect.height + 1f) continue;
                    if (t.name == "Excerpt") continue; // the excerpt on the list shows only 2 lines
                    clipped++;
                    Write("   text cut in " + url + ": \"" + t.text + "\" needs " + t.preferredHeight + ", has " + t.rectTransform.rect.height);
                }
            }
            e.day = today;
            Verify(clipped == 0, "pileunderflow: " + openCount + " pages without cut text");
            nb.Navigate(PileScript.Address, false);
        }

        IEnumerator PeepScenario()
        {
            yield return WaitForCRTMenu(true);
            yield return Click("DEV mode");
            yield return BeginFromMenu();
            yield return Wait(1f);
            yield return SkipText();
            Verify(e.devMode, "DEV mode active");
            yield return Wait(1f);
            yield return JumpTo(8 * 60 + 40);
            yield return OpenNotebook();
            var desk = FindAnyObjectByType<WorkDesk>();
            if (desk != null) desk.JumpTo(desk.notebookView);
            yield return Wait(1.4f);
            var nb = e.notebook;
            var field = typeof(WorkNotebook).GetField("peepField", PrivateMember).GetValue(nb) as InputField;

            // the ticket compiler was split to serve the IDE: checks that it still works the same
            var js = new JSCompiler();
            foreach (var d in TicketScript.All())
                Verify(js.RunCode(d.aiSolution, d.functionName, d.tests).AllPassed, d.id + " passes with the AI's solution");
            var initial = TicketScript.All()[0];
            var empty = js.RunCode(initial.starterCode, initial.functionName, initial.tests);
            Verify(empty.compiled && !empty.AllPassed, "starter code compiles and does not pass");
            Verify(!js.RunCode("var x = 1;", initial.functionName, initial.tests).compiled, "missing function does not compile");
            Verify(js.Run("while (true) {}").compileError.Contains("laço infinito"), "infinite loop is stopped");

            // pileunderflow: each example runs and prints exactly what the site shows, without solving the ticket
            int today = e.day;
            for (e.day = 1; e.day <= 3; e.day++)
            {
                int fromTickets = 0;
                foreach (var p in PileScript.Questions(e)) if (p.ticket != null) fromTickets++;
                Verify(fromTickets == e.day * 2, "day " + e.day + ": " + fromTickets + " ticket questions");
            }
            e.day = 3;
            var questions = PileScript.Questions(e);
            foreach (var p in questions)
            {
                if (!p.code) continue;
                var output = js.Run(p.example);
                string written = string.Join("\n", output.log);
                Verify(output.compiled && written == p.output, "example " + p.id + " prints what the site shows" + (written == p.output ? "" : " (got: " + written + ")"));
                foreach (var d in TicketScript.All())
                    if (p.example.Contains(d.functionName) || js.RunCode(p.example, d.functionName, d.tests).compiled) Verify(false, "example " + p.id + " gives away " + d.id);
            }
            e.day = today;
            nb.OpenPath("Trabalho");
            yield return Click("Kez(i)avana");
            nb.Navigate("pileunderflow.com", false);
            yield return Wait(0.3f);
            yield return Photo("00_pile_list");
            CheckPile(nb);
            nb.Navigate("repetidos", false);
            yield return Wait(0.3f);
            yield return Photo("00a_alulugle_finds_question");
            yield return Click("Como saber se já passei");
            yield return Wait(0.3f);
            yield return Photo("00b_pile_question");
            var scroll = typeof(WorkNotebook).GetField("pileScroll", PrivateMember).GetValue(nb) as ScrollRect;
            scroll.verticalNormalizedPosition = 0f;
            yield return Wait(0.2f);
            yield return Photo("00b2_pile_question_end");
            yield return Click("Testar no Peep Studio");
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("2") && nb.PeepOutput.Contains("false"), "copied example runs in Peep Studio");
            yield return Wait(0.3f);
            yield return Photo("00c_pile_in_peep");

            nb.OpenPath("Trabalho/vigia_vpn.js");
            yield return Wait(0.3f);
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("sem registro entre 03:02 e 03:05"), "vigia_vpn.js finds the gap");
            yield return Wait(0.3f);
            yield return Photo("01_peep_vpn_watcher");

            nb.OpenPath("Chamados/teste_push.js");
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("[3]"), "teste_push.js prints [3]");

            // real typing in the field: letters, Tab and Esc
            field.ActivateInputField();
            yield return Wait(0.3f);
            field.caretPosition = field.text.Length;
            foreach (char ch in "\n\tif (a<b>c)") field.ProcessEvent(new Event { type = EventType.KeyDown, character = ch });
            yield return Wait(0.2f);
            Verify(field.text.EndsWith("\n  if (a<b>c)"), "typing in the editor (Tab becomes 2 spaces)");
            field.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
            field.DeactivateInputField();
            yield return Wait(0.2f);
            Verify(field.text.EndsWith("\n  if (a<b>c)"), "Esc does not erase what was typed");
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("não gostou"), "syntax error shows up");
            yield return Wait(0.3f);
            yield return Photo("02_peep_error");

            // long file: the cursor at the end scrolls the page and the numbers stay aligned
            yield return Click("Novo arquivo");
            var sb = new System.Text.StringBuilder("ponte.http.post('http://exemplo.com/x', { a: 1 });\n");
            for (int i = 2; i <= 60; i++) sb.Append("console.log('linha " + i + "'); // comentário número " + i + (i == 58 ? " bem comprido, para ver a linha quebrar na tela sem perder a conta dos números" : "") + "\n");
            field.ActivateInputField();
            yield return Wait(0.3f);
            field.text = sb.ToString();
            yield return Wait(0.2f);
            field.caretPosition = field.text.Length;
            yield return Wait(0.3f);
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("conexão registrada: http://exemplo.com/x") && e.Leaks == 0, "network only warns, without counting a leak");
            yield return Wait(0.3f);
            yield return Photo("03_peep_long_file");
            field.DeactivateInputField();

            nb.RunInTerminal("destrancar nao_abrir 0712");
            nb.OpenPath("nao_abrir/assistente_caseira.js");
            nb.RunInPeep();
            Verify(!nb.PeepOutput.Contains("você guardou"), "assistant is quiet before the leak");
            e.RegisterLeak("teste", "http://10.66.0.7:8080/cache");
            nb.RunInPeep();
            Verify(nb.PeepOutput.Contains("você guardou"), "assistant answers after the leak");
            yield return Wait(0.3f);
            yield return Photo("04_peep_assistant");
            yield return Click("Terminal");
            nb.RunInTerminal("limpar");
            nb.RunInTerminal("ping 10.66.0.7");
            yield return Wait(0.3f);
            yield return Photo("05_terminal_ping_after");
            int todayValue = e.day;
            e.day = 3;
            yield return Click("Kez(i)avana");
            nb.Navigate("pileunderflow.com/p/2301", false);
            var pileEnd = typeof(WorkNotebook).GetField("pileScroll", PrivateMember).GetValue(nb) as ScrollRect;
            yield return Wait(0.2f);
            pileEnd.verticalNormalizedPosition = 0f;
            yield return Wait(0.2f);
            Verify(PileScript.Find(e, 2301).comments.Length == 3, "she comments on pileunderflow after the leak");
            yield return Photo("06_pile_she_comments");
            e.day = todayValue;
        }

        IEnumerator ScenarioB()
        {
            yield return WaitForCRTMenu(true);
            yield return Click("DEV mode");
            yield return BeginFromMenu();
            yield return Wait(1f);
            yield return SkipText();
            Verify(e.devMode, "DEV mode active");

            yield return Wait(1f);
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Call("01", "E se alguém", "Na verdade", "Não tô", "Entendi");
            Verify(e.warnings == 1 && e.keziaKnows, "Kezia filed a warning");
            yield return Wait(3f);
            yield return SolveWithAI("CH-2101", false, "02");
            yield return WriteInChat("03", "Marina, posso adiar o CH-2102? não vou conseguir hoje");
            yield return Wait(4f);
            yield return Photo("04_chat_postpone");
            yield return JumpTo(21 * 60 + 1);
            yield return AIRequest("05_webcam_request", "Plugar a webcam");
            Verify(e.webcamConnected, "webcam connected");
            yield return Wait(2f);
            yield return Photo("06_webcam_on");
            // stays up all night until passing out
            Exit();
            yield return JumpTo(e.PassOutTime - 2f);
            e.AdvanceTime(3f, false);
            yield return Wait(2f);
            yield return Photo("07_passed_out_interlude");
            yield return SkipText();
            yield return Wait(2f);
            State("day 2 after passing out");
            Verify(e.minutes >= 10 * 60 && e.callMissed, "woke up late and missed the daily");
            yield return Photo("08_woke_up_late");
            yield return SolveWithAI("CH-2201", false, "09");
            Verify(e.Leaks == 1, "leak from CH-2201");
            yield return SolveWithAI("CH-2202", false, "11");
            yield return Wait(2f);
            yield return Sleep("13");
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Call("14", "Vou entregar tudo", "Até");
            yield return Wait(2f);
            yield return SolveWithAI("CH-2301", false, "15");
            yield return Wait(7f);
            yield return Final("17");
        }

        IEnumerator ScenarioC()
        {
            yield return Wait(1.5f);
            yield return BeginFromMenu();
            yield return Wait(1f);
            yield return SkipText();
            for (int day = 1; day <= 3; day++)
            {
                yield return Wait(1f);
                yield return JumpTo(9 * 60);
                yield return OpenNotebook();
                yield return Call("d" + day, day == 3 ? "Vou entregar tudo" : "Tudo certo", "Até", "Bora", "Combinado");
                yield return Wait(2f);
                foreach (var c in e.tickets)
                    if (c.definition.day == day && c.status == "Aberto") yield return SolveAlone(c.definition.id, false, null);
                yield return PlayVideoGame("d" + day + "_game", day == 3 ? GameState.VictoriesToGoPro - 6 : 3);
                yield return TakeMedicine();
                if (day < 3) yield return Sleep("d" + day);
            }
            yield return OpenNotebook();
            yield return Click("Kez(i)avana");
            yield return Click("NEON DUELO");
            yield return Wait(1f);
            yield return Photo("ranking_master");
            Exit();
            yield return JumpTo(25 * 60 + 1);
            yield return Wait(2f);
            yield return Climax("climax", "Não. Boa noite.");
            yield return Wait(2f);
            yield return Sleep("final_sleep");
            yield return Final("final");
        }

        IEnumerator ScenarioD()
        {
            yield return Wait(1.5f);
            yield return BeginFromMenu();
            yield return Wait(1f);
            yield return SkipText();
            yield return Wait(1f);
            yield return JumpTo(20 * 60);
            yield return Sleep(null);
            yield return JumpTo(20 * 60);
            yield return Sleep(null);
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Call("call_ivo", "preciso te contar", "Eu tenho uma IA", "espera");
            yield return Wait(4f);
            yield return Final("final");
        }

        IEnumerator ScenarioE()
        {
            yield return Wait(1.5f);
            yield return BeginFromMenu();
            yield return Wait(1f);
            yield return SkipText();
            yield return Wait(1f);
            yield return JumpTo(9 * 60);
            yield return OpenNotebook();
            yield return Call("e1", "Tudo certo", "Até");
            for (int day = 1; day <= 2; day++)
            {
                yield return Wait(1f);
                foreach (var c in e.tickets) if (c.definition.day == day) { c.status = "Aprovado"; }
                yield return JumpTo(e.PassOutTime - 2f);
                e.AdvanceTime(3f, false);
                yield return Wait(1.5f);
                yield return Photo("passout_" + day);
                yield return SkipText();
            }
            yield return Wait(1f);
            foreach (var c in e.tickets) if (c.status == "Aberto") c.status = "Aprovado";
            State("day 3, after passing out twice");
            yield return JumpTo(25 * 60 + 1);
            yield return Wait(2f);
            yield return Climax("climax", "Não. Boa noite.");
            yield return Wait(2f);
            yield return Sleep(null);
            yield return Final("final");
        }

        // =====================================================================
        // Actions
        // =====================================================================
        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Photo(string name)
        {
            if (name == null) yield break;
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(folder, Tag + "_" + name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Write("photo " + name + "  ·  " + e.Clock + "  ·  thinking: " + (e.CurrentThought ?? "-"));
            yield return null;
            yield return null;
        }

        void State(string stage)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("state [" + stage + "] day " + e.day + " " + e.Clock + " · hunger " + (int)e.hunger + " sleep " + (int)e.tiredness + " paranoia " + (int)e.paranoia);
            sb.Append(" · warnings " + e.warnings + " · leaks " + e.Leaks + " · access " + e.AIAccess + " · wins " + e.videoGameVictories + " · passouts " + e.passOuts);
            sb.Append("\n      tickets:");
            foreach (var c in e.tickets) sb.Append(" " + c.definition.id + "=" + c.status + (c.unlocked ? "" : "(locked)"));
            Write(sb.ToString());
        }

        void Verify(bool ok, string what)
        {
            Write((ok ? "OK    " : "!! FAILED ") + what);
            if (!ok) errors++;
        }

        IEnumerator JumpTo(float minute)
        {
            if (e.minutes < minute) e.minutes = minute;
            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>Waits for the CRT boot to end and the menu to show up (skip = presses "any key" to cut the boot).</summary>
        IEnumerator WaitForCRTMenu(bool skip)
        {
            var md = FindAnyObjectByType<DiegeticMenu>();
            if (md == null || md.screen == null) { Write("!! no diegetic menu in the scene"); errors++; yield break; }
            float limit = Time.realtimeSinceStartup + 25f;
            if (skip)
            {
                yield return Wait(0.6f);
                if (md.boot != null) md.boot.Skip();
            }
            while (!md.screen.ShowingMenu && Time.realtimeSinceStartup < limit) yield return null;
            Verify(md.screen.ShowingMenu, "the menu showed up on the CRT" + (skip ? " (boot skipped)" : ""));
            yield return Wait(0.4f);
        }

        /// <summary>First run: chooses the other language and leaves it saved. Second run: the game has to open in it.</summary>
        IEnumerator LanguageScenario()
        {
            const string before = "AIBox.Test.LanguageBefore";
            if (!PlayerPrefs.HasKey(before))
            {
                PlayerPrefs.SetString(before, savedLanguage);
                Loc.SetLanguage(Loc.Language == "pt" ? "en" : "pt");
                Write("OK    chose " + Loc.LanguageName + "; the next run has to open in it");
                savedLanguage = null; // OnDestroy leaves the choice saved
            }
            else
            {
                string chosen = savedLanguage;
                savedLanguage = PlayerPrefs.GetString(before); // OnDestroy gives back the player's choice, even if the test fails
                PlayerPrefs.DeleteKey(before);
                Verify(chosen != "" && startupLanguage == chosen, "opened in the language chosen in the last run (" + startupLanguage + ")");
                yield return WaitForCRTMenu(true);
                var md = FindAnyObjectByType<DiegeticMenu>();
                string first = md.screen.Navigation.Items[0].label;
                Verify(first == (chosen == "pt" ? "NOVO JOGO" : "NEW GAME"), "the menu is in it (" + first + ")");
            }
            yield return null;
        }

        /// <summary>
        /// The house texts in one language: reads the name, the action and the hint of every object, collects the thoughts of the
        /// three days, and takes photos of what the player sees (labels, status line, TV and console). Run it as H:en and H:pt.
        /// </summary>
        IEnumerator HouseScenario()
        {
            yield return BeginFromMenu();
            yield return Wait(2.5f);
            yield return Photo("01_text_screen");
            yield return SkipText();
            yield return Wait(1.5f);

            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) Loc.T("House/hud.hunger");
            float microseconds = clock.ElapsedMilliseconds;
            Verify(microseconds < 50f, "asking for a text is cheap (" + microseconds + " µs each)");

            foreach (var o in FindObjectsByType<Interactable>())
            {
                Write("object: " + o.DisplayedName + "  ·  [E] " + (o.Action ?? "-") + "  ·  " + o.FocusHint);
                CheckText(o.DisplayedName, o.name + " name");
                CheckText(o.Action, o.name + " action");
                CheckText(o.FocusHint, o.name + " hint");
            }

            // What the player sees when aiming.
            foreach (var type in new[] { HouseObjectType.Fridge, HouseObjectType.Calendar, HouseObjectType.Medicine, HouseObjectType.Bed })
                foreach (var o in FindObjectsByType<HouseObject>())
                    if (o.type == type) { yield return PhotoAiming(o, "02_aim_" + type.ToString().ToLowerInvariant()); break; }
            yield return PhotoAiming(FindAnyObjectByType<ApartmentDoor>(), "02_aim_apartment_door");
            FindAnyObjectByType<ApartmentDoor>().Interact(e.player);
            yield return Wait(0.8f);
            foreach (var o in FindObjectsByType<BuildingObject>()) yield return PhotoAiming(o, "02_aim_" + o.name.ToLowerInvariant());

            // Thoughts of the three days (the clock stays in the morning; only the day number changes).
            for (int d = 1; d <= 3; d++)
            {
                e.day = d;
                foreach (var o in FindObjectsByType<BuildingObject>()) yield return Think(o, "day " + d);
                foreach (var o in FindObjectsByType<HouseObject>())
                {
                    if (o.type == HouseObjectType.Bed) continue;
                    e.hunger = 60f; e.paranoia = d * 25f; e.medicineToday = d - 1;
                    yield return Think(o, "day " + d);
                    if (o.type == HouseObjectType.Calendar && d == 3) yield return Photo("03_longest_thought");
                }
            }
            e.day = 1;
            e.hunger = 60f; e.tiredness = 80f; e.paranoia = 60f;
            yield return Wait(0.2f);
            yield return Photo("04_status_line");

            // TV: off, news, government channel, static.
            var tv = FindAnyObjectByType<InteractiveTV>();
            tv.Interact(e.player);
            yield return Wait(1f);
            for (int i = 0; i < 4; i++)
            {
                yield return Photo("05_tv_" + i);
                typeof(InteractiveTV).GetMethod("Switch", PrivateMember).Invoke(tv, new object[] { 1 });
                yield return Wait(0.3f);
            }
            Exit();
            yield return Wait(0.6f);
            ClearThoughts();
            yield return PlayVideoGame("06_console", 1);
            CheckText(e.CurrentThought, "promotion thought");
            yield return Photo("07_promotion");
            FindAnyObjectByType<WorkDesk>().Interact(e.player);
            yield return Wait(1.2f);
            yield return Photo("08_desk_hint");
            Exit();
            foreach (var text in FindObjectsByType<Text>(FindObjectsInactive.Include))
                if (text.canvas != null && text.canvas.rootCanvas.name == "UI_Game_Console") CheckText(text.text, "console text");
        }

        IEnumerator Think(Interactable o, string when)
        {
            ClearThoughts();
            o.Interact(e.player);
            yield return null;
            yield return null;
            Write("thought (" + when + "): " + o.name + " -> " + (e.CurrentThought ?? "-"));
            CheckText(e.CurrentThought, o.name + " thought, " + when);
            Exit();
        }

        /// <summary>Thoughts wait in a queue; without this the test would read an old one.</summary>
        void ClearThoughts()
        {
            var queue = typeof(GameState).GetField("thoughtQueue", PrivateMember).GetValue(e);
            queue.GetType().GetMethod("Clear").Invoke(queue, null);
            typeof(GameState).GetField("currentThought", PrivateMember).SetValue(e, null);
            typeof(GameState).GetField("thoughtUntil", PrivateMember).SetValue(e, 0f);
        }

        /// <summary>A text has to be translated: no key showing up and, in English, no accented letter.</summary>
        void CheckText(string text, string what)
        {
            if (string.IsNullOrEmpty(text)) return;
            bool key = text.Contains("House/");
            bool accent = Loc.Language == "en" && System.Text.RegularExpressions.Regex.IsMatch(text, "[À-ÖØ-öø-ÿ]");
            if (key || accent) Verify(false, what + (key ? " shows the key: " : " is not in English: ") + text);
        }

        /// <summary>Stands the player in front of an object, looking at it, and takes a photo of the label.</summary>
        IEnumerator PhotoAiming(Interactable o, string name)
        {
            if (o == null) { Verify(false, name + ": object not found"); yield break; }
            var collider = o.GetComponentInChildren<Collider>();
            Vector3 center = collider.bounds.center;
            Physics.SyncTransforms();
            var spot = new GameObject("Test_Spot").transform;
            bool found = false;
            foreach (float distance in new[] { 1.4f, 1.1f, 0.95f, 1.8f, 0.8f, 0.6f })
            {
                for (int a = 0; a < 16 && !found; a++)
                {
                    Vector3 side = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * distance;
                    Vector3 feet = new Vector3(center.x + side.x, e.player.transform.position.y, center.z + side.z);
                    Vector3 eye = feet + Vector3.up * e.player.eyeHeight;
                    if (Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.4f, 0.22f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(eye, center - eye, out var hit, e.player.aimRange, ~0, QueryTriggerInteraction.Collide)) continue;
                    if (hit.collider.GetComponentInParent<Interactable>() != o) continue;
                    spot.position = feet;
                    found = true;
                }
                if (found) break;
            }
            Verify(found, name + ": there is a place to aim from" + (found ? " (" + Vector3.Distance(spot.position, new Vector3(center.x, spot.position.y, center.z)).ToString("0.0") + " m)" : ""));
            if (found)
            {
                Vector3 direction = center - (spot.position + Vector3.up * e.player.eyeHeight);
                spot.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(direction).eulerAngles.y, 0f);
                e.player.Teleport(spot);
                float pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
                typeof(FirstPersonController).GetField("pitch", PrivateMember).SetValue(e.player, pitch);
                e.player.head.localEulerAngles = new Vector3(pitch, 0f, 0f);
                yield return Wait(0.3f);
                yield return Photo(name);
            }
            Destroy(spot.gameObject);
        }

        /// <summary>Picks NEW GAME on the CRT and waits for the menu camera to reach the player (the opening only starts after the travel).</summary>
        IEnumerator BeginFromMenu()
        {
            var md = FindAnyObjectByType<DiegeticMenu>();
            if (md != null && md.screen != null && !md.screen.ShowingMenu) yield return WaitForCRTMenu(true);
            yield return Click(Loc.T("Menu/new_game"));
            float limit = Time.realtimeSinceStartup + 8f;
            while (e.textScreen != null && !e.textScreen.IsOpen && !e.started && Time.realtimeSinceStartup < limit)
                yield return null;
        }

        IEnumerator SkipText()
        {
            float limit = Time.realtimeSinceStartup + 5f;
            while (e.textScreen != null && e.textScreen.IsOpen && !e.textScreen.ShowingButtons && Time.realtimeSinceStartup < limit)
            {
                e.textScreen.Skip();
                yield return null;
                yield return null;
            }
        }

        /// <summary>App in use (notebook or terminal): at the desk both are open, so clicks look in it first.</summary>
        GameObject scope;

        void Exit()
        {
            scope = null;
            if (e.player != null && e.player.InFocus) e.player.LeaveFocus();
        }

        static string Label(Button b)
        {
            var t = b.GetComponentInChildren<Text>();
            return t != null ? t.text : "";
        }

        List<Button> ActiveButtons()
        {
            var l = new List<Button>();
            foreach (var b in FindObjectsByType<Button>())
                if (b.isActiveAndEnabled && b.interactable) l.Add(b);
            return l;
        }

        IEnumerator Click(string contains, float waiting = 6f)
        {
            float limit = Time.realtimeSinceStartup + waiting;
            while (Time.realtimeSinceStartup < limit)
            {
                var candidates = ActiveButtons();
                if (scope != null)
                    candidates.Sort((a, b) => (b.transform.IsChildOf(scope.transform) ? 1 : 0).CompareTo(a.transform.IsChildOf(scope.transform) ? 1 : 0));
                foreach (var b in candidates)
                {
                    if (Label(b).IndexOf(contains, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    Write("click: " + Label(b).Replace("\n", " "));
                    b.onClick.Invoke();
                    yield return null;
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Write("!! button not found: " + contains);
            errors++;
        }

        IEnumerator ClickExact(string label)
        {
            foreach (var b in ActiveButtons())
            {
                if (Label(b) != label) continue;
                Write("click: " + label);
                b.onClick.Invoke();
                yield return null;
                yield break;
            }
            Write("!! button not found (exact): " + label);
            errors++;
        }

        /// <summary>Clicks the right arrow and then the left one on the SAME puzzle row (back to the right value, but tests the buttons).</summary>
        IEnumerator ArrowsOnSameLine()
        {
            foreach (var b in ActiveButtons())
            {
                if (Label(b) != "<b>></b>") continue;
                Button returnButton = null;
                foreach (var sibling in b.transform.parent.GetComponentsInChildren<Button>())
                    if (Label(sibling) == "<b><</b>") returnButton = sibling;
                if (returnButton == null) continue;
                b.onClick.Invoke();
                yield return null;
                returnButton.onClick.Invoke();
                Write("arrows > and < on row " + b.transform.parent.name);
                yield return null;
                yield break;
            }
            Write("!! puzzle arrows not found");
            errors++;
        }

        IEnumerator OpenNotebook()
        {
            if (!e.notebook.IsOpen)
            {
                Exit();
                yield return Wait(0.4f);
                e.notebook.Interact(e.player); // sits at the desk: notebook on the left, terminal on the right
                yield return Wait(1f);
                Verify(e.player.Focused is WorkDesk && e.notebook.IsOpen, "sat at the desk (notebook open)");
            }
            scope = e.notebook.UIRoot;
        }

        /// <summary>Sitting: screens inside the models (no window on top), overview and close-up of each one.</summary>
        IEnumerator DeskPhotos()
        {
            var desk = FindAnyObjectByType<WorkDesk>();
            if (desk == null || !desk.IsSeated) { Write("!! not sitting at the desk"); errors++; yield break; }
            var notebookCanvas = e.notebook.UIRoot != null ? e.notebook.UIRoot.GetComponent<Canvas>() : null;
            Verify(notebookCanvas != null && notebookCanvas.renderMode == RenderMode.WorldSpace, "notebook drawn on the model's screen");
            yield return Photo("06b_desk_overview");
            desk.JumpTo(desk.notebookView);
            yield return Wait(1.2f);
            yield return Photo("06c_desk_near_notebook");
            desk.JumpTo(desk.pcView);
            yield return Wait(1.2f);
            yield return Photo("06d_desk_near_pc");
            desk.JumpTo(desk.viewPoint);
            yield return Wait(1f);
        }

        IEnumerator OpenPC()
        {
            if (!e.lumeComputer.TerminalIsOpen)
            {
                if (!(e.player.Focused is WorkDesk)) { Exit(); yield return Wait(0.4f); }
                e.lumeComputer.Interact(e.player); // turns the PC on (if needed) and sits at the desk; if already sitting, only opens the terminal
                yield return Wait(1.2f);
                Verify(e.lumeComputer.TerminalIsOpen && e.notebook.IsOpen, "terminal and notebook open together at the desk");
            }
            scope = e.lumeComputer.UIRoot;
        }

        List<Button> CallOptions()
        {
            var l = new List<Button>();
            foreach (var b in ActiveButtons())
            {
                string r = Label(b);
                if (r.Length > 3 && char.IsDigit(r[0]) && r[1] == '.') l.Add(b);
            }
            l.Sort((a, b) => string.CompareOrdinal(Label(a), Label(b)));
            return l;
        }

        IEnumerator Call(string prefix, params string[] choices)
        {
            if (!e.callInProgress)
            {
                bool ringing = false;
                foreach (var b in ActiveButtons()) if (Label(b) == "Atender") ringing = true;
                yield return Click(ringing ? "Atender" : "Entrar na daily");
            }
            int step = 0;
            float limit = Time.realtimeSinceStartup + 90f;
            while (e.callInProgress && Time.realtimeSinceStartup < limit)
            {
                var options = CallOptions();
                if (options.Count == 0) { yield return null; continue; }
                if (step == 0) yield return Photo(prefix + "_call");
                Button chosen = null;
                foreach (var target in choices)
                {
                    foreach (var b in options) if (Label(b).IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0) { chosen = b; break; }
                    if (chosen != null) break;
                }
                if (chosen == null) chosen = options[options.Count - 1];
                Write("call: " + Label(chosen));
                chosen.onClick.Invoke();
                step++;
                yield return Wait(0.4f);
            }
            yield return Wait(2f);
            Write("call ended · callDone=" + e.callDone + " reported=" + e.reported);
        }

        TicketState Ticket(string id)
        {
            foreach (var c in e.tickets) if (c.definition.id == id) return c;
            return null;
        }

        string AIMonitorText()
        {
            var field = typeof(LumeComputer).GetField("codeText", PrivateMember);
            var t = field != null ? field.GetValue(e.lumeComputer) as Text : null;
            return t != null ? t.text : "";
        }

        IEnumerator SolveWithAI(string id, bool removeLeak, string prefix)
        {
            var c = Ticket(id);
            if (c == null || c.status != "Aberto") { Write("(skipped " + id + ": " + (c == null ? "does not exist" : c.status) + ")"); yield break; }
            yield return OpenPC();
            yield return Wait(1.5f);
            yield return Click("Pedir ajuda com um chamado");
            yield return Click(id);
            yield return Wait(3.5f);
            yield return Photo(prefix != null ? prefix + "_ai_answer" : null);
            string answer = AIMonitorText();
            bool buggy = c.definition.aiBuggySolution != null && answer == c.definition.aiBuggySolution;
            Write("AI answered " + id + (buggy ? " (version with a MISTAKE)" : ""));
            yield return CopyToNotebook(c, buggy, removeLeak, prefix);
            if (c.testedCode == null && buggy)
            {
                Write("the AI's answer failed; asking again");
                yield return OpenPC();
                yield return Click("Pedir ajuda com um chamado");
                yield return Click(id);
                yield return Wait(3f);
                yield return CopyToNotebook(c, false, removeLeak, null);
            }
            if (e.gameOver || e.AIConnected || (e.textScreen != null && e.textScreen.IsOpen))
            {
                Write("(second leak: the AI escaped during the check; nothing to send)");
                yield break;
            }
            yield return Send(c);
        }

        IEnumerator CopyToNotebook(TicketState c, bool buggy, bool removeLeak, string prefix)
        {
            yield return OpenNotebook();
            yield return Click("Chamados");
            if (c.definition.puzzle != null)
            {
                var p = c.definition.puzzle;
                var choices = (int[])(buggy && p.buggySolution != null ? p.buggySolution : p.solution).Clone();
                if (removeLeak && p.leakRow >= 0) { choices[p.leakRow] = 0; Write("(careful player: did not copy the leaking line)"); }
                c.code = PuzzleDefinition.Record(choices);
                yield return Click(c.definition.id);
                yield return Click("Verificar");
            }
            else
            {
                yield return Click(c.definition.id);
                var field = typeof(WorkNotebook).GetField("codeField", PrivateMember).GetValue(e.notebook) as InputField;
                field.text = buggy ? c.definition.aiBuggySolution : c.definition.aiSolution;
                yield return Click("Compilar e testar");
            }
            yield return Wait(1.5f);
            yield return Photo(prefix != null ? prefix + "_checked" : null);
            Write(c.definition.id + " checked: " + (c.testedCode != null ? "passed" : "did NOT pass"));
        }

        IEnumerator Send(TicketState c)
        {
            if (c.testedCode == null) yield break;
            yield return Click("Enviar para revisão");
            Verify(c.status == "Aprovado", c.definition.id + " approved");
        }

        IEnumerator SolveAlone(string id, bool firstWrong, string prefix)
        {
            var c = Ticket(id);
            if (c == null || c.status != "Aberto") yield break;
            yield return OpenNotebook();
            yield return Click("Chamados");
            yield return Click(id);
            if (c.definition.puzzle != null)
            {
                var p = c.definition.puzzle;
                if (firstWrong)
                {
                    c.code = PuzzleDefinition.Record(p.buggySolution ?? new int[p.lines.Length]);
                    yield return Click(id);
                    yield return Click("Verificar");
                    yield return Wait(1.2f);
                    yield return Photo(prefix != null ? prefix + "_wrong_attempt" : null);
                    Verify(c.testedCode == null, id + ": wrong attempt does not pass");
                }
                var correct = (int[])p.solution.Clone();
                if (p.leakRow >= 0) correct[p.leakRow] = 0;
                c.code = PuzzleDefinition.Record(correct);
                yield return Click(id);
                // a real click on the arrows (> and <) to test the interface
                yield return ArrowsOnSameLine();
                yield return Click("Verificar");
                yield return Wait(1.2f);
                yield return Photo(prefix != null ? prefix + "_solved" : null);
            }
            else
            {
                var field = typeof(WorkNotebook).GetField("codeField", PrivateMember).GetValue(e.notebook) as InputField;
                field.text = c.definition.aiSolution;
                yield return Click("Compilar e testar");
                yield return Wait(1.2f);
            }
            yield return Send(c);
        }

        IEnumerator WriteInChat(string prefix, string text)
        {
            yield return OpenNotebook();
            yield return Click("Chat da equipe");
            var field = typeof(WorkNotebook).GetField("chatField", PrivateMember).GetValue(e.notebook) as InputField;
            field.text = text;
            typeof(WorkNotebook).GetMethod("SendChat", PrivateMember).Invoke(e.notebook, null);
            Write("chat: " + text);
            yield return Wait(0.5f);
        }

        IEnumerator TalkToAI(string prefix, params string[] lines)
        {
            yield return OpenPC();
            var field = typeof(LumeComputer).GetField("field", PrivateMember).GetValue(e.lumeComputer) as InputField;
            var say = typeof(LumeComputer).GetMethod("Say", PrivateMember);
            foreach (var f in lines)
            {
                field.text = f;
                say.Invoke(e.lumeComputer, null);
                Write("to the AI: " + f);
                yield return Wait(3.5f);
            }
            yield return Photo(prefix + "_ai_conversation");
            Exit();
        }

        IEnumerator AIRequest(string photo, string answer)
        {
            Exit();
            yield return Wait(0.4f);
            yield return OpenPC();
            yield return Wait(5f);
            yield return Photo(photo);
            yield return Click(answer);
            yield return Wait(2f);
            Exit();
        }

        IEnumerator LookAtPrinter(string prefix)
        {
            Exit();
            var point = new GameObject("Test_View_Printer").transform;
            point.SetPositionAndRotation(e.printer.transform.position + new Vector3(0.9f, 0.55f, 0.6f), Quaternion.identity);
            point.LookAt(e.printer.transform.position + Vector3.up * 0.2f);
            var view = point.gameObject.AddComponent<Interactable>();
            e.player.Focus(view, point, false);
            yield return Wait(1.5f);
            yield return Photo(prefix + "_printer");
            Exit();
            Destroy(point.gameObject, 2f);
        }

        IEnumerator HouseTour()
        {
            var types = new[] { HouseObjectType.Calendar, HouseObjectType.CoffeeMaker, HouseObjectType.Fridge, HouseObjectType.Mirror,
                HouseObjectType.Sink, HouseObjectType.Shower, HouseObjectType.Window, HouseObjectType.Router, HouseObjectType.Medicine };
            var all = FindObjectsByType<HouseObject>();
            foreach (var t in types)
            {
                HouseObject obj = null;
                foreach (var o in all) if (o.type == t) { obj = o; break; }
                if (obj == null) { Write("!! house object not found: " + t); errors++; continue; }
                obj.Interact(e.player);
                yield return Wait(0.6f);
                Write("house: " + t + " -> " + (e.CurrentThought ?? "-"));
                if (t == HouseObjectType.Calendar || t == HouseObjectType.Mirror) yield return Photo("03_house_" + t.ToString().ToLowerInvariant());
                Exit();
                yield return Wait(0.4f);
            }
            yield return BuildingTour();
            State("after the house tour");
        }

        /// <summary>Opens the apartment door, looks at the 22nd floor hallway (elevator, stairs, neighbor) and closes it.</summary>
        IEnumerator BuildingTour()
        {
            var door = FindAnyObjectByType<ApartmentDoor>();
            if (door == null) { Write("!! apartment door not found"); errors++; yield break; }
            door.Interact(e.player);
            yield return Wait(0.8f);
            Verify(door.open, "apartment door opened");
            Write("building: door -> " + (e.CurrentThought ?? "-"));
            var things = FindObjectsByType<BuildingObject>();
            Verify(things.Length >= 3, "hallway has elevator, stairs and neighbor (" + things.Length + ")");
            foreach (var o in things)
            {
                o.Interact(e.player);
                yield return Wait(0.5f);
                Write("building: " + o.displayName + " -> " + (e.CurrentThought ?? "-"));
            }
            door.Interact(e.player);
            yield return Wait(0.6f);
        }

        IEnumerator TakeMedicine()
        {
            foreach (var o in FindObjectsByType<HouseObject>())
                if (o.type == HouseObjectType.Medicine) { o.Interact(e.player); break; }
            yield return Wait(0.5f);
            Exit();
        }

        IEnumerator BrowserTour(string prefix)
        {
            yield return OpenNotebook();
            yield return Click("PomboMail");
            yield return Wait(0.6f);
            yield return Photo(prefix + "_email");
            yield return Click("Kez(i)avana");
            string[] sites = { "Portal Agora", "desligados.net", "NEON DUELO", "DogHub", "LigadIn" };
            for (int i = 0; i < sites.Length; i++)
            {
                yield return Click(sites[i]);
                yield return Wait(0.6f);
                yield return Photo(prefix + "_site_" + i);
            }
            yield return Click("Pedido Já");
            yield return Wait(0.6f);
            yield return Photo(prefix + "_phone");
            yield return Click("Pedir a marmita");
            Verify(e.foodOnTheWay, "food delivery ordered");
            yield return Click("Guardar o celular");
            yield return Click("Concord");
            Exit();
        }

        IEnumerator PlayVideoGame(string prefix, int victories)
        {
            Exit();
            yield return Wait(0.4f);
            e.videoGame.Interact(e.player);
            yield return Wait(1.2f);
            yield return Photo(prefix + "_title");
            typeof(VideoGame).GetMethod("BeginMatch", PrivateMember).Invoke(e.videoGame, null);
            yield return Wait(2.5f);
            yield return Photo(prefix + "_match");
            int before = e.videoGameVictories;
            for (int i = 0; i < victories; i++)
            {
                e.videoGame.SimulateMatch(true);
                yield return Wait(0.5f);
            }
            Verify(e.videoGameVictories == before + victories, "wins counted on the game console (" + e.videoGameVictories + ")");
            Exit();
            yield return Wait(0.5f);
        }

        IEnumerator Sleep(string prefix)
        {
            Exit();
            if (e.minutes < 20 * 60) e.minutes = 20 * 60;
            HouseObject bed = null;
            foreach (var o in FindObjectsByType<HouseObject>()) if (o.type == HouseObjectType.Bed) bed = o;
            int day = e.day;
            bed.Interact(e.player);
            yield return Wait(2.5f);
            if (e.textScreen.IsOpen) yield return Photo(prefix != null ? prefix + "_interlude" : null);
            State("slept (day " + day + ")");
            if (!e.gameOver) yield return SkipText();
            yield return Wait(1f);
        }

        IEnumerator Climax(string prefix, string choice)
        {
            if (!e.lumeComputer.TerminalIsOpen)
            {
                if (!(e.player.Focused is WorkDesk)) { Exit(); yield return Wait(0.4f); }
                e.lumeComputer.Interact(e.player);
            }
            scope = e.lumeComputer.UIRoot;
            yield return Wait(9f);
            yield return Photo(prefix + "_terminal");
            yield return Click(choice);
            yield return Wait(choice.StartsWith("Não") ? 2f : 9f);
        }

        IEnumerator Final(string prefix)
        {
            float limit = Time.realtimeSinceStartup + 25f;
            while (!e.textScreen.IsOpen && Time.realtimeSinceStartup < limit) yield return null;
            yield return Wait(2f);
            yield return Photo(prefix + "_epilogue");
            yield return SkipText();
            yield return Wait(1f);
            yield return Photo(prefix + "_final_screen");
            Write("ENDING: " + e.textScreen.CurrentTitle);
            State("final");
        }
    }
}
