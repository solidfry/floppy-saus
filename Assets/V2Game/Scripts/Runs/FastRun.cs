using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Run 3, the fast run. The sausage rides curves, and tomato boost strips push it along them.
    /// Every section asks for one quick decision. A tap anywhere moves the next yellow part.
    ///   1. Curves: a flap in the slide. Shut = the sausage goes over the fryer. Open = it goes in.
    ///   2. Loop: the sausage goes round until a tap opens the way out.
    ///   3. Two lanes: under the flap = fast, with two more flaps over fryers. Over the flap = slow cheese, and safe.
    ///   4. Shutters: one tap swaps all three. Then a jump: the ramp stays up for a moment after a tap.
    ///   5. Second loop, then two flaps. The last one must be open, because the bun is under it.
    /// The flaps start in a random position on every try, so the player must look and can't learn the taps by heart.
    /// </summary>
    public sealed class FastRun : Course
    {
        readonly List<Rail> rails = new List<Rail>(16);
        readonly List<Loop> loops = new List<Loop>(2);
        TapPart trapdoor;
        Rail laneFlap, bunFlap;

        /// <summary>The lane that the sausage is in: 1 = fast, 2 = slow, 0 = not there yet.</summary>
        int lane;
        float laneWallX, laneTop, laneBottom;

        public FastRun(CourseTuning tune, SausageType sausage, Transform root, Func<float> random)
            : base(tune, sausage, root, random) { }

        /// <summary>The height of a floor at a place x, in local units.</summary>
        delegate float Floor(float x);

        static Vector2 P(float x, float y) => new Vector2(x, y);

        // ---------------------------------------------------------------- the course

        protected override void Build()
        {
            const float L = Left, R = Right;

            // 1. Curves
            Block("Start Tray Side", -2.3f, -2f, 0.4f, 2.4f);
            trapdoor = Trapdoor(-3.65f, 2.7f, -2.8f);
            var at = Curve("First Curve", -1, -1.8f, -2.7f, r: 3.2f, lid: 0f);
            float y = at(-2.7f) - 0.9f;
            at = Curve("Curve 2", 1, y, 1.6f);
            Flap("Flap 1", 1, at, 1.6f, -1.2f, 0);
            Band("Curve 2 End", 1, new[] { P(-1.2f, at(-1.2f)), P(-2.7f, at(-2.7f)) }, -1);
            Basin(1, -1.35f, 2f, at(-1.2f) - 2.6f, at(-1.2f) - 1.4f, at(-1.2f) - 0.3f);
            y = at(-2.7f) - 0.9f;
            at = Curve("Curve 3", -1, y, -2.7f, drop: 1.2f);

            // 2. Loop
            y = at(-2.7f) - 0.9f;
            at = Curve("Curve 4", 1, y, -2.7f);
            y = at(-2.7f) - 0.9f;
            CheckpointLine(L, L + 3f, y - 1f, 1);
            float cp1 = y + 0.6f;
            at = Curve("Drop", -1, y, 0f, drop: 3.6f, slope: 10f, boostFloor: true);
            y = AddLoop("Loop", 1, 0f, at(0f), 2.9f, 10f, 1, 3.3f) - 0.7f;

            // 3. Two lanes
            at = Curve("Curve 5", 1, y, -2.7f, r: 2f, lid: 60f);
            y = at(-2.7f) - 0.9f;
            CheckpointLine(L, L + 3f, y, 2);
            float cp2 = y + 0.8f;
            at = Curve("Curve 6", -1, y, 1.6f);
            laneFlap = Flap("Lane Flap", -1, at, 1.6f, -1.2f, 2, "LANE");
            laneFlap.onPass = () => lane = laneFlap.open ? 1 : 2;
            Band("Curve 6 End", -1, new[] { P(-1.2f, at(-1.2f)), P(-2.4f, at(-2.4f)) }, -1);
            const float wallX = 3.3f;
            float fork = at(-1.2f);
            laneWallX = wallX;
            laneTop = fork - 1f;
            laneBottom = fork - 9f;

            // The fast lane, on the left. Its curves are tight.
            const float laneWall = wallX - BarThickness - Middle;
            var fast = Curve("Fast 1", 1, fork - 1.7f, -0.7f, r: 1.5f, wall: laneWall, lid: 20f, drop: 1f, slope: 12f);
            Flap("Fast Flap 1", 1, fast, -0.7f, -3.1f, 2).lane = 1;
            Band("Fast 1 End", 1, new[] { P(-3.1f, fast(-3.1f)), P(-4.1f, fast(-4.1f)) }, -1);
            Basin(1, -3.25f, -0.3f, fast(-3.1f) - 2.5f, fast(-3.1f) - 1.4f, fast(-3.1f) - 0.3f);
            fast = Curve("Fast 2", -1, fast(-4.1f) - 0.8f, 3.3f, r: 1.9f, lid: 50f, drop: 2.2f, slope: 12f);
            Flap("Fast Flap 2", -1, fast, 3.3f, 0.9f, 2).lane = 1;
            Band("Fast 2 End", -1, new[] { P(0.9f, fast(0.9f)), P(0.3f, fast(0.3f)) }, -1);
            Basin(-1, 0.75f, 3.7f, fast(0.9f) - 2.5f, fast(0.9f) - 1.4f, fast(0.9f) - 0.3f);
            fast = Curve("Fast 3", 1, fast(0.3f) - 0.8f, -2f, r: 1.4f, wall: laneWall, lid: 40f, drop: 2.4f, slope: 14f);
            float low = fast(-2f);
            SauceBottle = P(wallX - 1.1f, fork - 12.5f);     // at the end of the fast lane, after both fryers

            // The slow lane, on the right: cheese slides.
            Block("Lane Wall", wallX, wallX + 0.3f, low + 0.4f, fork - 0.35f);
            float sy = fork - 2f;
            for (int i = 0; sy > low + 1f; i++, sy -= 3.6f)
            {
                if (i % 2 == 0) SauceSlide(SauceKind.Cheese, "Slow Slide", R, sy, 5.2f, sy - 1.7f);
                else Slide("Slow Slide", wallX + 0.3f, sy, 6.6f, sy - 1.7f);
            }
            at = Curve("Curve 7", 1, low + 0.3f, -2.7f, lid: 0f);

            // 4. Shutters: one tap swaps all three. Both lanes end in the same curve.
            float top = low - 0.8f, fall = top - (at(-2.7f) - 0.9f);
            y = top - fall;
            CheckpointLine(L, L + 3f, y, 3);
            float cp3 = y + 0.8f;
            at = Curve("Curve 8", -1, top, -2.7f, drop: fall);
            Shutter("Shutter 1", -1, at, 0.2f, 3, false);
            y = at(-2.7f) - 0.9f;
            at = Curve("Curve 9", 1, y, -2.7f);
            Shutter("Shutter 2", 1, at, 0f, 3, true);
            y = at(-2.7f) - 0.9f;
            at = Curve("Curve 10", -1, y, -2.7f);
            Shutter("Shutter 3", -1, at, 0.2f, 3, false);
            y = at(-2.7f) - 0.9f;
            at = Curve("Curve 11", 1, y, -2.7f);

            // 5. Jump
            y = at(-2.7f) - 0.9f;
            CheckpointLine(L, L + 3f, y, 4);
            float cp4 = y + 0.8f;
            at = Curve("Curve 12", -1, y, 1.4f, slope: 12f, boostFloor: true);
            float j = at(1.4f);
            var down = new List<Vector2>();
            var up = new List<Vector2>();
            for (int i = 0; i <= 6; i++)
            {
                float x = 1.4f - i * 0.3f;
                down.Add(P(x, at(x)));
                up.Add(P(x, j + 0.45f * Mathf.Pow(i / 6f, 1.7f)));
            }
            var jump = AddRail("Ramp", -1, down, up, -1, 4, "JUMP", true);
            jump.seconds = tune.jumpSeconds;
            jump.restSeconds = tune.jumpRestSeconds;
            jump.isPast = c => c.x > 2.2f || c.y < j - 2f;
            SetUp(jump);
            Block("Fryer Side", 5.3f, 5.6f, j - 3f, j + 0.6f);
            Block("Fryer Side", 1.9f, 2.2f, j - 3f, at(-0.4f) - 0.3f);
            Block("Fryer Floor", 2.2f, 5.3f, j - 3f, j - 2.7f);
            Fryer(2.2f, 5.3f, j - 2.7f, j - 1.9f, "Into the fryer!", new FryOut(7.2f, j + 0.3f, Hanging));

            // 6. Second loop, then two flaps
            CheckpointLine(5.6f, R, j - 1.5f, 5);
            float cp5 = j - 0.6f;
            at = Curve("Plunge", 1, j + 0.9f, 0f, lid: 95f, drop: 8.4f, slope: 10f, boostFloor: true);
            y = AddLoop("Loop 2", -1, 0f, at(0f), 2.9f, 10f, 5, 3.3f) - 0.7f;
            at = Curve("Curve 13", -1, y, 1.6f, r: 2f, lid: 60f);
            Flap("Flap 2", -1, at, 1.6f, -1.2f, 5);
            Band("Curve 13 End", -1, new[] { P(-1.2f, at(-1.2f)), P(-2.7f, at(-2.7f)) }, -1);
            Basin(-1, -1.35f, 2f, at(-1.2f) - 2.6f, at(-1.2f) - 1.4f, at(-1.2f) - 0.3f);
            y = at(-2.7f) - 0.9f;
            at = Curve("Curve 14", 1, y, 1.8f, drop: 1.4f);
            bunFlap = Flap("Bun Flap", 1, at, 1.8f, -1f, 5, "BUN");
            float e = at(-1f), floor = e - 4.6f;
            Block("Bun Roof", L, 0.75f, e - 0.45f, e - 0.15f);
            Fryer(L, 0.4f, e - 0.15f, e + 0.5f, "Into the fryer!", new FryOut(7f, y - 0.2f, Hanging, 0f, -4f) { again = () => bunFlap });
            Bun = P(0.95f, floor + 0.4f);
            Block("Bun Side", -1f, -0.7f, floor, e - 0.45f);
            Block("Bun Side", 2.6f, 3f, floor, floor + 2.2f);
            Block("Bun Bed", -0.7f, 2.6f, floor, floor + 0.35f);    // it lifts the sausage, so the bun does not hide it
            Block("Bottom", L, R, floor - 1.6f, floor);
            Goal(-0.7f, 2.7f, floor + 0.7f, floor + 1.6f);
            OuterWalls(floor - 1.6f);

            checkpoints = new[]
            {
                new Checkpoint("Start", -3.7f, 3.2f),
                new Checkpoint("Loop", -3.9f, cp1, true),
                new Checkpoint("Two lanes", -3.9f, cp2, true),
                new Checkpoint("Shutters", -3.9f, cp3, true),
                new Checkpoint("Jump", -3.9f, cp4, true),
                new Checkpoint("Second loop", 7.2f, cp5, true)
            };
        }

        // ---------------------------------------------------------------- pieces of the course

        // The end of a track that turns the sausage round. In local units the curve is on the +x side,
        // and the sausage goes back towards -x.
        // y = where the sausage comes in, to = where the floor ends, r = radius, wall = the x of the outside of the curve,
        // lid = the angle where the curve starts (0 = no roof), drop = a straight fall in the middle, slope = the slope of the floor.
        Floor Curve(string name, int o, float y, float to, float r = 2.4f, float drop = 0f, float slope = 15f, float lid = 50f,
            float wall = 6.45f, bool boostFloor = false)
        {
            float cx = wall - r;
            var low = Arc(cx, y - drop, r, 0f, -(90f - slope));
            var end = low[low.Count - 1];
            float fall = Mathf.Tan(slope * Mathf.Deg2Rad);
            float At(float x) => end.y - (end.x - x) * fall;

            var bend = new List<Vector2>();
            if (lid > 0f) bend.AddRange(Arc(cx, y, r, lid, 0f));
            if (drop > 0f || lid <= 0f) bend.AddRange(low);
            else bend.AddRange(low.GetRange(1, low.Count - 1));

            // A lid from the wall to the top of the curve, so nothing falls behind it.
            if (lid > 0f)
            {
                var first = bend[0];
                Band(name + " Lid", o, new[]
                {
                    P(wall + 0.2f, first.y + Mathf.Max(0.9f, (wall - first.x) * 0.7f)), first + Geo.Direction(lid) * 0.16f
                }, -1);
            }

            var goal = P(to, At(to));
            if (boostFloor)
            {
                bend.Add(goal);
                Band(name, o, bend, -1, true);
            }
            else
            {
                Band(name, o, bend, -1, true);
                Band(name + " Floor", o, new[] { end, goal }, -1);
            }
            return At;
        }

        void SetUp(Rail r)
        {
            r.onPress = () => PressRail(r);
            rails.Add(r);
        }

        void PressRail(Rail r)
        {
            if (NextPart != r) return;
            if (r.isShutter)
            {
                foreach (var q in rails)
                    if (q.isShutter) q.want = !q.want;
            }
            else if (r.seconds <= 0f) r.want = !r.want;
            else if (Time >= r.restUntil)
            {
                r.want = true;
                r.until = Time + r.seconds;
                r.restUntil = r.until + r.restSeconds;
            }
        }

        // A flap in a floor that goes towards -x. Shut: a piece of the floor. Open: its near end is up, and the sausage goes under it.
        Rail Flap(string name, int o, Floor at, float x0, float x1, int checkpoint, string label = "TAP")
        {
            const int n = 4;
            var shut = new List<Vector2>();
            var open = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + (x1 - x0) * i / n, k = 1f - (float)i / n;
                shut.Add(P(x, at(x)));
                open.Add(P(x + 0.25f * k, at(x) + 1.75f * k));
            }
            var r = AddRail(name, o, shut, open, -1, checkpoint, label);
            r.isFlap = true;
            r.hinge = n;
            // Once the sausage is at the flap, the choice is made, and the next tap is for the next part.
            float y = at(x0);
            r.isPast = c => c.y < y - 1.6f || (c.y < y + 2f && (c.x - Middle) * o < x0 - 0.1f);
            SetUp(r);
            return r;
        }

        // A yellow bar across the floor at x. The shutters are linked: a tap shuts the open ones and opens the shut ones.
        void Shutter(string name, int o, Floor at, float x, int checkpoint, bool odd)
        {
            float y = at(x) + 2.2f;
            var shut = new List<Vector2>();
            var up = new List<Vector2>();
            for (int i = 0; i <= 4; i++)
            {
                shut.Add(P(x, y - i * 0.53f));
                up.Add(P(x - i * 0.53f, y + 0.2f + i * 0.12f));
            }
            var r = AddRail(name, o, shut, up, 1, checkpoint, "SWAP");
            r.isShutter = true;
            r.odd = odd;
            r.hinge = 0;
            r.labelPos = P(Middle + o * x, y + 0.75f);
            r.isPast = c => ((c.x - Middle) * o < x - 0.9f && c.y < y) || c.y < y - 3.8f;
            SetUp(r);
        }

        // A loop on a floor that goes towards +x. (ex, ey) = the point where the floor touches the ring, slope = its slope.
        // Gives the height where the way out ends.
        float AddLoop(string name, int o, float ex, float ey, float r, float slope, int checkpoint, float exitTo)
        {
            float a = 270f - slope;
            const float cut = 335f;
            var c = P(ex, ey) - Geo.Direction(a) * r;
            Band(name + " Up", o, Arc(c.x, c.y, r, cut, 450f), 1, true);
            Band(name + " Top", o, Arc(c.x, c.y, r, 90f, 175f), 1);
            var back = Band(name + " Back", o, Arc(c.x, c.y, r, 175f, a), 1, true);
            back.SetSolid(false);
            var loop = new Loop { center = P(Middle + o * c.x, c.y), radius = r, side = o, back = back };
            loops.Add(loop);

            // Shut: the ring goes on. Open: a straight way out.
            var ring = Arc(c.x, c.y, r, a, cut);
            var flat = new List<Vector2>();
            float fall = Mathf.Tan(slope * Mathf.Deg2Rad);
            for (int i = 0; i < ring.Count; i++)
            {
                float x = ex + (exitTo - ex) * i / (ring.Count - 1);
                flat.Add(P(x, ey - (x - ex) * fall));
            }
            var exit = AddRail(name + " Exit", o, ring, flat, 1, checkpoint, "OUT", true);
            exit.seconds = tune.loopExitSeconds;
            exit.isReady = () => loop.round;
            exit.isPast = q => (q.x - Middle) * o > c.x + r + 0.1f || q.y < c.y - r - 1.2f;
            SetUp(exit);
            return flat[flat.Count - 1].y;
        }

        // A fryer with walls, under a flap. near = the top of the wall at x0, far = the top of the wall at x1.
        void Basin(int o, float x0, float x1, float y0, float far, float near)
        {
            float a = Middle + o * x0, b = Middle + o * x1, left = Mathf.Min(a, b), right = Mathf.Max(a, b);
            Block("Fryer Side", left - 0.3f, left, y0 - 0.3f, o > 0 ? near : far);
            Block("Fryer Side", right, right + 0.3f, y0 - 0.3f, o > 0 ? far : near);
            Block("Fryer Floor", left, right, y0 - 0.3f, y0);
            Fryer(left, right, y0, y0 + 0.8f, "Into the fryer!",
                new FryOut(Middle + o * (x0 - 0.7f), near + 0.75f, o * 15f, -5f * o, -1.3f));
        }

        // ---------------------------------------------------------------- flow

        /// <summary>The first yellow part that the sausage has not passed yet. A tap anywhere moves this one.</summary>
        public TapPart NextPart
        {
            get
            {
                if (Checkpoint == 0 && Center.y > 0f) return trapdoor;
                foreach (var r in rails)
                    if (r.checkpoint >= Checkpoint && !r.passed && InLane(r) && IsReady(r)) return r;
                return null;
            }
        }

        bool InLane(Rail r) => r.lane == 0 || r.lane == lane;
        static bool IsReady(Rail r) => r.isReady == null || r.isReady();

        void SetRail(Rail r, bool open)
        {
            r.open = open;
            r.changedAt = Time;
            r.a.SetSolid(!open);
            r.b.SetSolid(open);
        }

        protected override void Respawn()
        {
            base.Respawn();
            lane = 0;
            foreach (var g in loops)
            {
                g.round = false;
                g.back.SetSolid(false);
            }
            bool swap = Random01() < 0.5f;
            foreach (var r in rails)
            {
                r.passed = r.checkpoint < Checkpoint;
                r.want = r.isShutter ? swap == r.odd : r.isFlap && Random01() < 0.5f;
                r.restUntil = 0f;
                SetRail(r, r.want);
            }
        }

        protected override void StepPhysics()
        {
            var at = Center;
            foreach (var r in rails)
            {
                if (!r.passed && r.checkpoint <= Checkpoint && r.isPast(at) && IsReady(r) && InLane(r))
                {
                    r.passed = true;
                    r.onPass?.Invoke();
                }
                if (r.seconds > 0f && r.want && Time >= r.until) r.want = false;
                // A rail waits until the sausage is clear of it. But a shutter always opens at once.
                if (r.want != r.open && ((r.isShutter && r.want) || !SausageInRect(r.zone))) SetRail(r, r.want);
            }

            if (at.y < laneTop && at.y > laneBottom) lane = at.x < laneWallX ? 1 : 2;

            foreach (var g in loops)
            {
                float d = Vector2.Distance(at, g.center);
                // Over the top, and all of the sausage is inside the ring: the way back is shut.
                if (!g.round && d < g.radius && at.y > g.center.y + g.radius * 0.4f && (at.x - g.center.x) * g.side < 0f)
                {
                    g.round = true;
                    g.back.SetSolid(true);
                }
                else if (g.round && d > g.radius + 1.2f)
                {
                    g.round = false;
                    g.back.SetSolid(false);
                }
            }
            base.StepPhysics();
        }

        // A boost strip pushes each link that is close to it, along the piece that it is over.
        protected override void RunSauces()
        {
            base.RunSauces();
            foreach (var l in links)
            {
                if (l.body.bodyType != RigidbodyType2D.Dynamic) continue;
                foreach (var t in boosts)
                {
                    if (!t.on || !Near(t.box, l.pos, 0.5f)) continue;
                    int best = -1;
                    float bestAway = 0.55f;
                    for (int i = 0; i < t.segments.Length; i++)
                    {
                        var s = t.segments[i];
                        var d = l.pos - s.from;
                        float k = Vector2.Dot(d, s.along), away = Vector2.Dot(d, s.normal);
                        if (k <= -0.05f || k >= s.length + 0.05f || away <= 0f || away >= bestAway) continue;
                        best = i;
                        bestAway = away;
                    }
                    if (best < 0) continue;
                    t.usedAt = Time;
                    var along = t.segments[best].along;
                    if (Vector2.Dot(l.Velocity, along) < tune.boostMaxSpeed) l.body.AddForce(along * tune.boostPull);
                    break;
                }
            }
        }

        static bool Near(Rect box, Vector2 p, float by) =>
            p.x >= box.xMin - by && p.x <= box.xMax + by && p.y >= box.yMin - by && p.y <= box.yMax + by;

        protected override bool MayRest(Vector2 at) => Checkpoint == 0 && at.y > 0f;

        // A message goes away fast, because it covers the parts that come next.
        protected override float SayTime => 0.8f;

        // The sausage falls fast, so it stays in the upper part of the screen, and the player sees what comes.
        public override float CameraTargetY() =>
            Mathf.Max(Bounds.yMin + ViewHalf - 1f, Mathf.Min(4.6f - ViewHalf * 0.8f, Center.y - ViewHalf * 0.42f));

        public override float CameraSpeed => 8f;

        public override bool MovesWith(TapPart a, TapPart b) =>
            a is Rail p && b is Rail q && p.isShutter && q.isShutter && !q.passed;

        public override bool TakesKey(TapPart p, float viewY) => p is Rail ? p == NextPart : base.TakesKey(p, viewY);

        public override void FillAreas(List<TapArea> areas, float viewY)
        {
            var next = Sunk ? null : NextPart;
            if (next != null) areas.Add(Everywhere(next));
        }

        public override string Hint()
        {
            var next = NextPart;
            if (next == trapdoor) return "Tap anywhere to drop the sausage. Then each tap moves the next yellow part.";
            if (next == laneFlap) return "Flap up: the fast lane, with 2 fryers. Flap down: the slow, safe lane. Tap to change it.";
            if (next == bunFlap) return "The bun is under this flap. Tap if the flap is down.";
            if (next is Rail r)
            {
                if (r.isReady != null) return "Tap now to open the way out. Too late? The sausage goes round again.";
                if (r.isShutter) return "One tap swaps all 3 shutters. Pass one, then tap for the next.";
                if (r.isFlap) return "Flap up over a fryer? Tap to shut it, and the sausage goes over.";
                return "Tap just before the sausage reaches the ramp. The ramp stays up for a moment.";
            }
            return "Red strips with yellow arrows push the sausage. Look for the next yellow part.";
        }
    }
}
