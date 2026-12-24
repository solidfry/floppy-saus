using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Makes a course part (flipper, ramp or gate) react to a tap or click on the part itself.
    /// Put it on the same GameObject as the part. PartTapper finds the part under the pointer.
    /// A part can also have keyboard keys as an extra.
    /// </summary>
    public class TapPart : MonoBehaviour
    {
        public string label = "";
        public Vector2 labelOffset;

        [Tooltip("How far outside the part a tap still counts, in world units.")]
        public float tapPadding = 0.6f;

        [Tooltip("A very quick tap still counts as held for this long, so a flipper makes a full swing.")]
        public float minHoldSeconds = 0.2f;

        public Key[] keys = new Key[0];

        /// <summary>True while a tap on this part does nothing. It is drawn darker, and its glow is off.</summary>
        [HideInInspector] public bool dimmed;

        /// <summary>Optional. A shape behind the part that shows while the part can be tapped.</summary>
        [HideInInspector] public SpriteRenderer glow;

        public event Action OnPressed;

        /// <summary>True while a finger, the mouse or a key holds this part.</summary>
        public bool IsHeld => holders > 0 || keyHeld || Time.time < holdUntil;

        static readonly Color DimColor = new Color(0.3f, 0.29f, 0.4f);

        readonly List<Collider2D> colliders = new List<Collider2D>();
        readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        int holders;
        bool keyHeld;
        float holdUntil = -1f;
        float flashUntil = -1f;

        void Start()
        {
            GetComponentsInChildren(colliders);
            GetComponentsInChildren(sprites);
            sprites.Remove(glow);
            foreach (var s in sprites) baseColors.Add(s.color);
        }

        /// <summary>Distance from a world point to the nearest edge of this part. 0 if the point is on it.</summary>
        public float DistanceTo(Vector2 world)
        {
            float best = float.MaxValue;
            foreach (var c in colliders)
            {
                if (c == null) continue;
                best = Mathf.Min(best, Vector2.Distance(world, c.ClosestPoint(world)));
            }
            return best;
        }

        /// <summary>Flashes without a press, for a part that moves together with the one that was tapped.</summary>
        public void Flash()
        {
            flashUntil = Time.time + 0.12f;
        }

        /// <summary>A pointer goes down on this part.</summary>
        public void PointerDown()
        {
            holders++;
            Press();
        }

        /// <summary>The same pointer goes up.</summary>
        public void PointerUp()
        {
            holders = Mathf.Max(0, holders - 1);
        }

        /// <summary>Reads the keys. Off-screen parts ignore them.</summary>
        public void ReadKeys(bool onScreen)
        {
            bool any = false;
            var k = Keyboard.current;
            if (k != null && onScreen)
            {
                foreach (var key in keys)
                {
                    if (k[key].wasPressedThisFrame) Press();
                    any |= k[key].isPressed;
                }
            }
            keyHeld = any;
        }

        void Press()
        {
            holdUntil = Time.time + minHoldSeconds;
            flashUntil = Time.time + 0.12f;
            OnPressed?.Invoke();
        }

        void Update()
        {
            for (int i = 0; i < sprites.Count; i++)
                if (sprites[i] != null)
                    sprites[i].color = Time.time < flashUntil ? Color.white
                        : dimmed ? Color.Lerp(baseColors[i], DimColor, 0.6f) : baseColors[i];
            if (glow != null) glow.enabled = !dimmed;
        }
    }
}
