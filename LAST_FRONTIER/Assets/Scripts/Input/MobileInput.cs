using UnityEngine;

namespace LastFrontier.Controls
{
    /// <summary>Acciones de pulsación única de la interfaz táctil.</summary>
    public enum MobileAction
    {
        Jump = 0,
        Interact = 1,
        Crouch = 2,
        SwitchCamera = 3,
        Pause = 4,
        Map = 5
    }

    /// <summary>
    /// Punto central de la entrada táctil. Los controles de la UI escriben aquí y los sistemas
    /// del jugador leen/consumen. Las pulsaciones se guardan con marca de tiempo y caducan,
    /// así una pulsación nunca se pierde por el orden de ejecución ni se dispara tarde.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class MobileInput : MonoBehaviour
    {
        public static MobileInput Instance { get; private set; }

        [Tooltip("Segundos durante los que una pulsación sigue siendo válida si nadie la consume.")]
        [SerializeField] private float pressLifetime = 0.2f;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld { get; private set; }

        private readonly float[] pressTimes = { -1f, -1f, -1f, -1f, -1f, -1f };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetMove(Vector2 value) => MoveInput = Vector2.ClampMagnitude(value, 1f);

        /// <summary>Suma un delta de cámara (en píxeles de referencia a 1080p).</summary>
        public void AddLook(Vector2 delta) => LookDelta += delta;

        public Vector2 ConsumeLook()
        {
            Vector2 result = LookDelta;
            LookDelta = Vector2.zero;
            return result;
        }

        public void SetSprint(bool value) => SprintHeld = value;

        public void Press(MobileAction action) => pressTimes[(int)action] = Time.unscaledTime;

        /// <summary>Devuelve true una sola vez por pulsación (si no ha caducado).</summary>
        public bool Consume(MobileAction action)
        {
            int i = (int)action;
            float t = pressTimes[i];
            pressTimes[i] = -1f;
            return t >= 0f && Time.unscaledTime - t <= pressLifetime;
        }

        // API compatible con la especificación original.
        public void PressJump() => Press(MobileAction.Jump);
        public bool ConsumeJump() => Consume(MobileAction.Jump);

        private void OnDisable()
        {
            MoveInput = Vector2.zero;
            LookDelta = Vector2.zero;
            SprintHeld = false;
            for (int i = 0; i < pressTimes.Length; i++) pressTimes[i] = -1f;
        }
    }
}
