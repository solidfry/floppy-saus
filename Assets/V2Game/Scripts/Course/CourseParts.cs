using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Game
{
    public struct Checkpoint
    {
        public string name;
        /// <summary>Where the head of the sausage starts.</summary>
        public Vector2 head;
        /// <summary>The sausage hangs in the air for a moment, then drops.</summary>
        public bool autoDrop;

        public Checkpoint(string name, float x, float y, bool autoDrop = false)
        {
            this.name = name;
            head = new Vector2(x, y);
            this.autoDrop = autoDrop;
        }
    }

    /// <summary>What a collider of the course does when the sausage touches it. Most have none of these.</summary>
    public sealed class Surface
    {
        public Sauce sauce;
        public Bumper bumper;
        public bool grill;
        /// <summary>A smooth track of run 3. The sausage never bounces on it.</summary>
        public bool track;
        /// <summary>For triggers.</summary>
        public Action<Link> entered;
    }

    // ---------------------------------------------------------------- what the view draws

    public enum ShapeKind { Block, Bar, Grill, Danger, Check, Disc, Bumper, Gate, Ramp, Flipper, Band, Rail }

    /// <summary>One thing to draw. Things with a mover are drawn in the space of the mover.</summary>
    public sealed class Shape
    {
        public ShapeKind kind;
        public string name;
        public Vector2 pos;
        public float w, h, angle;
        public Color32 color;
        public Mover mover;
        public TapPart part;
        /// <summary>Flippers: 1 = the bat points right, -1 = left.</summary>
        public int dir;
        public Sauce sauce;
        public Bumper bumper;
        public Track track;
    }

    // ---------------------------------------------------------------- sauces and bumpers

    public enum SauceKind { Plain, Tomato, Mustard, Cheese, CheeseCeiling }

    /// <summary>Sauce on one side of a bar.</summary>
    public sealed class Sauce
    {
        public SauceKind kind;
        public Vector2 middle;
        /// <summary>Points away from the side with sauce.</summary>
        public Vector2 normal;
        public Vector2 downhill;
        /// <summary>Ceiling cheese: the way the catapult throws. 1 = right, -1 = left.</summary>
        public int dir;
        public readonly List<Link> touching = new List<Link>(8);
        public float last = -10f;
        /// <summary>For the view: when it last worked, and where mustard was hit.</summary>
        public float usedAt = -10f;
        public Vector2 hit;

        public bool OnSauceSide(Vector2 p) => Vector2.Dot(p - middle, normal) >= 0f;
    }

    public sealed class Bumper
    {
        public Vector2 pos;
        public float lastKick = -10f, flashUntil = -10f;
    }

    // ---------------------------------------------------------------- parts that react to a tap

    /// <summary>A box (or a circle, if radius is above 0) in the space of a part. A tap near it counts.</summary>
    public struct TapShape
    {
        public Vector2 center;
        public Vector2 size;
        public float radius;

        public static TapShape Box(float x, float y, float w, float h) =>
            new TapShape { center = new Vector2(x, y), size = new Vector2(w, h) };

        public static TapShape Disc(float x, float y, float r) =>
            new TapShape { center = new Vector2(x, y), radius = r };
    }

    public class TapPart
    {
        public string name;
        /// <summary>Null for a part that has no body of its own.</summary>
        public Mover mover;
        public Vector2 pos;
        public TapShape[] shapes = new TapShape[0];
        /// <summary>How far outside the part a tap still counts.</summary>
        public float padding;
        public Key[] keys = new Key[0];
        public string label = "";
        public Action onPress;

        public int holders;
        public bool keyHeld;
        public float holdUntil = -1f;
        public float flashUntil = -1f;

        public Vector2 Pos => mover != null ? mover.pos : pos;
        public virtual Vector2 LabelPos => Pos;

        public float DistanceTo(Vector2 world)
        {
            var q = world - Pos;
            if (mover != null) q = Geo.Rotate(q, -mover.angle);
            float best = float.MaxValue;
            foreach (var s in shapes)
            {
                var d = q - s.center;
                float away = s.radius > 0f ? Mathf.Max(0f, d.magnitude - s.radius)
                    : new Vector2(Mathf.Max(0f, Mathf.Abs(d.x) - s.size.x / 2f), Mathf.Max(0f, Mathf.Abs(d.y) - s.size.y / 2f)).magnitude;
                best = Mathf.Min(best, away);
            }
            return best;
        }
    }

    /// <summary>With big taps, a tap in this area moves this part. World units. The first area that holds the tap wins.</summary>
    public struct TapArea
    {
        public TapPart part;
        public Rect rect;
        /// <summary>Draw the left and top edge too.</summary>
        public bool allLines;
    }

    // ---------------------------------------------------------------- parts that move

    /// <summary>A kinematic body. Each step it gets the speed that brings it to its next place.</summary>
    public abstract class Mover
    {
        public Rigidbody2D body;
        public Vector2 pos, prevPos;
        /// <summary>Degrees.</summary>
        public float angle, prevAngle;

        public abstract void Move(Course course);

        public void BeforeStep(Course course)
        {
            prevPos = pos;
            prevAngle = angle;
            Move(course);
        }

        public void AfterStep()
        {
            pos = body.position;
            angle = body.rotation;
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        /// <summary>Puts the part at a place at once, with no move in between.</summary>
        public void Settle(Vector2 at, float degrees)
        {
            pos = prevPos = at;
            angle = prevAngle = degrees;
            body.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, degrees));
            body.position = at;
            body.rotation = degrees;
        }

        protected void TurnTo(float target, float speed)
        {
            float next = Mathf.MoveTowards(angle, target, speed * Course.Step);
            body.angularVelocity = (next - angle) / Course.Step;
        }
    }

    /// <summary>Slides open after a tap and closes after some time. It never closes on the sausage.</summary>
    public sealed class Gate : Mover
    {
        public Vector2 closed, openOffset, size;
        public float closeAt = -1f;

        public override void Move(Course c)
        {
            float left = Mathf.Max(0f, closeAt - c.Time);
            // About to close, or closing now: open again if the sausage is in the way.
            if (left < 0.1f && Vector2.Distance(pos, closed) > 0.05f && c.SausageInBox(closed, size + new Vector2(0.7f, 0.7f)))
                closeAt = c.Time + 0.1f;
            var target = c.Time < closeAt ? closed + openOffset : closed;
            body.velocity = (Vector2.MoveTowards(pos, target, c.tune.gateSpeed * Course.Step) - pos) / Course.Step;
        }

        public void Reset()
        {
            closeAt = -1f;
            Settle(closed, 0f);
        }
    }

    public sealed class Ramp : Mover
    {
        public float angleA, angleB;
        public bool atB;

        public override void Move(Course c) => TurnTo(atB ? angleB : angleA, c.tune.rampTurnSpeed);

        public void Reset()
        {
            atB = false;
            Settle(pos, angleA);
        }
    }

    public sealed class Flipper : Mover
    {
        public TapPart part;
        public float rest, up;

        public override void Move(Course c)
        {
            if (c.IsHeld(part)) TurnTo(up, c.tune.flipperUpSpeed);
            else TurnTo(rest, c.tune.flipperDownSpeed);
        }
    }

    // ---------------------------------------------------------------- run 3: tracks and rails

    /// <summary>A smooth band. The sausage slides on one side of it.</summary>
    public sealed class Track
    {
        public struct Segment
        {
            public Vector2 from, along, normal;
            public float length;
        }

        public string name;
        /// <summary>The line that the sausage slides on, and the direction away from the band at each point.</summary>
        public Vector2[] points, normals;
        public Segment[] segments;
        public Rect box;
        public GameObject go;
        /// <summary>A tomato strip that pushes the sausage along.</summary>
        public bool boost;
        public bool on = true;
        /// <summary>It is not always solid, so the view draws it every frame.</summary>
        public bool canChange;
        public float usedAt = -10f;
        /// <summary>For the arrows on a boost strip.</summary>
        public float length, flow, flowAt;

        public void SetSolid(bool solid)
        {
            canChange = true;
            if (on == solid) return;
            on = solid;
            go.SetActive(solid);
        }
    }

    /// <summary>
    /// A yellow part with two positions, A and B. Only one of them is solid. It changes at once,
    /// and the view bends it from one to the other.
    /// </summary>
    public sealed class Rail : TapPart
    {
        public Track a, b;
        /// <summary>want: the position that the player asked for. open: the position now. True = B.</summary>
        public bool want, open;
        /// <summary>The sausage has gone by, so taps go to the next part.</summary>
        public bool passed;
        public float changedAt = -10f;
        public int checkpoint;
        /// <summary>The rail does not move while the sausage is in this box.</summary>
        public Rect zone;
        public Vector2 labelPos;
        /// <summary>The point that the part turns on. -1 = none.</summary>
        public int hinge = -1;

        /// <summary>A flap starts open or shut by chance.</summary>
        public bool isFlap;
        public bool isShutter, odd;
        /// <summary>0 = both lanes, 1 = fast lane only.</summary>
        public int lane;
        /// <summary>Above 0: B goes back to A after this time, and then rests.</summary>
        public float seconds, restSeconds, until, restUntil;
        public Func<Vector2, bool> isPast;
        public Func<bool> isReady;
        public Action onPass;

        public override Vector2 LabelPos => labelPos;
    }

    /// <summary>
    /// A loop. Its lower left quarter is in the way of the sausage as it comes in,
    /// so that quarter is solid only after the sausage went over the top.
    /// </summary>
    public sealed class Loop
    {
        public Vector2 center;
        public float radius;
        public int side;
        public Track back;
        public bool round;
    }

    // ---------------------------------------------------------------- a chain in a fryer

    /// <summary>Where the rest of a chain lands after a fryer ate one link.</summary>
    public sealed class FryOut
    {
        public Vector2 at;
        /// <summary>The angle of the chain, in degrees.</summary>
        public float angle;
        public Vector2 velocity;
        /// <summary>A rail that the player must tap again.</summary>
        public Func<Rail> again;

        public FryOut(float x, float y, float angle, float vx = 0f, float vy = 0f)
        {
            at = new Vector2(x, y);
            this.angle = angle;
            velocity = new Vector2(vx, vy);
        }
    }

    public static class Geo
    {
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public static Vector2 Direction(float degrees) => Rotate(Vector2.right, degrees);
        public static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
    }
}
