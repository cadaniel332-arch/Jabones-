using System;
using LastFrontier.Controls;
using LastFrontier.Core;
using LastFrontier.Player;
using UnityEngine;

namespace LastFrontier.CameraSystem
{
    /// <summary>
    /// Cámara única con dos perspectivas sobre el mismo personaje:
    /// tercera persona (órbita con colisión y suavizado) y primera persona (ojos, balanceo opcional).
    /// Lee la entrada táctil, ratón y mando. Se ejecuta antes que PlayerMotor para que el yaw esté actualizado.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CameraRig : MonoBehaviour
    {
        [Header("Objetivo")]
        [SerializeField] private Transform target;
        [Tooltip("Opcional: si se asigna, la altura de los ojos sigue al personaje al agacharse.")]
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private float cameraHeight = 1.55f;

        [Header("Tercera persona")]
        [SerializeField] private float thirdPersonDistance = 3.5f;
        [SerializeField] private float minDistance = 0.3f;
        [SerializeField] private float shoulderOffset = 0.35f;
        [SerializeField] private float thirdPersonMinPitch = -35f;
        [SerializeField] private float thirdPersonMaxPitch = 70f;
        [SerializeField] private float positionSmooth = 15f;
        [SerializeField] private float distanceRecoverSpeed = 5f;
        [SerializeField] private float collisionRadius = 0.22f;
        [SerializeField] private LayerMask collisionMask = Physics.DefaultRaycastLayers;

        [Header("Primera persona")]
        [SerializeField] private float firstPersonDistance = 0.08f;
        [SerializeField] private float firstPersonMinPitch = -80f;
        [SerializeField] private float firstPersonMaxPitch = 80f;
        [SerializeField] private bool headBob = true;
        [SerializeField] private float headBobAmplitude = 0.035f;
        [SerializeField] private float headBobFrequency = 1.9f;

        [Header("Sensibilidad")]
        [Tooltip("Grados por píxel de referencia. Se multiplica por la sensibilidad de Configuración.")]
        [SerializeField] private float sensitivity = 0.12f;

        [Header("Inicio")]
        [SerializeField] private bool startInFirstPerson;
        [SerializeField] private bool useSavedPreference = true;

        private readonly RaycastHit[] hits = new RaycastHit[12];
        private float yaw;
        private float pitch = 15f;
        private bool firstPerson;
        private Vector3 smoothedFocus;
        private float currentDistance;
        private float bobPhase;
        private float bobWeight;

        public float Yaw => yaw;
        public float Pitch => pitch;
        public bool IsFirstPerson => firstPerson;
        public Transform Target => target;
        public Vector3 FlatForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        /// <summary>Se invoca con true al pasar a primera persona y false a tercera.</summary>
        public event Action<bool> PerspectiveChanged;

        private void Start()
        {
            if (target == null)
            {
                Debug.LogError("CameraRig: falta asignar Target.", this);
                enabled = false;
                return;
            }

            yaw = target.eulerAngles.y;
            smoothedFocus = FocusPoint();
            currentDistance = thirdPersonDistance;
            bool fp = useSavedPreference ? GameSettings.StartInFirstPerson : startInFirstPerson;
            SetFirstPerson(fp, true);
            SnapToTarget();
        }

        private void Update()
        {
            bool toggle = DesktopInput.SwitchCameraPressed();
            if (MobileInput.Instance != null) toggle |= MobileInput.Instance.Consume(MobileAction.SwitchCamera);

            Vector2 look = MobileInput.Instance != null ? MobileInput.Instance.ConsumeLook() : Vector2.zero;
            look += DesktopInput.GetLookDelta();

            if (GameState.IsGameplayBlocked) return;
            if (toggle) TogglePerspective();

            float sens = sensitivity * GameSettings.LookSensitivity;
            float invert = GameSettings.InvertY ? -1f : 1f;
            yaw = Mathf.Repeat(yaw + look.x * sens, 360f);
            pitch -= look.y * sens * invert;
            ClampPitch();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = FocusPoint();

            if (firstPerson)
            {
                smoothedFocus = focus;
                transform.position = focus + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * firstPersonDistance
                                     + HeadBobOffset(dt);
            }
            else
            {
                smoothedFocus = Vector3.Lerp(smoothedFocus, focus, 1f - Mathf.Exp(-positionSmooth * dt));
                Vector3 right = rotation * Vector3.right;
                float shoulder = CastDistance(smoothedFocus, right, shoulderOffset);
                Vector3 pivot = smoothedFocus + right * shoulder;

                Vector3 back = -(rotation * Vector3.forward);
                float allowed = CastDistance(pivot, back, thirdPersonDistance);
                currentDistance = allowed < currentDistance
                    ? allowed
                    : Mathf.MoveTowards(currentDistance, allowed, distanceRecoverSpeed * dt);
                transform.position = pivot + back * currentDistance;
            }

            transform.rotation = rotation;
        }

        public void TogglePerspective() => SetFirstPerson(!firstPerson, false);

        public void SetFirstPerson(bool value, bool force)
        {
            if (firstPerson == value && !force) return;
            firstPerson = value;
            if (firstPerson) pitch = Mathf.Clamp(pitch - 10f, firstPersonMinPitch, firstPersonMaxPitch);
            else
            {
                currentDistance = minDistance;
                smoothedFocus = FocusPoint();
            }
            ClampPitch();
            PerspectiveChanged?.Invoke(firstPerson);
        }

        /// <summary>Coloca la cámara en su posición final sin suavizado (al aparecer o teletransportar).</summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            smoothedFocus = FocusPoint();
            currentDistance = firstPerson ? 0f : thirdPersonDistance;
            LateUpdate();
        }

