using System;
using LastFrontier.CameraSystem;
using LastFrontier.Controls;
using LastFrontier.Core;
using UnityEngine;

namespace LastFrontier.Player
{
    /// <summary>
    /// Detecta el objeto interactuable más adecuado y lo activa con el botón "Usar" o la tecla E.
    /// Primera persona: lo que hay en el centro de la mirada. Tercera persona: lo más cercano delante.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float lookRange = 2.8f;
        [SerializeField] private float lookRadius = 0.25f;
        [SerializeField] private float proximityRadius = 2.0f;
        [SerializeField] private LayerMask interactionMask = Physics.DefaultRaycastLayers;
        [SerializeField] private float scanInterval = 0.1f;
        [SerializeField] private float interactCooldown = 0.25f;

        private readonly Collider[] overlapBuffer = new Collider[24];
        private float scanTimer;
        private float lastInteractTime = -10f;
        private IInteractable currentTarget;

        public IInteractable CurrentTarget => IsAlive(currentTarget) ? currentTarget : null;
        public event Action<IInteractable> TargetChanged;

        private void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        private void Update()
        {
            scanTimer -= Time.deltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = scanInterval;
                Scan();
            }

            bool pressed = DesktopInput.InteractPressed();
            if (MobileInput.Instance != null) pressed |= MobileInput.Instance.Consume(MobileAction.Interact);
            if (pressed && !GameState.IsGameplayBlocked) TryInteract();
        }

        public void TryInteract()
        {
            if (Time.time - lastInteractTime < interactCooldown) return;
            Scan();
            IInteractable target = CurrentTarget;
            if (target == null || !target.CanInteract(this)) return;
            lastInteractTime = Time.time;
            target.Interact(this);
            Scan();
        }

        private void Scan()
        {
            IInteractable best = null;
            bool firstPerson = cameraRig != null && cameraRig.IsFirstPerson && viewCamera != null;

            if (firstPerson)
            {
                Transform cam = viewCamera.transform;
                if (Physics.SphereCast(cam.position, lookRadius, cam.forward, out RaycastHit hit, lookRange,
                        interactionMask, QueryTriggerInteraction.Ignore))
                {
                    var candidate = hit.collider.GetComponentInParent<IInteractable>();
                    if (candidate != null && candidate.CanInteract(this)) best = candidate;
                }
            }

            if (best == null) best = FindNearby(firstPerson);
            SetTarget(best);
        }

        private IInteractable FindNearby(bool firstPerson)
        {
            Vector3 forward = cameraRig != null ? cameraRig.FlatForward : transform.forward;
            Vector3 center = transform.position + Vector3.up * 0.9f + forward * 0.6f;
            int count = Physics.OverlapSphereNonAlloc(center, proximityRadius, overlapBuffer, interactionMask,
                QueryTriggerInteraction.Ignore);

            IInteractable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = overlapBuffer[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract(this)) continue;

                Vector3 to = candidate.InteractionPoint.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                float facing = distance > 0.01f ? Vector3.Dot(forward, to / distance) : 1f;
                if (firstPerson && facing < 0.3f) continue;
                float score = distance + (1f - facing) * 1.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }

        private void SetTarget(IInteractable target)
        {
            if (ReferenceEquals(target, currentTarget) && IsAlive(target)) return;
            if (!IsAlive(target)) target = null;
            if (ReferenceEquals(target, currentTarget)) return;
            currentTarget = target;
            TargetChanged?.Invoke(target);
        }

        private static bool IsAlive(IInteractable interactable)
        {
            if (interactable == null) return false;
            return !(interactable is UnityEngine.Object unityObject) || unityObject != null;
        }
    }
}
