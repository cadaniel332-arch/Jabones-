using LastFrontier.Core;
using LastFrontier.Player;
using UnityEngine;

namespace LastFrontier.World
{
    /// <summary>
    /// Volumen de agua (mar, lago). Hasta que exista el sistema de nado, si la cabeza del jugador queda
    /// bajo la superficie se le devuelve a la orilla segura más cercana.
    /// Requiere un BoxCollider marcado como Trigger.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WaterVolume : MonoBehaviour
    {
        [SerializeField] private float surfaceHeight;
        [SerializeField] private string warning = "El agua es demasiado profunda. Vuelves a la orilla.";
        [SerializeField] private float graceSeconds = 0.6f;

        private float submergedTime;

        public float SurfaceHeight => surfaceHeight;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        private void OnTriggerStay(Collider other)
        {
            var motor = other.GetComponent<PlayerMotor>();
            if (motor == null) return;

            float headY = motor.transform.position.y + motor.EyeHeight;
            if (headY < surfaceHeight + 0.6f) motor.BlockSafeTracking(1f);
            if (headY < surfaceHeight)
            {
                submergedTime += Time.deltaTime;
                if (submergedTime >= graceSeconds)
                {
                    submergedTime = 0f;
                    motor.ReturnToSafePosition();
                    GameEvents.Notify(warning);
                }
            }
            else submergedTime = 0f;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<PlayerMotor>() != null) submergedTime = 0f;
        }

#if UNITY_EDITOR
        public void EditorSetup(float surface, string message)
        {
            surfaceHeight = surface;
            warning = message;
        }
#endif
    }
}
