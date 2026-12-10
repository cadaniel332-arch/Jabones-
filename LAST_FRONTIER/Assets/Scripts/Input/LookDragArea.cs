using UnityEngine;
using UnityEngine.EventSystems;

namespace LastFrontier.Controls
{
    /// <summary>
    /// Zona táctil para girar la cámara. Normaliza el desplazamiento a una pantalla de 1080 px de alto
    /// para que la sensibilidad sea igual en cualquier resolución.
    /// </summary>
    public class LookDragArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float ReferenceHeight = 1080f;

        private int activePointer = int.MinValue;
        private Vector2 previousPosition;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointer != int.MinValue) return;
            activePointer = eventData.pointerId;
            previousPosition = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer || MobileInput.Instance == null) return;

            Vector2 delta = eventData.position - previousPosition;
            previousPosition = eventData.position;

            float scale = ReferenceHeight / Mathf.Max(1f, Screen.height);
            MobileInput.Instance.AddLook(delta * scale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointer) activePointer = int.MinValue;
        }

        private void OnDisable() => activePointer = int.MinValue;
    }
}
