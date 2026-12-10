using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastFrontier.Controls
{
    /// <summary>
    /// Entrada de teclado, ratón y mando para pruebas en el Editor y en PC.
    /// Funciona con el Input System nuevo, con el Input Manager clásico o con ambos ("Both").
    /// Controles: WASD mover · Shift correr · Espacio saltar · C/Ctrl agacharse · E interactuar ·
    /// V cambiar cámara · M mapa · Esc pausa · Botón derecho del ratón (mantener) para mirar.
    /// </summary>
    public static class DesktopInput
    {
        /// <summary>Factor para que el delta del Input Manager clásico se parezca a píxeles.</summary>
        private const float LegacyMouseToPixels = 10f;
        /// <summary>Grados/segundo equivalentes del stick derecho del mando (en píxeles de referencia).</summary>
        private const float GamepadLookSpeed = 900f;

        public static Vector2 GetMove()
        {
            Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
            }
            var pad = Gamepad.current;
            if (pad != null) v += pad.leftStick.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
            v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
            return Vector2.ClampMagnitude(v, 1f);
        }

        /// <summary>Delta de cámara en píxeles (solo mientras se mantiene el botón derecho del ratón).</summary>
        public static Vector2 GetLookDelta()
        {
            Vector2 d = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) d += mouse.delta.ReadValue();
            var pad = Gamepad.current;
            if (pad != null) d += pad.rightStick.ReadValue() * GamepadLookSpeed * Time.unscaledDeltaTime;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButton(1))
                d += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * LegacyMouseToPixels;
#endif
            return d;
        }

        public static bool SprintHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.leftShiftKey.isPressed) || (pad != null && pad.leftStickButton.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftShift);
#else
            return false;
#endif
        }

        public static bool JumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Keyboard.current?.spaceKey) || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        public static bool CrouchPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Keyboard.current?.cKey) || KeyDown(Keyboard.current?.leftCtrlKey) ||
                   (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl);
#else
            return false;
#endif
        }

        public static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Keyboard.current?.eKey) || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }

        public static bool SwitchCameraPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Keyboard.current?.vKey) || (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.V);
#else
            return false;
#endif
        }

        public static bool MapPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Keyboard.current?.mKey) || (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.M);
#else
            return false;
#endif
        }

        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return KeyDown(Keyboard.current?.escapeKey) || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static bool KeyDown(UnityEngine.InputSystem.Controls.KeyControl key) => key != null && key.wasPressedThisFrame;
#endif
    }
}
