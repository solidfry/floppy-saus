using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Input for the v2 test scenes. Reads the new Input System devices directly,
    /// so it does not need the old Inputs action asset or the old Player script.
    /// </summary>
    public static class V2Input
    {
        // ---- Pinball: left / right flippers ----

        public static bool LeftFlipperHeld
        {
            get
            {
                var k = Keyboard.current;
                bool key = k != null && (k.aKey.isPressed || k.leftArrowKey.isPressed ||
                                         k.leftShiftKey.isPressed || k.zKey.isPressed);
                return key || PointerHeldOnSide(true);
            }
        }

        public static bool RightFlipperHeld
        {
            get
            {
                var k = Keyboard.current;
                bool key = k != null && (k.dKey.isPressed || k.rightArrowKey.isPressed ||
                                         k.rightShiftKey.isPressed || k.slashKey.isPressed);
                return key || PointerHeldOnSide(false);
            }
        }

        // ---- Shared ----

        /// <summary>-1, 0 or 1 from A/D or the arrow keys.</summary>
        public static float AimAxis
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return 0f;
                float v = 0f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v += 1f;
                return v;
            }
        }

        public static bool DropPressed
        {
            get
            {
                var k = Keyboard.current;
                return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame ||
                                     k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame);
            }
        }

        public static bool RestartPressed
        {
            get
            {
                var k = Keyboard.current;
                return k != null && k.rKey.wasPressedThisFrame;
            }
        }

        public static bool KeyPressed(Key key)
        {
            var k = Keyboard.current;
            return k != null && k[key].wasPressedThisFrame;
        }

        /// <summary>True on the frame a mouse click or a touch starts.</summary>
        public static bool PointerPressedThisFrame(out Vector2 screenPos)
        {
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame)
            {
                screenPos = m.position.ReadValue();
                return true;
            }

            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (t.press.wasPressedThisFrame)
                    {
                        screenPos = t.position.ReadValue();
                        return true;
                    }
                }
            }

            screenPos = Vector2.zero;
            return false;
        }

        static bool PointerHeldOnSide(bool left)
        {
            float half = Screen.width * 0.5f;

            var m = Mouse.current;
            if (m != null && m.leftButton.isPressed)
            {
                float x = m.position.ReadValue().x;
                if (left ? x < half : x >= half) return true;
            }

            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    float x = t.position.ReadValue().x;
                    if (left ? x < half : x >= half) return true;
                }
            }

            return false;
        }
    }
}
