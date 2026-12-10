using System;
using LastFrontier.CameraSystem;
using LastFrontier.Controls;
using LastFrontier.Core;
using UnityEngine;

namespace LastFrontier.Player
{
    /// <summary>
    /// Movimiento del personaje con CharacterController: caminar, correr, saltar (con coyote time y
    /// buffer de salto), agacharse, aceleración suave y orientación según la cámara.
    /// El pivote del jugador está en los pies.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-50)]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Velocidades (m/s)")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float sprintSpeed = 5.5f;
        [SerializeField] private float crouchSpeed = 1.8f;
        [Tooltip("Aceleración en el suelo (m/s²).")]
        [SerializeField] private float acceleration = 25f;
        [Range(0f, 1f)] [SerializeField] private float airControl = 0.35f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Salto y gravedad")]
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float terminalVelocity = -45f;
        [SerializeField] private float coyoteTime = 0.15f;
        [SerializeField] private float jumpBufferTime = 0.15f;

        [Header("Agacharse")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private float crouchTransitionSpeed = 6f;
        [Tooltip("Distancia de los ojos a la parte superior de la cápsula.")]
        [SerializeField] private float eyeOffsetFromTop = 0.14f;

        [Header("Referencias")]
        [SerializeField] private CameraRig cameraRig;

        [Header("Seguridad")]
        [Tooltip("Si el jugador cae por debajo de esta altura, reaparece en el último punto seguro.")]
        [SerializeField] private float fallRespawnY = -40f;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsMoving { get; private set; }
        public float HorizontalSpeed { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float WalkSpeed => walkSpeed;
        public float StandingHeight => standingHeight;
        public float CurrentHeight => controller != null ? controller.height : standingHeight;
        public float EyeHeight => CurrentHeight - eyeOffsetFromTop;
        public CameraRig CameraRig => cameraRig;

        /// <summary>Permite a otros sistemas (cinemáticas, menús) bloquear el control.</summary>
        public bool InputEnabled { get; set; } = true;

        public event Action Jumped;
        public event Action Landed;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalSpeed;
        private float lastGroundedTime = -10f;
        private float lastJumpPressedTime = -10f;
        private float targetHeight;
        private bool wasGrounded;
        private Vector3 lastSafePosition;
        private float safePositionTimer;
        private float safeTrackingBlockedUntil;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            targetHeight = standingHeight;
            ApplyHeight(standingHeight);
            lastSafePosition = transform.position;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            ReadInput(out Vector2 move, out bool sprintHeld, out bool jumpPressed, out bool crouchPressed);

            if (crouchPressed) ToggleCrouch();
            UpdateHeight(dt);

            bool grounded = controller.isGrounded;
            if (grounded) lastGroundedTime = Time.time;
            if (jumpPressed) lastJumpPressedTime = Time.time;

            // Dirección relativa a la cámara.
            float yaw = cameraRig != null ? cameraRig.Yaw : transform.eulerAngles.y;
            Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 desiredDirection = yawRotation * new Vector3(move.x, 0f, move.y);

            IsSprinting = sprintHeld && !IsCrouching && move.sqrMagnitude > 0.04f;
            float speed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
            Vector3 targetVelocity = desiredDirection * speed;
            float accel = grounded ? acceleration : acceleration * airControl;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, accel * dt);

            // Orientación: en primera persona el cuerpo sigue a la cámara; en tercera, al movimiento.
            bool firstPerson = cameraRig != null && cameraRig.IsFirstPerson;
            if (firstPerson)
            {
                transform.rotation = yawRotation;
            }
            else if (desiredDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(desiredDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSpeed * dt));
            }

            // Salto.
            if (grounded && verticalSpeed < 0f) verticalSpeed = -2f;

            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool canUseGround = Time.time - lastGroundedTime <= coyoteTime && verticalSpeed <= 0.01f;
            if (jumpBuffered && canUseGround)
            {
                lastJumpPressedTime = -10f;
                if (IsCrouching)
                {
                    TryStand();
                }
                else
                {
                    verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    lastGroundedTime = -10f;
                    Jumped?.Invoke();
                }
            }

            verticalSpeed = Mathf.Max(verticalSpeed + gravity * dt, terminalVelocity);

            CollisionFlags flags = controller.Move((horizontalVelocity + Vector3.up * verticalSpeed) * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;

            IsGrounded = controller.isGrounded;
            if (IsGrounded && !wasGrounded) Landed?.Invoke();
            wasGrounded = IsGrounded;

            Velocity = controller.velocity;
            HorizontalSpeed = new Vector3(Velocity.x, 0f, Velocity.z).magnitude;
            IsMoving = HorizontalSpeed > 0.1f;

            TrackSafePosition(dt);
            if (transform.position.y < fallRespawnY) ReturnToSafePosition();
        }

        private void ReadInput(out Vector2 move, out bool sprint, out bool jump, out bool crouch)
        {
            move = Vector2.zero;
            sprint = jump = crouch = false;

            MobileInput mobile = MobileInput.Instance;
            if (mobile != null)
            {
                move = mobile.MoveInput;
                sprint = mobile.SprintHeld;
                jump = mobile.Consume(MobileAction.Jump);
                crouch = mobile.Consume(MobileAction.Crouch);
            }

            move += DesktopInput.GetMove();
            move = Vector2.ClampMagnitude(move, 1f);
            sprint |= DesktopInput.SprintHeld();
            jump |= DesktopInput.JumpPressed();
            crouch |= DesktopInput.CrouchPressed();

            if (!InputEnabled || GameState.IsGameplayBlocked)
            {
                move = Vector2.zero;
                sprint = jump = crouch = false;
            }
        }

        public void ToggleCrouch()
        {
            if (IsCrouching) TryStand();
            else
            {
                IsCrouching = true;
                targetHeight = crouchHeight;
            }
        }

        private void TryStand()
        {
            if (!CanStand()) return;
            IsCrouching = false;
            targetHeight = standingHeight;
        }

        private bool CanStand()
        {
            float radius = controller.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (controller.height - controller.radius);
            float distance = standingHeight - controller.height + 0.05f;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, Mathf.Max(0.01f, distance),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void UpdateHeight(float dt)
        {
            if (Mathf.Approximately(controller.height, targetHeight)) return;
            ApplyHeight(Mathf.MoveTowards(controller.height, targetHeight, crouchTransitionSpeed * dt));
        }

        private void ApplyHeight(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void TrackSafePosition(float dt)
        {
            safePositionTimer += dt;
            if (!IsGrounded || safePositionTimer < 0.5f || Time.time < safeTrackingBlockedUntil) return;
            safePositionTimer = 0f;
            lastSafePosition = transform.position;
        }

        /// <summary>Impide registrar puntos seguros durante un tiempo (p. ej. dentro de agua profunda).</summary>
        public void BlockSafeTracking(float seconds) =>
            safeTrackingBlockedUntil = Mathf.Max(safeTrackingBlockedUntil, Time.time + seconds);

        /// <summary>Marca la posición actual como segura (p. ej. al llegar a un refugio).</summary>
        public void MarkSafePosition(Vector3 position) => lastSafePosition = position;

        /// <summary>Devuelve al jugador al último punto seguro registrado (caídas, agua profunda).</summary>
        public void ReturnToSafePosition() => Teleport(lastSafePosition + Vector3.up * 0.2f, transform.rotation);

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalSpeed = 0f;
        }
    }
}
