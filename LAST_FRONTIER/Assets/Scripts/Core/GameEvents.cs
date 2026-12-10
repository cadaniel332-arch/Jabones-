using System;
using LastFrontier.Inventory;

namespace LastFrontier.Core
{
    /// <summary>
    /// Bus de eventos desacoplado. Los sistemas de la Fase 2 (inventario, supervivencia, misiones)
    /// se suscribirán aquí sin que los emisores (recursos, puntos de interés) los conozcan.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Un recurso fue recolectado: (objeto, cantidad).</summary>
        public static event Action<ItemDefinition, int> ItemGathered;

        /// <summary>Mensaje corto para mostrar en el HUD.</summary>
        public static event Action<string> Notification;

        /// <summary>El jugador descubrió un lugar del mapa (id del punto de interés).</summary>
        public static event Action<string> LocationDiscovered;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ItemGathered = null;
            Notification = null;
            LocationDiscovered = null;
        }

        public static void RaiseItemGathered(ItemDefinition item, int amount) => ItemGathered?.Invoke(item, amount);
        public static void Notify(string message) => Notification?.Invoke(message);
        public static void RaiseLocationDiscovered(string id) => LocationDiscovered?.Invoke(id);
    }
}
