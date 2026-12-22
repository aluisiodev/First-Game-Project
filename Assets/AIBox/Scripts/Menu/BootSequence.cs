using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// The CRT startup before the menu: power button pop, tube thump, BOX/BIOS POST (memory counting up,
    /// disks, "no network card"), the logo and then the menu. Any key or click skips to the end.
    /// Only writes to ComputerScreen and plays sounds; DiegeticMenu decides what comes next (OnFinish event).
    /// </summary>
    public class BootSequence : MonoBehaviour
    {
        public ComputerScreen screen;
        [Tooltip("Monitor/case sound (3D, near the desk).")]
        public AudioSource sound;
        [Tooltip("Continuous hum of the CRT when on (loop).")]
        public AudioSource hum;
        [Tooltip("Wait before turning on (the bedroom shows up still first).")]
        public float initialWait = 1.2f;
        [Tooltip("Multiplies every pause of the boot (1 = normal, lower = faster).")]
        public float rhythm = 1f;

        /// <summary>The CRT lit up (the camera starts to get closer).</summary>
        public event Action OnLightUp;
        /// <summary>The boot is over (complete or skipped): time for the menu.</summary>
        public event Action OnFinish;

        public bool Running { get; private set; }
        public float Progress { get; private set; }

        Coroutine routine;
        float canSkipAt;

        public void Begin()
        {
            if (Running || screen == null) return;
            Running = true;
            Progress = 0f;
            canSkipAt = Time.time + initialWait + 0.5f;
            routine = StartCoroutine(Boot());
        }

        /// <summary>Cuts the boot and goes straight to the end (logo skipped, menu at once).</summary>
        public void Skip()
        {
            if (!Running) return;
            if (routine != null) StopCoroutine(routine);
            if (sound != null) sound.Stop();
            StartHum();
            Finish();
        }

        /// <summary>Stops everything without telling anyone (the game was started some other way).</summary>
        public void Cancel()
        {
            if (routine != null) StopCoroutine(routine);
            Running = false;
        }

        public void StopHum()
        {
            if (hum != null) hum.Stop();
        }

        void Update()
        {
            // Only with the game window focused: in the editor the Input System also hears the keyboard of other programs.
            if (!Running || Time.time < canSkipAt || !Application.isFocused) return;
            var t = Keyboard.current;
            var m = Mouse.current;
            if ((t != null && t.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame)) Skip();
        }

        IEnumerator Boot()
        {
            yield return Wait(initialWait);
            Play(ProceduralSound.Crackle(), 1f);
            yield return Wait(0.25f);
            screen.ShowBoot();
            OnLightUp?.Invoke();
            Play(ProceduralSound.TurnOnCRT(), 0.9f);
            StartHum();
            yield return Wait(0.9f);

            screen.WriteBoot("BOX/BIOS v2.07  ·  Caixa Sistemas Ltda.");
            screen.WriteBoot("");
            yield return Wait(0.45f);
            screen.WriteBoot("Processador: K7  900 MHz");
            Play(ProceduralSound.Beep(1000f, 0.12f), 0.5f);
            yield return Wait(0.35f);

            // Memory counting up, as in old PCs.
            screen.WriteBoot("Memória: 0 KB");
            const int total = 262144;
            float start = Time.time, duration = 1.1f * rhythm;
            while (Time.time - start < duration)
            {
                int kb = Mathf.RoundToInt(Mathf.Lerp(0, total, (Time.time - start) / duration) / 1024f) * 1024;
                screen.ReplaceLastLine("Memória: " + kb + " KB");
                yield return null;
            }
            screen.ReplaceLastLine("Memória: " + total + " KB  OK");
            Progress = 0.3f;
            yield return Wait(0.3f);

            Play(ProceduralSound.Disc(1.6f), 0.8f);
            screen.WriteBoot("");
            screen.WriteBoot("Detectando unidades...");
            yield return Wait(0.55f);
            screen.WriteBoot("  Primário mestre ....... DISCO 40 GB");
            yield return Wait(0.35f);
            screen.WriteBoot("  Primário escravo ...... CD-ROM");
            yield return Wait(0.35f);
            screen.WriteBoot("  Rede .................. nenhuma placa encontrada");
            Progress = 0.6f;
            yield return Wait(0.6f);
            screen.WriteBoot("");
            screen.WriteBoot("Último desligamento: há 2 anos, 3 meses");
            yield return Wait(0.9f);
            screen.WriteBoot("Iniciando a partir do disco");
            for (int i = 0; i < 3; i++)
            {
                yield return Wait(0.3f);
                screen.ReplaceLastLine("Iniciando a partir do disco" + new string('.', i + 1));
            }
            yield return Wait(0.4f);

            screen.ShowLogo(
                "<size=120>A.I. BOX</size>\n\n" +
                "<color=#6b6a5e>sistema de inicialização</color>");
            Play(ProceduralSound.Beep(880f, 0.08f), 0.4f);
            Progress = 0.9f;
            yield return Wait(1.4f);
            Finish();
        }

        void Finish()
        {
            Running = false;
            Progress = 1f;
            OnFinish?.Invoke();
        }

        void StartHum()
        {
            if (hum == null || hum.isPlaying) return;
            if (hum.clip == null) hum.clip = ProceduralSound.Hum();
            hum.loop = true;
            hum.Play();
        }

        void Play(AudioClip c, float volume)
        {
            if (sound != null && c != null) sound.PlayOneShot(c, volume);
        }

        WaitForSeconds Wait(float s) => new WaitForSeconds(s * rhythm);
    }
}
