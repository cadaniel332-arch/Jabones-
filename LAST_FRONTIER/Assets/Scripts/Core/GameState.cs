using System;
using UnityEngine;

namespace LastFrontier.Core
{
    /// <summary>
    /// Estado global de la partida en curso (pausa y paneles modales que bloquean el control del jugador).
    /// </summary>
    public static class GameState
    {
        private static int modalCount;

        public static bool IsPaused { get; private set; }

        /// <summary>True si hay pausa o un panel modal abierto (mapa, inventario...). El jugador no debe moverse.</summary>
        public static bool IsGameplayBlocked => IsPaused || modalCount > 0;

        public static event Action<bool> PausedChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            modalCount = 0;
            PausedChanged = null;
        }

        public static void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            PausedChanged?.Invoke(paused);
        }

        public static void PushModal() => modalCount++;
        public static void PopModal() => modalCount = Mathf.Max(0, modalCount - 1);

        /// <summary>Restablece el estado al cambiar de escena.</summary>
        public static void ResetForSceneChange()
        {
            modalCount = 0;
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}
