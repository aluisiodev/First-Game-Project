using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIBox.EditorTools
{
    /// <summary>
    /// Builds the "Room_Prototype" scene out of simple blocks (greybox): bedroom, hallway, kitchen and bathroom, with the game already wired up.
    /// Menu: AI-Box > Build room prototype. Safe to run again: it recreates the scene from scratch.
    /// Units in meters. Floor at y = 0. Bedroom is 5 x 4 m, ceiling height 2.6 m.
    /// North = +Z (work desk), East = +X (window), South = -Z (door, TV, printer), West = -X (bed).
    /// </summary>
    public static class RoomPrototypeBuilder
    {
        const string RootFolder = "Assets/AIBox";
        const string MaterialsFolder = RootFolder + "/Materials";
        const string TexturesFolder = RootFolder + "/Textures";
        const string SurfacesFolder = TexturesFolder + "/Surfaces"; // CC0 photos (Poly Haven), downsized, one per material
        const string ScenePath = "Assets/Scenes/Room_Prototype.unity";

        // Computed properties (no static field), so Unity 6.7 does not raise warning UAL0013.
        static Shader shaderLit => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        static Shader shaderUnlit => Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");

        [MenuItem("AI-Box/Build room prototype")]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "AIBox");
            EnsureFolder(RootFolder, "Materials");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materials ----------
            var mWall = Mat("Wall", new Color(0.62f, 0.60f, 0.55f));
            var mFloor = Mat("Wood_Floor", new Color(0.36f, 0.26f, 0.19f), 0.35f);
            var mCeiling = Mat("Ceiling", new Color(0.70f, 0.69f, 0.66f));
            var mBaseboard = Mat("Baseboard", new Color(0.30f, 0.27f, 0.24f));
            var mFrame = Mat("White_Trim", new Color(0.85f, 0.84f, 0.80f));
            var mWood = Mat("Dark_Wood", new Color(0.28f, 0.19f, 0.13f), 0.3f);
            var mLightWood = Mat("Light_Wood", new Color(0.52f, 0.39f, 0.27f), 0.3f);
            var mDoor = Mat("Door", new Color(0.40f, 0.27f, 0.17f), 0.3f);
            var mMetal = Mat("Dark_Metal", new Color(0.12f, 0.12f, 0.13f), 0.5f);
            var mBeige = Mat("Beige_Plastic", new Color(0.78f, 0.74f, 0.64f), 0.25f);
            var mDarkBeige = Mat("Dark_Beige_Plastic", new Color(0.58f, 0.54f, 0.46f), 0.2f);
            var mBlack = Mat("Black_Plastic", new Color(0.06f, 0.06f, 0.07f), 0.4f);
            var mNotebookGray = Mat("Notebook_Gray", new Color(0.32f, 0.33f, 0.36f), 0.5f);
            var mMattress = Mat("Mattress", new Color(0.85f, 0.83f, 0.78f));
            var mBlanket = Mat("Blanket", new Color(0.24f, 0.33f, 0.45f));
            var mPillow = Mat("Pillow", new Color(0.90f, 0.88f, 0.84f));
            var mRug = Mat("Rug", new Color(0.42f, 0.20f, 0.18f));
            var mBeanbag = Mat("Beanbag", new Color(0.30f, 0.36f, 0.28f));
            var mFilament = Mat("Orange_Filament", new Color(0.90f, 0.45f, 0.12f), 0.4f);
            var mMug = Mat("Mug", new Color(0.80f, 0.78f, 0.72f), 0.6f);
            var mConcrete1 = Mat("Concrete_1", new Color(0.46f, 0.46f, 0.47f));
            var mConcrete2 = Mat("Concrete_2", new Color(0.36f, 0.37f, 0.39f));
            var mConcrete3 = Mat("Concrete_3", new Color(0.55f, 0.53f, 0.50f));
            var mGround = Mat("Street_Ground", new Color(0.22f, 0.22f, 0.23f));
            // Things that "glow" use Unlit (full color, ignores light). Lit emission did not show up in our tests;
            // when bloom comes in with the visual pass, we go back to real emission.
            var mRedLed = GlowMat("LED_Red", new Color(1f, 0.2f, 0.12f));
            var mGreenLed = GlowMat("LED_Green", new Color(0.35f, 1f, 0.45f));
            var mLightBulb = Mat("Light_Bulb", new Color(0.92f, 0.9f, 0.85f), 0.6f); // ceiling lamp turned off
            var mTile = Mat("Tile", new Color(0.72f, 0.74f, 0.72f), 0.5f);
            var mCeramicFloor = Mat("Ceramic_Floor", new Color(0.48f, 0.45f, 0.40f), 0.35f);
            var mWhite = Mat("White_Plastic", new Color(0.86f, 0.85f, 0.82f), 0.45f);
            var mSteel = Mat("Stainless_Steel", new Color(0.55f, 0.56f, 0.58f), 0.65f);
            var mMirror = Mat("Mirror", new Color(0.62f, 0.68f, 0.74f), 0.95f);
            var mPaper = Mat("Paper", new Color(0.88f, 0.85f, 0.78f));
            var mWebcamLed = GlowMat("LED_Webcam", new Color(1f, 0.15f, 0.1f));
            var mIris = GlowMat("Printed_Iris", new Color(0.55f, 0.9f, 0.84f));

            var mAIScreen = ScreenMat("AI_Screen", TexturesFolder + "/ai_screen_terminal.png", new Color(0.05f, 0.08f, 0.07f));
            var mNotebookScreen = ScreenMat("Notebook_Screen", TexturesFolder + "/notebook_screen.png", new Color(0.12f, 0.15f, 0.22f));
            var mTVScreen = ScreenMat("TV_Screen", TexturesFolder + "/tv_screen.png", new Color(0.1f, 0.15f, 0.25f));

            // ---------- Room structure ----------
            var bedroom = Group("Bedroom");
            // Thick, overlapping walls, floor and ceiling: thin pieces let sunlight "leak" at the corners.
            Box("Floor", bedroom, new Vector3(0f, -0.15f, 0f), new Vector3(5.6f, 0.3f, 4.6f), mFloor);
            Box("Ceiling", bedroom, new Vector3(0f, 2.75f, 0f), new Vector3(5.6f, 0.3f, 4.6f), mCeiling);
            Box("Wall_West", bedroom, new Vector3(-2.65f, 1.3f, 0f), new Vector3(0.3f, 3.0f, 4.6f), mWall);
            Box("Wall_North", bedroom, new Vector3(0f, 1.3f, 2.15f), new Vector3(5.6f, 3.0f, 0.3f), mWall);

            // South wall with the doorway (x -0.85 to 0.05, height 2.05)
            Box("Wall_South_Left", bedroom, new Vector3(-1.775f, 1.3f, -2.15f), new Vector3(1.85f, 3.0f, 0.3f), mWall);
            Box("Wall_South_Right", bedroom, new Vector3(1.425f, 1.3f, -2.15f), new Vector3(2.75f, 3.0f, 0.3f), mWall);
            Box("Wall_South_Top", bedroom, new Vector3(-0.4f, 2.45f, -2.15f), new Vector3(0.9f, 0.8f, 0.3f), mWall);
            // Bedroom door: hinge on the east side of the opening; opens into the bedroom.
            var doorHinge = Group("Bedroom_Door", bedroom);
            doorHinge.localPosition = new Vector3(0.04f, 0f, -2.02f);
            var door = Box("Door_Leaf", doorHinge, new Vector3(-0.44f, 1.025f, 0f), new Vector3(0.88f, 2.05f, 0.05f), mDoor);
            Box("Handle", door.transform, new Vector3(-0.38f, 0f, 0.8f), new Vector3(0.06f, 0.02f, 1.5f), mMetal);
            Box("Handle_Outside", door.transform, new Vector3(-0.38f, 0f, -0.8f), new Vector3(0.06f, 0.02f, 1.5f), mMetal);
            var bedroomDoor = doorHinge.gameObject.AddComponent<InteractiveDoor>();
            bedroomDoor.displayName = "House/object.bedroom_door";
            bedroomDoor.hinge = doorHinge;
            bedroomDoor.openAngle = 90f;
            bedroomDoor.open = true;
            Box("Frame_Left", bedroom, new Vector3(-0.87f, 1.05f, -1.99f), new Vector3(0.05f, 2.1f, 0.04f), mFrame);
            Box("Frame_Right", bedroom, new Vector3(0.07f, 1.05f, -1.99f), new Vector3(0.05f, 2.1f, 0.04f), mFrame);
            Box("Frame_Top", bedroom, new Vector3(-0.4f, 2.08f, -1.99f), new Vector3(0.99f, 0.05f, 0.04f), mFrame);

            // East wall with a window (z 0.2 to 1.4, height 0.9 to 2.0)
            Box("Wall_East_Lower", bedroom, new Vector3(2.65f, 0.3f, 0f), new Vector3(0.3f, 1.2f, 4.6f), mWall);
            Box("Wall_East_Upper", bedroom, new Vector3(2.65f, 2.45f, 0f), new Vector3(0.3f, 0.9f, 4.6f), mWall);
            Box("Wall_East_South", bedroom, new Vector3(2.65f, 1.45f, -1.2f), new Vector3(0.3f, 1.1f, 2.8f), mWall);
            Box("Wall_East_North", bedroom, new Vector3(2.65f, 1.45f, 1.8f), new Vector3(0.3f, 1.1f, 0.8f), mWall);
            var window = Group("Window", bedroom);
            Box("Sill", window, new Vector3(2.5f, 0.91f, 0.8f), new Vector3(0.36f, 0.04f, 1.3f), mFrame);
            Box("Upright", window, new Vector3(2.55f, 1.45f, 0.8f), new Vector3(0.06f, 1.1f, 0.04f), mFrame);
            Box("Crossbar", window, new Vector3(2.55f, 1.45f, 0.8f), new Vector3(0.06f, 0.04f, 1.2f), mFrame);
            Box("Trim_South", window, new Vector3(2.52f, 1.45f, 0.2f), new Vector3(0.08f, 1.1f, 0.04f), mFrame);
            Box("Trim_North", window, new Vector3(2.52f, 1.45f, 1.4f), new Vector3(0.08f, 1.1f, 0.04f), mFrame);
            Box("Trim_Top", window, new Vector3(2.52f, 2.0f, 0.8f), new Vector3(0.08f, 0.04f, 1.24f), mFrame);
            var windowAim = new GameObject("Aim_Window");
            windowAim.transform.SetParent(window, false);
            windowAim.transform.localPosition = new Vector3(2.55f, 1.45f, 0.8f);
            var trigger = windowAim.AddComponent<BoxCollider>();
            trigger.size = new Vector3(0.1f, 1.1f, 1.2f);
            trigger.isTrigger = true;
            var windowObject = HouseItem(windowAim, HouseObjectType.Window, "House/object.bedroom_window");
            // Cigarette pack and ashtray on the sill: he smokes at the window.
            var cigarettePack = Box("Cigarette_Pack", window, new Vector3(2.42f, 0.965f, 0.36f), new Vector3(0.055f, 0.085f, 0.022f), mWhite);
            cigarettePack.transform.localEulerAngles = new Vector3(0f, 25f, 0f);
            Box("Pack_Stripe", cigarettePack.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.04f, 0.4f, 1.04f), Mat("Red_Pack", new Color(0.55f, 0.08f, 0.06f), 0.3f));
            Cylinder("Ashtray", window, new Vector3(2.42f, 0.94f, 0.52f), 0.05f, 0.012f, mMetal);
            Box("Cigarette_Butt", window, new Vector3(2.43f, 0.95f, 0.53f), new Vector3(0.035f, 0.008f, 0.008f), mMug);
            var cigaretteObject = HouseItem(cigarettePack, HouseObjectType.Cigarette, "House/object.cigarettes");
            AimArea(cigarettePack.transform, window, new Vector3(2.4f, 1.02f, 0.44f), new Vector3(0.2f, 0.22f, 0.36f));

            // Baseboards
            Box("Baseboard_North", bedroom, new Vector3(0f, 0.04f, 1.995f), new Vector3(5f, 0.08f, 0.02f), mBaseboard);
            Box("Baseboard_West", bedroom, new Vector3(-2.495f, 0.04f, 0f), new Vector3(0.02f, 0.08f, 4f), mBaseboard);
            Box("Baseboard_East", bedroom, new Vector3(2.495f, 0.04f, 0f), new Vector3(0.02f, 0.08f, 4f), mBaseboard);

            // Ceiling lamp (object only; the light is the night one)
            Cylinder("Ceiling_Lamp", bedroom, new Vector3(0f, 2.58f, 0.2f), 0.18f, 0.06f, mLightBulb);

            // ---------- Work desk (north wall) ----------
            var desk = Group("Work_Desk");
            SimpleTable(desk, new Vector3(0.4f, 0f, 1.62f), new Vector2(1.6f, 0.7f), 0.76f, mLightWood, mMetal);

            // Notebook (online)
            var notebook = Group("Notebook", desk);
            // Right next to her CRT and turned to the chair: sitting down, both screens can be read at the same time.
            notebook.localPosition = new Vector3(0.31f, 0.76f, 1.4f);
            notebook.localEulerAngles = new Vector3(0f, -18f, 0f);
            notebook.localScale = Vector3.one * 1.2f; // a 17" notebook: its screen is what gets read the most in the game
            Box("Base", notebook, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.02f, 0.24f), mNotebookGray);
            Box("Keyboard", notebook, new Vector3(0f, 0.021f, 0.02f), new Vector3(0.29f, 0.003f, 0.11f), mBlack);
            var hinge = Group("Hinge", notebook);
            hinge.localPosition = new Vector3(0f, 0.02f, 0.12f);
            hinge.localEulerAngles = new Vector3(12f, 0f, 0f); // lid tilted back
            Box("Lid", hinge, new Vector3(0f, 0.115f, 0.006f), new Vector3(0.34f, 0.23f, 0.012f), mNotebookGray);
            var notebookScreen = Monitor("Screen", hinge, new Vector3(0f, 0.117f, -0.0005f), new Vector2(0.31f, 0.185f), mNotebookScreen); // same aspect ratio as the app (1040x620)
            var interactiveNotebook = notebook.gameObject.AddComponent<WorkNotebook>();
            interactiveNotebook.displayName = "House/object.notebook";
            // (without the desk) the camera faces the screen straight on
            interactiveNotebook.viewPoint = ViewPoint("View_Notebook", notebook,
                notebookScreen.transform.position - notebookScreen.transform.forward * 0.35f + Vector3.up * 0.05f, notebookScreen.transform.position);

            // Router (makes it clear which side is online)
            var router = Box("Router", desk, new Vector3(0.33f, 0.785f, 1.88f), new Vector3(0.2f, 0.05f, 0.13f), mBlack);
            Box("Antenna_1", router.transform, new Vector3(-0.35f, 2.2f, 0.3f), new Vector3(0.06f, 3.6f, 0.12f), mBlack);
            Box("Antenna_2", router.transform, new Vector3(0.35f, 2.2f, 0.3f), new Vector3(0.06f, 3.6f, 0.12f), mBlack);
            var routerLeds = new Renderer[4];
            for (int i = 0; i < 4; i++)
                routerLeds[i] = Box("LED_" + i, router.transform, new Vector3(-0.3f + i * 0.2f, 0f, -0.51f), new Vector3(0.06f, 0.2f, 0.02f), mGreenLed).GetComponent<Renderer>();
            var routerObject = HouseItem(router, HouseObjectType.Router, "House/object.router");

            // The AI's PC (offline): CRT monitor, separate keyboard and mouse, case
            var lumeComputer = Group("AI_PC", desk);
            var monitor = Group("CRT_Monitor", lumeComputer);
            monitor.localPosition = new Vector3(0.78f, 0.76f, 1.62f);
            monitor.localEulerAngles = new Vector3(0f, 14f, 0f); // turned to the chair
            Box("Foot", monitor, new Vector3(0f, 0.015f, 0f), new Vector3(0.24f, 0.03f, 0.2f), mDarkBeige);
            Box("Body", monitor, new Vector3(0f, 0.23f, 0f), new Vector3(0.42f, 0.38f, 0.38f), mBeige);
            Box("Back", monitor, new Vector3(0f, 0.22f, 0.25f), new Vector3(0.3f, 0.28f, 0.14f), mDarkBeige);
            Box("Screen_Bezel", monitor, new Vector3(0f, 0.24f, -0.191f), new Vector3(0.37f, 0.3f, 0.004f), mBlack);
            var aiScreen = Monitor("Screen", monitor, new Vector3(0f, 0.245f, -0.1945f), new Vector2(0.33f, 0.25f), mAIScreen);
            Box("LED_Monitor", monitor, new Vector3(0.16f, 0.07f, -0.192f), new Vector3(0.012f, 0.012f, 0.004f), mGreenLed);
            Box("PC_Keyboard", lumeComputer, new Vector3(0.78f, 0.773f, 1.33f), new Vector3(0.42f, 0.025f, 0.14f), mBeige);
            Box("PC_Mouse", lumeComputer, new Vector3(1.06f, 0.773f, 1.34f), new Vector3(0.06f, 0.025f, 0.1f), mBeige);
            var computerCase = Box("PC_Case", lumeComputer, new Vector3(1.0f, 0.22f, 1.68f), new Vector3(0.2f, 0.44f, 0.45f), mBeige);
            var caseLed = Box("LED_PC_Case", computerCase.transform, new Vector3(0.3f, 0.35f, -0.51f), new Vector3(0.1f, 0.025f, 0.02f), mRedLed);
            // Old webcam on top of the monitor (its light turns on when she asks and the player plugs it in)
            Box("Webcam", lumeComputer, new Vector3(0.78f, 1.205f, 1.53f), new Vector3(0.07f, 0.05f, 0.05f), mBlack);
            var webcamLed = Box("LED_Webcam", lumeComputer, new Vector3(0.80f, 1.205f, 1.5035f), new Vector3(0.01f, 0.01f, 0.003f), mWebcamLed);
            var pcComponent = lumeComputer.gameObject.AddComponent<LumeComputer>();
            pcComponent.displayName = "House/object.lume_pc";
            pcComponent.screen = aiScreen.GetComponent<Renderer>();
            pcComponent.onTexture = LoadPixelTexture(TexturesFolder + "/ai_screen_terminal.png");
            pcComponent.caseLed = caseLed.GetComponent<Renderer>();
            pcComponent.viewPoint = ViewPoint("View_AI_PC", lumeComputer, new Vector3(0.78f, 1.17f, 0.98f), new Vector3(0.78f, 1.0f, 1.43f));
            var mascotNames = new[] { "normal", "happy", "pleading", "sad", "glitched", "offended", "blinking" };
            pcComponent.expressionNames = mascotNames;
            pcComponent.expressions = new Texture2D[mascotNames.Length];
            for (int i = 0; i < mascotNames.Length; i++)
                pcComponent.expressions[i] = LoadReadableSprite(TexturesFolder + "/Mascot/" + mascotNames[i] + ".png");

            // Mug and desk lamp
            Cylinder("Mug", desk, new Vector3(0.02f, 0.81f, 1.38f), 0.045f, 0.1f, mMug);
            var lamp = Group("Desk_Lamp", desk);
            lamp.localPosition = new Vector3(-0.29f, 0.76f, 1.84f);
            // Jointed: base, lower arm leaning back, upper arm coming down to the front, shade aimed at the desk.
            Cylinder("Base", lamp, new Vector3(0f, 0.012f, 0f), 0.075f, 0.024f, mBlack);
            Vector3 baseJoint = new Vector3(0f, 0.03f, 0.01f), elbow = new Vector3(0f, 0.38f, 0.08f), armTip = new Vector3(0f, 0.36f, -0.17f);
            Bar("Lower_Arm", lamp, baseJoint, elbow, 0.016f, mMetal);
            Bar("Upper_Arm", lamp, elbow, armTip, 0.014f, mMetal);
            Sphere("Elbow_Joint", lamp, elbow, Vector3.one * 0.03f, mBlack);
            Sphere("Base_Joint", lamp, baseJoint, Vector3.one * 0.03f, mBlack);
            var lampshade = Cylinder("Lampshade", lamp, armTip + new Vector3(0f, -0.035f, -0.02f), 0.06f, 0.09f, mBlack);
            lampshade.transform.localEulerAngles = new Vector3(-28f, 0f, 0f);
            var lightBulb = Sphere("Light_Bulb", lampshade.transform, new Vector3(0f, -0.9f, 0f), new Vector3(0.6f, 0.4f, 0.6f), mLightBulb);
            // The lamp's light starts inside the shade: shade and bulb must not cast its shadow.
            lampshade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            lightBulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Label(lamp.gameObject, "House/object.lamp");

            // Papers scattered on the desk and sticky notes on the wall next to the CRT
            var mPaper1 = PhotoMat("Paper_1", TexturesFolder + "/Posters/paper_1.png", new Color(0.9f, 0.89f, 0.84f));
            var mPaper2 = PhotoMat("Paper_2", TexturesFolder + "/Posters/paper_2.png", new Color(0.9f, 0.89f, 0.84f));
            var mPostit = PhotoMat("Postit", TexturesFolder + "/Posters/postit.png", new Color(0.91f, 0.84f, 0.42f));
            var papers = Group("Papers", desk);
            Paper("Paper_A", papers, new Vector3(-0.16f, 0.7605f, 1.47f), 12f, mPaper1);
            Paper("Paper_B", papers, new Vector3(-0.04f, 0.7612f, 1.58f), -21f, mPaper2);
            Paper("Paper_C", papers, new Vector3(-0.28f, 0.7619f, 1.5f), 4f, mPaper2);
            Paper("Paper_D", papers, new Vector3(-0.27f, 0.7626f, 1.49f), -7f, mPaper1);
            Label(papers.gameObject, "House/object.papers");
            Monitor("Postit_1", desk, new Vector3(1.08f, 1.2f, 1.992f), new Vector2(0.075f, 0.075f), mPostit).transform.localEulerAngles = new Vector3(0f, 0f, 6f);
            Monitor("Postit_2", desk, new Vector3(1.17f, 1.13f, 1.992f), new Vector2(0.075f, 0.075f), mPostit).transform.localEulerAngles = new Vector3(0f, 0f, -9f);
            Monitor("Postit_3", desk, new Vector3(1.1f, 1.04f, 1.992f), new Vector2(0.075f, 0.075f), mPostit).transform.localEulerAngles = new Vector3(0f, 0f, 3f);

            // Chair
            var chair = Group("Chair");
            chair.localPosition = new Vector3(0.4f, 0f, 0.92f);
            chair.localEulerAngles = new Vector3(0f, -8f, 0f); // facing the desk, between the notebook and her PC
            Cylinder("Base", chair, new Vector3(0f, 0.03f, 0f), 0.28f, 0.04f, mMetal);
            Cylinder("Column", chair, new Vector3(0f, 0.25f, 0f), 0.03f, 0.4f, mMetal);
            Box("Seat", chair, new Vector3(0f, 0.48f, 0f), new Vector3(0.46f, 0.07f, 0.46f), mBlack);
            Box("Backrest", chair, new Vector3(0f, 0.8f, -0.22f), new Vector3(0.44f, 0.55f, 0.06f), mBlack);
            var deskComponent = chair.gameObject.AddComponent<WorkDesk>();
            deskComponent.displayName = "House/object.desk_chair";
            // Sitting: both screens in full (notebook on the left, CRT on the right). Up close: one screen fills the view.
            Transform notebookGlass = notebookScreen.transform, aiGlass = aiScreen.transform;
            Vector3 screensMiddle = (notebookGlass.position + aiGlass.position) * 0.5f;
            Vector3 screensForward = -(notebookGlass.forward + aiGlass.forward).normalized; // where the player looks from
            // The CRT glass sits further forward than the notebook's: the head shifts a little to the notebook's side.
            Vector3 notebookSide = Vector3.ProjectOnPlane(notebookGlass.position - aiGlass.position, Vector3.up).normalized;
            deskComponent.viewPoint = ViewPoint("View_Desk", chair,
                screensMiddle + screensForward * 0.52f + Vector3.up * 0.1f + notebookSide * 0.06f, screensMiddle);
            deskComponent.notebookView = ViewPoint("View_Desk_Notebook", chair,
                notebookGlass.position - notebookGlass.forward * (notebookGlass.lossyScale.x * 0.7f) + Vector3.up * 0.015f, notebookGlass.position);
            deskComponent.pcView = ViewPoint("View_Desk_PC", chair,
                aiGlass.position - aiGlass.forward * 0.23f + Vector3.up * 0.015f, aiGlass.position);
            deskComponent.notebook = interactiveNotebook;
            deskComponent.lumeComputer = pcComponent;
            interactiveNotebook.desk = deskComponent;
            pcComponent.desk = deskComponent;
            // In the editor (outside Play) the screens already show their content, to see the result without running the game.
            var preview = chair.gameObject.AddComponent<ScreenPreview>();
            preview.notebook = interactiveNotebook;
            preview.lumeComputer = pcComponent;

            // ---------- Bed (west wall) ----------
            var bed = Group("Bed");
            Box("Structure", bed, new Vector3(-1.98f, 0.15f, 0.98f), new Vector3(1.0f, 0.3f, 2.0f), mWood);
            Box("Headboard", bed, new Vector3(-1.98f, 0.45f, 1.97f), new Vector3(1.0f, 0.9f, 0.05f), mWood);
            Box("Mattress", bed, new Vector3(-1.98f, 0.39f, 0.97f), new Vector3(0.94f, 0.18f, 1.9f), mMattress);
            Box("Pillow", bed, new Vector3(-1.98f, 0.53f, 1.72f), new Vector3(0.6f, 0.1f, 0.32f), mPillow);
            Box("Blanket", bed, new Vector3(-1.98f, 0.49f, 0.62f), new Vector3(0.97f, 0.05f, 1.15f), mBlanket);
            var bedObject = HouseItem(bed.gameObject, HouseObjectType.Bed, "House/object.bed");
            var created = Box("Nightstand", bed, new Vector3(-1.22f, 0.25f, 1.78f), new Vector3(0.4f, 0.5f, 0.4f), mWood);
            Label(created, "House/object.nightstand");

            // ---------- 3D printer table (southwest corner) ----------
            var printerTable = Group("Printer3D_Table");
            SimpleTable(printerTable, new Vector3(-1.95f, 0f, -1.65f), new Vector2(1.0f, 0.6f), 0.76f, mWood, mMetal);
            var printer = Group("Printer3D", printerTable);
            printer.localPosition = new Vector3(-2.1f, 0.76f, -1.65f);
            Box("Base", printer, new Vector3(0f, 0.025f, 0f), new Vector3(0.42f, 0.05f, 0.42f), mMetal);
            float[] corners = { -0.19f, 0.19f };
            foreach (float px in corners)
            foreach (float pz in corners)
                Box("Column", printer, new Vector3(px, 0.28f, pz), new Vector3(0.03f, 0.46f, 0.03f), mMetal);
            Box("Top_Front", printer, new Vector3(0f, 0.51f, -0.19f), new Vector3(0.41f, 0.03f, 0.03f), mMetal);
            Box("Top_Back", printer, new Vector3(0f, 0.51f, 0.19f), new Vector3(0.41f, 0.03f, 0.03f), mMetal);
            Box("Top_Left", printer, new Vector3(-0.19f, 0.51f, 0f), new Vector3(0.03f, 0.03f, 0.41f), mMetal);
            Box("Top_Right", printer, new Vector3(0.19f, 0.51f, 0f), new Vector3(0.03f, 0.03f, 0.41f), mMetal);
            Box("Heated_Bed", printer, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.01f, 0.3f), mBlack);
            Box("X_Axis", printer, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.02f, 0.02f), mMetal);
            var printHead = Box("Print_Head", printer, new Vector3(0.05f, 0.32f, 0f), new Vector3(0.07f, 0.07f, 0.06f), mDarkBeige);
            var oldPart = Box("Printed_Part", printer, new Vector3(0f, 0.15f, 0f), new Vector3(0.06f, 0.05f, 0.06f), mFilament);
            var printerPanel = Box("Panel", printer, new Vector3(0.12f, 0.04f, -0.215f), new Vector3(0.1f, 0.04f, 0.01f), mGreenLed);
            var printerComponent = printer.gameObject.AddComponent<Printer3D>();
            printerComponent.displayName = "House/object.printer";
            printerComponent.printHead = printHead.transform;
            var deskPoint = new GameObject("Desk_Point").transform;
            deskPoint.SetParent(printer, false);
            deskPoint.localPosition = new Vector3(0f, 0.125f, 0f);
            printerComponent.deskPoint = deskPoint;
            printerComponent.oldPart = oldPart;
            printerComponent.partMaterial = mWhite;
            printerComponent.materialIris = mIris;
            printerComponent.pupilMaterial = mBlack;
            printerComponent.panel = printerPanel.GetComponent<Renderer>();
            var spool = Cylinder("Filament_Spool", printerTable, new Vector3(-1.62f, 0.86f, -1.65f), 0.1f, 0.06f, mFilament);
            spool.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
            Label(spool, "House/object.filament");

            // ---------- TV and game console corner (southeast corner) ----------
            var tvCorner = Group("TV_Corner");
            var rack = Box("Rack", tvCorner, new Vector3(1.35f, 0.225f, -1.78f), new Vector3(1.2f, 0.45f, 0.4f), mWood);
            Label(rack, "House/object.tv_stand");
            var tv = Group("CRT_TV", tvCorner);
            tv.localPosition = new Vector3(1.25f, 0.45f, -1.76f);
            Box("Body", tv, new Vector3(0f, 0.24f, 0f), new Vector3(0.6f, 0.48f, 0.42f), mBlack);
            Box("Back", tv, new Vector3(0f, 0.23f, -0.16f), new Vector3(0.44f, 0.36f, 0.12f), mBlack);
            var tvScreen = Monitor("Screen", tv, new Vector3(0f, 0.26f, 0.2105f), new Vector2(0.46f, 0.34f), mTVScreen, 180f);
            var interactiveTV = tv.gameObject.AddComponent<InteractiveTV>();
            interactiveTV.displayName = "House/object.tv";
            interactiveTV.screen = tvScreen.GetComponent<Renderer>();
            // as if sitting on the beanbag
            interactiveTV.viewPoint = ViewPoint("View_TV", tv, new Vector3(1.25f, 0.98f, -0.72f), new Vector3(1.25f, 0.71f, -1.55f));
            interactiveTV.channels = new Texture[]
            {
                LoadPixelTexture(TexturesFolder + "/tv_screen.png"),
                LoadPixelTexture(TexturesFolder + "/tv_screen_warning.png"),
                null, // static
            };
            interactiveTV.channelNames = new[] { "House/tv.news", "House/tv.public", "" };
            interactiveTV.newsByDay = new Texture[]
            {
                LoadPixelTexture(TexturesFolder + "/News/news_day1.png"),
                LoadPixelTexture(TexturesFolder + "/News/news_day2.png"),
                LoadPixelTexture(TexturesFolder + "/News/news_day3.png"),
            };
            var videoGame = Group("Game_Console", tvCorner);
            videoGame.localPosition = new Vector3(1.75f, 0.45f, -1.72f);
            Box("Console", videoGame, new Vector3(0f, 0.035f, 0f), new Vector3(0.3f, 0.07f, 0.22f), mDarkBeige);
            Box("LED", videoGame, new Vector3(0.11f, 0.04f, 0.111f), new Vector3(0.015f, 0.01f, 0.004f), mRedLed);
            Box("Controller_1", videoGame, new Vector3(-0.05f, 0.015f, 0.17f), new Vector3(0.14f, 0.03f, 0.08f), mBlack);
            var videoGameComponent = videoGame.gameObject.AddComponent<VideoGame>();
            videoGameComponent.displayName = "House/object.console";
            videoGameComponent.tv = interactiveTV;
            AimArea(videoGame, tvCorner, new Vector3(1.76f, 0.58f, -1.66f), new Vector3(0.38f, 0.32f, 0.46f));
            Box("Rug", tvCorner, new Vector3(1.35f, 0.005f, -0.75f), new Vector3(1.6f, 0.01f, 1.2f), mRug);
            var beanbag = Sphere("Beanbag", tvCorner, new Vector3(1.35f, 0.2f, -0.45f), new Vector3(0.75f, 0.42f, 0.75f), mBeanbag);
            Label(beanbag, "House/object.beanbag");
            var controller2 = Box("Controller_2", tvCorner, new Vector3(1.0f, 0.025f, -0.7f), new Vector3(0.14f, 0.03f, 0.08f), mBlack);
            controller2.transform.localEulerAngles = new Vector3(0f, 25f, 0f);
            var controllerComponent = controller2.AddComponent<VideoGame>();
            controllerComponent.displayName = "House/object.controller";
            controllerComponent.redirectTo = videoGameComponent;
            AimArea(controller2.transform, tvCorner, new Vector3(1.0f, 0.08f, -0.7f), new Vector3(0.34f, 0.16f, 0.3f));

            // ---------- City outside (concrete jungle) ----------
            var city = Group("City");
            // The apartment is the penthouse of a 22-story building: bedroom floor = y 0, street = y -70.
            // Buildings in front stay below the window (their roofs are visible); the ones behind rise and close the horizon.
            const float streetY = -70f;
            Box("Street_Ground", city, new Vector3(45f, streetY, 0f), new Vector3(170f, 0.1f, 210f), mGround);
            var random = new System.Random(7);
            Material[] concretes = { mConcrete1, mConcrete2, mConcrete3 };
            var allWindows = new List<Vector3>();  // dark glass (always visible; makes them look like buildings by day)
            var litWindows = new List<Vector3>(); // night only, slightly in front of the glass
            for (int line = 0; line < 6; line++)
            for (int column = 0; column < 12; column++)
            {
                float x = 16f + line * 11f + (float)random.NextDouble() * 4f;
                float z = -60f + column * 11f + (float)random.NextDouble() * 4f;
                float height = 28f + (float)random.NextDouble() * (30f + line * 17f);
                float width = 6f + (float)random.NextDouble() * 3f;
                var building = Box("Building", city, new Vector3(x, streetY + height * 0.5f, z),
                    new Vector3(width, height, width), concretes[random.Next(concretes.Length)]);
                Object.DestroyImmediate(building.GetComponent<Collider>());
                building.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; // do not block the sun
                building.isStatic = true;

                // Roofs visible from up there: water tank and machine room on buildings lower than the bedroom
                float topBar = streetY + height;
                if (topBar < -1f)
                {
                    float ox = ((float)random.NextDouble() - 0.5f) * (width - 2.5f);
                    float oz = ((float)random.NextDouble() - 0.5f) * (width - 2.5f);
                    var waterTank = Box("Water_Tank", city, new Vector3(x + ox, topBar + 0.9f, z + oz), new Vector3(2.2f, 1.8f, 2.2f), mConcrete3);
                    Object.DestroyImmediate(waterTank.GetComponent<Collider>());
                    var computers = Box("Machine_Room", city, new Vector3(x - ox * 0.5f, topBar + 1.2f, z - oz), new Vector3(1.8f, 2.4f, 2.6f), mConcrete2);
                    Object.DestroyImmediate(computers.GetComponent<Collider>());
                    waterTank.isStatic = computers.isStatic = true;
                }

                // Windows on the facade facing the bedroom (-X); some light up at night
                float faceX = x - width * 0.5f - 0.03f;
                for (float y = streetY + 2.5f; y < streetY + height - 1.5f; y += 3f)
                for (float dz = -width * 0.5f + 1f; dz < width * 0.5f - 0.8f; dz += 1.6f)
                {
                    allWindows.Add(new Vector3(faceX, y, z + dz));
                    if (random.NextDouble() < 0.3) litWindows.Add(new Vector3(faceX - 0.03f, y, z + dz));
                }
            }
            var mBuildingGlass = Mat("Building_Glass", new Color(0.16f, 0.19f, 0.23f), 0.8f);
            CreateWestFacingQuads("Building_Windows", city, allWindows, new Vector2(0.9f, 1.1f), mBuildingGlass);
            var mLitWindow = GlowMat("Night_Lit_Window", new Color(1f, 0.74f, 0.38f));
            var cityLights = CreateWestFacingQuads("Night_Lit_Windows", city, litWindows,
                new Vector2(0.9f, 1.1f), mLitWindow);

            // ---------- The building itself (22-story tower under the apartment and the hallway) ----------
            var ownBuilding = Group("Own_Building");
            float towerHeight = -0.3f - streetY;
            Box("Tower_Apartment", ownBuilding, new Vector3(0f, streetY + towerHeight * 0.5f, -2.1f), new Vector3(5.6f, towerHeight, 8.8f), mConcrete1);
            Box("Tower_Hallway", ownBuilding, new Vector3(6.05f, streetY + towerHeight * 0.5f, -3.375f), new Vector3(6.5f, towerHeight, 2.25f), mConcrete1);
            // East facade (the one with the windows): the slab of each floor and the windows of the apartments below
            for (int floor = 1; floor <= 22; floor++)
            {
                float slabY = -floor * 3.05f;
                Box("Slab_" + floor, ownBuilding, new Vector3(2.85f, slabY, -2.1f), new Vector3(0.1f, 0.22f, 8.8f), mConcrete3);
                Box("Bedroom_Window_" + floor, ownBuilding, new Vector3(2.81f, slabY + 1.5f, 0.8f), new Vector3(0.02f, 1.1f, 1.2f), mBuildingGlass);
                Box("Kitchen_Window_" + floor, ownBuilding, new Vector3(2.81f, slabY + 1.5f, -4.9f), new Vector3(0.02f, 1.1f, 1.0f), mBuildingGlass);
            }

            // ---------- Rest of the home (south of the bedroom): hallway, kitchen and bathroom ----------
            var houseObjects = new List<HouseObject> { windowObject, routerObject, bedObject, cigaretteObject };
            var home = Group("Home");
            // Area: x -2.5 to 2.5; z -2.3 to -6.2. Bathroom in the northwest corner (x -2.5 to -0.96; z -2.3 to -4.34).
            Box("Floor_Home", home, new Vector3(0f, -0.15f, -4.35f), new Vector3(5.6f, 0.3f, 4.1f), mCeramicFloor);
            Box("Ceiling_Home", home, new Vector3(0f, 2.75f, -4.35f), new Vector3(5.6f, 0.3f, 4.1f), mCeiling);
            Box("Wall_West_Bathroom", home, new Vector3(-2.65f, 1.3f, -3.35f), new Vector3(0.3f, 3.0f, 2.1f), mTile);
            Box("Wall_West_Kitchen", home, new Vector3(-2.65f, 1.3f, -5.4f), new Vector3(0.3f, 3.0f, 2.0f), mWall);
            Box("Wall_South_Home", home, new Vector3(0f, 1.3f, -6.35f), new Vector3(5.6f, 3.0f, 0.3f), mWall);
            // East wall with the kitchen window (z -5.4 to -4.4; height 0.9 to 2.0)
            // ...and the apartment doorway (z -2.7 to -3.6; height 2.05), which leads to the building hallway.
            Box("Wall_East_Home_Lower", home, new Vector3(2.65f, 0.3f, -4.975f), new Vector3(0.3f, 1.2f, 2.75f), mWall);
            Box("Wall_East_Home_Upper", home, new Vector3(2.65f, 2.45f, -4.975f), new Vector3(0.3f, 0.9f, 2.75f), mWall);
            Box("Wall_East_Home_South", home, new Vector3(2.65f, 1.45f, -5.875f), new Vector3(0.3f, 1.1f, 0.95f), mWall);
            Box("Wall_East_Home_North", home, new Vector3(2.65f, 1.45f, -4.0f), new Vector3(0.3f, 1.1f, 0.8f), mWall);
            Box("Wall_East_Home_Pillar", home, new Vector3(2.65f, 0.875f, -2.5f), new Vector3(0.3f, 2.35f, 0.4f), mWall);
            Box("Wall_East_Home_Above_Door", home, new Vector3(2.65f, 2.475f, -2.95f), new Vector3(0.3f, 0.85f, 1.3f), mWall);
            var kitchenWindow = Group("Kitchen_Window", home);
            Box("Sill", kitchenWindow, new Vector3(2.5f, 0.91f, -4.9f), new Vector3(0.36f, 0.04f, 1.1f), mFrame);
            Box("Upright", kitchenWindow, new Vector3(2.55f, 1.45f, -4.9f), new Vector3(0.06f, 1.1f, 0.04f), mFrame);
            Box("Trim_Top", kitchenWindow, new Vector3(2.52f, 2.0f, -4.9f), new Vector3(0.08f, 0.04f, 1.04f), mFrame);
            var windowAim2 = new GameObject("Aim_Kitchen_Window");
            windowAim2.transform.SetParent(kitchenWindow, false);
            windowAim2.transform.localPosition = new Vector3(2.55f, 1.45f, -4.9f);
            var trigger2 = windowAim2.AddComponent<BoxCollider>();
            trigger2.size = new Vector3(0.1f, 1.1f, 1.0f);
            trigger2.isTrigger = true;
            houseObjects.Add(HouseItem(windowAim2, HouseObjectType.Window, "House/object.kitchen_window"));

            // Bathroom partition (x -0.9) with a doorway (z -3.35 to -2.55)
            Box("Partition_North", home, new Vector3(-0.9f, 1.3f, -2.425f), new Vector3(0.12f, 3.0f, 0.25f), mWall);
            Box("Partition_South", home, new Vector3(-0.9f, 1.3f, -3.905f), new Vector3(0.12f, 3.0f, 1.11f), mWall);
            Box("Partition_Top", home, new Vector3(-0.9f, 2.475f, -2.95f), new Vector3(0.12f, 0.85f, 0.8f), mWall);
            Box("Wall_South_Bathroom", home, new Vector3(-1.67f, 1.3f, -4.4f), new Vector3(1.66f, 3.0f, 0.12f), mTile);
            Box("Bathroom_Frame", home, new Vector3(-0.83f, 2.07f, -2.95f), new Vector3(0.03f, 0.04f, 0.84f), mFrame);

            // Bathroom
            var bathroom = Group("Bathroom", home);
            var box = Box("Shower_Stall", bathroom, new Vector3(-2.1f, 0.03f, -3.9f), new Vector3(0.75f, 0.06f, 0.75f), mWhite);
            Box("Shower", bathroom, new Vector3(-2.44f, 2.05f, -3.9f), new Vector3(0.12f, 0.05f, 0.14f), mSteel);
            Box("Pipe", bathroom, new Vector3(-2.48f, 1.6f, -3.9f), new Vector3(0.03f, 0.9f, 0.03f), mSteel);
            var showerAim = new GameObject("Aim_Shower");
            showerAim.transform.SetParent(bathroom, false);
            showerAim.transform.localPosition = new Vector3(-2.1f, 1.1f, -3.9f);
            var showerTrigger = showerAim.AddComponent<BoxCollider>();
            showerTrigger.size = new Vector3(0.7f, 2.0f, 0.7f);
            showerTrigger.isTrigger = true;
            houseObjects.Add(HouseItem(showerAim, HouseObjectType.Shower, "House/object.shower"));
            var sink = Box("Bathroom_Sink", bathroom, new Vector3(-1.45f, 0.84f, -4.12f), new Vector3(0.5f, 0.12f, 0.38f), mWhite);
            Box("Sink_Pedestal", bathroom, new Vector3(-1.45f, 0.4f, -4.2f), new Vector3(0.16f, 0.78f, 0.16f), mWhite);
            Box("Faucet", bathroom, new Vector3(-1.45f, 0.95f, -4.26f), new Vector3(0.03f, 0.1f, 0.06f), mSteel);
            houseObjects.Add(HouseItem(sink, HouseObjectType.Sink, "House/object.bathroom_sink"));
            var mirror = Box("Mirror", bathroom, new Vector3(-1.45f, 1.55f, -4.33f), new Vector3(0.45f, 0.6f, 0.02f), mMirror);
            houseObjects.Add(HouseItem(mirror, HouseObjectType.Mirror, "House/object.mirror"));
            // On the wall with the doorway, facing the shower: next to the sink there is no room, and behind the shower it could not be aimed at.
            var smallCabinet = Box("Medicine_Cabinet", bathroom, new Vector3(-1.02f, 1.5f, -3.68f), new Vector3(0.36f, 0.46f, 0.12f), mWhite);
            smallCabinet.transform.localEulerAngles = new Vector3(0f, -90f, 0f);
            Box("Cross", smallCabinet.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.3f, 0.08f, 0.1f), mRedLed);
            Box("Cross_V", smallCabinet.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.08f, 0.24f, 0.1f), mRedLed);
            houseObjects.Add(HouseItem(smallCabinet, HouseObjectType.Medicine, "House/object.medicine_cabinet"));
            var toilet = Box("Toilet", bathroom, new Vector3(-2.2f, 0.2f, -2.75f), new Vector3(0.38f, 0.4f, 0.5f), mWhite);
            Box("Toilet_Tank", bathroom, new Vector3(-2.42f, 0.6f, -2.75f), new Vector3(0.14f, 0.4f, 0.42f), mWhite);
            Label(toilet, "House/object.toilet");

            // Kitchen
            var kitchen = Group("Kitchen", home);
            Box("Counter", kitchen, new Vector3(-1.05f, 0.44f, -5.9f), new Vector3(2.7f, 0.88f, 0.6f), mWood);
            Box("Countertop", kitchen, new Vector3(-1.05f, 0.9f, -5.9f), new Vector3(2.74f, 0.04f, 0.64f), mSteel);
            var kitchenSink = Box("Basin", kitchen, new Vector3(-1.7f, 0.915f, -5.88f), new Vector3(0.5f, 0.02f, 0.38f), mMetal);
            Box("Kitchen_Faucet", kitchen, new Vector3(-1.7f, 1.02f, -6.12f), new Vector3(0.03f, 0.2f, 0.03f), mSteel);
            Label(kitchenSink, "House/object.kitchen_sink");
            var stove = Box("Stove", kitchen, new Vector3(0.6f, 0.45f, -5.9f), new Vector3(0.6f, 0.9f, 0.6f), mWhite);
            Box("Stovetop", kitchen, new Vector3(0.6f, 0.91f, -5.9f), new Vector3(0.58f, 0.02f, 0.58f), mBlack);
            Label(stove, "House/object.stove");
            var coffeeMaker = Box("Coffee_Maker", kitchen, new Vector3(-0.4f, 1.05f, -6.0f), new Vector3(0.2f, 0.26f, 0.2f), mBlack);
            Cylinder("Carafe", kitchen, new Vector3(-0.4f, 0.98f, -5.92f), 0.06f, 0.12f, mSteel);
            houseObjects.Add(HouseItem(coffeeMaker, HouseObjectType.CoffeeMaker, "House/object.coffee_maker"));
            Cylinder("Kitchen_Mug", kitchen, new Vector3(-0.15f, 0.96f, -5.85f), 0.045f, 0.1f, mMug);
            var fridge = Box("Fridge", kitchen, new Vector3(-2.12f, 0.9f, -4.95f), new Vector3(0.66f, 1.8f, 0.66f), mWhite);
            Box("Pull_Handle", fridge.transform, new Vector3(0.52f, 0.1f, 0.3f), new Vector3(0.04f, 0.25f, 0.06f), mSteel);
            Box("Freezer_Divider", fridge.transform, new Vector3(0.51f, 0.22f, 0f), new Vector3(0.02f, 0.01f, 0.96f), mMetal);
            houseObjects.Add(HouseItem(fridge, HouseObjectType.Fridge, "House/object.fridge"));
            var kitchenTable = Group("Kitchen_Table", kitchen);
            SimpleTable(kitchenTable, new Vector3(1.4f, 0f, -4.9f), new Vector2(0.9f, 0.7f), 0.75f, mLightWood, mMetal);
            Box("Bills", kitchenTable, new Vector3(1.3f, 0.755f, -4.85f), new Vector3(0.21f, 0.004f, 0.3f), mPaper);
            Label(kitchenTable.gameObject, "House/object.kitchen_table");
            var kitchenChair = Group("Kitchen_Chair", kitchen);
            Box("Seat", kitchenChair, new Vector3(1.4f, 0.45f, -4.3f), new Vector3(0.42f, 0.05f, 0.42f), mWood);
            Box("Backrest", kitchenChair, new Vector3(1.4f, 0.72f, -4.1f), new Vector3(0.42f, 0.5f, 0.04f), mWood);
            Box("Legs", kitchenChair, new Vector3(1.4f, 0.22f, -4.3f), new Vector3(0.36f, 0.44f, 0.36f), mMetal);

            // Apartment door (2201), on the east wall of the home hallway. Hinge on the north side; opens inward.
            var apartmentHinge = Group("Apartment_Door", home);
            apartmentHinge.localPosition = new Vector3(2.53f, 0f, -2.7f);
            Box("Door_Leaf", apartmentHinge, new Vector3(0f, 1.025f, -0.45f), new Vector3(0.05f, 2.05f, 0.9f), mDoor);
            Box("Handle_Inside", apartmentHinge, new Vector3(-0.05f, 1.0f, -0.8f), new Vector3(0.06f, 0.02f, 0.12f), mMetal);
            Box("Handle_Outside", apartmentHinge, new Vector3(0.05f, 1.0f, -0.8f), new Vector3(0.06f, 0.02f, 0.12f), mMetal);
            // On the leaf itself, so it turns with the door (loose in the doorway it floated and blocked the way).
            Box("Number_2201", apartmentHinge, new Vector3(0.03f, 1.6f, -0.45f), new Vector3(0.01f, 0.08f, 0.2f), mSteel);
            Box("Chain", apartmentHinge, new Vector3(-0.035f, 1.35f, -0.72f), new Vector3(0.01f, 0.03f, 0.18f), mSteel);
            var apartmentDoor = apartmentHinge.gameObject.AddComponent<ApartmentDoor>();
            apartmentDoor.displayName = "House/object.apartment_door";
            apartmentDoor.hinge = apartmentHinge;
            apartmentDoor.openAngle = 95f;
            apartmentDoor.open = false;
            Box("Apartment_Frame", home, new Vector3(2.48f, 2.07f, -3.15f), new Vector3(0.04f, 0.05f, 1.0f), mFrame);

            // ---------- 22nd floor hallway (penthouse): elevator, stairs and the neighbor in 2202 ----------
            // Area: x 2.8 to 9.0; z -2.55 to -4.2. Narrow on purpose: nothing blocks the view from the windows.
            var hallway = Group("Building_Hallway");
            Box("Floor_Hallway", hallway, new Vector3(5.9f, -0.15f, -3.375f), new Vector3(6.2f, 0.3f, 1.65f), mCeramicFloor);
            Box("Ceiling_Hallway", hallway, new Vector3(5.9f, 2.75f, -3.375f), new Vector3(6.2f, 0.3f, 1.65f), mCeiling);
            Box("Wall_North_Hallway", hallway, new Vector3(5.975f, 1.3f, -2.4f), new Vector3(6.65f, 3.0f, 0.3f), mWall);
            // The south wall has an opening (x 7.6 to 9.0) to the corridors that go around the apartment.
            Box("Wall_South_Hallway", hallway, new Vector3(5.125f, 1.3f, -4.35f), new Vector3(4.95f, 3.0f, 0.3f), mWall);
            Box("Wall_Hallway_End", hallway, new Vector3(9.15f, 1.3f, -3.375f), new Vector3(0.3f, 3.0f, 2.25f), mWall);
            Box("Doormat", hallway, new Vector3(3.15f, 0.01f, -3.15f), new Vector3(0.45f, 0.02f, 0.8f), mBlanket);

            // Elevator (north wall)
            var elevator = Group("Elevator", hallway);
            Box("Elevator_Frame", elevator, new Vector3(5.0f, 1.1f, -2.56f), new Vector3(1.2f, 2.25f, 0.04f), mMetal);
            Box("Elevator_Doors", elevator, new Vector3(5.0f, 1.05f, -2.585f), new Vector3(1.0f, 2.1f, 0.02f), mSteel);
            Box("Elevator_Gap", elevator, new Vector3(5.0f, 1.05f, -2.597f), new Vector3(0.01f, 2.1f, 0.005f), mMetal);
            Box("Floor_Display_22", elevator, new Vector3(5.0f, 2.32f, -2.575f), new Vector3(0.28f, 0.1f, 0.02f), mRedLed);
            Box("Call_Button", elevator, new Vector3(5.8f, 1.15f, -2.575f), new Vector3(0.07f, 0.12f, 0.02f), mSteel);
            var elevatorObject = elevator.gameObject.AddComponent<BuildingObject>();
            elevatorObject.displayName = "House/object.elevator";
            elevatorObject.action = "House/action.elevator";
            elevatorObject.thoughtsByDay = new[]
            {
                "House/thought.elevator.day1",
                "House/thought.elevator.day2",
                "House/thought.elevator.day3",
            };
            elevatorObject.paranoia = 2f;

            // Fire stairs (end of the hallway)
            var stairs = Group("Stairs", hallway);
            Box("Fire_Door", stairs, new Vector3(8.98f, 1.025f, -3.375f), new Vector3(0.05f, 2.05f, 0.9f), mMetal);
            Box("Panic_Bar", stairs, new Vector3(8.95f, 1.0f, -3.375f), new Vector3(0.03f, 0.05f, 0.7f), mSteel);
            Box("Exit_Sign", stairs, new Vector3(8.97f, 2.25f, -3.375f), new Vector3(0.02f, 0.14f, 0.42f), mGreenLed);
            var stairsObject = stairs.gameObject.AddComponent<BuildingObject>();
            stairsObject.displayName = "House/object.stairs";
            stairsObject.action = "House/action.stairs";
            stairsObject.thoughtsByDay = new[]
            {
                "House/thought.stairs.day1",
                "House/thought.stairs.day2",
                "House/thought.stairs.day3",
            };

            // Neighbor's door (south wall)
            var neighbor = Group("Apartment_2202", hallway);
            Box("Door_2202", neighbor, new Vector3(6.9f, 1.025f, -4.18f), new Vector3(0.9f, 2.05f, 0.05f), mDoor);
            Box("Handle_2202", neighbor, new Vector3(7.25f, 1.0f, -4.14f), new Vector3(0.12f, 0.02f, 0.06f), mMetal);
            Box("Number_2202", neighbor, new Vector3(6.9f, 1.75f, -4.15f), new Vector3(0.2f, 0.08f, 0.01f), mSteel);
            var neighborObject = neighbor.gameObject.AddComponent<BuildingObject>();
            neighborObject.displayName = "House/object.neighbor";
            neighborObject.action = "House/action.neighbor";
            neighborObject.thoughtsByDay = new[]
            {
                "House/thought.neighbor.day1",
                "House/thought.neighbor.day2",
                "House/thought.neighbor.day3",
            };

            var corridorLights = Corridors(hallway, streetY, mWall, mCeramicFloor, mCeiling, mFrame, mDoor, mSteel, mMetal, mConcrete1, mLightBulb);

            var hallwayLight = NewLight("Hallway_Light", hallway, LightType.Point, new Vector3(5.9f, 2.35f, -3.375f), new Color(0.82f, 0.92f, 1f), 1.1f, 4.5f);
            Cylinder("Ceiling_Lamp_Hallway", hallway, new Vector3(5.9f, 2.58f, -3.375f), 0.16f, 0.06f, mLightBulb);

            // Bedroom calendar (north wall, next to the desk)
            var calendar = Monitor("Calendar", bedroom, new Vector3(-0.85f, 1.55f, 1.995f), new Vector2(0.3f, 0.4f),
                PhotoMat("Calendar", TexturesFolder + "/calendar.png", new Color(0.88f, 0.85f, 0.78f)));
            var calendarColumn = calendar.AddComponent<BoxCollider>();
            calendarColumn.size = new Vector3(1f, 1f, 0.05f);
            houseObjects.Add(HouseItem(calendar, HouseObjectType.Calendar, "House/object.calendar"));

            // Posters (made by Tools/make_posters.py): one above the headboard, another to the right of the desk
            var cityPoster = Monitor("Poster_Blue_Night", bedroom, new Vector3(-1.98f, 1.56f, 1.993f), new Vector2(0.42f, 0.595f),
                PhotoMat("Poster_City", TexturesFolder + "/Posters/poster_city.png", new Color(0.1f, 0.14f, 0.3f)));
            Label(cityPoster, "House/object.city_poster");
            cityPoster.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.05f);
            var signalPoster = Monitor("Poster_Signal", bedroom, new Vector3(1.78f, 1.6f, 1.993f), new Vector2(0.4f, 0.567f),
                PhotoMat("Poster_Signal", TexturesFolder + "/Posters/poster_signal.png", new Color(0.3f, 0.12f, 0.3f)));
            Label(signalPoster, "House/object.signal_poster");
            signalPoster.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.05f);

            // Shelf above the desk, with books and a box
            var shelf = Group("Shelf", bedroom);
            var mShelf = mLightWood;
            Box("Board", shelf, new Vector3(0.1f, 1.9f, 1.88f), new Vector3(1.1f, 0.025f, 0.22f), mShelf);
            Box("Support_Left", shelf, new Vector3(-0.35f, 1.85f, 1.97f), new Vector3(0.02f, 0.1f, 0.04f), mMetal);
            Box("Support_Right", shelf, new Vector3(0.55f, 1.85f, 1.97f), new Vector3(0.02f, 0.1f, 0.04f), mMetal);
            Color[] bookColors =
            {
                new Color(0.45f, 0.12f, 0.1f), new Color(0.12f, 0.2f, 0.35f), new Color(0.75f, 0.68f, 0.5f), new Color(0.15f, 0.3f, 0.2f),
                new Color(0.2f, 0.2f, 0.22f), new Color(0.55f, 0.35f, 0.15f), new Color(0.12f, 0.2f, 0.35f), new Color(0.6f, 0.58f, 0.55f),
            };
            float bookX = -0.4f;
            for (int i = 0; i < bookColors.Length; i++)
            {
                float thickness = 0.025f + (i * 7 % 4) * 0.008f, height = 0.17f + (i * 5 % 3) * 0.03f;
                var book = Box("Book_" + i, shelf, new Vector3(bookX + thickness * 0.5f, 1.9125f + height * 0.5f, 1.87f),
                    new Vector3(thickness, height, 0.15f + (i % 2) * 0.02f), Mat("Book_" + i, bookColors[i], 0.2f));
                if (i == bookColors.Length - 1) // the last one leaning on the previous one
                {
                    book.transform.localEulerAngles = new Vector3(0f, 0f, 18f);
                    book.transform.localPosition += new Vector3(0.03f, -0.005f, 0f);
                }
                bookX += thickness + 0.002f;
            }
            Box("Cardboard_Box", shelf, new Vector3(0.42f, 1.985f, 1.88f), new Vector3(0.2f, 0.145f, 0.18f), Mat("Cardboard", new Color(0.55f, 0.42f, 0.28f), 0.1f));
            Label(shelf.gameObject, "House/object.shelf");

            // Where the player wakes up (beside the bed)
            var wakePoint = new GameObject("Wake_Up_Point").transform;
            wakePoint.position = new Vector3(-1.15f, 0f, 0.45f);
            wakePoint.rotation = Quaternion.Euler(0f, 60f, 0f);

            // ---------- Lights ----------
            var lights = Group("Lights");
            var sun = NewLight("Sun", lights, LightType.Directional, Vector3.zero, new Color(1f, 0.92f, 0.8f), 2.2f, 0f);
            sun.transform.localEulerAngles = new Vector3(28f, -100f, 0f);
            sun.shadows = LightShadows.Soft;

            var lampLight = NewLight("Desk_Lamp_Light", lights, LightType.Spot, new Vector3(-0.29f, 1.08f, 1.64f),
                new Color(1f, 0.78f, 0.5f), 2.5f, 3f);
            lampLight.transform.localEulerAngles = new Vector3(70f, 0f, 0f);
            lampLight.spotAngle = 95f;
            lampLight.shadows = LightShadows.Soft;

            // Daylight coming in through the window (day only): makes the window side brighter than the back of the room
            var skyLight = NewLight("Window_Daylight", lights, LightType.Spot, new Vector3(2.45f, 1.55f, 0.8f),
                new Color(0.78f, 0.86f, 1f), 1.4f, 6.5f);
            skyLight.transform.localEulerAngles = new Vector3(18f, -90f, 0f);
            skyLight.spotAngle = 130f;
            skyLight.innerSpotAngle = 40f;

            var aiGlow = NewLight("AI_Screen_Glow", lights, LightType.Point, new Vector3(0.78f, 1.12f, 1.12f), new Color(0.45f, 1f, 0.75f), 0.6f, 1.8f);
            var notebookGlow = NewLight("Notebook_Glow", lights, LightType.Point, new Vector3(0.33f, 0.98f, 1.22f), new Color(0.5f, 0.65f, 1f), 0.4f, 1.2f);
            var tvGlow = NewLight("TV_Glow", lights, LightType.Point, new Vector3(1.25f, 0.8f, -1.25f), new Color(0.45f, 0.6f, 1f), 0.5f, 2f);
            interactiveTV.glow = tvGlow;
            var kitchenLight = NewLight("Kitchen_Light", lights, LightType.Point, new Vector3(0.2f, 2.4f, -5.0f), new Color(1f, 0.85f, 0.62f), 1.6f, 5.5f);
            kitchenLight.shadows = LightShadows.Soft;
            var bathroomLight = NewLight("Bathroom_Light", lights, LightType.Point, new Vector3(-1.7f, 2.3f, -3.3f), new Color(0.85f, 0.95f, 1f), 1.1f, 2.6f);
            var kitchenSkyLight = NewLight("Kitchen_Window_Daylight", lights, LightType.Spot, new Vector3(2.45f, 1.55f, -4.9f),
                new Color(0.78f, 0.86f, 1f), 1.2f, 6f);
            kitchenSkyLight.transform.localEulerAngles = new Vector3(18f, -90f, 0f);
            kitchenSkyLight.spotAngle = 130f;
            kitchenSkyLight.innerSpotAngle = 40f;
            // Menu only: moonlight through the window (the frame draws a cross on the floor) and the cold glow of the CRT on standby.
            var windowMenuLight = NewLight("Menu_Window_Light", lights, LightType.Spot, new Vector3(3.7f, 2.2f, 0.85f),
                new Color(0.45f, 0.58f, 1f), 28f, 10f);
            windowMenuLight.transform.rotation = Quaternion.LookRotation(new Vector3(-0.5f, 0f, 0.9f) - windowMenuLight.transform.position);
            windowMenuLight.spotAngle = 38f;
            windowMenuLight.innerSpotAngle = 22f;
            windowMenuLight.shadows = LightShadows.Soft;
            windowMenuLight.enabled = false;
            var crtMenuLight = NewLight("Menu_CRT_Light", lights, LightType.Point, new Vector3(0.74f, 1.05f, 1.2f), new Color(0.55f, 0.68f, 0.95f), 0.18f, 1.6f); // weak: any more than this blows out the beige bezel
            crtMenuLight.enabled = false;
            Cylinder("Ceiling_Lamp_Kitchen", home, new Vector3(0.2f, 2.58f, -5.0f), 0.18f, 0.06f, mLightBulb);
            Cylinder("Ceiling_Lamp_Bathroom", home, new Vector3(-1.7f, 2.58f, -3.3f), 0.14f, 0.06f, mLightBulb);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 190f; // fog/pollution: the buildings in the back fade into the sky
            RenderSettings.skybox = null;

            // ---------- Player ----------
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(wakePoint.position, wakePoint.rotation);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.55f;
            cc.radius = 0.25f;
            cc.center = new Vector3(0f, 0.775f, 0f);
            var head = new GameObject("Head_Camera");
            head.tag = "MainCamera";
            head.transform.SetParent(player.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            var cam = head.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 250f;
            head.AddComponent<AudioListener>();
            var controller = player.AddComponent<FirstPersonController>();
            controller.head = head.transform;
            controller.eyeHeight = 1.45f;

            // Pixelation + palette (washed-out VHS by day, Blue night by night)
            var effect = head.AddComponent<PixelEffect>();
            effect.shader = AssetDatabase.LoadAssetAtPath<Shader>(RootFolder + "/Shaders/PixelPalette.shader");
            if (effect.shader == null) Debug.LogWarning("[AI-Box] Assets/AIBox/Shaders/PixelPalette.shader not found");
            effect.occluderShader = AssetDatabase.LoadAssetAtPath<Shader>(RootFolder + "/Shaders/ScreenOccluder.shader");
            effect.screenOccluders = new[] { chair }; // seen from the door, the backrest is in front of the CRT

            // ---------- Day / night ----------
            var cycle = new GameObject("Day_Night_Cycle").AddComponent<DayNightCycle>();
            cycle.sun = sun;
            cycle.nightLights = new[] { lampLight, kitchenLight };
            cycle.dayLights = new[] { skyLight, kitchenSkyLight };
            cycle.nightObjects = new[] { cityLights };
            cycle.screenGlows = new[] { aiGlow, notebookGlow, tvGlow };
            cycle.glowIntensities = new[] { aiGlow.intensity, notebookGlow.intensity, tvGlow.intensity };
            cycle.playerCamera = cam;
            cycle.pixelEffect = effect;
            cycle.player = controller;
            cycle.night = false;
            cycle.Apply();

            // ---------- Game: state, text screens and wiring ----------
            var game = new GameObject("Game");
            var state = game.AddComponent<GameState>();
            var textScreen = game.AddComponent<TextScreen>();
            var menu = game.AddComponent<MainMenu>();
            menu.cursor = LoadCursor(TexturesFolder + "/cursor.png");
            state.menu = menu;
            state.videoGame = videoGameComponent;
            videoGameComponent.state = state;
            controllerComponent.state = state;
            state.player = controller;
            state.cycle = cycle;
            state.effect = effect;
            state.tv = interactiveTV;
            state.notebook = interactiveNotebook;
            state.lumeComputer = pcComponent;
            state.printer = printerComponent;
            state.textScreen = textScreen;
            state.wakePoint = wakePoint;
            state.houseLights = new[] { lampLight, kitchenLight, bathroomLight, skyLight, kitchenSkyLight, hallwayLight, corridorLights[0], corridorLights[1], corridorLights[2] };
            state.minutesPerSecond = 0.2f; // 1 game hour = 5 real minutes
            deskComponent.state = state;
            apartmentDoor.state = state;
            elevatorObject.state = stairsObject.state = neighborObject.state = state;
            state.routerLeds = routerLeds;
            state.webcamLed = webcamLed.GetComponent<Renderer>();
            controller.state = state;

            // ---------- Diegetic menu (phase 1): fixed camera at the door, night light, travel to the player ----------
            // View_Menu is the camera pose in the menu: move/rotate it in the editor to adjust the framing.
            var menuView = ViewPoint("View_Menu", bedroom, new Vector3(-0.15f, 1.55f, -1.8f), new Vector3(0.05f, 0.95f, 1.4f));
            var menuCamera = game.AddComponent<MenuCamera>();
            menuCamera.head = head.transform;
            menuCamera.view = menuView;
            menuCamera.fieldOfView = 66f;
            var menuLight = game.AddComponent<MenuLight>();
            menuLight.cycle = cycle;
            menuLight.menuLightList = new[] { windowMenuLight, crtMenuLight };
            menuLight.flickeringLights = new[] { lampLight, aiGlow };
            menuLight.crtGlass = aiScreen.GetComponent<Renderer>();
            var diegeticMenu = game.AddComponent<DiegeticMenu>();
            diegeticMenu.state = state;
            diegeticMenu.options = menu;
            diegeticMenu.menuCamera = menuCamera;
            diegeticMenu.lightSource = menuLight;
            diegeticMenu.bedroomDoor = bedroomDoor;

            // ---------- Diegetic menu (phase 2): the CRT turns itself on (BOX/BIOS) and the menu shows up on it ----------
            // View_Menu_CRT: the camera slides from the door to here while the computer boots. Shifted a little to the
            // notebook's side, so that it and the lamp are in the frame.
            {
                Transform crtGlass = aiScreen.transform;
                Vector3 towardNotebook = Vector3.ProjectOnPlane(notebookScreen.transform.position - crtGlass.position, Vector3.up).normalized;
                Vector3 crtTarget = crtGlass.position + towardNotebook * 0.1f;
                diegeticMenu.crtView = ViewPoint("View_Menu_CRT", bedroom,
                    crtGlass.position - crtGlass.forward * 0.92f + Vector3.up * 0.12f + towardNotebook * 0.2f, crtTarget);
                diegeticMenu.crtFieldOfView = 50f;

                var menuSound = new GameObject("Menu_CRT_Sound");
                menuSound.transform.SetParent(monitor, false);
                menuSound.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                AudioSource NewSource(float volume)
                {
                    var output = menuSound.AddComponent<AudioSource>();
                    output.playOnAwake = false;
                    output.spatialBlend = 0.6f;
                    output.minDistance = 1f;
                    output.maxDistance = 8f;
                    output.volume = volume;
                    return output;
                }
                var menuScreen = game.AddComponent<ComputerScreen>();
                menuScreen.glass = aiScreen.GetComponent<Renderer>();
                menuScreen.sound = NewSource(0.8f);
                var menuBoot = game.AddComponent<BootSequence>();
                menuBoot.screen = menuScreen;
                menuBoot.sound = menuScreen.sound;
                menuBoot.hum = NewSource(0.35f);
                diegeticMenu.screen = menuScreen;
                diegeticMenu.boot = menuBoot;
            }

            interactiveTV.state = state;
            interactiveNotebook.state = state;
            interactiveNotebook.worldScreen = notebookScreen.GetComponent<Renderer>();
            interactiveNotebook.keziaPortrait = LoadPixelTexture(TexturesFolder + "/Portraits/kezia.png");
            interactiveNotebook.federicoPortrait = LoadPixelTexture(TexturesFolder + "/Portraits/federico.png");
            interactiveNotebook.ivoPortrait = LoadPixelTexture(TexturesFolder + "/Portraits/ivo.png");
            interactiveNotebook.keziaTalkingPortrait = LoadPixelTexture(TexturesFolder + "/Portraits/kezia_talk.png");
            interactiveNotebook.federicoTalkingPortrait = LoadPixelTexture(TexturesFolder + "/Portraits/federico_talk.png");
            interactiveNotebook.ivoTalkingPortrait = LoadPixelTexture(TexturesFolder + "/Portraits/ivo_talk.png");
            pcComponent.state = state;
            pcComponent.glow = aiGlow;
            printerComponent.state = state;
            foreach (var o in houseObjects) o.state = state;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("[AI-Box] Room prototype built at " + ScenePath + ". Press Play to walk around.");
        }

        // ---------- Helpers ----------

        static Transform ViewPoint(string name, Transform parent, Vector3 worldPosition, Vector3 lookAt)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.SetPositionAndRotation(worldPosition, Quaternion.LookRotation(lookAt - worldPosition, Vector3.up));
            return g;
        }

        static Texture2D LoadPixelTexture(string path, bool repeat = false)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter textureImporter)
            {
                textureImporter.filterMode = FilterMode.Point;
                textureImporter.mipmapEnabled = false;
                textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                textureImporter.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// The rest of the 22nd floor: from the end of the hallway, a corridor goes south, another west (behind the kitchen)
        /// and a last one north, up to a locked door. It goes around the apartment by the sides without a bedroom window;
        /// the south corridor has windows on both sides, so the kitchen still sees the city through them.
        /// Returns the three lights (the building ones go out in the blackout too).
        /// </summary>
        static Light[] Corridors(Transform hallway, float streetY, Material wall, Material floor, Material ceiling, Material frame,
            Material door, Material steel, Material metal, Material concrete, Material bulb)
        {
            var g = Group("Corridors", hallway);
            // South: x 7.6 to 9.0, z -4.2 to -8.4. West: z -8.4 to -9.8, x -4.4 to 9.0. North: x -4.4 to -3.0, z -8.4 to -1.0.
            FloorAndCeiling(g, "South", 7.3f, 9.3f, -8.4f, -4.2f, floor, ceiling);
            FloorAndCeiling(g, "West", -4.7f, 9.3f, -10.1f, -8.4f, floor, ceiling);
            FloorAndCeiling(g, "North", -4.7f, -2.8f, -8.4f, -0.7f, floor, ceiling);

            // South corridor: both walls with the same window (z -5.7 to -4.4, height 0.9 to 2.0), lined up with the kitchen one.
            foreach (float x in new[] { 7.45f, 9.15f })
            {
                string side = x < 8f ? "_Inner" : "_Outer";
                float end = x < 8f ? -8.4f : -10.1f; // the outer wall also closes the corner
                WallZ(g, "Wall_South" + side + "_Lower", x, end, -4.2f, -0.2f, 0.9f, wall);
                WallZ(g, "Wall_South" + side + "_Upper", x, end, -4.2f, 2.0f, 2.8f, wall);
                WallZ(g, "Wall_South" + side + "_Far", x, end, -5.7f, 0.9f, 2.0f, wall);
                WallZ(g, "Wall_South" + side + "_Near", x, -4.4f, -4.2f, 0.9f, 2.0f, wall);
                Box("Corridor_Sill" + side, g, new Vector3(x, 0.91f, -5.05f), new Vector3(0.36f, 0.04f, 1.34f), frame);
                Box("Corridor_Upright" + side, g, new Vector3(x, 1.45f, -5.05f), new Vector3(0.05f, 1.1f, 0.04f), frame);
            }
            var windowAim = new GameObject("Corridor_Window");
            windowAim.transform.SetParent(g, false);
            windowAim.transform.localPosition = new Vector3(9.15f, 1.45f, -5.05f);
            windowAim.AddComponent<BoxCollider>().size = new Vector3(0.1f, 1.1f, 1.3f); // solid: nobody falls 22 floors
            BuildingThoughts(windowAim, "corridor_window");
            var glass = new GameObject("Inner_Window_Barrier");
            glass.transform.SetParent(g, false);
            glass.transform.localPosition = new Vector3(7.45f, 1.45f, -5.05f);
            glass.AddComponent<BoxCollider>().size = new Vector3(0.1f, 1.1f, 1.3f);

            // West corridor
            WallX(g, "Wall_West_Inner", -8.25f, -3.0f, 7.6f, wall);
            WallX(g, "Wall_West_Outer", -9.95f, -4.7f, 9.3f, wall);
            // North corridor (the apartment's own west wall ends at x -2.8)
            WallZ(g, "Wall_North_Outer", -4.55f, -10.1f, -0.7f, -0.2f, 2.8f, wall);
            WallZ(g, "Wall_North_Inner", -2.9f, -8.4f, -0.7f, -0.2f, 2.8f, wall);
            Box("Wall_North_End", g, new Vector3(-3.75f, 1.3f, -0.85f), new Vector3(1.9f, 3.0f, 0.3f), wall);

            // Doors of the neighbors and what is left of the floor
            CorridorDoor(g, "Apartment_2203", new Vector3(4.6f, 0f, -9.78f), 0f, "neighbor_2203", door, steel, metal);
            CorridorDoor(g, "Apartment_2204", new Vector3(-0.6f, 0f, -9.78f), 0f, "neighbor_2204", door, steel, metal);
            CorridorDoor(g, "Maintenance_Door", new Vector3(-3.7f, 0f, -1.02f), 180f, "maintenance", metal, steel, metal);
            var chute = Box("Garbage_Chute", g, new Vector3(1.9f, 1.1f, -8.42f), new Vector3(0.5f, 0.45f, 0.05f), steel);
            Box("Chute_Handle", chute.transform, new Vector3(0f, 0.35f, -0.8f), new Vector3(0.5f, 0.08f, 0.8f), metal);
            BuildingThoughts(chute, "garbage_chute");

            // The tower goes down to the street under the corridors; the space in the middle is an air shaft.
            float height = -0.3f - streetY, middle = streetY + height * 0.5f;
            Tower("Tower_Corridor_South", g, new Vector3(8.3f, middle, -6.45f), new Vector3(2f, height, 3.9f), concrete);
            Tower("Tower_Corridor_West", g, new Vector3(2.3f, middle, -9.25f), new Vector3(14f, height, 1.7f), concrete);
            Tower("Tower_Corridor_North", g, new Vector3(-3.75f, middle, -4.55f), new Vector3(1.9f, height, 7.7f), concrete);

            var spots = new[] { new Vector3(8.3f, 2.58f, -6.9f), new Vector3(2.0f, 2.58f, -9.1f), new Vector3(-3.7f, 2.58f, -5.2f) };
            var lights = new Light[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                Cylinder("Ceiling_Lamp_Corridor_" + (i + 1), g, spots[i], 0.16f, 0.06f, bulb);
                lights[i] = NewLight("Corridor_Light_" + (i + 1), g, LightType.Point, spots[i] + Vector3.down * 0.23f,
                    new Color(0.82f, 0.92f, 1f), i == 2 ? 0.55f : 0.95f, i == 1 ? 7f : 5f);
            }
            return lights;
        }

        static void FloorAndCeiling(Transform g, string name, float x0, float x1, float z0, float z1, Material floor, Material ceiling)
        {
            var center = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            var size = new Vector3(x1 - x0, 0.3f, z1 - z0);
            Box("Floor_" + name, g, center + Vector3.down * 0.15f, size, floor);
            Box("Ceiling_" + name, g, center + Vector3.up * 2.75f, size, ceiling);
        }

        /// <summary>Wall along the Z axis, 0.3 m thick.</summary>
        static void WallZ(Transform g, string name, float x, float z0, float z1, float y0, float y1, Material m) =>
            Box(name, g, new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.3f, y1 - y0, z1 - z0), m);

        /// <summary>Wall along the X axis, 0.3 m thick, from the floor to the ceiling.</summary>
        static void WallX(Transform g, string name, float z, float x0, float x1, Material m) =>
            Box(name, g, new Vector3((x0 + x1) * 0.5f, 1.3f, z), new Vector3(x1 - x0, 3.0f, 0.3f), m);

        static void Tower(string name, Transform g, Vector3 center, Vector3 size, Material m)
        {
            var tower = Box(name, g, center, size, m);
            Object.DestroyImmediate(tower.GetComponent<Collider>());
        }

        /// <summary>Door of the building that does not open: E only gives the thought of the day.</summary>
        static void CorridorDoor(Transform g, string name, Vector3 floorPoint, float yaw, string key, Material leaf, Material handle, Material frame)
        {
            var d = Group(name, g);
            d.localPosition = floorPoint;
            d.localEulerAngles = new Vector3(0f, yaw, 0f);
            Box("Leaf", d, new Vector3(0f, 1.025f, 0f), new Vector3(0.9f, 2.05f, 0.05f), leaf);
            Box("Door_Frame", d, new Vector3(0f, 1.05f, -0.01f), new Vector3(1.0f, 2.12f, 0.04f), frame);
            Box("Door_Handle", d, new Vector3(0.35f, 1.0f, 0.04f), new Vector3(0.12f, 0.02f, 0.06f), handle);
            Box("Plate", d, new Vector3(0f, 1.6f, 0.03f), new Vector3(0.2f, 0.08f, 0.01f), handle);
            BuildingThoughts(d.gameObject, key);
        }

        /// <summary>Name, action and one thought per day, all from the House table: object.X, action.X, thought.X.day1 to day3.</summary>
        static void BuildingThoughts(GameObject g, string key)
        {
            var o = g.AddComponent<BuildingObject>();
            o.displayName = "House/" + "object." + key;
            o.action = "House/" + "action." + key;
            o.thoughtsByDay = new string[3];
            for (int day = 1; day <= 3; day++) o.thoughtsByDay[day - 1] = "House/" + "thought." + key + ".day" + day;
        }

        static HouseObject HouseItem(GameObject g, HouseObjectType type, string name)
        {
            var o = g.AddComponent<HouseObject>();
            o.type = type;
            o.displayName = name;
            return o;
        }

        /// <summary>Game cursor: imported as type Cursor (needs Read/Write and alpha).</summary>
        static Texture2D LoadCursor(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter textureImporter)
            {
                textureImporter.textureType = TextureImporterType.Cursor;
                textureImporter.filterMode = FilterMode.Point;
                textureImporter.mipmapEnabled = false;
                textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = TextureWrapMode.Clamp;
                textureImporter.alphaIsTransparency = true;
                textureImporter.isReadable = true;
                textureImporter.npotScale = TextureImporterNPOTScale.None;
                textureImporter.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Small sprite (mascot) with Read/Write on: the game repaints the antenna light.</summary>
        static Texture2D LoadReadableSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter textureImporter)
            {
                textureImporter.filterMode = FilterMode.Point;
                textureImporter.mipmapEnabled = false;
                textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = TextureWrapMode.Clamp;
                textureImporter.alphaIsTransparency = true;
                textureImporter.isReadable = true;
                textureImporter.npotScale = TextureImporterNPOTScale.None;
                textureImporter.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        static Transform Group(string name, Transform parent = null)
        {
            var g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent, false);
            return g.transform;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<MeshFilter>().sharedMesh = BoxMeshInMeters(name, pos, size, MetersPerRepeat(m.name));
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <summary>
        /// Unit cube (scaled by the transform) with UVs in real meters: the texture repeats every
        /// "metersPerRepeat" and does not stretch on long walls. Neighboring boxes in the same group
        /// continue the texture seamlessly, because the UV comes from the position in the group.
        /// </summary>
        static Mesh BoxMeshInMeters(string name, Vector3 pos, Vector3 size, float metersPerRepeat)
        {
            // (normal, u axis, v axis). u x v = -normal, so the texture is not mirrored.
            Vector3[,] faces =
            {
                { Vector3.right,   Vector3.forward, Vector3.up },
                { Vector3.left,    Vector3.back,    Vector3.up },
                { Vector3.forward, Vector3.left,    Vector3.up },
                { Vector3.back,    Vector3.right,   Vector3.up },
                { Vector3.up,      Vector3.right,   Vector3.forward },
                { Vector3.down,    Vector3.right,   Vector3.back },
            };
            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);
            float k = 1f / Mathf.Max(0.01f, metersPerRepeat);
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = faces[f, 0], a = faces[f, 1] * 0.5f, b = faces[f, 2] * 0.5f, c = n * 0.5f;
                int i = verts.Count;
                foreach (var v in new[] { c - a - b, c - a + b, c + a + b, c + a - b })
                {
                    verts.Add(v);
                    normals.Add(n);
                    Vector3 p = pos + Vector3.Scale(v, size);
                    uvs.Add(new Vector2(Vector3.Dot(p, faces[f, 1]), Vector3.Dot(p, faces[f, 2])) * k);
                }
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var mesh = new Mesh { name = "Box_" + name };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Real size (m) covered by one repeat of the texture, per material.</summary>
        static float MetersPerRepeat(string materialName) => materialName switch
        {
            "Wall" => 2f,
            "Wood_Floor" => 2f,
            "Ceiling" => 1f,
            "Baseboard" => 0.5f,
            "Dark_Wood" => 0.55f,
            "Light_Wood" => 0.85f,
            "Mattress" or "Blanket" or "Pillow" => 0.5f,
            "Rug" => 0.6f,
            "Concrete_1" or "Concrete_2" or "Concrete_3" or "Street_Ground" => 4f,
            "Tile" => 1.2f,
            "Ceramic_Floor" => 1.6f,
            _ => 1f,
        };

        static GameObject Cylinder(string name, Transform parent, Vector3 pos, float radius, float height, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <summary>Quad without a collider. By default the visible face points to -Z (to someone standing south).</summary>
        static GameObject Monitor(string name, Transform parent, Vector3 pos, Vector2 size, Material m, float yaw = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
            g.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        /// <summary>Thin bar (box) between two points in the parent's space: the lamp's arms.</summary>
        static GameObject Bar(string name, Transform parent, Vector3 from, Vector3 to, float thickness, Material m)
        {
            Vector3 middle = (from + to) * 0.5f;
            float length = Vector3.Distance(from, to);
            var g = Box(name, parent, middle, new Vector3(thickness, thickness, length), m);
            g.transform.localRotation = Quaternion.LookRotation(to - from, Vector3.up);
            return g;
        }

        /// <summary>Sheet of paper lying on the desk (quad facing up), rotated on the desk plane.</summary>
        static GameObject Paper(string name, Transform parent, Vector3 pos, float rotation, Material m)
        {
            var g = Monitor(name, parent, pos, new Vector2(0.21f, 0.284f), m);
            g.transform.localEulerAngles = new Vector3(90f, rotation, 0f);
            return g;
        }

        static void SimpleTable(Transform parent, Vector3 floorCenter, Vector2 tabletop, float height, Material mTop, Material mLegs)
        {
            Box("Tabletop", parent, floorCenter + new Vector3(0f, height - 0.02f, 0f), new Vector3(tabletop.x, 0.04f, tabletop.y), mTop);
            float dx = tabletop.x * 0.5f - 0.04f, dz = tabletop.y * 0.5f - 0.04f;
            float hp = height - 0.04f;
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box("Leg", parent, floorCenter + new Vector3(sx * dx, hp * 0.5f, sz * dz), new Vector3(0.04f, hp, 0.04f), mLegs);
        }

        /// <summary>
        /// Invisible area that makes a small object easy to aim at: the pack and the console are only a few centimeters wide.
        /// It is a trigger (does not block walking), a child of the object. Position and size in the space of "space".
        /// </summary>
        static void AimArea(Transform target, Transform space, Vector3 center, Vector3 size)
        {
            var g = new GameObject("Aim_Area");
            g.transform.SetParent(space, false);
            g.transform.localPosition = center;
            g.transform.localScale = size;
            g.transform.rotation = target.rotation; // same rotation as the object: a turned child of a stretched parent would be skewed
            var c = g.AddComponent<BoxCollider>();
            c.isTrigger = true;
            g.transform.SetParent(target, true);
        }

        static void Label(GameObject g, string text)
        {
            if (!g.TryGetComponent(out Interactable i)) i = g.AddComponent<Interactable>();
            i.displayName = text;
        }

        /// <summary>Merges several rectangles facing -X (to the bedroom) into a single mesh.</summary>
        static GameObject CreateWestFacingQuads(string name, Transform parent, List<Vector3> centers, Vector2 size, Material m)
        {
            var verts = new List<Vector3>(centers.Count * 4);
            var tris = new List<int>(centers.Count * 6);
            float hz = size.x * 0.5f, hy = size.y * 0.5f;
            foreach (var c in centers)
            {
                int i = verts.Count;
                verts.Add(c + new Vector3(0f, -hy, hz));
                verts.Add(c + new Vector3(0f, hy, hz));
                verts.Add(c + new Vector3(0f, hy, -hz));
                verts.Add(c + new Vector3(0f, -hy, -hz));
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        static Light NewLight(string name, Transform parent, LightType type, Vector3 pos, Color color, float intensity, float range)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var l = g.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            if (range > 0f) l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        static Material Mat(string name, Color color, float smoothness = 0.15f)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shaderLit);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shaderLit;
            // If there is a photo for the surface (Textures/Surfaces/<name>.png), its average color was already
            // adjusted to "color"; so the tint stays white, to avoid darkening it twice.
            var photo = LoadPixelTexture(SurfacesFolder + "/" + name + ".png", repeat: true);
            var tone = photo != null ? Color.white : color;
            m.SetTexture("_BaseMap", photo);
            m.SetTexture("_MainTex", photo);
            m.SetColor("_BaseColor", tone);
            m.SetColor("_Color", tone);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Lit material with one whole image (no repeat): calendar, papers.</summary>
        static Material PhotoMat(string name, string texturePath, Color fallbackColor)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shaderLit);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shaderLit;
            var tex = LoadPixelTexture(texturePath);
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_BaseColor", tex != null ? Color.white : fallbackColor);
            m.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Unlit material with a solid color: LEDs, lit windows, etc.</summary>
        static Material GlowMat(string name, Color color)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shaderUnlit);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shaderUnlit;
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_MainTex", null);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Unlit screen material (glows by itself), with a pixel texture (Point filter).</summary>
        static Material ScreenMat(string name, string texturePath, Color fallbackColor)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shaderUnlit);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shaderUnlit;

            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
                m.SetColor("_BaseColor", Color.white);
            }
            else
            {
                m.SetColor("_BaseColor", fallbackColor);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void AddToBuild()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == ScenePath))
            {
                list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }
    }
}
