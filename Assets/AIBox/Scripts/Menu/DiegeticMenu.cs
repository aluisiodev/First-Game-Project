using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Runs the menu that takes place inside the bedroom. It is the only one that knows the menu systems
    /// (camera, light, boot, CRT screen) and the only bridge to GameState, which does not know the menu is diegetic.
    ///
    /// Stages: Boot (the bedroom seen from the door; the CRT turns on and the camera gets closer) → Menu (options on the CRT)
    /// → Transition (the screen goes dark and the camera travels to the protagonist's eyes) → Game.
    /// </summary>
    public class DiegeticMenu : MonoBehaviour
    {
        public enum Stage { Boot, Menu, Transition, Game }

        public GameState state;
        [Tooltip("Old menu: here it only handles the cursor (it stays in diegetic mode, without a window).")]
        public MainMenu options;
        public MenuCamera menuCamera;
        public MenuLight lightSource;
        public BootSequence boot;
        public ComputerScreen screen;
        [Tooltip("Shot close to the CRT, where the camera slides to while the computer boots.")]
        public Transform crtView;
        public float crtFieldOfView = 52f;
        [Tooltip("Seconds of the slide from the door to the CRT (starts when the screen lights up).")]
        public float moveCloserDuration = 4.5f;
        [Tooltip("The menu camera is in front of the bedroom door: it closes in the menu and opens again in the game.")]
        public InteractiveDoor bedroomDoor;
        [Tooltip("Seconds of the camera travel from the menu to the protagonist.")]
        public float transitionDuration = 2.2f;

        public Stage CurrentStage { get; private set; } = Stage.Game;
        public bool IsDevMode { get; private set; }

        bool doorOpenInGame = true;
        bool movedCloser;

        void Awake()
        {
            // Before any Start: the cycle is born at night, without a single day frame before the menu.
            if (!Active()) return;
            if (lightSource != null && lightSource.cycle != null) lightSource.cycle.night = true;
            if (bedroomDoor != null) { doorOpenInGame = bedroomDoor.open; bedroomDoor.open = false; }
            // GameState calls options.Show(...) in its Start: in diegetic mode that only frees the cursor.
            if (options != null) options.diegetic = true;
        }

        bool Active() => state != null && !state.skipOpening && !state.started;

        void Start()
        {
            if (!Active()) return;
            CurrentStage = Stage.Boot;
            if (lightSource != null) lightSource.Apply();
            if (menuCamera != null) menuCamera.Show();
            // Without the sharp camera, the CRT text would go through the pixelated image (unreadable) and clicks would not arrive.
            if (state.effect != null) state.effect.forceSharpScreens = true;
            if (state.notebook != null) state.notebook.sleepMode = true; // notebook asleep during the menu
            if (screen != null) screen.OnChoose += Chosen;
            if (boot != null)
            {
                boot.OnLightUp += ScreenLitUp;
                boot.OnFinish += BootFinished;
                boot.Begin();
            }
            else BootFinished();
        }

        void OnDestroy()
        {
            if (screen != null) screen.OnChoose -= Chosen;
            if (boot != null) { boot.OnLightUp -= ScreenLitUp; boot.OnFinish -= BootFinished; }
        }

        void Update()
        {
            // If the game was started some other way, the menu leaves at once.
            if ((CurrentStage == Stage.Boot || CurrentStage == Stage.Menu) && state != null &&
                (state.started || (state.textScreen != null && state.textScreen.IsOpen)))
                End();
        }

        void ScreenLitUp() => MoveCloser(moveCloserDuration);

        void MoveCloser(float duration)
        {
            if (movedCloser) return;
            movedCloser = true;
            if (menuCamera != null && crtView != null) menuCamera.ChangeView(crtView, duration, crtFieldOfView);
        }

        void BootFinished()
        {
            if (CurrentStage != Stage.Boot) return;
            CurrentStage = Stage.Menu;
            MoveCloser(1.2f); // boot skipped before the CRT lit up: the camera arrives faster
            if (screen != null) screen.ShowMenu(IsDevMode, false);
        }

        void Chosen(ComputerScreen.Option op)
        {
            if (CurrentStage != Stage.Menu) return;
            switch (op)
            {
                case ComputerScreen.Option.NewGame:
                    Begin(IsDevMode);
                    break;
                case ComputerScreen.Option.DevMode:
                    IsDevMode = !IsDevMode;
                    screen.RefreshDev(IsDevMode);
                    break;
                case ComputerScreen.Option.TurnOff:
                    CurrentStage = Stage.Transition;
                    if (boot != null) boot.StopHum();
                    screen.TurnOff(0.6f, Exit);
                    break;
                case ComputerScreen.Option.Continue:
                    break; // phase 4 (saving): for now the item is disabled
            }
        }

        /// <summary>New Game: the screen goes dark, the menu lights fade and the camera travels to the protagonist's eyes.</summary>
        void Begin(bool dev)
        {
            CurrentStage = Stage.Transition;
            if (lightSource != null) lightSource.Erase();
            if (boot != null) boot.StopHum();
            if (screen != null) screen.TurnOff(0.5f);

            var player = state != null ? state.player : null;
            if (menuCamera == null || player == null)
            {
                Arrived(dev);
                return;
            }
            Transform body = player.transform;
            Vector3 eyes = body.TransformPoint(new Vector3(0f, player.eyeHeight, 0f));
            menuCamera.GoTo(eyes, body.rotation, transitionDuration, () => Arrived(dev));
        }

        void Arrived(bool dev)
        {
            End();
            if (state != null) state.BeginMatch(dev);
        }

        /// <summary>Leaves the menu without the travel: camera, light, screen and door belong to the game again.</summary>
        public void End()
        {
            if (CurrentStage == Stage.Game) return;
            CurrentStage = Stage.Game;
            if (boot != null) { boot.Cancel(); boot.StopHum(); }
            if (screen != null) screen.Erase();
            if (state != null && state.effect != null) state.effect.forceSharpScreens = false;
            if (state != null && state.notebook != null) state.notebook.sleepMode = false;
            if (menuCamera != null) menuCamera.Release();
            if (lightSource != null) lightSource.Restore();
            if (bedroomDoor != null) bedroomDoor.open = doorOpenInGame;
        }

        static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
