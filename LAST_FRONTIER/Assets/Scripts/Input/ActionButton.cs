using UnityEngine;
using UnityEngine.EventSystems;

namespace LastFrontier.Controls
{
    /// <summary>Botón táctil de pulsación única (saltar, interactuar, agacharse, cámara, pausa, mapa).</summary>
    public class ActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private MobileAction action = MobileAction.Jump;
        [SerializeField] private float pressedScale = 0.9f;

        private Vector3 baseScale = Vector3.one;
        private bool pressed;

        public MobileAction Action => action;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInput.Instance != null) MobileInput.Instance.Press(action);
            if (!pressed) baseScale = transform.localScale;
            pressed = true;
            transform.localScale = baseScale * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData) => Restore();
        private void OnDisable() => Restore();

        private void Restore()
        {
            if (pressed) transform.localScale = baseScale;
            pressed = false;
        }
    }
}
