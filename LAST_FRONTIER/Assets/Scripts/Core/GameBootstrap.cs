using UnityEngine;

namespace LastFrontier.Core
{
    /// <summary>
    /// Escena Boot: inicializa sistemas globales y abre el menú principal.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private int targetFrameRate = 60;
        [SerializeField] private bool preventScreenSleep = true;
        [SerializeField] private string firstScene = SceneLoader.MainMenu;

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            if (preventScreenSleep) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            GameSettings.Load();
        }

        private void Start()
        {
            SceneLoader.Load(firstScene);
        }
    }
}
