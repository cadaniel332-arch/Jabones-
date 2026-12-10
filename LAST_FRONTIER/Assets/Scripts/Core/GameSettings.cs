using System;
using UnityEngine;

namespace LastFrontier.Core
{
    /// <summary>
    /// Preferencias del jugador persistidas en PlayerPrefs (sensibilidad, controles, calidad, audio, cámara).
    /// Se carga de forma perezosa: cualquier sistema puede leerla aunque la escena Boot no se haya ejecutado.
    /// </summary>
    public static class GameSettings
    {
        private const string Prefix = "lf.settings.";

        public const float MinSensitivity = 0.2f, MaxSensitivity = 3f;
        public const float MinOpacity = 0.15f, MaxOpacity = 1f;
        public const float MinButtonScale = 0.7f, MaxButtonScale = 1.4f;

        private static bool loaded;
        private static float lookSensitivity = 1f;
        private static float controlsOpacity = 0.65f;
        private static float buttonScale = 1f;
        private static float masterVolume = 0.8f;
        private static int qualityLevel = -1;
        private static bool invertY;
        private static bool startInFirstPerson;
        private static bool showFps;

        /// <summary>Se invoca cada vez que cambia algún valor.</summary>
        public static event Action Changed;

        public static float LookSensitivity { get { EnsureLoaded(); return lookSensitivity; } }
        public static float ControlsOpacity { get { EnsureLoaded(); return controlsOpacity; } }
        public static float ButtonScale { get { EnsureLoaded(); return buttonScale; } }
        public static float MasterVolume { get { EnsureLoaded(); return masterVolume; } }
        /// <summary>-1 = usar el nivel por defecto del proyecto.</summary>
        public static int QualityLevel { get { EnsureLoaded(); return qualityLevel; } }
        public static bool InvertY { get { EnsureLoaded(); return invertY; } }
        public static bool StartInFirstPerson { get { EnsureLoaded(); return startInFirstPerson; } }
        public static bool ShowFps { get { EnsureLoaded(); return showFps; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }

        public static void EnsureLoaded()
        {
            if (!loaded) Load();
        }

        public static void Load()
        {
            lookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "look", 1f), MinSensitivity, MaxSensitivity);
            controlsOpacity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "opacity", 0.65f), MinOpacity, MaxOpacity);
            buttonScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "buttons", 1f), MinButtonScale, MaxButtonScale);
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "volume", 0.8f));
            qualityLevel = PlayerPrefs.GetInt(Prefix + "quality", -1);
            invertY = PlayerPrefs.GetInt(Prefix + "invertY", 0) == 1;
            startInFirstPerson = PlayerPrefs.GetInt(Prefix + "firstPerson", 0) == 1;
            showFps = PlayerPrefs.GetInt(Prefix + "fps", 0) == 1;
            loaded = true;
            Apply();
        }

        public static void Save()
        {
            EnsureLoaded();
            PlayerPrefs.SetFloat(Prefix + "look", lookSensitivity);
            PlayerPrefs.SetFloat(Prefix + "opacity", controlsOpacity);
            PlayerPrefs.SetFloat(Prefix + "buttons", buttonScale);
            PlayerPrefs.SetFloat(Prefix + "volume", masterVolume);
            PlayerPrefs.SetInt(Prefix + "quality", qualityLevel);
            PlayerPrefs.SetInt(Prefix + "invertY", invertY ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "firstPerson", startInFirstPerson ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "fps", showFps ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetLookSensitivity(float v) { EnsureLoaded(); lookSensitivity = Mathf.Clamp(v, MinSensitivity, MaxSensitivity); Notify(); }
        public static void SetControlsOpacity(float v) { EnsureLoaded(); controlsOpacity = Mathf.Clamp(v, MinOpacity, MaxOpacity); Notify(); }
        public static void SetButtonScale(float v) { EnsureLoaded(); buttonScale = Mathf.Clamp(v, MinButtonScale, MaxButtonScale); Notify(); }
        public static void SetMasterVolume(float v) { EnsureLoaded(); masterVolume = Mathf.Clamp01(v); Notify(); }
        public static void SetInvertY(bool v) { EnsureLoaded(); invertY = v; Notify(); }
        public static void SetStartInFirstPerson(bool v) { EnsureLoaded(); startInFirstPerson = v; Notify(); }
        public static void SetShowFps(bool v) { EnsureLoaded(); showFps = v; Notify(); }

        public static void SetQualityLevel(int level)
        {
            EnsureLoaded();
            qualityLevel = Mathf.Clamp(level, -1, QualitySettings.names.Length - 1);
            Notify();
        }

        private static void Notify()
        {
            Apply();
            Changed?.Invoke();
        }

        private static void Apply()
        {
            AudioListener.volume = masterVolume;
            if (qualityLevel >= 0 && qualityLevel < QualitySettings.names.Length &&
                QualitySettings.GetQualityLevel() != qualityLevel)
            {
                QualitySettings.SetQualityLevel(qualityLevel, true);
            }
        }
    }
}
