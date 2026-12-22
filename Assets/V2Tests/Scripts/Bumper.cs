using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>A round pinball bumper. It kicks the sausage part that hits it away from its centre.</summary>
    public class Bumper : MonoBehaviour
    {
        public float kick = 7f;
        public float cooldown = 0.08f;
        public Color flashColor = Color.white;

        SpriteRenderer sr;
        Color baseColor;
        float lastKick = -10f;
        float flashUntil;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            var body = collision.rigidbody;
            if (body == null || body.bodyType != RigidbodyType2D.Dynamic) return;
            if (Time.time - lastKick < cooldown) return;
            lastKick = Time.time;

            Vector2 dir = body.position - (Vector2)transform.position;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
            body.AddForce(dir.normalized * kick, ForceMode2D.Impulse);
            flashUntil = Time.time + 0.1f;
        }

        void Update()
        {
            if (sr != null) sr.color = Time.time < flashUntil ? flashColor : baseColor;
        }
    }
}
