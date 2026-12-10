using UnityEngine;

namespace LastFrontier.World
{
    /// <summary>
    /// Zona de niebla (Bosque Nuboso, cumbre del volcán). Aumenta la densidad y cambia el color de la
    /// niebla global de forma suave según la distancia del jugador al centro de la zona.
    /// </summary>
    public class FogZone : MonoBehaviour
    {
        [SerializeField] private float innerRadius = 60f;
        [SerializeField] private float outerRadius = 120f;
        [SerializeField] private float fogDensity = 0.03f;
        [SerializeField] private Color fogColor = new Color(0.78f, 0.82f, 0.82f);

        private static float baseDensity = -1f;
        private static Color baseColor;
        private static FogZone strongest;
        private static float strongestWeight;
        private static int lastFrame = -1;

        private Transform player;

        private void Start()
        {
            if (baseDensity < 0f)
            {
                baseDensity = RenderSettings.fogDensity;
                baseColor = RenderSettings.fogColor;
            }
            var go = GameObject.FindWithTag("Player");
            if (go != null) player = go.transform;
        }

        private void OnDestroy()
        {
            if (baseDensity >= 0f)
            {
                RenderSettings.fogDensity = baseDensity;
                RenderSettings.fogColor = baseColor;
                baseDensity = -1f;
            }
        }

        private void LateUpdate()
        {
            if (player == null || baseDensity < 0f) return;

            if (lastFrame != Time.frameCount)
            {
                lastFrame = Time.frameCount;
                strongest = null;
                strongestWeight = 0f;
            }

            Vector3 d = player.position - transform.position;
            d.y = 0f;
            float weight = 1f - Mathf.InverseLerp(innerRadius, outerRadius, d.magnitude);
            if (weight > strongestWeight || strongest == null)
            {
                strongestWeight = weight;
                strongest = this;
            }
        }

        /// <summary>Aplica la zona dominante del frame. Llamado por el FogZoneManager.</summary>
        internal static void ApplyFrame(float dt)
        {
            if (baseDensity < 0f) return;
            float targetDensity = baseDensity;
            Color targetColor = baseColor;
            if (strongest != null && strongestWeight > 0f)
            {
                float w = Mathf.SmoothStep(0f, 1f, strongestWeight);
                targetDensity = Mathf.Lerp(baseDensity, strongest.fogDensity, w);
                targetColor = Color.Lerp(baseColor, strongest.fogColor, w);
            }
            float k = 1f - Mathf.Exp(-2f * dt);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetDensity, k);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetColor, k);
        }

#if UNITY_EDITOR
        public void EditorSetup(float inner, float outer, float density, Color color)
        {
            innerRadius = inner;
            outerRadius = outer;
            fogDensity = density;
            fogColor = color;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.9f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, innerRadius);
            Gizmos.DrawWireSphere(transform.position, outerRadius);
        }
#endif
    }
}
