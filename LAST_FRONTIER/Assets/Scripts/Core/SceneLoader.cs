using UnityEngine.SceneManagement;

namespace LastFrontier.Core
{
    /// <summary>Nombres de escena centralizados y carga segura (restablece pausa y modales).</summary>
    public static class SceneLoader
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string SurvivalPrototype = "SurvivalPrototype";

        public static void Load(string sceneName)
        {
            GameState.ResetForSceneChange();
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}
