using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Day or night light (the clock in GameState decides). Prototype: only light, sky and fog.
    /// Later, each phase gets its own palette (washed-out VHS by day, Blue night by night).
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public Light sun;
        [Tooltip("Lights that only turn on at night (desk lamp, etc.).")]
        public Light[] nightLights;
        [Tooltip("Lights that are only on by day (daylight through the window, etc.).")]
        public Light[] dayLights;
        [Tooltip("Objects that only show up at night (lit windows in the city, etc.).")]
        public GameObject[] nightObjects;
        [Tooltip("Screen glow (AI, notebook, TV). Weaker by day; at night they dominate the room.")]
        public Light[] screenGlows;
        public float[] glowIntensities;
        [Range(0f, 1f)] public float dayGlowFactor = 0.25f;
        public Camera playerCamera;
        [Tooltip("Changes the pixel effect palette along with day/night.")]
        public PixelEffect pixelEffect;
        [Tooltip("Avoids switching day/night while the player types on the notebook.")]
        public FirstPersonController player;
        public bool night;

        public Color daySunColor = new Color(1f, 0.92f, 0.8f);
        public float daySunIntensity = 3.0f;
        public Color moonColor = new Color(0.5f, 0.6f, 0.95f);
        public float moonIntensity = 0.25f;

        public Color dayAmbient = new Color(0.34f, 0.35f, 0.37f);
        public Color nightAmbient = new Color(0.035f, 0.045f, 0.08f);
        public Color daySky = new Color(0.66f, 0.74f, 0.82f);
        public Color nightSky = new Color(0.025f, 0.035f, 0.07f);

        void Start() => Apply();

        public void Apply()
        {
            if (sun != null)
            {
                sun.color = night ? moonColor : daySunColor;
                sun.intensity = night ? moonIntensity : daySunIntensity;
            }

            if (nightLights != null)
                foreach (var lightSource in nightLights)
                    if (lightSource != null) lightSource.enabled = night;

            if (dayLights != null)
                foreach (var lightSource in dayLights)
                    if (lightSource != null) lightSource.enabled = !night;

            if (nightObjects != null)
                foreach (var item in nightObjects)
                    if (item != null) item.SetActive(night);

            if (screenGlows != null && glowIntensities != null)
                for (int i = 0; i < screenGlows.Length && i < glowIntensities.Length; i++)
                    if (screenGlows[i] != null)
                        screenGlows[i].intensity = glowIntensities[i] * (night ? 1f : dayGlowFactor);

            RenderSettings.ambientLight = night ? nightAmbient : dayAmbient;
            Color sky = night ? nightSky : daySky;
            RenderSettings.fogColor = sky;
            if (playerCamera != null) playerCamera.backgroundColor = sky;
            if (pixelEffect != null) pixelEffect.SetPalette(night ? PixelEffect.Palette.Night : PixelEffect.Palette.Day);
        }
    }
}
