using UnityEngine;
using UnityEngine.Rendering;

namespace LastFrontier.CameraSystem
{
    /// <summary>
    /// Ajusta todo lo que depende de la perspectiva: el modelo del personaje solo proyecta sombra en
    /// primera persona, campo de visión, plano cercano y la mira (crosshair) de la interfaz.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraModeManager : MonoBehaviour
    {
        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Renderers del personaje que se ocultan en primera persona (siguen proyectando sombra).")]
        [SerializeField] private Renderer[] hideInFirstPerson = new Renderer[0];
        [SerializeField] private GameObject firstPersonCrosshair;
        [SerializeField] private float firstPersonFov = 70f;
        [SerializeField] private float thirdPersonFov = 60f;
        [SerializeField] private float fovLerpSpeed = 10f;
        [SerializeField] private float firstPersonNearClip = 0.05f;
        [SerializeField] private float thirdPersonNearClip = 0.15f;

        private Camera cam;
        private float targetFov;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cameraRig == null) cameraRig = GetComponent<CameraRig>();
            targetFov = thirdPersonFov;
        }

        private void OnEnable()
        {
            if (cameraRig != null) cameraRig.PerspectiveChanged += Apply;
        }

        private void OnDisable()
        {
            if (cameraRig != null) cameraRig.PerspectiveChanged -= Apply;
        }

        private void Start()
        {
            if (cameraRig != null) Apply(cameraRig.IsFirstPerson);
            cam.fieldOfView = targetFov;
        }

        private void LateUpdate()
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-fovLerpSpeed * Time.deltaTime));
        }

        private void Apply(bool firstPerson)
        {
            targetFov = firstPerson ? firstPersonFov : thirdPersonFov;
            cam.nearClipPlane = firstPerson ? firstPersonNearClip : thirdPersonNearClip;

            foreach (Renderer r in hideInFirstPerson)
                if (r != null) r.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;

            if (firstPersonCrosshair != null) firstPersonCrosshair.SetActive(firstPerson);
        }
    }
}
