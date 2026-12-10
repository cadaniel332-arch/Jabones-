using LastFrontier.Controls;
using LastFrontier.Core;
using UnityEngine;

namespace LastFrontier.UI
{
    /// <summary>Menú de pausa: reanudar, configuración y volver al menú principal.</summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private SettingsUI settings;
        [SerializeField] private MapUI map;

        private void Awake()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settings != null)
            {
                settings.gameObject.SetActive(false);
                settings.Closed += OnSettingsClosed;
            }
        }

        private void OnDestroy()
        {
            if (settings != null) settings.Closed -= OnSettingsClosed;
            if (GameState.IsPaused) GameState.SetPaused(false);
        }

        private void Update()
        {
            bool toggle = DesktopInput.PausePressed();
            if (MobileInput.Instance != null) toggle |= MobileInput.Instance.Consume(MobileAction.Pause);
            if (!toggle) return;

            if (map != null && map.IsOpen) { map.Close(); return; }
            if (settings != null && settings.gameObject.activeSelf) { settings.Close(); return; }
            TogglePause();
        }

        private void OnApplicationPause(bool paused)
        {
            // Al minimizar la app en Android, pausar automáticamente.
            if (paused && !GameState.IsPaused) Pause();
        }

        public void TogglePause()
        {
            if (GameState.IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            GameState.SetPaused(true);
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        public void Resume()
        {
            if (settings != null && settings.gameObject.activeSelf) settings.Close();
            if (pausePanel != null) pausePanel.SetActive(false);
            GameState.SetPaused(false);
        }

        public void OpenSettings()
        {
            if (settings == null) return;
            if (pausePanel != null) pausePanel.SetActive(false);
            settings.Open();
        }

        private void OnSettingsClosed()
        {
            if (GameState.IsPaused && pausePanel != null) pausePanel.SetActive(true);
        }

        public void GoToMainMenu()
        {
            GameSettings.Save();
            PlayerPrefs.Save();
            SceneLoader.Load(SceneLoader.MainMenu);
        }
    }
}
