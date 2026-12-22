using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Menu lighting: night, blue moonlight coming through the window, the desk lamp on and the CRT on standby.
    /// Makes a very discreet flicker on the lamp and the monitor (no horror movie blinking).
    /// When the game starts, it fades out the extra lights and puts everything back as it was.
    /// </summary>
    public class MenuLight : MonoBehaviour
    {
        public DayNightCycle cycle;
        [Tooltip("Lights that only exist in the menu (moonlight, CRT glow). They stay off in the game.")]
        public Light[] menuLightList;
        [Tooltip("Lights that flicker slightly in the menu (desk lamp, monitor glow).")]
        public Light[] flickeringLights;
        [Range(0f, 0.15f)] public float flickerStrength = 0.04f;
        [Tooltip("CRT glass: in the menu it stays in a cold standby glow.")]
        public Renderer crtGlass;
        public Color crtIdleColor = new Color(0.09f, 0.12f, 0.16f);

        float[] menuIntensities, flickerIntensities;
        float extrasFactor = 1f, extrasTarget = 1f;
        bool active;
        MaterialPropertyBlock block;

        public void Apply()
        {
            if (cycle != null)
            {
                cycle.night = true;
                cycle.Apply();
            }
            menuIntensities = Store(menuLightList);
            flickerIntensities = Store(flickeringLights);
            foreach (var l in menuLightList) if (l != null) l.enabled = true;
            extrasFactor = extrasTarget = 1f;
            if (crtGlass != null)
            {
                block ??= new MaterialPropertyBlock();
                crtGlass.GetPropertyBlock(block);
                block.SetColor("_BaseColor", crtIdleColor);
                crtGlass.SetPropertyBlock(block);
            }
            active = true;
        }

        /// <summary>Starts to fade out the menu lights (the camera is leaving).</summary>
        public void Erase() => extrasTarget = 0f;

        /// <summary>Restores the game lighting: extra lights off, original intensities, normal CRT.</summary>
        public void Restore()
        {
            if (!active) return;
            active = false;
            if (menuLightList != null)
                for (int i = 0; i < menuLightList.Length; i++)
                    if (menuLightList[i] != null)
                    {
                        menuLightList[i].intensity = menuIntensities[i];
                        menuLightList[i].enabled = false;
                    }
            if (flickeringLights != null)
                for (int i = 0; i < flickeringLights.Length; i++)
                    if (flickeringLights[i] != null) flickeringLights[i].intensity = flickerIntensities[i];
            if (crtGlass != null) crtGlass.SetPropertyBlock(null);
        }

        void Update()
        {
            if (!active) return;
            extrasFactor = Mathf.MoveTowards(extrasFactor, extrasTarget, Time.deltaTime / 1.5f);
            if (menuLightList != null)
                for (int i = 0; i < menuLightList.Length; i++)
                    if (menuLightList[i] != null) menuLightList[i].intensity = menuIntensities[i] * extrasFactor;

            if (flickeringLights != null)
                for (int i = 0; i < flickeringLights.Length; i++)
                {
                    if (flickeringLights[i] == null) continue;
                    // Slow noise + a rare, short dip (the bulb "breathes").
                    float noise = Mathf.PerlinNoise(Time.time * 0.8f, i * 7.3f) * 2f - 1f;
                    float outage = Mathf.PerlinNoise(Time.time * 3.1f, 40f + i) > 0.86f ? -1.5f : 0f;
                    flickeringLights[i].intensity = flickerIntensities[i] * (1f + (noise + outage) * flickerStrength);
                }
        }

        void OnDisable() => Restore();

        static float[] Store(Light[] lights)
        {
            if (lights == null) return new float[0];
            var v = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) v[i] = lights[i] != null ? lights[i].intensity : 0f;
            return v;
        }
    }
}
