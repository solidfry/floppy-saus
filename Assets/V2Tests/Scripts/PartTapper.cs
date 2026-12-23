using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Sends taps and clicks to the course part under the pointer. If no part is exactly under the
    /// pointer, the nearest part in tap range gets it. Works with more than one finger.
    /// </summary>
    public class PartTapper : MonoBehaviour
    {
        public Camera cam;
        public readonly List<TapPart> parts = new List<TapPart>();

        /// <summary>Return true to use up a press before any part gets it (for on-screen buttons).</summary>
        public System.Func<Vector2, bool> ScreenPressFilter;

        /// <summary>Optional. Picks the part for a press at this screen position, in place of PartAt.</summary>
        public System.Func<Vector2, TapPart> PickPart;

        const int MousePointer = -1;
        readonly Dictionary<int, TapPart> held = new Dictionary<int, TapPart>();

        void Update()
        {
            foreach (var p in parts) p.ReadKeys(IsOnScreen(p.transform.position));

            var m = Mouse.current;
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame) Down(MousePointer, m.position.ReadValue());
                if (!m.leftButton.isPressed) Up(MousePointer);
            }

            var ts = Touchscreen.current;
            if (ts != null)
            {
                int i = 0;
                foreach (var t in ts.touches)
                {
                    if (t.press.wasPressedThisFrame) Down(i, t.position.ReadValue());
                    if (!t.press.isPressed) Up(i);
                    i++;
                }
            }
        }

        void Down(int pointer, Vector2 screen)
        {
            Up(pointer);
            if (ScreenPressFilter != null && ScreenPressFilter(screen)) return;
            var part = PickPart != null ? PickPart(screen) : PartAt(ToWorld(screen));
            if (part == null) return;
            held[pointer] = part;
            part.PointerDown();
        }

        public Vector2 ToWorld(Vector2 screen)
        {
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        }

        void Up(int pointer)
        {
            if (!held.TryGetValue(pointer, out var part)) return;
            held.Remove(pointer);
            if (part != null) part.PointerUp();
        }

        public TapPart PartAt(Vector2 world)
        {
            TapPart best = null;
            float bestDistance = float.MaxValue;
            foreach (var p in parts)
            {
                float d = p.DistanceTo(world);
                if (d <= p.tapPadding && d < bestDistance)
                {
                    best = p;
                    bestDistance = d;
                }
            }
            return best;
        }

        bool IsOnScreen(Vector3 world)
        {
            float halfHeight = cam.orthographicSize + 1f;
            float halfWidth = cam.orthographicSize * cam.aspect + 1f;
            Vector3 d = world - cam.transform.position;
            return Mathf.Abs(d.x) < halfWidth && Mathf.Abs(d.y) < halfHeight;
        }
    }
}
