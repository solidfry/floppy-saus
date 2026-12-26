using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// One run: the course, the sausage on it, and the rules. No drawing, no input and no menu here.
    ///
    /// The course runs its own physics steps (see CourseGame), so the order of work in a step is always the same:
    /// move the parts, use the sauces, step the physics, then look at what the sausage touched.
    /// This is the same order and the same numbers as in the phone test.
    ///
    /// Parts of this class: Course (rules and steps), CourseSausage (the body), CourseBuild (helpers that make parts).
    /// Each run is a subclass that builds its own parts.
    /// </summary>
    public abstract partial class Course
    {
        public const float Step = 0.02f;
        public const float Left = -5f, Right = 8.5f, Wall = 0.5f, Middle = 1.75f;
        /// <summary>The angle of a chain that lands after a fryer.</summary>
        protected const float Hanging = -90f, Flat = 0f;

        public readonly CourseTuning tune;
        public readonly SausageType sausage;

        // ---- For the view, the menu and the input ----

        /// <summary>The clock of the course. It is slow in slow motion.</summary>
        public float Time { get; private set; }
        public readonly List<Shape> shapes = new List<Shape>(128);
        public readonly List<TapPart> parts = new List<TapPart>(16);
        public readonly List<Sauce> sauces = new List<Sauce>(16);
        public readonly List<Track> boosts = new List<Track>(16);
        public Rect Bounds { get; protected set; }
        /// <summary>The bun: the middle of its floor.</summary>
        public Vector2 Bun { get; protected set; }
        public Vector2 SauceBottle { get; protected set; }

        public int Checkpoint { get; private set; }
        public int Misses { get; private set; }
        public bool Sunk { get; private set; }
        public bool SauceTaken { get; private set; }
        public float SauceTakenAt { get; private set; } = -10f;
        /// <summary>Changes with each new sausage.</summary>
        public int SpawnCount { get; private set; }
        public string Message { get; private set; } = "";
        public float MessageUntil { get; private set; }
        /// <summary>0 = cold, 1 = burnt.</summary>
        public float GrillHeat { get; private set; }

        /// <summary>The camera goes to its target at once. The camera sets it back to false.</summary>
        public bool SnapCamera;
        /// <summary>Half of the height that the camera shows. Some rooms use it to stay on the screen.</summary>
        public float ViewHalf = 8f;

        /// <summary>Speed of the hardest hit since the sound player last looked. It sets this back to 0.</summary>
        public float HitSpeed;

        public event Action<CourseEvent, Vector2> Happened;

        public bool Started => runStart >= 0f;
        public float RunTime => Sunk ? sunkTime : Started ? Time - runStart : 0f;

        protected Checkpoint[] checkpoints;
        protected Vector2? grillPlace;

        readonly Transform root;
        readonly Func<float> random;
        readonly List<Mover> movers = new List<Mover>(16);
        readonly List<Gate> gates = new List<Gate>(4);
        readonly List<Ramp> ramps = new List<Ramp>(4);
        readonly Dictionary<Collider2D, Surface> surfaces = new Dictionary<Collider2D, Surface>(256);

        struct Touch
        {
            public Link link;
            public Surface surface;
            public bool on;
        }

        List<Touch> touches = new List<Touch>(64), touchesNow = new List<Touch>(64);

        float runStart = -1f, sunkTime, dropAt;
        bool pendingRespawn;

        // Cheese on a ceiling.
        Sauce holding;
        Link heldLink;
        Rigidbody2D hook;
        HingeJoint2D hookJoint;
        float heldSince;

        // The push for a sausage that is stuck.
        float stalledFor, pushSide = -1f;
        Vector2? stallAt;
        int pushes;

        readonly List<Link> grillTouch = new List<Link>(8);
        float heat, lastGrill = -10f;

        // The hardest hit of a step, for a sausage that rebounds.
        Vector2 speedIn, hitNormal;
        float hitSpeed, reboundAt = -10f;
        readonly ContactPoint2D[] contacts = new ContactPoint2D[32];

        readonly List<Vector2> path = new List<Vector2>(40);
        readonly RaycastHit2D[] rayHits = new RaycastHit2D[16];

        protected Course(CourseTuning tune, SausageType sausage, Transform root, Func<float> random)
        {
            this.tune = tune;
            this.sausage = sausage;
            this.root = root;
            this.random = random;
        }

        public static Course Create(RunKind kind, CourseTuning tune, SausageType sausage, Transform root, Func<float> random)
        {
            Course c;
            switch (kind)
            {
                case RunKind.Catapult: c = new CatapultRun(tune, sausage, root, random); break;
                case RunKind.Fast: c = new FastRun(tune, sausage, root, random); break;
                default: c = new PinballRun(tune, sausage, root, random); break;
            }
            c.MakeMaterials();
            c.Build();
            c.MakeCheeseParts();
            c.MakeSausage();
            c.Restart();
            return c;
        }

        protected abstract void Build();

        /// <summary>A random number from 0 to 1.</summary>
        protected float Random01() => random();

        // ---------------------------------------------------------------- flow

        public void Restart()
        {
            Checkpoint = 0;
            Misses = 0;
            Sunk = false;
            sunkTime = 0f;
            runStart = -1f;
            SauceTaken = false;
            Eaten = default;
            savedLinks = sausage.chainLinks;
            foreach (var r in ramps) r.Reset();
            Respawn();
            SnapCamera = true;
        }

        public void BackToCheckpoint()
        {
            if (!Sunk) Respawn();
        }

        protected virtual void Respawn()
        {
            pendingRespawn = false;
            foreach (var g in gates) g.Reset();
            ResetHeat();
            var c = checkpoints[Checkpoint];
            var head = c.head;
            // A drop that starts at the same spot always falls the same way. Each miss moves it a little,
            // so one unlucky path does not repeat.
            if (c.autoDrop) head.x += (Misses % 3 - 1) * 0.35f;
            Spawn(head, c.autoDrop);
            dropAt = Time + tune.respawnDropDelay;
        }

        protected void Miss(string why)
        {
            if (Sunk || pendingRespawn) return;
            Misses++;
            pendingRespawn = true;
            Say(why, SayTime);
            Tell(CourseEvent.Miss, Center);
        }

        void Reach(int index)
        {
            if (index <= Checkpoint) return;
            Checkpoint = index;
            // A checkpoint gives back the links that the chain had when it got there.
            savedLinks = sausage.IsChain ? links.Count : 0;
            Say(checkpoints[index].name, SayTime);
        }

        void Sink()
        {
            if (Sunk) return;
            sunkTime = RunTime;
            Sunk = true;
            Say("In the bun!", 6f);
            Tell(CourseEvent.Sunk, Center);
        }

        /// <summary>How long a message stays, in seconds.</summary>
        protected virtual float SayTime => 1.5f;

        void Say(string text, float seconds)
        {
            Message = text;
            MessageUntil = Time + seconds;
        }

        void Tell(CourseEvent what, Vector2 where) => Happened?.Invoke(what, where);

        /// <summary>The trapdoor of the start tray. The clock starts with the first tap on it.</summary>
        protected TapPart Trapdoor(float x, float w, float openX)
        {
            var trap = AddGate("Trapdoor", x, 0.4f, w, 0.4f, openX, 0f, tune.trapdoorSeconds, "TAP",
                UnityEngine.InputSystem.Key.Space);
            trap.onPress += () => { if (runStart < 0f) runStart = Time; };
            return trap;
        }

        // ---------------------------------------------------------------- one step

        /// <summary>One step of 0.02 s.</summary>
        public void Tick()
        {
            Time += Step;
            StepPhysics();
            if (pendingRespawn) Respawn();
            if (Held && Time >= dropAt) Release();
            PushIfStalled();
            HeatGrill();
        }

        protected virtual void StepPhysics()
        {
            foreach (var m in movers) m.BeforeStep(this);
            RunSauces();
            bool landed = hopping && Fly();
            foreach (var l in links)
            {
                l.prevPos = l.pos;
                l.prevAngle = l.angle;
            }
            if (sausage.rebound > 0f) speedIn = MeanVelocity;

            Physics2D.Simulate(Step);

            foreach (var l in links) l.ReadBody();
            if (landed) Land();
            if (sausage.rebound > 0f) Rebound();
            Unhook();
            foreach (var m in movers) m.AfterStep();
            HandleTouches();
            TakeSauceBottle();
        }

        /// <summary>Called by the links during the physics step.</summary>
        public void AddTouch(Link link, Collider2D other, bool on, float speed)
        {
            if (!surfaces.TryGetValue(other, out var surface)) return;
            if (link.ghost) return;
            if (on && speed > HitSpeed) HitSpeed = speed;
            touches.Add(new Touch { link = link, surface = surface, on = on });
        }

        void HandleTouches()
        {
            var now = touches;
            touches = touchesNow;
            touchesNow = now;
            foreach (var t in now) HandleTouch(t.link, t.surface, t.on);
            now.Clear();
        }

        void HandleTouch(Link link, Surface s, bool on)
        {
            if (link.gone) return;
            if (s.sauce != null)
            {
                if (!on) s.sauce.touching.Remove(link);
                else if (!s.sauce.touching.Contains(link)) s.sauce.touching.Add(link);
                return;
            }
            if (s.grill)
            {
                if (!on) grillTouch.Remove(link);
                else
                {
                    if (!grillTouch.Contains(link)) grillTouch.Add(link);
                    lastGrill = Time;
                }
                return;
            }
            if (!on) return;
            s.entered?.Invoke(link);
            var b = s.bumper;
            if (b == null || Time - b.lastKick < 0.08f) return;
            b.lastKick = Time;
            b.flashUntil = Time + 0.1f;
            var away = link.pos - b.pos;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            link.AddVelocity(away.normalized * (sausage.bumperKick > 0f ? sausage.bumperKick : tune.bumperKick));
            Tell(CourseEvent.Bumper, link.pos);
        }

        // The bottle is not a body, so it can't change how the sausage moves.
        void TakeSauceBottle()
        {
            if (SauceTaken || Held || hopping || pendingRespawn) return;
            foreach (var l in links)
            {
                if (Vector2.Distance(l.pos, SauceBottle) >= 0.85f) continue;
                SauceTaken = true;
                SauceTakenAt = Time;
                Say("Sauce!", 0.8f);
                Tell(CourseEvent.SauceBottle, SauceBottle);
                return;
            }
        }

        // ---------------------------------------------------------------- sauces

        // Tomato pulls the sausage downhill. Mustard throws the whole sausage off at one fixed speed,
        // so every bounce has the same strength and can't build up. Cheese on a slide makes it creep.
        protected virtual void RunSauces()
        {
            foreach (var s in sauces)
            {
                if (s.kind == SauceKind.CheeseCeiling)
                {
                    HoldWithCheese(s);
                    continue;
                }

                foreach (var l in s.touching)
                {
                    if (!s.OnSauceSide(l.pos)) continue;
                    if (s.kind != SauceKind.Mustard)
                    {
                        s.last = s.usedAt = Time;
                        break;
                    }
                    if (Time - s.last < tune.mustardCooldown) continue;
                    s.last = s.usedAt = Time;
                    s.hit = l.pos - s.normal * 0.27f;
                    foreach (var q in links)
                    {
                        float add = tune.mustardSpring - Vector2.Dot(q.Velocity, s.normal);
                        if (add > 0f) q.AddVelocity(s.normal * add);
                    }
                    Tell(CourseEvent.Mustard, s.hit);
                    break;
                }

                // The sausage makes tiny hops on a slide, so these go on for a moment after each touch.
                if (Time - s.last >= 0.1f) continue;
                if (s.kind == SauceKind.Cheese) Creep(s);
                else if (s.kind == SauceKind.Tomato)
                    foreach (var q in links)
                        if (Vector2.Dot(q.Velocity, s.downhill) < tune.tomatoMaxSpeed)
                            q.body.AddForce(s.downhill * tune.tomatoPull);
            }
        }

        void Creep(Sauce s)
        {
            foreach (var q in links)
            {
                var v = q.Velocity;
                float along = Vector2.Dot(v, s.downhill), away = Vector2.Dot(v, s.normal);
                if (along > tune.cheeseCreep) along += (tune.cheeseCreep - along) * 0.3f;
                if (away > 0f) away *= 0.4f;
                q.Velocity = s.downhill * along + s.normal * away;
            }
        }

        // The first link that touches the cheese hangs on a hinge, and the hinge moves down.
        void HoldWithCheese(Sauce s)
        {
            if (holding == s)
            {
                s.last = s.usedAt = Time;
                if (HeldFrom.y - hook.position.y >= tune.cheeseStretch) LetGo();
                return;
            }
            if (holding != null || Held || Time - s.last < tune.cheeseRestSeconds) return;
            foreach (var l in s.touching)
            {
                if (!s.OnSauceSide(l.pos)) continue;
                SetVelocity(Vector2.zero);
                hook.transform.position = l.pos;
                hookJoint.connectedBody = l.body;
                hook.gameObject.SetActive(true);
                hook.velocity = Vector2.down * tune.cheeseLowerSpeed;
                holding = s;
                heldLink = l;
                HeldFrom = l.pos;
                heldSince = Time;
                return;
            }
        }

        void LetGo()
        {
            if (holding == null) return;
            holding.last = Time;
            holding = null;
            heldLink = null;
            hook.gameObject.SetActive(false);
            hookJoint.connectedBody = null;
        }

        /// <summary>The link that hangs on the ceiling cheese, or null.</summary>
        public Link HangingLink => heldLink;
        public bool IsHanging => holding != null;
        public Vector2 HeldFrom { get; private set; }
        public bool CanFling => holding != null && Time - heldSince >= tune.cheeseGrabSeconds;

        Vector2 FlingVelocity => new Vector2(holding.dir * tune.flingSpeed.x, tune.flingSpeed.y);

        // The catapult. The whole sausage leaves at one fixed speed, so the dots show the real path.
        void Fling()
        {
            if (!CanFling) return;
            var v = FlingVelocity;
            LetGo();
            SetVelocity(v);
            Tell(CourseEvent.Fling, Center);
        }

        /// <summary>Points on the path of a fling now, up to the first thing that it hits. The list is used again.</summary>
        public List<Vector2> FlingPath()
        {
            path.Clear();
            var from = Center;
            var v = FlingVelocity;
            path.Add(from);
            for (float t = 0.05f; t < 1.6f; t += 0.05f)
            {
                var a = path[path.Count - 1];
                var b = from + v * t + 0.5f * t * t * Physics2D.gravity;
                // The sausage is long, so its ends must clear the walls too.
                bool hit = PathHits(a, ref b, 0f) || PathHits(a, ref b, sausage.reach) || PathHits(a, ref b, -sausage.reach);
                path.Add(b);
                if (hit) break;
            }
            return path;
        }

        bool PathHits(Vector2 a, ref Vector2 b, float up)
        {
            var offset = new Vector2(0f, up);
            var d = b - a;
            var filter = new ContactFilter2D { useTriggers = false };
            int n = Physics2D.Raycast(a + offset, d.normalized, filter, rayHits, d.magnitude);
            for (int i = 0; i < n; i++)
            {
                // Skip the sausage, and a bar that the line starts in (the ceiling with the cheese).
                if (rayHits[i].distance <= 0f || !surfaces.ContainsKey(rayHits[i].collider)) continue;
                b = rayHits[i].point - offset;
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- help for a stuck sausage

        /// <summary>True where the sausage may rest, for example on the start tray.</summary>
        protected abstract bool MayRest(Vector2 at);

        void PushIfStalled()
        {
            var at = Center;
            bool rest = Sunk || Held || hopping || holding != null || MayRest(at);
            // A chain can lie over the hinge of a flipper. Fast taps must not stop the push, so only a long press counts for it.
            foreach (var p in parts) rest = rest || (sausage.IsChain ? p.holders > 0 || p.keyHeld : IsHeld(p));

            // Measured by place, not by speed, because a caught sausage can shake without getting anywhere.
            var from = stallAt ?? at;
            if (rest || Vector2.Distance(at, from) > 0.3f)
            {
                stalledFor = 0f;
                stallAt = at;
                if (!rest) pushes = 0;
            }
            else stalledFor += Step;

            if (stalledFor < tune.stallSeconds) return;
            stalledFor = 0f;
            pushSide = -pushSide;
            pushes = Mathf.Min(3, pushes + 1);          // each push in the same place is a little stronger
            float f = 0.7f + 0.3f * pushes;
            foreach (var l in links) l.AddVelocity(new Vector2(2f * f * pushSide, f));
        }

        // ---------------------------------------------------------------- grill

        void ResetHeat()
        {
            grillTouch.Clear();
            heat = 0f;
            GrillHeat = 0f;
            lastGrill = -10f;
        }

        void HeatGrill()
        {
            if (grillPlace == null) return;
            if (grillTouch.Count > 0) lastGrill = Time;
            if (Time - lastGrill < 0.3f) heat += Step;
            else heat = Mathf.Max(0f, heat - Step * 2f);
            GrillHeat = Mathf.Clamp01(heat / tune.grillBurnSeconds);
            if (heat < tune.grillBurnSeconds) return;

            // The grill eats the end of a chain that is nearest to it. The rest stays there,
            // so the player must still open the gate.
            ResetHeat();
            Link first = links[0], last = links[links.Count - 1];
            bool firstIsNear = Vector2.Distance(first.pos, grillPlace.Value) < Vector2.Distance(last.pos, grillPlace.Value);
            Fry(firstIsNear ? first : last, "Burnt on the grill!", null);
        }

        // ---------------------------------------------------------------- camera

        /// <summary>The height that the camera wants to look at.</summary>
        public abstract float CameraTargetY();
        /// <summary>Higher = the camera follows faster.</summary>
        public virtual float CameraSpeed => 5f;

        // ---------------------------------------------------------------- taps

        public virtual bool IsHeld(TapPart p) => p.holders > 0 || p.keyHeld || Time < p.holdUntil;

        /// <summary>A very quick tap still counts as held for 0.2 s, so a flipper makes a full swing.</summary>
        public void Press(TapPart p)
        {
            p.holdUntil = Time + 0.2f;
            p.onPress?.Invoke();
            foreach (var q in parts)
                if (q == p || MovesWith(p, q)) q.flashUntil = Time + 0.12f;
        }

        /// <summary>The part of the ceiling cheese. A tap on it is the catapult. It has no shape of its own.</summary>
        public TapPart Catapult { get; private set; }

        /// <summary>True if a tap on a also moves b.</summary>
        public virtual bool MovesWith(TapPart a, TapPart b) => a.mover is Ramp && b.mover is Ramp;

        /// <summary>With big taps: the areas now. Only the parts of the section that the sausage is in are on the list.</summary>
        public abstract void FillAreas(List<TapArea> areas, float viewY);

        /// <summary>True if a key can move this part now.</summary>
        public virtual bool TakesKey(TapPart p, float viewY) => Mathf.Abs(p.Pos.y - viewY) < ViewHalf + 1f;

        public float DistanceTo(TapPart p, Vector2 world)
        {
            if (p != Catapult) return p.DistanceTo(world);
            if (!CanFling) return float.MaxValue;
            float best = float.MaxValue;
            foreach (var l in links) best = Mathf.Min(best, Mathf.Max(0f, Vector2.Distance(l.pos, world) - 0.27f));
            return best;
        }

        const float Far = 1000f;

        /// <summary>An area of the screen, from x0 to x1 and y0 to y1. Leave a side out and it goes to the edge of the screen.</summary>
        protected static TapArea Area(TapPart part, float x0 = -Far, float x1 = Far, float y0 = -Far, float y1 = Far, bool allLines = false) =>
            new TapArea { part = part, rect = Rect.MinMaxRect(x0, y0, x1, y1), allLines = allLines };

        protected static TapArea Everywhere(TapPart part) => Area(part);

        // A late flipper tap must not open a gate, so a puzzle room waits a moment after each arrival.
        int roomSpawn = -1;
        float roomSince;

        protected bool RoomIsReady()
        {
            if (roomSpawn != SpawnCount)
            {
                roomSpawn = SpawnCount;
                roomSince = Time;
            }
            return Time - roomSince >= 0.7f;
        }

        /// <summary>One line of help for this moment.</summary>
        public abstract string Hint();
    }

    public enum CourseEvent { Miss, Sunk, SauceBottle, Bumper, Mustard, Fling, Eaten }
}
