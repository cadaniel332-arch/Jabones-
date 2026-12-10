using UnityEngine;
using UnityEngine.EventSystems;

namespace LastFrontier.Controls
{
    /// <summary>
    /// Joystick virtual fijo. Sigue a un único dedo (pointerId) para que otros toques no lo secuestren.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [Range(0f, 0.5f)] [SerializeField] private float deadZone = 0.08f;
        [Range(0.3f, 1f)] [SerializeField] private float handleRange = 0.8f;

        private int activePointer = int.MinValue;

        private void Awake()
        {
            if (background == null) background = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointer != int.MinValue) return;
            activePointer = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer || MobileInput.Instance == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, eventData.pressEventCamera, out Vector2 point))
                return;

            Vector2 halfSize = background.rect.size * 0.5f;
            if (halfSize.x <= 0f || halfSize.y <= 0f) return;

            Vector2 axis = Vector2.ClampMagnitude(new Vector2(point.x / halfSize.x, point.y / halfSize.y), 1f);
            Vector2 output = axis.magnitude < deadZone
                ? Vector2.zero
                : axis.normalized * Mathf.InverseLerp(deadZone, 1f, axis.magnitude);

            MobileInput.Instance.SetMove(output);
            if (handle != null) handle.anchoredPosition = axis * halfSize * handleRange;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            activePointer = int.MinValue;
            if (MobileInput.Instance != null) MobileInput.Instance.SetMove(Vector2.zero);
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }
}
