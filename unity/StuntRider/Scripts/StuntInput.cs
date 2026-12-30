using UnityEngine;
#if ENABLE_INPUT_SYSTEM && HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StuntCharacters
{
    /// Keyboard untuk Input System baru maupun lama.
    public static class StuntInput
    {
#if ENABLE_INPUT_SYSTEM && HAS_INPUT_SYSTEM
        static float Axis(Key plus, Key plusAlt, Key minus, Key minusAlt)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return 0f;
            float v = 0f;
            if (k[plus].isPressed || k[plusAlt].isPressed) v += 1f;
            if (k[minus].isPressed || k[minusAlt].isPressed) v -= 1f;
            return v;
        }
        public static float Vertical { get { return Axis(Key.W, Key.UpArrow, Key.S, Key.DownArrow); } }
        public static float Horizontal { get { return Axis(Key.D, Key.RightArrow, Key.A, Key.LeftArrow); } }
        public static bool Run { get { return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed; } }
        public static bool MountPressed { get { return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame; } }
        public static bool JumpPressed { get { return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame; } }
#elif ENABLE_LEGACY_INPUT_MANAGER
        static float Axis(KeyCode plus, KeyCode plusAlt, KeyCode minus, KeyCode minusAlt)
        {
            float v = 0f;
            if (Input.GetKey(plus) || Input.GetKey(plusAlt)) v += 1f;
            if (Input.GetKey(minus) || Input.GetKey(minusAlt)) v -= 1f;
            return v;
        }
        public static float Vertical { get { return Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow); } }
        public static float Horizontal { get { return Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow); } }
        public static bool Run { get { return Input.GetKey(KeyCode.LeftShift); } }
        public static bool MountPressed { get { return Input.GetKeyDown(KeyCode.E); } }
        public static bool JumpPressed { get { return Input.GetKeyDown(KeyCode.Space); } }
#else
        public static float Vertical { get { return 0f; } }
        public static float Horizontal { get { return 0f; } }
        public static bool Run { get { return false; } }
        public static bool MountPressed { get { return false; } }
        public static bool JumpPressed { get { return false; } }
#endif
    }
}
