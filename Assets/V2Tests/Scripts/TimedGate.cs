using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>A gate that slides open when a switch is pressed, then closes after a set time.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class TimedGate : MonoBehaviour
    {
        public Vector2 openOffset = new Vector2(0f, -3f);
        public float openSeconds = 2.5f;
        public float moveSpeed = 12f;

        public bool IsOpen => Time.time < closeAt;
        public float SecondsLeft => Mathf.Max(0f, closeAt - Time.time);

        Rigidbody2D rb;
        Vector2 closedPos;
        float closeAt = -1f;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            closedPos = transform.position;
        }

        public void Open()
        {
            closeAt = Time.time + openSeconds;
        }

        public void ResetClosed()
        {
            closeAt = -1f;
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            rb.position = closedPos;
            transform.position = closedPos;
        }

        void FixedUpdate()
        {
            Vector2 target = IsOpen ? closedPos + openOffset : closedPos;
            rb.MovePosition(Vector2.MoveTowards(rb.position, target, moveSpeed * Time.fixedDeltaTime));
        }
    }
}
