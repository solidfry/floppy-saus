using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>A ramp that turns between two angles when a switch is pressed. Kinematic body.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RotatingRamp : MonoBehaviour
    {
        public float angleA = 16f;
        public float angleB = -16f;
        public float turnSpeed = 240f;

        public bool AtB { get; private set; }

        Rigidbody2D rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        public void Toggle()
        {
            AtB = !AtB;
        }

        public void ResetToA()
        {
            AtB = false;
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            rb.rotation = angleA;
            transform.rotation = Quaternion.Euler(0f, 0f, angleA);
        }

        void FixedUpdate()
        {
            float target = AtB ? angleB : angleA;
            rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
        }
    }
}
