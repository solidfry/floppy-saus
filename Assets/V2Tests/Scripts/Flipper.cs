using System;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// A pinball flipper: a kinematic body turned with MoveRotation in FixedUpdate.
    /// The GameObject sits on the pivot. The bat is a child box.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Flipper : MonoBehaviour
    {
        [Tooltip("Angle in degrees when the button is up.")]
        public float restAngle = -25f;

        [Tooltip("Angle in degrees when the button is held.")]
        public float activeAngle = 30f;

        [Tooltip("Turn speed going up, degrees per second. Higher = stronger hit.")]
        public float upSpeed = 1100f;

        [Tooltip("Turn speed going back down, degrees per second.")]
        public float downSpeed = 500f;

        public Func<bool> IsHeld;

        Rigidbody2D rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        void Start()
        {
            rb.rotation = restAngle;
        }

        void FixedUpdate()
        {
            bool held = IsHeld != null && IsHeld();
            float target = held ? activeAngle : restAngle;
            float speed = held ? upSpeed : downSpeed;
            float next = Mathf.MoveTowardsAngle(rb.rotation, target, speed * Time.fixedDeltaTime);
            rb.MoveRotation(next);
        }

        /// <summary>
        /// Builds a flipper. For a left flipper the bat points right from the pivot.
        /// For a right flipper it points left. Angles are mirrored for the right side.
        /// </summary>
        public static Flipper Create(string name, Transform parent, Vector2 pivot, bool isLeft, float length,
            float restDown, float activeUp, Color color, Func<bool> isHeld)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivot;
            go.AddComponent<Rigidbody2D>();

            float dir = isLeft ? 1f : -1f;
            // Bat: a box from the pivot along +x (left) or -x (right).
            Greybox.Box("Bat", go.transform, new Vector2(dir * length * 0.5f, 0f), new Vector2(length, 0.32f), 0f,
                color);
            // Round cap on the pivot.
            Greybox.Disc("Pivot", go.transform, Vector2.zero, 0.5f, color);

            var f = go.AddComponent<Flipper>();
            // Left: rest points down-right (negative angle), active points up-right (positive).
            // Right: mirrored.
            f.restAngle = isLeft ? -restDown : restDown;
            f.activeAngle = isLeft ? activeUp : -activeUp;
            f.IsHeld = isHeld;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, f.restAngle);
            return f;
        }
    }
}
