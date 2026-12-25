using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Miyagi.Core
{
    /// <summary>
    /// Thin input wrapper supporting both Unity's New Input System (default in Unity 6 URP)
    /// and Legacy Input Manager. Easily swappable to an InputActionAsset later.
    /// </summary>
    public static class MiyagiInput
    {
        public static Vector2 GetMoveAxes()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            return new Vector2(x, y);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        public static Vector2 GetMouseLookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse == null) return Vector2.zero;
            return mouse.delta.ReadValue() * 0.1f;
#else
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
        }

        public static bool LightAttackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool key = Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
            return mouse || key;
#else
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J);
#endif
        }

        public static bool HeavyAttackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool mouse = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
            bool key = Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;
            return mouse || key;
#else
            return Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.K);
#endif
        }

        public static bool GuardHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed || kb.lKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.L);
#endif
        }

        public static bool DodgePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        public static bool LockOnTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Tab);
#endif
        }

        public static bool PresenceSensingPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }

        public static bool SoulInfusionPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        public static bool ZeroPresencePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Z);
#endif
        }

        public static bool RematchPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        public static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F);
#endif
        }

        public static bool DialogueAdvancePressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool kbAdvance = Keyboard.current != null &&
                             (Keyboard.current.enterKey.wasPressedThisFrame ||
                              Keyboard.current.spaceKey.wasPressedThisFrame ||
                              Keyboard.current.jKey.wasPressedThisFrame);
            bool mouseAdvance = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return kbAdvance || mouseAdvance;
#else
            return Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.Space) ||
                   Input.GetKeyDown(KeyCode.J) ||
                   Input.GetMouseButtonDown(0);
#endif
        }
    }
}
