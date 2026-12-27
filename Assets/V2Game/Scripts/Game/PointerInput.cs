using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Game
{
    /// <summary>Reads the mouse, fingers and keys, with the new Input System. More than one finger works.</summary>
    public sealed class PointerInput
    {
        const int MousePointer = -1;

        /// <summary>A finger or the mouse button goes down: pointer number, and place in screen pixels.</summary>
        public Action<int, Vector2> onDown;
        public Action<int> onUp;

        readonly List<int> down = new List<int>(8);

        public void Read()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) Down(MousePointer, mouse.position.ReadValue());
                if (!mouse.leftButton.isPressed) Up(MousePointer);
            }

            var screen = Touchscreen.current;
            if (screen == null) return;
            var touches = screen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                if (t.press.wasPressedThisFrame) Down(i, t.position.ReadValue());
                if (!t.press.isPressed) Up(i);
            }
        }

        void Down(int pointer, Vector2 at)
        {
            Up(pointer);
            down.Add(pointer);
            onDown?.Invoke(pointer, at);
        }

        void Up(int pointer)
        {
            if (down.Remove(pointer)) onUp?.Invoke(pointer);
        }

        public static bool KeyPressed(Key key)
        {
            var k = Keyboard.current;
            return k != null && k[key].wasPressedThisFrame;
        }

        public static bool KeyHeld(Key key)
        {
            var k = Keyboard.current;
            return k != null && k[key].isPressed;
        }
    }
}
