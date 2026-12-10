using System.Collections.Generic;
using LastFrontier.Core;
using UnityEngine;

namespace LastFrontier.World
{
    public enum POIType
    {
        Landmark = 0,
        Volcano = 1,
        Lake = 2,
        River = 3,
        Forest = 4,
        Settlement = 5,
        Ruins = 6,
        Cave = 7,
        Waterfall = 8,
        Camp = 9
    }

    /// <summary>
    /// Punto de interés del mapa. Se descubre al acercarse y aparece en el mapa con su icono.
    /// El descubrimiento se guarda en PlayerPrefs hasta que exista el SaveManager (Fase 2).
    /// </summary>
    public class WorldPOI : MonoBehaviour
    {
        private const string PrefsPrefix = "lf.poi.";
        private static readonly List<WorldPOI> all = new List<WorldPOI>();

        [SerializeField] private string poiId = "poi";
        [SerializeField] private string displayName = "Lugar";
        [SerializeField] private POIType type = POIType.Landmark;
        [SerializeField] private float discoveryRadius = 40f;
        [SerializeField] private bool visibleBeforeDiscovery = true;

        private Transform player;
        private float checkTimer;

        public static IReadOnlyList<WorldPOI> All => all;
        public string Id => poiId;
        public string DisplayName => displayName;
        public POIType Type => type;
        public bool VisibleBeforeDiscovery => visibleBeforeDiscovery;
        public bool Discovered { get; private set; }

        private void OnEnable()
        {
            all.Add(this);
            Discovered = PlayerPrefs.GetInt(PrefsPrefix + poiId, 0) == 1;
        }

        private void OnDisable() => all.Remove(this);

        private void Update()
        {
            if (Discovered) { enabled = false; return; }
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = 0.5f;

            if (player == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go == null) return;
                player = go.transform;
            }

            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude <= discoveryRadius * discoveryRadius) Discover();
        }

        public void Discover()
        {
            if (Discovered) return;
            Discovered = true;
            PlayerPrefs.SetInt(PrefsPrefix + poiId, 1);
            GameEvents.RaiseLocationDiscovered(poiId);
            GameEvents.Notify($"Descubierto: {displayName}");
        }

        /// <summary>Borra los descubrimientos (al comenzar una partida nueva).</summary>
        public static void ResetAllDiscoveries(IEnumerable<string> ids)
        {
            foreach (var id in ids) PlayerPrefs.DeleteKey(PrefsPrefix + id);
        }

#if UNITY_EDITOR
        public void EditorSetup(string id, string name, POIType poiType, float radius)
        {
            poiId = id;
            displayName = name;
            type = poiType;
            discoveryRadius = radius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, discoveryRadius);
        }
#endif
    }
}
