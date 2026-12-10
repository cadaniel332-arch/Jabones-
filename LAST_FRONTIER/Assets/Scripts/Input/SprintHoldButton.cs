using UnityEngine;
using UnityEngine.EventSystems;

namespace LastFrontier.Controls
{
    /// <summary>Botón de correr: activo mientras se mantiene pulsado.</summary>
    public class SprintHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.92f;

        private Vector3 baseScale = Vector3.one;
        private bool held;

        private void Awake() => baseScale = transform.localScale;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInput.Instance != null) MobileInput.Instance.SetSprint(true);
            if (!held) baseScale = transform.localScale;
            held = true;
            transform.localScale = baseScale * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData) => ResetSprint();
        public void OnPointerExit(PointerEventData eventData) => ResetSprint();
        private void OnDisable() => ResetSprint();

        private void ResetSprint()
        {
            if (MobileInput.Instance != null) MobileInput.Instance.SetSprint(false);
            if (held) transform.localScale = baseScale;
            held = false;
        }
    }
}
