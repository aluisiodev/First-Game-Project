using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Tube TV: E to sit and watch; arrows (or A / D) change the channel; E or Esc to leave.
    /// Channels with a null texture become static. The last "channel" is the TV turned off.
    /// </summary>
    public class InteractiveTV : Interactable
    {
        public Renderer screen;
        public Transform viewPoint;
        public Light glow;
        public Texture[] channels;
        [Tooltip("Keys of the channel names, in the House table. Empty: only the number is shown.")]
        public string[] channelNames;
        [Tooltip("24H News image for each day (goes to channel 1).")]
        public Texture[] newsByDay;
        public GameState state;
        public int channel;

        Material screenMaterial;
        Texture2D staticNoise;
        Color32[] staticPixels;
        float nextStatic;
        FirstPersonController player;
        float showChannelUntil;
        GUIStyle channelStyle;

        public override string Action => Loc.T("House/action.tv");
        public override string FocusHint => Loc.T("House/hint.tv");

        bool Off => channel >= Total - 1;

        /// <summary>Start of each day: the day's news on channel 1 and the TV off.</summary>
        public void SetDay(int d)
        {
            if (newsByDay != null && channels != null && channels.Length > 0 && d - 1 < newsByDay.Length && newsByDay[d - 1] != null)
                channels[0] = newsByDay[d - 1];
            channel = Total - 1;
            ShowChannel();
        }

        /// <summary>The TV turns itself on: on static or on the government channel.</summary>
        public void TurnOnByItself(bool inStatic)
        {
            int target = 1;
            if (inStatic && channels != null)
                for (int i = 0; i < channels.Length; i++) if (channels[i] == null) { target = i; break; }
            channel = Mathf.Clamp(target, 0, Total - 2);
            ShowChannel();
        }

        Texture external;

        /// <summary>The game console uses the TV: shows its image until StopExternal().</summary>
        public void ShowExternal(Texture t)
        {
            external = t;
            ShowChannel();
        }

        public void StopExternal()
        {
            external = null;
            ShowChannel();
        }

        public void TurnOff()
        {
            external = null;
            channel = Total - 1;
            ShowChannel();
        }

        string Caption()
        {
            if (Off) return null;
            if (channel == 0) return state != null ? DayScript.Headline(state.day) : null;
            if (channel == 1) return Loc.T("House/tv.notice");
            return Loc.T("House/tv.static");
        }
        string ChannelName => channelNames != null && channel < channelNames.Length ? Loc.T(channelNames[channel]) : "";

        int Total => (channels != null ? channels.Length : 0) + 1; // + "off"

        void Start()
        {
            if (screen != null) screenMaterial = screen.material; // copy for this TV only
            staticNoise = new Texture2D(64, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "TV_Static" };
            staticPixels = new Color32[64 * 48];
            ShowChannel();
        }

        void OnDestroy()
        {
            if (staticNoise != null) Destroy(staticNoise);
            if (screenMaterial != null) Destroy(screenMaterial);
        }

        public override void Interact(FirstPersonController who)
        {
            player = who;
            who.Focus(this, viewPoint != null ? viewPoint : transform, false);
            showChannelUntil = Time.time + 2f;
        }

        public override void OnFocusLost() { }

        void Update()
        {
            bool focused = player != null && player.Focused == this;
            var keyboard = Keyboard.current;
            if (focused && keyboard != null)
            {
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) Switch(+1);
                if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) Switch(-1);
                if (keyboard.eKey.wasPressedThisFrame && Time.frameCount != player.FocusStartFrame) player.LeaveFocus();
            }

            if (!Off && channels[channel] == null && Time.time >= nextStatic)
            {
                nextStatic = Time.time + 0.06f;
                for (int i = 0; i < staticPixels.Length; i++)
                {
                    byte v = (byte)Random.Range(20, 235);
                    staticPixels[i] = new Color32(v, v, v, 255);
                }
                staticNoise.SetPixels32(staticPixels);
                staticNoise.Apply(false);
            }
        }

        void Switch(int step)
        {
            channel = (channel + step + Total) % Total;
            showChannelUntil = Time.time + 2f;
            ShowChannel();
        }

        void ShowChannel()
        {
            if (screenMaterial == null) return;
            if (external != null)
            {
                screenMaterial.SetTexture("_BaseMap", external);
                screenMaterial.SetTexture("_MainTex", external);
                if (glow != null) glow.enabled = true;
                return;
            }
            Texture tex = Off ? Texture2D.blackTexture : (channels[channel] != null ? channels[channel] : staticNoise);
            screenMaterial.SetTexture("_BaseMap", tex);
            screenMaterial.SetTexture("_MainTex", tex);
            if (glow != null) glow.enabled = !Off;
        }

        GUIStyle captionStyle;

        void OnGUI()
        {
            if (player == null || player.Focused != this) return;
            string caption = Caption();
            if (!string.IsNullOrEmpty(caption))
            {
                if (captionStyle == null)
                {
                    captionStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                    captionStyle.normal.textColor = new Color(1f, 0.97f, 0.9f);
                }
                float scaleFactor = Mathf.Max(0.5f, Screen.height / 720f);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scaleFactor, scaleFactor, 1f));
                float width = Screen.width / scaleFactor, height = Screen.height / scaleFactor;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(width * 0.15f, height - 120f, width * 0.7f, 64f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(width * 0.15f + 12f, height - 118f, width * 0.7f - 24f, 60f), caption, captionStyle);
            }
            if (Time.time > showChannelUntil) return;
            if (channelStyle == null)
            {
                channelStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                channelStyle.normal.textColor = new Color(0.55f, 1f, 0.55f);
            }
            float scale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            string text = Off ? Loc.T("House/tv.off") :
                Loc.T("House/tv.channel", channel + 1, ChannelName);
            GUI.Label(new Rect(30f, 130f, 700f, 32f), text, channelStyle); // below the thought box
        }
    }
}
