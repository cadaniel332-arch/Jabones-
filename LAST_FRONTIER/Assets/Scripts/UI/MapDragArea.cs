using UnityEngine;
using UnityEngine.EventSystems;

namespace LastFrontier.UI
{
    /// <summary>Permite desplazar el mapa arrastrando con el dedo o el ratón.</summary>
    public class MapDragArea : MonoBehaviour, IDragHandler
    {
        [SerializeField] private MapUI map;
        [SerializeField] private Canvas canvas;

        public void OnDrag(PointerEventData eventData)
        {
            if (map == null) return;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            map.Pan(eventData.delta / Mathf.Max(0.01f, scale));
        }
    }
}
