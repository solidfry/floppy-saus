using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Spawns the existing Sausage prefab, holds it, moves it while held, and drops it.
    /// The sausage physics (bodies, hinge limits, masses, material) stay as they are in the prefab.
    /// Only these extra settings are changed: continuous collision (so fast flipper hits do not
    /// pass through), interpolation (smooth camera follow) and no sleeping (so hazard timers work).
    /// </summary>
    public class SausageController
    {
        readonly GameObject prefab;
        readonly List<Rigidbody2D> bodies = new List<Rigidbody2D>();

        public Transform Root { get; private set; }
        public Rigidbody2D Head { get; private set; }
        public bool IsHeld { get; private set; }

        /// <summary>Goes up by one for each new sausage.</summary>
        public int SpawnCount { get; private set; }

        public bool Exists => Root != null;

        public SausageController(GameObject prefab)
        {
            this.prefab = prefab;
        }

        /// <summary>Average position of all sausage bodies.</summary>
        public Vector2 Center
        {
            get
            {
                if (!Exists || bodies.Count == 0) return Vector2.zero;
                Vector2 sum = Vector2.zero;
                int n = 0;
                foreach (var b in bodies)
                {
                    if (b == null) continue;
                    sum += b.position;
                    n++;
                }
                return n > 0 ? sum / n : Vector2.zero;
            }
        }

        /// <summary>Makes a new sausage. headPosition is where the top (held) end goes.</summary>
        public void Spawn(Vector2 headPosition, bool hold)
        {
            Despawn();
            if (prefab == null)
            {
                Debug.LogError("[V2Tests] No sausage prefab is set on the test object.");
                return;
            }

            // Same rotation the old Player.Respawn used: the sausage hangs down.
            var go = Object.Instantiate(prefab, headPosition, Quaternion.Euler(0f, 0f, -90f));
            go.name = "Sausage (v2 test)";
            SpawnCount++;
            Root = go.transform;

            bodies.Clear();
            go.GetComponentsInChildren(bodies);

            Head = null;
            foreach (var b in bodies)
            {
                if (b.CompareTag("Player"))
                {
                    Head = b;
                    break;
                }
            }

            if (Head == null)
            {
                // Fall back to the highest body.
                foreach (var b in bodies)
                    if (Head == null || b.transform.position.y > Head.transform.position.y)
                        Head = b;
            }

            // Move the whole sausage so that the head is at headPosition.
            // This happens before the next physics step, so the bodies sync from the transforms.
            if (Head != null)
            {
                Vector3 offset = (Vector3)headPosition - Head.transform.position;
                offset.z = 0f;
                Root.position += offset;
            }

            foreach (var b in bodies)
            {
                b.velocity = Vector2.zero;
                b.angularVelocity = 0f;
                b.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                b.interpolation = RigidbodyInterpolation2D.Interpolate;
                b.sleepMode = RigidbodySleepMode2D.NeverSleep;
            }

            IsHeld = false;
            if (hold && Head != null)
            {
                Head.bodyType = RigidbodyType2D.Kinematic;
                IsHeld = true;
            }
        }

        /// <summary>Moves the held head. Call this from FixedUpdate.</summary>
        public void MoveHeld(Vector2 position)
        {
            if (IsHeld && Head != null) Head.MovePosition(position);
        }

        public void Release()
        {
            if (!IsHeld || Head == null) return;
            Head.bodyType = RigidbodyType2D.Dynamic;
            Head.velocity = Vector2.zero;
            IsHeld = false;
        }

        public void Despawn()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            Root = null;
            Head = null;
            bodies.Clear();
            IsHeld = false;
        }

        /// <summary>Speed of the fastest sausage body.</summary>
        public float MaxSpeed
        {
            get
            {
                float max = 0f;
                foreach (var b in bodies)
                    if (b != null) max = Mathf.Max(max, b.velocity.magnitude);
                return max;
            }
        }

        /// <summary>True if the centre of any sausage body is in this box.</summary>
        public bool IsInBox(Vector2 center, Vector2 size)
        {
            foreach (var b in bodies)
            {
                if (b == null) continue;
                Vector2 d = b.position - center;
                if (Mathf.Abs(d.x) < size.x * 0.5f && Mathf.Abs(d.y) < size.y * 0.5f) return true;
            }
            return false;
        }

        /// <summary>Gives every sausage body the same small push.</summary>
        public void Push(Vector2 impulse)
        {
            foreach (var b in bodies)
                if (b != null) b.AddForce(impulse, ForceMode2D.Impulse);
        }

        // ---- For sauces ----

        /// <summary>Extra acceleration along a surface, up to a top speed.</summary>
        public void PullAlong(Vector2 direction, float acceleration, float maxSpeed)
        {
            foreach (var b in bodies)
                if (b != null && b.bodyType == RigidbodyType2D.Dynamic && Vector2.Dot(b.velocity, direction) < maxSpeed)
                    b.AddForce(direction * (acceleration * b.mass));
        }

        /// <summary>Every body leaves a surface with at least this speed, straight away from it.</summary>
        public void SpringOff(Vector2 normal, float speed)
        {
            foreach (var b in bodies)
            {
                if (b == null) continue;
                float add = speed - Vector2.Dot(b.velocity, normal);
                if (add > 0f) b.AddForce(normal * (add * b.mass), ForceMode2D.Impulse);
            }
        }

        /// <summary>Slows the sausage on a sticky slide and takes the bounce out. Call this from FixedUpdate.</summary>
        public void CreepAlong(Vector2 downhill, Vector2 normal, float maxSpeed)
        {
            foreach (var b in bodies)
            {
                if (b == null) continue;
                float along = Vector2.Dot(b.velocity, downhill);
                float away = Vector2.Dot(b.velocity, normal);
                if (along > maxSpeed) along += (maxSpeed - along) * 0.3f;
                if (away > 0f) away *= 0.4f;
                b.velocity = downhill * along + normal * away;
            }
        }

        /// <summary>Gives every body the same velocity and stops the spin.</summary>
        public void SetVelocity(Vector2 velocity)
        {
            foreach (var b in bodies)
            {
                if (b == null) continue;
                b.velocity = velocity;
                b.angularVelocity = 0f;
            }
        }

        /// <summary>Distance from a world point to the edge of the nearest sausage body.</summary>
        public float DistanceTo(Vector2 world)
        {
            float best = float.MaxValue;
            foreach (var b in bodies)
                if (b != null) best = Mathf.Min(best, Mathf.Max(0f, Vector2.Distance(b.position, world) - 0.27f));
            return best;
        }

        /// <summary>The body of the first collider on this side of a surface, or null.</summary>
        public static Rigidbody2D FirstOnSide(IEnumerable<Collider2D> colliders, Vector2 surface, Vector2 normal)
        {
            foreach (var c in colliders)
            {
                var body = c.attachedRigidbody;
                if (body != null && Vector2.Dot(body.position - surface, normal) > 0f) return body;
            }
            return null;
        }

        /// <summary>True if the collider is part of the current sausage.</summary>
        public bool Owns(Collider2D c)
        {
            return Root != null && c != null && c.transform.IsChildOf(Root);
        }
    }
}
