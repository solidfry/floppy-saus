using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>One body of the sausage: a circle of the long sausage, or one small sausage of a chain.</summary>
    public sealed class Link
    {
        public GameObject go;
        public Rigidbody2D body;
        public CircleCollider2D[] circles;
        /// <summary>The joint to the link before this one. Null on the first link.</summary>
        public AnchoredJoint2D joint;
        public float radius;

        /// <summary>Place and angle (degrees) after the last physics step, and one step before. The view blends them.</summary>
        public Vector2 pos, prevPos;
        public float angle, prevAngle;

        /// <summary>A fryer ate this link.</summary>
        public bool gone;
        /// <summary>This link slips through a bar to get free. See Course.Unhook.</summary>
        public bool loose;
        /// <summary>True while the link goes through everything.</summary>
        public bool ghost;

        public Vector2 Velocity
        {
            get => body.velocity;
            set => body.velocity = value;
        }

        /// <summary>A push that works at once. Each link has a mass of 1.</summary>
        public void AddVelocity(Vector2 v)
        {
            if (body.bodyType == RigidbodyType2D.Dynamic) body.velocity += v;
        }

        // The colliders stay on, as triggers. A body without colliders would get another inertia.
        public void SetGhost(bool on)
        {
            if (ghost == on) return;
            ghost = on;
            foreach (var c in circles) c.isTrigger = on;
        }

        public void ReadBody()
        {
            pos = body.position;
            angle = body.rotation;
        }
    }
}
