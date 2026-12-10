using LastFrontier.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LastFrontier.UI
{
    /// <summary>Menú principal: continuar, nueva partida, configuración, créditos y salir.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private SettingsUI settings;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Text versionText;
        [Tooltip("Ids de los puntos de interés que se reinician al empezar una partida nueva.")]
        [SerializeField] private string[] poiIds = new string[0];

        private const string StartedKey = "lf.game.started";

        private void Awake()
        {
            GameState.ResetForSceneChange();
            if (settings != null)
            {
                settings.gameObject.SetActive(false);
                settings.Closed += ShowMain;
            }
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (versionText != null) versionText.text = "v" + Application.version + " · Prototipo MVP 0.1";
            // "Continuar" estará disponible cuando exista el SaveManager (Fase 2). De momento
            // retoma la exploración conservando los lugares descubiertos.
            if (continueButton != null) continueButton.interactable = PlayerPrefs.GetInt(StartedKey, 0) == 1;
            ShowMain();
        }

        private void OnDestroy()
        {
            if (settings != null) settings.Closed -= ShowMain;
        }

        public void NewGame()
        {
            WorldPOIResetter.Reset(poiIds);
            PlayerPrefs.SetInt(StartedKey, 1);
            PlayerPrefs.Save();
            SceneLoader.Load(SceneLoader.SurvivalPrototype);
        }

        public void ContinueGame() => SceneLoader.Load(SceneLoader.SurvivalPrototype);

        public void OpenSettings()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settings != null) settings.Open();
        }

        public void OpenCredits()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(true);
        }

        public void ShowMain()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (mainPanel != null) mainPanel.SetActive(true);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

#if UNITY_EDITOR
        public void EditorSetPoiIds(string[] ids) => poiIds = ids;
#endif
    }

    internal static class WorldPOIResetter
    {
        public static void Reset(string[] ids) => World.WorldPOI.ResetAllDiscoveries(ids);
    }
}
