using UnityEngine;

namespace LastFrontier.UI
{
    /// <summary>Oculta este objeto en móviles (p. ej. la ayuda de teclado).</summary>
    public class DesktopOnly : MonoBehaviour
    {
        private void Awake()
        {
            if (Application.isMobilePlatform) gameObject.SetActive(false);
        }
    }
}
