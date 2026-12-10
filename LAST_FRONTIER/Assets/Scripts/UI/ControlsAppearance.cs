using LastFrontier.Core;
using UnityEngine;

namespace LastFrontier.UI
{
    /// <summary>Aplica la transparencia y el tamaño de los controles táctiles elegidos en Configuración.</summary>
    public class ControlsAppearance : MonoBehaviour
    {
        [SerializeField] private CanvasGroup controlsGroup;
        [SerializeField] private RectTransform[] scalableControls = new RectTransform[0];

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply()
        {
            if (controlsGroup != null) controlsGroup.alpha = GameSettings.ControlsOpacity;
            float s = GameSettings.ButtonScale;
            foreach (var rt in scalableControls)
                if (rt != null) rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