        private Vector3 FocusPoint()
        {
            float eye = motor != null ? motor.EyeHeight : cameraHeight;
            return target.position + Vector3.up * eye;
        }

        private void ClampPitch()
        {
            pitch = firstPerson
                ? Mathf.Clamp(pitch, firstPersonMinPitch, firstPersonMaxPitch)
                : Mathf.Clamp(pitch, thirdPersonMinPitch, thirdPersonMaxPitch);
        }

        private Vector3 HeadBobOffset(float dt)
        {
            if (!headBob || motor == null) return Vector3.zero;
            float speedFactor = motor.IsGrounded ? Mathf.Clamp01(motor.HorizontalSpeed / Mathf.Max(0.1f, motor.WalkSpeed)) : 0f;
            bobWeight = Mathf.Lerp(bobWeight, speedFactor, 1f - Mathf.Exp(-10f * dt));
            bobPhase += dt * headBobFrequency * Mathf.Max(0.5f, motor.HorizontalSpeed / Mathf.Max(0.1f, motor.WalkSpeed)) * Mathf.PI * 2f;
            float vertical = Mathf.Sin(bobPhase * 2f) * headBobAmplitude;
            float lateral = Mathf.Cos(bobPhase) * headBobAmplitude * 0.6f;
            return (Vector3.up * vertical + (Quaternion.Euler(0f, yaw, 0f) * Vector3.right) * lateral) * bobWeight;
        }

        /// <summary>Distancia libre desde origin en una dirección, ignorando al propio personaje y triggers.</summary>
        private float CastDistance(Vector3 origin, Vector3 direction, float maxDistance)
        {
            if (maxDistance <= 0f) return 0f;
            int count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, hits, maxDistance,
                collisionMask, QueryTriggerInteraction.Ignore);
            float best = maxDistance;
            for (int i = 0; i < count; i++)
            {
                Transform t = hits[i].transform;
                if (t == target || t.IsChildOf(target)) continue;
                if (hits[i].distance <= 0f && hits[i].point == Vector3.zero) continue;
                best = Mathf.Min(best, hits[i].distance);
            }
            return Mathf.Max(0f, best - 0.05f);
        }
    }
}
