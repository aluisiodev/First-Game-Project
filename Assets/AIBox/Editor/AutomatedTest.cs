using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AIBox.EditorTools
{
    /// <summary>
    /// Menu "AI-Box > Automated test": enters Play mode, plays a scenario by itself (AutoTest) and exits.
    /// Screenshots and the log go to &lt;project&gt;/Captures/test/. "All" runs the 5 scenarios in sequence.
    /// </summary>
    [InitializeOnLoad]
    public static class AutomatedTest
    {
        const string CurrentKey = "AIBox.Test.Current";
        const string QueueKey = "AIBox.Test.Queue";
        const string MaximizedKey = "AIBox.Test.Maximized";
        const string BackgroundKey = "AIBox.Test.RanInBackground";
        const string ScenePart = "Assets/Scenes/Room_Prototype.unity";

        static AutomatedTest()
        {
            EditorApplication.playModeStateChanged += ModeChanged;
            EditorApplication.update += ReadCommand;
        }

        // Commands by file (to run without clicking the menus): write one line to <project>/Temp/aibox_command.txt.
        //   stop            -> leaves Play mode and clears the test queue
        //   build           -> AI-Box > Build room prototype
        //   test A,B,C,D,E  -> runs those scenarios in sequence (H:pt runs scenario H, the house texts, in Portuguese)
        //   localization create        -> AI-Box > Localization > Create settings and tables
        //   localization check         -> AI-Box > Localization > Check texts
        //   localization forget        -> AI-Box > Localization > Forget the chosen language
        //   localization import <file> -> brings the texts of a JSON file into the tables
        const string CommandFile = "Temp/aibox_command.txt";
        static double nextRead;

        static void ReadCommand()
        {
            if (EditorApplication.timeSinceStartup < nextRead) return;
            nextRead = EditorApplication.timeSinceStartup + 1.0;
            if (!System.IO.File.Exists(CommandFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string cmd = System.IO.File.ReadAllText(CommandFile).Trim();
            System.IO.File.Delete(CommandFile);
            Debug.Log("[AI-Box] command: " + cmd);
            if (cmd == "stop")
            {
                SessionState.SetString(QueueKey, "");
                if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            }
            else if (cmd == "build")
            {
                if (!EditorApplication.isPlaying) RoomPrototypeBuilder.Generate();
            }
            else if (cmd.StartsWith("test "))
            {
                RunCode(cmd.Substring(5).Trim());
            }
            else if (cmd == "localization create") LocalizationSetup.Create();
            else if (cmd == "localization check") LocalizationCheck.Run();
            else if (cmd == "localization forget") LocalizationSetup.ForgetChoice();
            else if (cmd.StartsWith("localization import ")) LocalizationSetup.Import(cmd.Substring(20).Trim());
        }

        [MenuItem("AI-Box/Automated test/A · normal mode, contained")] static void A() => RunCode("A");
        [MenuItem("AI-Box/Automated test/B · DEV mode, connected")] static void B() => RunCode("B");
        [MenuItem("AI-Box/Automated test/C · pro player")] static void C() => RunCode("C");
        [MenuItem("AI-Box/Automated test/D · reported")] static void D() => RunCode("D");
        [MenuItem("AI-Box/Automated test/E · breakdown")] static void E() => RunCode("E");
        [MenuItem("AI-Box/Automated test/All (A to E)")] static void All() => RunCode("A,B,C,D,E");
        [MenuItem("AI-Box/Automated test/Endings (B to E)")] static void Endings() => RunCode("B,C,D,E");

        static void RunCode(string queue)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[AI-Box] test ignored: Unity is already in Play mode. Send \"stop\" first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePart);
            SessionState.SetString(QueueKey, queue);
            // Without this, Play mode freezes when Unity loses focus (the test runs with the window in the background).
            if (!SessionState.GetBool(BackgroundKey + ".saved", false))
            {
                SessionState.SetBool(BackgroundKey, PlayerSettings.runInBackground);
                SessionState.SetBool(BackgroundKey + ".saved", true);
            }
            PlayerSettings.runInBackground = true;
            Next();
        }

        static void Next()
        {
            string queue = SessionState.GetString(QueueKey, "");
            if (string.IsNullOrEmpty(queue))
            {
                SessionState.EraseString(CurrentKey);
                Debug.Log("[AI-Box] Automated test finished. See Captures/test/.");
                return;
            }
            var parts = queue.Split(',');
            SessionState.SetString(CurrentKey, parts[0].Trim());
            SessionState.SetString(QueueKey, string.Join(",", parts, 1, parts.Length - 1));
            MaximizeGameView(true);
            EditorApplication.isPlaying = true;
        }

        static void ModeChanged(PlayModeStateChange m)
        {
            if (m == PlayModeStateChange.EnteredPlayMode)
            {
                string current = SessionState.GetString(CurrentKey, "");
                if (string.IsNullOrEmpty(current)) return;
                var go = new GameObject("AutoTest");
                var test = go.AddComponent<AutoTest>();
                var parts = current.Split(':'); // scenario:language
                test.scenario = parts[0];
                if (parts.Length > 1) test.language = parts[1];
            }
            else if (m == PlayModeStateChange.EnteredEditMode)
            {
                if (string.IsNullOrEmpty(SessionState.GetString(CurrentKey, ""))) return;
                SessionState.EraseString(CurrentKey);
                if (string.IsNullOrEmpty(SessionState.GetString(QueueKey, "")))
                {
                    MaximizeGameView(false);
                    if (SessionState.GetBool(BackgroundKey + ".saved", false))
                    {
                        PlayerSettings.runInBackground = SessionState.GetBool(BackgroundKey, false);
                        SessionState.EraseBool(BackgroundKey);
                        SessionState.EraseBool(BackgroundKey + ".saved");
                    }
                    Debug.Log("[AI-Box] Automated test finished. See Captures/test/.");
                    return;
                }
                EditorApplication.delayCall += Next;
            }
        }

        static void MaximizeGameView(bool maximizeButton)
        {
            try
            {
                var type = Type.GetType("UnityEditor.GameView,UnityEditor");
                if (type == null) return;
                var window = EditorWindow.GetWindow(type, false, null, false);
                if (window == null) return;
                if (maximizeButton && !window.maximized) { window.maximized = true; SessionState.SetBool(MaximizedKey, true); }
                else if (!maximizeButton && SessionState.GetBool(MaximizedKey, false)) { window.maximized = false; SessionState.EraseBool(MaximizedKey); }
            }
            catch (Exception) { }
        }
    }
}
