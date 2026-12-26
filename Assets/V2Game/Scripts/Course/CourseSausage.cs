using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Game
{
    // The sausage body: a row of circles on joints, or a chain of small sausages.
    public abstract partial class Course
    {
        // The seven circles of Assets/Prefabs/Sausage.prefab: place along the sausage, and diameter.
        // In that prefab the circles overlap, and every second pair can collide. So the body jams in a bent shape.
        // Here the circles of one sausage never touch each other.
        static readonly float[] CircleX = { -0.68f, -0.514f, -0.332f, -0.092f, 0.119f, 0.329f, 0.535f };
        static readonly float[] CircleSize = { 0.54385704f, 0.5430822f, 0.5420147f, 0.5442637f, 0.55109245f, 0.5420147f, 0.5508086f };

        /// <summary>One small sausage of a chain: two circles with this radius, this far from its middle.</summary>
        const float ChainRadius = 0.2f, ChainHalf = 0.1f;
        /// <summary>From the middle of one small sausage to the next.</summary>
        public const float ChainPitch = 0.62f;

        /// <summary>The links that are left, head first.</summary>
        public readonly List<Link> links = new List<Link>(8);
        /// <summary>All links. A respawn uses the same objects again.</summary>
        readonly List<Link> allLinks = new List<Link>(8);
        int savedLinks;

        /// <summary>The sausage hangs at a checkpoint and waits for its drop.</summary>
        public bool Held { get; private set; }

        /// <summary>The last link that a fryer or the grill ate. For the view.</summary>
        public struct EatenLink
        {
            public bool any;
            public Vector2 pos;
            public float angle, at;
        }

        public EatenLink Eaten { get; private set; }

        PhysicsMaterial2D sausageMaterial;

        void MakeSausage()
        {
            int count = sausage.IsChain ? sausage.chainLinks : CircleX.Length;
            for (int i = 0; i < count; i++) allLinks.Add(MakeLink(i));
            for (int i = 1; i < count; i++) MakeJoint(allLinks[i], allLinks[i - 1], i);

            var go = new GameObject("Cheese Hook");
            go.SetActive(false);
            go.transform.SetParent(root, false);
            hook = go.AddComponent<Rigidbody2D>();
            hook.bodyType = RigidbodyType2D.Kinematic;
            hook.sleepMode = RigidbodySleepMode2D.NeverSleep;
            hookJoint = go.AddComponent<HingeJoint2D>();
            hookJoint.autoConfigureConnectedAnchor = false;
            hookJoint.anchor = Vector2.zero;
            hookJoint.connectedAnchor = Vector2.zero;
        }

        Link MakeLink(int i)
        {
            var go = new GameObject("Link " + i);
            go.SetActive(false);
            go.transform.SetParent(root, false);
            var link = new Link { go = go };

            link.body = go.AddComponent<Rigidbody2D>();
            link.body.mass = 1f;
            link.body.drag = 0f;
            link.body.angularDrag = sausage.IsChain ? 0.3f : 0.05f;
            link.body.gravityScale = 1f;
            link.body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            link.body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            link.body.interpolation = RigidbodyInterpolation2D.None;     // the view blends the steps itself

            if (sausage.IsChain)
            {
                link.radius = ChainRadius;
                link.circles = new[] { AddCircle(go, -ChainHalf, ChainRadius), AddCircle(go, ChainHalf, ChainRadius) };
            }
            else
            {
                link.radius = CircleSize[i] / 2f;
                link.circles = new[] { AddCircle(go, 0f, link.radius) };
            }

            var contacts = go.AddComponent<LinkContacts>();
            contacts.course = this;
            contacts.link = link;
            return link;
        }

        CircleCollider2D AddCircle(GameObject go, float x, float radius)
        {
            var c = go.AddComponent<CircleCollider2D>();
            c.offset = new Vector2(x, 0f);
            c.radius = radius;
            c.sharedMaterial = sausageMaterial;
            return c;
        }

        void MakeJoint(Link link, Link before, int i)
        {
            if (!sausage.IsChain && sausage.springHz > 0f)
            {
                // The Cooked sausage: a soft weld that springs back to straight.
                var weld = link.go.AddComponent<FixedJoint2D>();
                weld.frequency = sausage.springHz;
                weld.dampingRatio = sausage.springDamping;
                link.joint = weld;
            }
            else
            {
                float bend = !sausage.IsChain && i == 1 ? sausage.headDegrees : sausage.bendDegrees;
                var hinge = link.go.AddComponent<HingeJoint2D>();
                hinge.limits = new JointAngleLimits2D { min = -bend, max = bend };
                hinge.useLimits = true;
                link.joint = hinge;
            }

            link.joint.enableCollision = false;
            link.joint.autoConfigureConnectedAnchor = false;
            if (sausage.IsChain)
            {
                // The skin between two small sausages: a hinge half way.
                link.joint.anchor = new Vector2(-ChainPitch / 2f, 0f);
                link.joint.connectedAnchor = new Vector2(ChainPitch / 2f, 0f);
            }
            else
            {
                // The joint is in the middle of the circle before this one.
                link.joint.anchor = new Vector2(CircleX[i - 1] - CircleX[i], 0f);
                link.joint.connectedAnchor = Vector2.zero;
            }
            link.joint.connectedBody = before.body;
        }

        void Spawn(Vector2 head, bool hold)
        {
            LetGo();
            foreach (var l in allLinks)
            {
                l.go.SetActive(false);
                l.body.bodyType = RigidbodyType2D.Dynamic;
                l.body.gravityScale = 1f;
                l.SetGhost(false);
                l.gone = l.loose = false;
            }
            links.Clear();
            touches.Clear();
            foreach (var s in sauces)
            {
                s.touching.Clear();
                s.last = -10f;
            }
            SpawnCount++;
            hopping = false;
            looseUntil = -1f;
            hookedFor = 0f;
            Held = hold;

            // The sausage hangs down from its head. An inactive body starts fresh when it becomes active again:
            // no speed, no contacts, and straight joints.
            int count = sausage.IsChain ? savedLinks : allLinks.Count;
            for (int i = 0; i < count; i++)
            {
                var l = allLinks[i];
                var at = head;
                at.y -= sausage.IsChain ? i * ChainPitch : CircleX[i] - CircleX[0];
                l.go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, -90f));
                if (hold && i == 0) l.body.bodyType = RigidbodyType2D.Kinematic;
                if (l.joint != null)
                {
                    l.joint.connectedBody = allLinks[i - 1].body;
                    l.joint.enabled = true;
                }
                l.go.SetActive(true);
                l.body.velocity = Vector2.zero;
                l.body.angularVelocity = 0f;
                l.pos = l.prevPos = at;
                l.angle = l.prevAngle = -90f;
                links.Add(l);
            }

            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                    foreach (var a in allLinks[i].circles)
                        foreach (var b in allLinks[j].circles)
                            Physics2D.IgnoreCollision(a, b, true);
        }

        void Release()
        {
            var head = links[0].body;
            head.bodyType = RigidbodyType2D.Dynamic;
            head.velocity = Vector2.zero;
            Held = false;
        }

        public Vector2 Center
        {
            get
            {
                var sum = Vector2.zero;
                foreach (var l in links) sum += l.pos;
                return sum / links.Count;
            }
        }

        public Vector2 MeanVelocity
        {
            get
            {
                var sum = Vector2.zero;
                foreach (var l in links) sum += l.Velocity;
                return sum / links.Count;
            }
        }

        void SetVelocity(Vector2 v)
        {
            foreach (var l in links)
            {
                l.Velocity = v;
                l.body.angularVelocity = 0f;
            }
        }

        /// <summary>True if the middle of a link is in this box.</summary>
        public bool SausageInBox(Vector2 center, Vector2 size)
        {
            foreach (var l in links)
                if (Mathf.Abs(l.pos.x - center.x) < size.x / 2f && Mathf.Abs(l.pos.y - center.y) < size.y / 2f) return true;
            return false;
        }

        protected bool SausageInRect(Rect r)
        {
            foreach (var l in links)
                if (l.pos.x > r.xMin && l.pos.x < r.xMax && l.pos.y > r.yMin && l.pos.y < r.yMax) return true;
            return false;
        }

        // ---------------------------------------------------------------- the rebound of the Cooked sausage

        // A row of circles loses its speed inside itself when one end lands first. So the hardest hit of the step
        // is noted, and then the whole body gets its share of that speed back.
        void Rebound()
        {
            hitSpeed = sausage.reboundFrom;
            bool any = false;
            foreach (var l in links)
            {
                if (l.ghost) continue;
                int n = l.body.GetContacts(contacts);
                for (int i = 0; i < n; i++)
                {
                    var c = contacts[i];
                    if (!surfaces.TryGetValue(c.collider, out var s) && !surfaces.TryGetValue(c.otherCollider, out s)) continue;
                    if (s.sauce != null || s.track) continue;
                    var normal = c.normal;
                    if (Vector2.Dot(l.pos - c.point, normal) < 0f) normal = -normal;    // away from the surface
                    if (normal.y < -0.2f) continue;     // not off a ceiling, or the flipper jumps turn to luck
                    float speed = -Vector2.Dot(speedIn, normal);
                    if (speed <= hitSpeed) continue;
                    hitSpeed = speed;
                    hitNormal = normal;
                    any = true;
                }
            }

            if (!any || holding != null || Held || Time - reboundAt < 0.12f) return;
            reboundAt = Time;
            float add = hitSpeed * sausage.rebound - Vector2.Dot(MeanVelocity, hitNormal);
            if (add <= 0f) return;
            foreach (var l in links) l.AddVelocity(hitNormal * add);
        }

        // ---------------------------------------------------------------- free a sausage that hangs over a bar

        float hookedFor, looseUntil;
        int looseAt;

        // A ramp can press the sausage so hard on a thin bar that the bar ends up between two of its circles.
        // Then the shorter end slips through the bar until the two circles are together again.
        void Unhook()
        {
            if (hopping) return;
            int at = -1;
            float most = 0.15f;
            for (int i = 1; i < links.Count; i++)
            {
                float over = Stretch(i);
                if (over <= most) continue;
                most = over;
                at = i;
            }

            // Once an end slips, it stays loose for a moment, so the body gets clear of the bar.
            bool on = Time < looseUntil;
            hookedFor = !on && at > 0 ? hookedFor + Step : 0f;
            if (hookedFor > 0.2f)
            {
                looseUntil = Time + 0.4f;
                looseAt = at;
                on = true;
            }

            bool frontIsShort = looseAt <= (sausage.IsChain ? links.Count / 2f : 3f);
            for (int i = 0; i < links.Count; i++)
            {
                bool loose = on && (frontIsShort ? i < looseAt : i >= looseAt);
                if (loose == links[i].loose) continue;
                links[i].loose = loose;
                SetGhost(links[i], loose);
            }
        }

        // How far two neighbours are apart, beyond their normal distance.
        float Stretch(int i)
        {
            Link a = links[i - 1], b = links[i];
            if (!sausage.IsChain) return Vector2.Distance(a.pos, b.pos) - (CircleX[i] - CircleX[i - 1]);
            var end = a.pos + Geo.Direction(a.angle) * (ChainPitch / 2f);
            var start = b.pos - Geo.Direction(b.angle) * (ChainPitch / 2f);
            return Vector2.Distance(end, start);
        }

        void SetGhost(Link l, bool on)
        {
            l.SetGhost(on);
            if (!on) return;
            foreach (var s in sauces) s.touching.Remove(l);
            grillTouch.Remove(l);
        }

        // ---------------------------------------------------------------- a fryer

        // The jump of a chain out of the oil.
        bool hopping;
        FryOut hopOut;
        Vector2 hopFrom;
        float hopTime, hopLength, hopHeight, hopAngle;
        /// <summary>The link that lost the one before it. It gets a new joint when the chain lands.</summary>
        int hopBroken;
        readonly Vector2[] hopStart = new Vector2[8];
        readonly float[] hopStartAngle = new float[8];

        /// <summary>
        /// A fryer or the grill. One long sausage is a miss. A chain loses the link that touched the oil,
        /// and the rest jumps to "to". With no "to", the rest stays where it is.
        /// </summary>
        void Fry(Link link, string why, FryOut to)
        {
            if (!sausage.IsChain || links.Count < 2)
            {
                Miss(why);
                return;
            }
            if (Sunk || pendingRespawn || hopping) return;
            LetGo();

            int i = links.IndexOf(link);
            Eaten = new EatenLink { any = true, pos = link.pos, angle = link.angle, at = Time };
            // Turn the joints off first. A joint to a missing body would pin the chain to the world.
            if (link.joint != null) link.joint.enabled = false;
            if (i + 1 < links.Count) links[i + 1].joint.enabled = false;
            link.gone = true;
            links.RemoveAt(i);
            foreach (var s in sauces) s.touching.Remove(link);
            grillTouch.Remove(link);
            link.go.SetActive(false);
            Say(links.Count == 1 ? "Last link!" : links.Count + " links left!", 1f);
            Tell(CourseEvent.Eaten, Eaten.pos);

            hopBroken = i > 0 && i < links.Count ? i : 0;
            if (to == null)
            {
                // On the grill only an end goes, so no joint is missing in the middle.
                hopBroken = 0;
                return;
            }

            var c = Center;
            hopping = true;
            hopOut = to;
            hopFrom = c;
            hopTime = 0f;
            hopAngle = to.angle + Mathf.Round((links[0].angle - to.angle) / 360f) * 360f;
            hopLength = Mathf.Min(0.9f, 0.5f + 0.045f * Vector2.Distance(to.at, c));
            hopHeight = Mathf.Max(1.2f, 1.6f + (to.at.y - c.y) * 0.1f);
            for (int k = 0; k < links.Count; k++)
            {
                hopStart[k] = links[k].pos - c;
                hopStartAngle[k] = links[k].angle;
                links[k].loose = false;
                SetGhost(links[k], true);
                links[k].body.gravityScale = 0f;
            }
            var again = to.again?.Invoke();
            if (again != null) again.passed = false;
        }

        // An arc over everything. The chain gets straight on the way. True on the last step.
        bool Fly()
        {
            hopTime = Mathf.Min(hopLength, hopTime + Step);
            float u = hopTime / hopLength, e = Mathf.Min(1f, u / 0.6f), k = e * e * (3f - 2f * e);
            var center = Vector2.Lerp(hopFrom, hopOut.at, u) + Vector2.up * (hopHeight * 4f * u * (1f - u));
            var along = Geo.Direction(hopAngle);
            for (int i = 0; i < links.Count; i++)
            {
                var l = links[i];
                float d = (i - (links.Count - 1) / 2f) * ChainPitch;
                var to = center + Vector2.Lerp(hopStart[i], along * d, k);
                float angle = Mathf.Lerp(hopStartAngle[i], hopAngle, k);
                l.Velocity = (to - l.pos) / Step;
                l.body.angularVelocity = (angle - l.angle) / Step;
            }
            return hopTime >= hopLength;
        }

        void Land()
        {
            hopping = false;
            if (hopBroken > 0)
            {
                links[hopBroken].joint.connectedBody = links[hopBroken - 1].body;
                links[hopBroken].joint.enabled = true;
            }
            foreach (var l in links)
            {
                l.SetGhost(false);
                l.body.gravityScale = 1f;
                l.Velocity = hopOut.velocity;
                l.body.angularVelocity = 0f;
            }
        }
    }
}
