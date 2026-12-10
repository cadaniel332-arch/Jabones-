using System.Collections.Generic;
using UnityEngine;

namespace LastFrontier.Player
{
    /// <summary>
    /// Puente entre el movimiento y la animación. Si hay un Animator, envía los parámetros
    /// estándar (Speed, Grounded, Crouching, Sprinting, Jump). Si no, anima proceduralmente el
    /// modelo provisional (balanceo al caminar, agacharse, inclinación al correr).
    /// </summary>
    public class PlayerAnimation : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [Tooltip("Opcional. Se usará cuando exista el personaje definitivo con rig.")]
        [SerializeField] private Animator animator;
        [Tooltip("Raíz del modelo provisional (pivote en los pies).")]
        [SerializeField] private Transform proceduralModel;
        [SerializeField] private float bobAmplitude = 0.05f;
        [SerializeField] private float bobFrequency = 1.9f;
        [SerializeField] private float sprintLean = 8f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int CrouchingHash = Animator.StringToHash("Crouching");
        private static readonly int SprintingHash = Animator.StringToHash("Sprinting");
        private static readonly int JumpHash = Animator.StringToHash("Jump");

        private readonly HashSet<int> animatorParameters = new HashSet<int>();
        private float bobPhase;
        private float lean;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<PlayerMotor>();
            if (animator != null)
                foreach (var p in animator.parameters) animatorParameters.Add(p.nameHash);
        }

        private void OnEnable()
        {
            if (motor != null) motor.Jumped += OnJumped;
        }

        private void OnDisable()
        {
            if (motor != null) motor.Jumped -= OnJumped;
        }

        private void Update()
        {
            if (motor == null) return;

            if (animator != null)
            {
                SetFloat(SpeedHash, motor.HorizontalSpeed);
                SetBool(GroundedHash, motor.IsGrounded);
                SetBool(CrouchingHash, motor.IsCrouching);
                SetBool(SprintingHash, motor.IsSprinting);
            }

            if (proceduralModel != null) AnimatePlaceholder(Time.deltaTime);
        }

        private void AnimatePlaceholder(float dt)
        {
            float heightRatio = motor.CurrentHeight / Mathf.Max(0.01f, motor.StandingHeight);
            float moveFactor = motor.IsGrounded ? Mathf.Clamp01(motor.HorizontalSpeed / Mathf.Max(0.1f, motor.WalkSpeed)) : 0f;

            bobPhase += dt * bobFrequency * Mathf.Max(0.5f, motor.HorizontalSpeed / Mathf.Max(0.1f, motor.WalkSpeed)) * Mathf.PI * 2f;
            float bob = Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmplitude * moveFactor;

            lean = Mathf.Lerp(lean, motor.IsSprinting ? sprintLean : 0f, 1f - Mathf.Exp(-8f * dt));

            proceduralModel.localScale = new Vector3(1f, heightRatio, 1f);
            proceduralModel.localPosition = new Vector3(0f, bob, 0f);
            proceduralModel.localRotation = Quaternion.Euler(lean, 0f, 0f);
        }

        private void OnJumped()
        {
            if (animator != null && animatorParameters.Contains(JumpHash)) animator.SetTrigger(JumpHash);
        }

        private void SetFloat(int hash, float value)
        {
            if (animatorParameters.Contains(hash)) animator.SetFloat(hash, value, 0.1f, Time.deltaTime);
        }

        private void SetBool(int hash, bool value)
        {
            if (animatorParameters.Contains(hash)) animator.SetBool(hash, value);
        }
    }
}
