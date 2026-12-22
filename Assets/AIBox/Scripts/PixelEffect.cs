using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Pixelation: the player's camera draws to a small image (e.g. 480 x 270), which is scaled up
    /// without smoothing to the full screen and goes through a shader that swaps each color for the closest one in the palette,
    /// with 4x4 dither. Day = "washed-out VHS", night = "Blue night", special moment = "Infected signal".
    /// Keys (prototype): P cycles pixel+palette / soft palette / pixel only / off; [ and ] change the resolution.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PixelEffect : MonoBehaviour
    {
        public enum Mode { PixelWithPalette, SoftPalette, PixelOnly, Off }
        public enum Palette { Day, Night, InfectedSignal }

        public Shader shader;
        public Mode mode = Mode.SoftPalette; // decided on 2026-12-17: the soft palette lets the photo textures show
        [Tooltip("Image height in big pixels. 270 = each pixel becomes 4x4 on a 1080p screen.")]
        public int pixelHeight = 270;
        public int[] availableHeights = { 180, 225, 270, 360 };
        [Range(0f, 0.3f)] public float ditherStrength = 0.08f;
        public Palette currentPalette = Palette.Day;
        [Header("State of mind (controlled by GameState)")]
        [Range(0f, 1f)] public float paranoia;
        [Tooltip("Blend with the Infected signal palette (flashes and ending B).")]
        [Range(0f, 1f)] public float infection;

        public Color[] dayPalette = Hex("141210", "2a2622", "47403a", "6b6157", "938778", "b9ad9b", "ddd3c0", "8a2f2a", "3b5874", "5d6b3e");
        public Color[] nightPalette = Hex("05070d", "0e1420", "1b2433", "2c3a4f", "46566e", "6b7d94", "a3b2c2", "dfe6ea", "c8402e", "e8b04a");
        public Color[] infectedSignalPalette = Hex("07040a", "1c0b1a", "3a0f2a", "651237", "9b1b3a", "d63a3a", "ff7b54", "ffe0c2");

        Camera cam;
        FirstPersonController player;
        RenderTexture rt;
        Material material;
        GameObject screen;
        Camera screenCam, sharpCam;
        static PixelEffect instance;
        const int ImageLayer = 2; // "Ignore Raycast": only the pixelated image's camera draws this canvas

        /// <summary>
        /// Camera that draws straight to the monitor, in the same place as the player's camera. It is the event camera for the
        /// world-space screens (the player's camera draws to a small texture, so it cannot be used to aim the mouse).
        /// </summary>
        public static Camera CameraForClicks()
        {
            if (instance != null && instance.sharpCam != null) return instance.sharpCam;
            return Camera.main;
        }
        RawImage image;
        int rtWidth, rtHeight, screenWidth, screenHeight;
        float noticeUntil;
        string notice;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            instance = this;
            player = GetComponentInParent<FirstPersonController>();
            if (shader == null) shader = Shader.Find("AIBox/PixelPalette");
            material = CreateMaterial(currentPalette);
            CreateScreen();
            Refresh(true);
        }

        void OnDisable()
        {
            if (cam != null) cam.targetTexture = null;
            if (screen != null) Destroy(screen);
            if (sharpCam != null) Destroy(sharpCam.gameObject);
            if (cam != null) cam.cullingMask = ~0;
            if (instance == this) instance = null;
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
            if (material != null) Destroy(material);
        }

        void CreateScreen()
        {
            screen = new GameObject("Pixelated_Screen");
            // Some camera has to draw to the monitor; this one only clears to black. The image comes from the canvas.
            screenCam = screen.AddComponent<Camera>();
            screenCam.cullingMask = 1 << ImageLayer;
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.depth = cam.depth + 10;

            // The pixelated image is drawn by the camera (and not on top of everything), so the sharp camera can draw after it.
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(screen.transform, false);
            canvas.gameObject.layer = ImageLayer;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = screenCam;
            canvas.planeDistance = 1f;

            image = new GameObject("Picture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(canvas.transform, false);
            image.gameObject.layer = ImageLayer;
            var r = image.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            image.material = material;

            // Sitting at the desk: the notebook's and her PC's screens (UI layer) come out sharp, on top of the pixelated image.
            var sharpCamObject = new GameObject("Sharp_Screens_Camera");
            sharpCamObject.transform.SetParent(cam.transform, false);
            sharpCam = sharpCamObject.AddComponent<Camera>();
            sharpCam.clearFlags = CameraClearFlags.Depth;
            sharpCam.cullingMask = 0;
            sharpCam.depth = screenCam.depth + 1;
            sharpCam.enabled = false;
            // URP: "overlay" camera stacked on the pixelated image's camera (draws on top, without clearing the color).
            var sharpCamData = sharpCam.GetUniversalAdditionalCameraData();
            sharpCamData.renderType = CameraRenderType.Overlay;
            sharpCamData.renderShadows = false;
            screenCam.GetUniversalAdditionalCameraData().cameraStack.Add(sharpCam);
            CreateOccluders();
        }

        [Tooltip("Turns on the sharp screens camera even if the player is not sitting (the diegetic menu uses it on the CRT).")]
        public bool forceSharpScreens;

        [Header("Objects in front of the screens")]
        [Tooltip("Objects that can stand between the camera and the screens (the desk chair). They cover the sharp screens.")]
        public Transform[] screenOccluders;
        [Tooltip("AIBox/ScreenOccluder: writes only depth.")]
        public Shader occluderShader;
        readonly System.Collections.Generic.List<GameObject> occluderCopies = new System.Collections.Generic.List<GameObject>();
        Material occluderMaterial;

        /// <summary>
        /// The sharp camera draws only the screens, on top of the finished image, so it does not know what is in front of them.
        /// Each occluder gets an invisible copy that this camera also draws, writing only depth: the screen is cut where the object covers it.
        /// </summary>
        void CreateOccluders()
        {
            if (screenOccluders == null || occluderShader == null) return;
            occluderMaterial = new Material(occluderShader);
            foreach (var occluder in screenOccluders)
            {
                if (occluder == null) continue;
                foreach (var source in occluder.GetComponentsInChildren<MeshFilter>())
                {
                    var copy = new GameObject("Screen_Occluder", typeof(MeshFilter), typeof(MeshRenderer));
                    copy.transform.SetParent(source.transform, false);
                    copy.layer = UIKit.ScreensLayer;
                    copy.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    var copyRenderer = copy.GetComponent<MeshRenderer>();
                    copyRenderer.sharedMaterial = occluderMaterial;
                    copyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    copyRenderer.receiveShadows = false;
                    copy.SetActive(false);
                    occluderCopies.Add(copy);
                }
            }
        }

        bool SharpScreens() => forceSharpScreens || (player != null && player.Focused is WorkDesk desk && desk.IsSeated);

        void Update()
        {
            var keyboard = Keyboard.current;
            bool canType = player == null || !player.InFocus || player.Focused == null || !player.Focused.UsesKeyboard;
            if (keyboard != null && canType)
            {
                if (keyboard.pKey.wasPressedThisFrame)
                {
                    mode = (Mode)(((int)mode + 1) % 4);
                    Notify(mode switch
                    {
                        Mode.PixelWithPalette => Loc.T("House/effect.palette"),
                        Mode.SoftPalette => Loc.T("House/effect.soft"),
                        Mode.PixelOnly => Loc.T("House/effect.pixel"),
                        _ => Loc.T("House/effect.off"),
                    });
                }
                if (keyboard.rightBracketKey.wasPressedThisFrame) ChangeResolution(+1);
                if (keyboard.leftBracketKey.wasPressedThisFrame) ChangeResolution(-1);
            }
            Refresh(false);
        }

        void ChangeResolution(int step)
        {
            int i = System.Array.IndexOf(availableHeights, pixelHeight);
            if (i < 0) i = 0;
            i = Mathf.Clamp(i + step, 0, availableHeights.Length - 1);
            pixelHeight = availableHeights[i];
            Notify(Loc.T("House/effect.resolution", Mathf.RoundToInt(pixelHeight * (float)Screen.width / Screen.height), pixelHeight));
        }

        void Notify(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + 2f;
        }

        void Refresh(bool force)
        {
            bool isOn = mode != Mode.Off;
            screen.SetActive(isOn);
            bool sharp = isOn && SharpScreens();
            int screensMask = 1 << UIKit.ScreensLayer;
            cam.cullingMask = ~(1 << ImageLayer) & (sharp ? ~screensMask : ~0);
            // Only while the sharp camera is on: the player's camera would draw the copies too.
            foreach (var copy in occluderCopies) if (copy != null && copy.activeSelf != sharp) copy.SetActive(sharp);
            if (sharpCam != null)
            {
                sharpCam.enabled = sharp;
                sharpCam.cullingMask = sharp ? screensMask : 0;
                sharpCam.fieldOfView = cam.fieldOfView;
                sharpCam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.01f);
                sharpCam.farClipPlane = 5f;
            }
            if (!isOn)
            {
                cam.targetTexture = null;
                return;
            }

            int height = Mathf.Max(60, pixelHeight);
            int width = Mathf.Max(80, Mathf.RoundToInt(height * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (force || rt == null || width != rtWidth || height != rtHeight
                || Screen.width != screenWidth || Screen.height != screenHeight)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                {
                    filterMode = FilterMode.Point,
                    antiAliasing = 1,
                    name = "Pixelated_Image"
                };
                rt.Create();
                rtWidth = width;
                rtHeight = height;
                screenWidth = Screen.width;
                screenHeight = Screen.height;
                image.texture = rt;
            }
            cam.targetTexture = rt;

            material.SetVector("_Resolution", new Vector4(rtWidth, rtHeight, 0f, 0f));
            material.SetFloat("_UsePalette", PaletteValue(mode));
            material.SetFloat("_DitherStrength", ditherStrength);
            material.SetFloat("_Paranoia", paranoia);
            material.SetFloat("_Infection", infection);
        }

        public void SetPalette(Palette p)
        {
            currentPalette = p;
            if (material != null) ApplyPalette(material, p);
        }

        /// <summary>Material ready for a palette. Also used by the capture tool.</summary>
        public Material CreateMaterial(Palette p)
        {
            var sh = shader != null ? shader : Shader.Find("AIBox/PixelPalette");
            var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            m.SetFloat("_DitherStrength", ditherStrength);
            m.SetFloat("_UsePalette", PaletteValue(mode));
            ApplyPalette(m, p);
            var infected = new Vector4[16];
            int ni = Mathf.Min(16, infectedSignalPalette != null ? infectedSignalPalette.Length : 0);
            for (int i = 0; i < 16; i++)
            {
                Color c = i < ni ? infectedSignalPalette[i] : Color.black;
                infected[i] = new Vector4(c.r, c.g, c.b, 1f);
            }
            m.SetVectorArray("_InfectedColors", infected);
            m.SetFloat("_InfectedColorCount", Mathf.Max(1, ni));
            return m;
        }

        /// <summary>Value of _UsePalette in the shader: 0 no palette, 1 hard palette, 2 soft palette.</summary>
        public static float PaletteValue(Mode m) => m == Mode.PixelWithPalette ? 1f : m == Mode.SoftPalette ? 2f : 0f;

        void ApplyPalette(Material m, Palette p)
        {
            Color[] colors = p == Palette.Night ? nightPalette : p == Palette.InfectedSignal ? infectedSignalPalette : dayPalette;
            var vectors = new Vector4[16];
            int n = Mathf.Min(16, colors != null ? colors.Length : 0);
            for (int i = 0; i < 16; i++)
            {
                Color c = i < n ? colors[i] : Color.black;
                vectors[i] = new Vector4(c.r, c.g, c.b, 1f); // sRGB values, as in the color picker
            }
            m.SetVectorArray("_Colors", vectors);
            m.SetFloat("_ColorCount", Mathf.Max(1, n));
        }

        void OnGUI()
        {
            if (Time.unscaledTime > noticeUntil || string.IsNullOrEmpty(notice)) return;
            float scale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperRight };
            style.normal.textColor = new Color(0.91f, 0.69f, 0.29f);
            GUI.Label(new Rect(0f, 36f, Screen.width / scale - 14f, 24f), notice, style);
        }

        static Color[] Hex(params string[] codes)
        {
            var colors = new Color[codes.Length];
            for (int i = 0; i < codes.Length; i++)
                ColorUtility.TryParseHtmlString("#" + codes[i], out colors[i]);
            return colors;
        }
    }
}
