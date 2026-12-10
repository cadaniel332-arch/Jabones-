using UnityEngine;

namespace LastFrontier.World
{
    /// <summary>Aplica la niebla de la zona dominante después de que todas las FogZone se evalúen.</summary>
    [DefaultExecutionOrder(1000)]
    public class FogZoneManager : MonoBehaviour
    {
        private void LateUpdate() => FogZone.ApplyFrame(Time.deltaTime);
    }
}
