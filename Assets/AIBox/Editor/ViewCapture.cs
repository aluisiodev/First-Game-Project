using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIBox.EditorTools
{
    /// <summary>
    /// Takes screenshots of the open scene from fixed points of the room, by day and by night,
    /// without entering Play mode. Saves to "Captures/" in the project root (outside Assets).
    /// Menu: AI-Box > Capture views (day and night).
    /// </summary>
    public static class ViewCapture
    {
        const int Width = 1280;
        const int Height = 720;
        const string Folder = "Captures";

        struct View
        {
            public string name;
            public Vector3 position;
            public Vector3 target;
            public float fov;

            public View(string name, Vector3 position, Vector3 target, float fov)
            {
                this.name = name;
                this.position = position;
                this.target = target;
                this.fov = fov;
            }
        }

        // Bedroom: x from -2.5 to 2.5 (east = window), z from -2 to 2 (north = desk), height 2.6.
        static View[] Views() => new[]
        {
            new View("1_entrance_facing_desk", new Vector3(-0.4f, 1.6f, -1.7f), new Vector3(0.3f, 0.9f, 1.6f), 70f),
            new View("2_sitting_at_desk", new Vector3(0.55f, 1.2f, 0.85f), new Vector3(0.55f, 0.95f, 1.9f), 70f),
            new View("3_window", new Vector3(-0.2f, 1.6f, 0.4f), new Vector3(2.5f, 1.45f, 0.8f), 70f),
            new View("4_tv_and_printer", new Vector3(0.6f, 1.6f, 1.3f), new Vector3(-0.2f, 0.8f, -1.9f), 75f),
            new View("5_bed", new Vector3(1.4f, 1.6f, -0.6f), new Vector3(-2.2f, 0.6f, 1.0f), 70f),
            new View("6_overview", new Vector3(2.3f, 2.45f, -1.85f), new Vector3(-1.2f, 0.4f, 1.0f), 95f),
            new View("7_watching_tv", new Vector3(1.25f, 0.98f, -0.72f), new Vector3(1.25f, 0.71f, -1.55f), 65f),
            new View("8_hallway_kitchen", new Vector3(-0.4f, 1.45f, -2.5f), new Vector3(0.4f, 1.0f, -6.0f), 80f),
            new View("9_bathroom", new Vector3(-0.6f, 1.45f, -2.9f), new Vector3(-2.2f, 1.0f, -4.0f), 80f),
            new View("10_kitchen_fridge", new Vector3(1.8f, 1.45f, -3.2f), new Vector3(-1.6f, 0.9f, -5.6f), 80f),
        };

        [MenuItem("AI-Box/Capture views (day and night)")]
        public static void Capture()
        {
            var cycle = Object.FindAnyObjectByType<DayNightCycle>();
            Camera reference = cycle != null && cycle.playerCamera != null ? cycle.playerCamera : Camera.main;
            if (reference == null)
            {
                EditorUtility.DisplayDialog("AI-Box", "Open the Room_Prototype scene first (player camera not found).", "Ok");
                return;
            }

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, Folder);
            Directory.CreateDirectory(folder);

            bool originalNight = cycle != null && cycle.night;
            var go = new GameObject("Temporary_Capture_Camera") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var effect = reference.GetComponent<PixelEffect>();
            bool pixelate = effect != null && effect.enabled && effect.mode != PixelEffect.Mode.Off;
            int lowHeight = pixelate ? effect.pixelHeight : Height;
            int lowWidth = Mathf.RoundToInt(lowHeight * (float)Width / Height);
            var lowRt = new RenderTexture(lowWidth, lowHeight, 24, RenderTextureFormat.ARGB32)
                { filterMode = FilterMode.Point, antiAliasing = 1 };
            int total = 0;

            try
            {
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(reference);
                cam.targetTexture = pixelate ? lowRt : rt;
                cam.enabled = false;

                var modes = cycle != null ? new[] { false, true } : new[] { false };
                foreach (bool night in modes)
                {
                    if (cycle != null)
                    {
                        cycle.night = night;
                        cycle.Apply();
                        cam.backgroundColor = cycle.playerCamera != null ? cycle.playerCamera.backgroundColor : cam.backgroundColor;
                    }

                    foreach (var v in Views())
                    {
                        cam.transform.SetPositionAndRotation(v.position, Quaternion.LookRotation(v.target - v.position, Vector3.up));
                        cam.fieldOfView = v.fov;
                        if (pixelate) Render(cam, lowRt);
                        else Render(cam, rt);

                        // With the pixel effect on, saves three versions: soft palette (default), hard palette and pixel only.
                        var variants = pixelate
                            ? new[] { PixelEffect.Mode.SoftPalette, PixelEffect.Mode.PixelWithPalette, PixelEffect.Mode.PixelOnly }
                            : new[] { PixelEffect.Mode.Off };
                        foreach (var variant in variants)
                        {
                            if (pixelate)
                            {
                                var mat = effect.CreateMaterial(night ? PixelEffect.Palette.Night : PixelEffect.Palette.Day);
                                mat.SetVector("_Resolution", new Vector4(lowWidth, lowHeight, 0f, 0f));
                                mat.SetFloat("_UsePalette", PixelEffect.PaletteValue(variant));
                                Graphics.Blit(lowRt, rt, mat);
                                Object.DestroyImmediate(mat);
                            }

                            var previous = RenderTexture.active;
                            RenderTexture.active = rt;
                            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                            tex.Apply();
                            RenderTexture.active = previous;

                            // No suffix = the game's default look (soft palette); the others are for comparison.
                            string suffix = variant == PixelEffect.Mode.PixelWithPalette ? "_hard_palette"
                                : variant == PixelEffect.Mode.PixelOnly ? "_no_palette" : "";
                            string file = Path.Combine(folder, $"{v.name}_{(night ? "night" : "day")}{suffix}.png");
                            File.WriteAllBytes(file, tex.EncodeToPNG());
                            total++;
                        }
                    }
                }
            }
            finally
            {
                if (cycle != null)
                {
                    cycle.night = originalNight;
                    cycle.Apply();
                }
                RenderTexture.active = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(tex);
                rt.Release();
                Object.DestroyImmediate(rt);
                lowRt.Release();
                Object.DestroyImmediate(lowRt);
            }

            Debug.Log($"[AI-Box] {total} captures saved to {folder}");
        }

        static void Render(Camera cam, RenderTexture rt)
        {
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request))
                RenderPipeline.SubmitRenderRequest(cam, request);
            else
                cam.Render();
        }
    }
}
