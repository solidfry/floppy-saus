using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Game
{
    // Helpers that make the parts of a course. Each one makes the colliders, and a Shape for the view.
    public abstract partial class Course
    {
        // Colors of the parts. Everything yellow can be tapped.
        protected static readonly Color32 WallColor = new Color32(0x8C, 0x86, 0xA8, 255);
        protected static readonly Color32 SlideColor = new Color32(0xB9, 0xA8, 0xE0, 255);
        protected static readonly Color32 TapColor = new Color32(0xFF, 0xD2, 0x7A, 255);
        protected static readonly Color32 BumperColor = new Color32(0xFF, 0x9D, 0xB5, 255);
        protected static readonly Color32 DangerColor = new Color32(0xE2, 0x58, 0x6A, 255);
        protected static readonly Color32 GrillColor = new Color32(0xE8, 0x89, 0x4A, 255);
        protected static readonly Color32 CheckColor = new Color32(0x7F, 0xD8, 0xBE, 255);

        protected const float BarThickness = 0.3f;

        // Unity uses the larger bounciness of two colliders. So the sausage has 0, and the course carries the bounce
        // of the sausage that is playing. The tracks of run 3 have 0, so the sausage hugs them.
        // Friction is the square root of the two values multiplied.
        PhysicsMaterial2D plain, slippery, tomato, track, boostTrack;

        void MakeMaterials()
        {
            float bounce = sausage.bounce;
            sausageMaterial = new PhysicsMaterial2D("Sausage") { friction = 0.2f, bounciness = 0f };
            plain = new PhysicsMaterial2D("Plain") { friction = 0.4f, bounciness = bounce };
            slippery = new PhysicsMaterial2D("Slippery") { friction = 0.05f, bounciness = bounce };
            tomato = new PhysicsMaterial2D("Tomato") { friction = tune.tomatoFriction, bounciness = bounce };
            track = new PhysicsMaterial2D("Track") { friction = 0.05f, bounciness = 0f };
            boostTrack = new PhysicsMaterial2D("Boost Track") { friction = 0f, bounciness = 0f };
        }

        /// <summary>Removes the materials that this course made. Its objects go with the root object.</summary>
        public void Dispose()
        {
            foreach (var m in new[] { sausageMaterial, plain, slippery, tomato, track, boostTrack })
                UnityEngine.Object.Destroy(m);
        }

        GameObject NewObject(string name, Vector2 at, float degrees = 0f, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, degrees));
            return go;
        }

        void AddBox(GameObject go, Vector2 size, PhysicsMaterial2D material, Surface surface, float offsetX = 0f)
        {
            var c = go.AddComponent<BoxCollider2D>();
            c.size = size;
            c.offset = new Vector2(offsetX, 0f);
            c.sharedMaterial = material;
            surfaces[c] = surface;
        }

        void AddDisc(GameObject go, float radius, PhysicsMaterial2D material, Surface surface)
        {
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = radius;
            c.sharedMaterial = material;
            surfaces[c] = surface;
        }

        protected Shape Draw(ShapeKind kind, string name, float x, float y, float w, float h, Color32 color, float angle = 0f)
        {
            var s = new Shape { kind = kind, name = name, pos = new Vector2(x, y), w = w, h = h, angle = angle, color = color };
            shapes.Add(s);
            return s;
        }

        // ---------------------------------------------------------------- fixed parts

        protected void Block(string name, float x0, float x1, float y0, float y1)
        {
            float x = (x0 + x1) / 2f, y = (y0 + y1) / 2f, w = x1 - x0, h = y1 - y0;
            AddBox(NewObject(name, new Vector2(x, y)), new Vector2(w, h), plain, new Surface());
            Draw(ShapeKind.Block, name, x, y, w, h, WallColor);
        }

        Shape Bar(string name, float ax, float ay, float bx, float by, Color32 color, PhysicsMaterial2D material, Surface surface)
        {
            var d = new Vector2(bx - ax, by - ay);
            float x = (ax + bx) / 2f, y = (ay + by) / 2f, angle = Geo.Angle(d);
            AddBox(NewObject(name, new Vector2(x, y), angle), new Vector2(d.magnitude, BarThickness), material, surface);
            return Draw(ShapeKind.Bar, name, x, y, d.magnitude, BarThickness, color, angle);
        }

        /// <summary>A plain slide from a to b.</summary>
        protected void Slide(string name, float ax, float ay, float bx, float by) =>
            Bar(name, ax, ay, bx, by, SlideColor, slippery, new Surface());

        /// <summary>A bar that only guides the sausage, in the color of the walls.</summary>
        protected void Roof(string name, float ax, float ay, float bx, float by) =>
            Bar(name, ax, ay, bx, by, WallColor, slippery, new Surface());

        protected void Grill(string name, float ax, float ay, float bx, float by)
        {
            var s = Bar(name, ax, ay, bx, by, GrillColor, slippery, new Surface { grill = true });
            s.kind = ShapeKind.Grill;
            grillPlace = s.pos;
        }

        /// <summary>A slide with sauce on its upper side.</summary>
        protected void SauceSlide(SauceKind kind, string name, float ax, float ay, float bx, float by, Color32? color = null)
        {
            if (kind == SauceKind.Plain)
            {
                Slide(name, ax, ay, bx, by);
                return;
            }
            var d = new Vector2(bx - ax, by - ay).normalized;
            var downhill = ay > by ? d : -d;
            var normal = new Vector2(-downhill.y, downhill.x);
            if (normal.y < 0f) normal = -normal;
            AddSauce(kind, name, ax, ay, bx, by, color ?? SlideColor, normal, downhill, 0);
        }

        /// <summary>A ceiling bar with cheese under it. dir is the way the catapult throws: 1 = right, -1 = left.</summary>
        protected void CheeseCeiling(string name, float ax, float ay, float bx, float by, int dir)
        {
            var d = new Vector2(bx - ax, by - ay).normalized;
            var under = new Vector2(-d.y, d.x);
            if (under.y > 0f) under = -under;
            AddSauce(SauceKind.CheeseCeiling, name, ax, ay, bx, by, WallColor, under, Vector2.down, dir);
        }

        void AddSauce(SauceKind kind, string name, float ax, float ay, float bx, float by, Color32 color, Vector2 normal,
            Vector2 downhill, int dir)
        {
            var sauce = new Sauce
            {
                kind = kind, middle = new Vector2((ax + bx) / 2f, (ay + by) / 2f), normal = normal, downhill = downhill, dir = dir
            };
            var s = Bar(name, ax, ay, bx, by, color, kind == SauceKind.Tomato ? tomato : slippery, new Surface { sauce = sauce });
            s.sauce = sauce;
            sauces.Add(sauce);
        }

        protected void Post(float x, float y, float radius)
        {
            AddDisc(NewObject("Post", new Vector2(x, y)), radius, plain, new Surface());
            Draw(ShapeKind.Disc, "Post", x, y, radius * 2f, radius * 2f, WallColor);
        }

        protected void AddBumper(float x, float y)
        {
            const float radius = 0.8f;
            var b = new Bumper { pos = new Vector2(x, y) };
            AddDisc(NewObject("Bumper", b.pos), radius, plain, new Surface { bumper = b });
            Draw(ShapeKind.Bumper, "Bumper", x, y, radius * 2f, radius * 2f, BumperColor).bumper = b;
        }

        // ---------------------------------------------------------------- places that something happens in

        void Zone(string name, float x0, float x1, float y0, float y1, Action<Link> entered)
        {
            var go = NewObject(name, new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f));
            var c = go.AddComponent<BoxCollider2D>();
            c.size = new Vector2(x1 - x0, y1 - y0);
            c.isTrigger = true;
            surfaces[c] = new Surface { entered = entered };
        }

        /// <summary>Hot oil. It is a miss, or it eats one link of a chain and the rest jumps to "to".</summary>
        protected void Fryer(float x0, float x1, float y0, float y1, string why, FryOut to)
        {
            Zone("Fryer", x0, x1, y0, y1, l => Fry(l, why, to));
            Draw(ShapeKind.Danger, "Fryer", (x0 + x1) / 2f, (y0 + y1) / 2f, x1 - x0, y1 - y0, DangerColor);
        }

        protected void CheckpointLine(float x0, float x1, float y, int index)
        {
            Zone("Checkpoint " + index, x0, x1, y - 0.12f, y + 0.12f, l => Reach(index));
            Draw(ShapeKind.Check, "Checkpoint " + index, (x0 + x1) / 2f, y, x1 - x0, 0.24f, CheckColor);
        }

        protected void Goal(float x0, float x1, float y0, float y1) => Zone("Goal", x0, x1, y0, y1, l => Sink());

        /// <summary>The outer walls, and a net far below that catches a sausage that got out.</summary>
        protected void OuterWalls(float bottom)
        {
            Bounds = Rect.MinMaxRect(Left - Wall, bottom, Right + Wall, 5f);
            Block("Wall Left", Left - Wall, Left, bottom, 5f);
            Block("Wall Right", Right, Right + Wall, bottom, 5f);
            Block("Ceiling", Left - Wall, Right + Wall, 4.5f, 5f);
            Zone("Out Of Bounds", -40f, 40f, bottom - 14f, bottom - 10f, l => Miss("Out of bounds!"));
        }

        // ---------------------------------------------------------------- parts that move

        T AddMover<T>(T m, string name, float x, float y, float degrees) where T : Mover
        {
            var go = NewObject(name, new Vector2(x, y), degrees);
            m.body = go.AddComponent<Rigidbody2D>();
            m.body.bodyType = RigidbodyType2D.Kinematic;
            m.body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            m.pos = m.prevPos = new Vector2(x, y);
            m.angle = m.prevAngle = degrees;
            movers.Add(m);
            return m;
        }

        TapPart AddPart(TapPart p, string name, Mover mover, float padding, string label, Key[] keys, params TapShape[] tapShapes)
        {
            p.name = name;
            p.mover = mover;
            p.padding = padding;
            p.label = label;
            p.keys = keys;
            p.shapes = tapShapes;
            parts.Add(p);
            return p;
        }

        protected TapPart AddGate(string name, float x, float y, float w, float h, float openX, float openY, float seconds,
            string label, Key key)
        {
            var size = new Vector2(w, h);
            var g = AddMover(new Gate(), name, x, y, 0f);
            g.closed = new Vector2(x, y);
            g.openOffset = new Vector2(openX, openY);
            g.size = size;
            AddBox(g.body.gameObject, size, plain, new Surface());
            gates.Add(g);
            var part = AddPart(new TapPart(), name, g, 0.7f, label, new[] { key }, TapShape.Box(0f, 0f, w, h));
            part.onPress = () => g.closeAt = Time + seconds;
            var s = Draw(ShapeKind.Gate, name, x, y, w, h, TapColor);
            s.mover = g;
            s.part = part;
            return part;
        }

        /// <summary>One tap turns all ramps of a run.</summary>
        protected TapPart AddRamp(string name, float x, float y, float length, params Key[] keys)
        {
            var r = AddMover(new Ramp { angleA = -tune.rampAngle, angleB = tune.rampAngle }, name, x, y, -tune.rampAngle);
            AddBox(r.body.gameObject, new Vector2(length, BarThickness), slippery, new Surface());
            string label = ramps.Count == 0 ? "TURN" : "";
            ramps.Add(r);
            var part = AddPart(new TapPart(), name, r, 0.6f, label, keys, TapShape.Box(0f, 0f, length, BarThickness));
            part.onPress = () => { foreach (var q in ramps) q.atB = !q.atB; };
            var s = Draw(ShapeKind.Ramp, name, x, y, length, BarThickness, TapColor);
            s.mover = r;
            s.part = part;
            return part;
        }

        protected TapPart AddFlipper(string name, float x, float y, bool isLeft)
        {
            const float thick = 0.32f;
            int dir = isLeft ? 1 : -1;
            float length = tune.flipperLength;
            var f = AddMover(new Flipper { rest = -dir * tune.flipperRestDown, up = dir * tune.flipperActiveUp }, name, x, y,
                -dir * tune.flipperRestDown);
            AddBox(f.body.gameObject, new Vector2(length, thick), plain, new Surface(), dir * length / 2f);
            AddDisc(f.body.gameObject, 0.25f, plain, new Surface());
            // Flippers need fast taps, so their tap range is large.
            f.part = AddPart(new TapPart(), name, f, 1.5f, "", isLeft ? new[] { Key.A, Key.LeftArrow } : new[] { Key.D, Key.RightArrow },
                TapShape.Box(dir * length / 2f, 0f, length, thick), TapShape.Disc(0f, 0f, 0.25f));
            var s = Draw(ShapeKind.Flipper, name, x, y, length, thick, TapColor);
            s.mover = f;
            s.part = f.part;
            s.dir = dir;
            return f.part;
        }

        void MakeCheeseParts()
        {
            Catapult = AddPart(new TapPart(), "Catapult", null, 1.2f, "", new[] { Key.F });
            Catapult.onPress = Fling;
        }

        protected TapPart PartNamed(string name)
        {
            foreach (var p in parts)
                if (p.name == name) return p;
            return null;
        }
    }
}
