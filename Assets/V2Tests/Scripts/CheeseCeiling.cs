using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Cheese under a ceiling bar. The first sausage part that touches it hangs on a hinge, and the hinge
    /// moves down slowly. Fling() is the catapult. If nobody calls it, the cheese lets go by itself.
    /// </summary>
    public class CheeseCeiling : MonoBehaviour
    {
        public SausageController sausage;

        [Tooltip("Points away from the sticky side. For a ceiling this points down.")]
        public Vector2 normal = Vector2.down;

        [Tooltip("The hanging sausage goes down at this speed.")]
        public float lowerSpeed = 1f;

        [Tooltip("The cheese lets go after this much stretch.")]
        public float maxStretch = 2.8f;

        [Tooltip("The catapult does nothing until the cheese holds for this long, so a late flipper tap cannot fire it.")]
        public float grabSeconds = 0.35f;

        [Tooltip("After it lets go, the cheese cannot hold the sausage again for this long.")]
        public float restSeconds = 1f;

        [Tooltip("Speed of the whole sausage after a throw.")]
        public Vector2 flingVelocity = new Vector2(12f, 3f);

        public bool IsHolding => anchor != null;
        public bool CanFling => IsHolding && Time.time - heldSince >= grabSeconds;

        const int DotCount = 32;
        const float PathStep = 0.05f;
        static readonly Color CheeseColor = Greybox.Hex("#FF8A1F");

        readonly HashSet<Collider2D> touching = new HashSet<Collider2D>();
        readonly List<Vector2> path = new List<Vector2>();
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        readonly List<Transform> dots = new List<Transform>();
        Transform strand;
        Transform blob;
        Rigidbody2D anchor;
        HingeJoint2D hinge;
        Rigidbody2D heldBody;
        float startY;
        float heldSince;
        float lastHold = -10f;

        void OnCollisionEnter2D(Collision2D c)
        {
            if (sausage != null && sausage.Owns(c.collider)) touching.Add(c.collider);
        }

        void OnCollisionExit2D(Collision2D c)
        {
            touching.Remove(c.collider);
        }

        void FixedUpdate()
        {
            if (sausage == null || !sausage.Exists) return;
            touching.RemoveWhere(c => c == null || !sausage.Owns(c));

            if (IsHolding)
            {
                if (startY - anchor.position.y >= maxStretch) LetGo();
                return;
            }

            if (sausage.IsHeld || Time.time - lastHold < restSeconds) return;
            var body = SausageController.FirstOnSide(touching, transform.position, normal);
            if (body != null) Grab(body);
        }

        void Grab(Rigidbody2D body)
        {
            sausage.SetVelocity(Vector2.zero);

            var go = new GameObject("Cheese Anchor");
            go.transform.position = body.position;
            anchor = go.AddComponent<Rigidbody2D>();
            anchor.bodyType = RigidbodyType2D.Kinematic;
            anchor.sleepMode = RigidbodySleepMode2D.NeverSleep;
            anchor.velocity = Vector2.down * lowerSpeed;
            hinge = go.AddComponent<HingeJoint2D>();
            hinge.autoConfigureConnectedAnchor = false;
            hinge.connectedBody = body;
            hinge.anchor = Vector2.zero;
            hinge.connectedAnchor = Vector2.zero;

            heldBody = body;
            startY = body.position.y;
            heldSince = Time.time;
        }

        /// <summary>The cheese drops the sausage. Call this before the sausage is removed.</summary>
        public void LetGo()
        {
            if (anchor == null) return;
            lastHold = Time.time;
            // Destroy works at the end of the frame, so turn the hinge off now.
            hinge.enabled = false;
            Destroy(anchor.gameObject);
            anchor = null;
            hinge = null;
            heldBody = null;
        }

        /// <summary>Forgets the last touch, so a new sausage can stick at once.</summary>
        public void ResetCheese()
        {
            LetGo();
            touching.Clear();
            lastHold = -10f;
        }

        /// <summary>The catapult. The speed is always the same, so the dots show the real path.</summary>
        public void Fling()
        {
            if (!CanFling) return;
            LetGo();
            sausage.SetVelocity(flingVelocity);
        }

        /// <summary>The path of a throw at this moment, up to the first thing it hits.</summary>
        public List<Vector2> FlingPath()
        {
            path.Clear();
            Vector2 from = sausage.Center;
            path.Add(from);
            for (int i = 1; i < DotCount; i++)
            {
                float t = i * PathStep;
                Vector2 a = path[path.Count - 1];
                Vector2 b = from + flingVelocity * t + 0.5f * t * t * Physics2D.gravity;
                bool hit = Blocked(a, ref b, 0f) || Blocked(a, ref b, 0.5f) || Blocked(a, ref b, -0.5f);
                path.Add(b);
                if (hit) break;
            }
            return path;
        }

        // The sausage is long, so its ends must clear too. offsetY checks a line above or below the centre.
        bool Blocked(Vector2 a, ref Vector2 b, float offsetY)
        {
            var offset = new Vector2(0f, offsetY);
            Vector2 d = b - a;
            var filter = new ContactFilter2D { useTriggers = false };
            Physics2D.Raycast(a + offset, d.normalized, filter, hits, d.magnitude);
            foreach (var h in hits)
            {
                if (sausage.Owns(h.collider)) continue;
                b = h.point - offset;
                return true;
            }
            return false;
        }

        // ---- Greybox view: a strand that gets thinner, and dots for the path ----

        public void BuildView(Transform parent)
        {
            strand = Greybox.Box("Cheese Strand", parent, Vector2.zero, Vector2.one, 0f, CheeseColor, false, false,
                null, 2).transform;
            blob = Greybox.Disc("Cheese Blob", parent, Vector2.zero, 0.72f, CheeseColor, false, false, 2).transform;
            for (int i = 0; i < DotCount; i++)
                dots.Add(Greybox.Disc("Path Dot", parent, Vector2.zero, 0.2f, Color.white, false, false, 3).transform);
            ShowView();
        }

        void LateUpdate()
        {
            ShowView();
        }

        void ShowView()
        {
            if (strand == null) return;
            bool on = IsHolding && heldBody != null;
            strand.gameObject.SetActive(on);
            blob.gameObject.SetActive(on);
            if (on)
            {
                Vector2 low = heldBody.transform.position;
                float top = startY + 0.35f;
                float part = Mathf.Clamp01((startY - low.y) / maxStretch);
                strand.position = new Vector2(low.x, (top + low.y) * 0.5f);
                strand.localScale = new Vector3(Mathf.Lerp(0.8f, 0.14f, part), Mathf.Max(0.05f, top - low.y), 1f);
                blob.position = low;
            }

            int count = 0;
            if (on && CanFling)
            {
                FlingPath();
                count = path.Count;
            }

            for (int i = 0; i < dots.Count; i++)
            {
                bool show = i >= 2 && i < count;
                dots[i].gameObject.SetActive(show);
                if (!show) continue;
                dots[i].position = path[i];
                float size = i == count - 1 ? 0.5f : 0.2f;
                dots[i].localScale = new Vector3(size, size, 1f);
            }
        }
    }
}
