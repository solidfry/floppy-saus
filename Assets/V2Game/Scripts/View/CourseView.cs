using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Draws a course. The walls and slides are one mesh that is made once. Everything that moves or changes
    /// is drawn again each frame, but only the things on the screen.
    /// </summary>
    public sealed class CourseView
    {
        const float LineWidth = 0.035f;     // half of the dark line around a part, on each side of its edge

        readonly Course course;
        readonly GameObject root;
        readonly Material pictureMaterial;
        readonly SausageView sausage;
        readonly SplashView splashes;
        readonly ShapeBrush back, still, moving, eaten, low, body, high, top;
        readonly List<Vector3> rows = new List<Vector3>(16);
        readonly List<Shape> live = new List<Shape>(64);

        // Per frame.
        float now, blend, viewY, viewHalf;
        bool bigTaps;
        List<TapArea> areas;

        struct Ripple
        {
            public Vector2 at;
            public float time;
            public bool hit;
        }

        readonly Ripple[] ripples = new Ripple[8];
        int nextRipple;

        struct TrailPoint
        {
            public Vector2 at;
            public float time;
            public bool fast;
        }

        readonly TrailPoint[] trail = new TrailPoint[32];
        int trailCount, trailSpawn = -1;

        /// <summary>The part that a finger holds, for the light on its area.</summary>
        public TapPart Pressed;

        public CourseView(Course course, Transform parent, Material material, Sprite bunBack, Sprite bunFront, float unitsPerPixel)
        {
            this.course = course;
            root = new GameObject("View");
            root.transform.SetParent(parent, false);
            pictureMaterial = new Material(material) { name = "Sausage Picture", mainTexture = course.sausage.bodyPicture.texture };

            back = Layer("Back", material, 0);
            still = Layer("Walls and slides", material, 10);
            moving = Layer("Moving parts", material, 20);
            MakeBun("Bun Back", bunBack, 2.75f, 30);
            eaten = Layer("Eaten link", pictureMaterial, 34);
            low = Layer("Behind the sausage", material, 36);
            body = Layer("Sausage", pictureMaterial, 40);
            high = Layer("In front of the sausage", material, 45);
            MakeBun("Bun Front", bunFront, 2.95f, 50);
            top = Layer("Top", material, 55);

            sausage = new SausageView(course, low, body, high);
            splashes = new SplashView(course);
            for (int i = 0; i < ripples.Length; i++) ripples[i].time = -10f;

            still.Soft = unitsPerPixel;
            foreach (var s in course.shapes)
            {
                DrawStill(s);
                if (IsLive(s)) live.Add(s);
            }
            still.Upload();
        }

        ShapeBrush Layer(string name, Material material, int order) => new ShapeBrush(name, root.transform, material, order);

        void MakeBun(string name, Sprite sprite, float width, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            float scale = width / sprite.bounds.size.x;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            go.transform.localPosition = course.Bun + new Vector2(0f, -0.37f + sprite.bounds.size.y * scale / 2f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
        }

        public void Destroy()
        {
            splashes.Dispose();
            foreach (var b in new[] { back, still, moving, eaten, low, body, high, top }) b.Destroy();
            Object.Destroy(pictureMaterial);
            Object.Destroy(root);
        }

        public void AddRipple(Vector2 at, bool hit)
        {
            ripples[nextRipple] = new Ripple { at = at, time = now, hit = hit };
            nextRipple = (nextRipple + 1) % ripples.Length;
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>
        /// extra = the part of a step that has passed since the last one, in seconds. dt = the course time of this frame.
        /// slow = 0 at normal speed, 1 in full slow motion.
        /// </summary>
        public void Draw(float extra, float dt, float slow, Camera cam, List<TapArea> tapAreas, bool big)
        {
            blend = Mathf.Clamp01(extra / Course.Step);
            now = course.Time + extra;
            viewY = cam.transform.position.y;
            viewHalf = cam.orthographicSize;
            areas = tapAreas;
            bigTaps = big;
            float soft = 2f * viewHalf / Mathf.Max(1, cam.pixelHeight);

            back.Soft = moving.Soft = low.Soft = high.Soft = top.Soft = soft;
            back.Clear();
            moving.Clear();
            eaten.Clear();
            low.Clear();
            body.Clear();
            high.Clear();
            top.Clear();

            var b = course.Bounds;
            back.Box(b.center.x, b.center.y, b.width, b.height, 0f, Paint.Back);
            foreach (var s in live)
                if (IsNear(s)) DrawLive(s);

            sausage.DrawEaten(eaten, now);
            DrawBottle();
            DrawStreaks();
            sausage.Draw(blend);
            DrawStrand();
            DrawFlingDots();
            splashes.Draw(top, dt);
            DrawRipples();
            if (slow > 0.02f)
            {
                float far = new Vector2(viewHalf, viewHalf * cam.aspect).magnitude * 2f;
                top.Vignette(new Vector2(Course.Middle, course.Center.y), far * 0.22f, far * 0.62f, far * 1.5f, Paint.WithAlpha(Paint.Night, 0.8f * slow));
            }
            if (big && !(course is FastRun)) DrawAreas(cam);

            back.Upload();
            moving.Upload();
            eaten.Upload();
            low.Upload();
            body.Upload();
            high.Upload();
            top.Upload();
        }

        bool IsNear(Shape s)
        {
            float y = s.mover != null ? s.mover.pos.y : s.pos.y;
            return Mathf.Abs(y - viewY) < viewHalf + Mathf.Max(s.w, s.h) / 2f + 1f;
        }

        /// <summary>With big taps, only the parts that a tap can move now are bright.</summary>
        public bool IsLit(TapPart p)
        {
            if (!bigTaps) return true;
            if (areas == null) return false;
            foreach (var a in areas)
                if (a.part == p || course.MovesWith(a.part, p)) return true;
            return false;
        }

        Color32 PartColor(TapPart p) => now < p.flashUntil ? Paint.White : IsLit(p) ? Paint.Tap : Paint.Dim;

        float GlowAlpha => 0.34f + 0.12f * Mathf.Sin(now * 5f);

        // ---------------------------------------------------------------- walls and slides

        static bool IsLive(Shape s)
        {
            switch (s.kind)
            {
                case ShapeKind.Block:
                case ShapeKind.Check:
                case ShapeKind.Disc:
                    return false;
                case ShapeKind.Bar:
                    return s.sauce != null && (s.sauce.kind == SauceKind.Tomato || s.sauce.kind == SauceKind.Mustard);
                default:
                    return true;
            }
        }

        void DrawStill(Shape s)
        {
            still.Place(s.pos, s.angle);
            switch (s.kind)
            {
                case ShapeKind.Block:
                    still.Box(0f, 0f, s.w + 0.03f, s.h + 0.03f, 0f, s.color);
                    break;
                case ShapeKind.Bar:
                    Outlined(still, 0f, 0f, s.w, s.h, 0.08f, s.color);
                    if (s.sauce != null) DrawSauce(s);
                    break;
                case ShapeKind.Grill:
                    Outlined(still, 0f, 0f, s.w, s.h, 0.05f, s.color);
                    for (float x = -0.8f; x < 0.9f; x += 0.32f) still.Box(x, 0f, 0.08f, 0.3f, 0f, Paint.Night);
                    break;
                case ShapeKind.Disc:
                    Ball(still, Vector2.zero, s.w / 2f, s.color);
                    break;
                case ShapeKind.Bumper:
                    DrawBumper(still, s, s.color);
                    break;
                case ShapeKind.Check:
                    still.Box(0f, 0f, s.w, s.h, 0f, Paint.WithAlpha(s.color, 0.85f));
                    break;
                case ShapeKind.Band:
                    still.ResetPlace();
                    if (!s.track.canChange) DrawBand(still, s.track);
                    break;
            }
            still.ResetPlace();
        }

        static void Outlined(ShapeBrush b, float x, float y, float w, float h, float round, Color32 color)
        {
            b.Box(x, y, w, h, round, Paint.Night, LineWidth);
            b.Box(x, y, w, h, round, color, -LineWidth);
        }

        static void Ball(ShapeBrush b, Vector2 at, float r, Color32 color)
        {
            b.Disc(at, r + LineWidth, Paint.Night);
            b.Disc(at, r - LineWidth, color);
        }

        static void DrawBumper(ShapeBrush b, Shape s, Color32 color)
        {
            Ball(b, Vector2.zero, s.w / 2f, color);
            b.Circle(Vector2.zero, s.w * 0.31f, 0.14f, new Color32(255, 255, 255, 176));
        }

        static void DrawBand(ShapeBrush b, Track t)
        {
            float width = t.boost ? 0.42f : 0.3f;
            b.Band(t.points, t.normals, width, Paint.Night, 0.07f);
            b.Band(t.points, t.normals, width, t.boost ? Paint.Tomato : Paint.Slide);
        }

        // The sauce that does not move. Its coated side is up in the space of the shape.
        void DrawSauce(Shape s)
        {
            float up = Mathf.Sign(Vector2.Dot(s.sauce.normal, Geo.Rotate(Vector2.up, s.angle)));
            still.Place(s.pos, s.angle, up);
            if (s.sauce.kind == SauceKind.Tomato) DrawTomato(s.w);
            else if (s.sauce.kind != SauceKind.Mustard) DrawCheese(s.w, s.sauce.kind == SauceKind.Cheese);
        }

        // A red layer with drips on the lower side.
        void DrawTomato(float width)
        {
            float half = width / 2f;
            int n = Mathf.RoundToInt(width / 0.55f);
            float step = width / n;
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? 0.07f : 0f;
                var color = pass == 0 ? Paint.Night : Paint.Tomato;
                still.Box(0f, 0.14f, width, 0.32f, 0.12f, color, grow);
                for (int i = 0; i < n; i++)
                {
                    float x = half - (i + 0.36f) * step, d = 0.12f + 0.34f * Mathf.Abs(Mathf.Sin(i * 2.3f + 0.6f));
                    float h = 0.2f + d * 0.75f + 0.1f;
                    still.Box(x, 0.2f - h / 2f, step * 0.62f, h, step * 0.3f, color, grow);
                }
            }
        }

        // A thick orange layer with round holes, and soft drips on the coated side.
        void DrawCheese(float width, bool onSlide)
        {
            float half = width / 2f, up = onSlide ? 0.36f : 0.42f;
            int n = Mathf.RoundToInt(width / 0.6f);
            float step = width / n;
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? 0.07f : 0f;
                var color = pass == 0 ? Paint.Night : Paint.Cheese;
                float bottom = onSlide ? -0.1f : 0f, layer = up - 0.04f - bottom;
                still.Box(0f, bottom + layer / 2f, width, layer, 0.05f, color, grow);
                for (int i = 0; i < n; i++)
                {
                    float d = onSlide ? 0.05f : 0.15f + 0.42f * Mathf.Abs(Mathf.Sin(i * 1.9f + 0.8f));
                    float h = 0.2f + d;
                    still.Box(-half + (i + 0.4f) * step, up - 0.2f + h / 2f, step * 0.72f, h, step * 0.33f, color, grow);
                }
            }
            for (int i = 0; i < n; i++)
                still.Disc(new Vector2(-half + (i + 0.45f) * step, 0.17f), i % 2 == 0 ? 0.11f : 0.07f, Paint.CheeseHole, 12);
        }

        // ---------------------------------------------------------------- parts that move or change

        void DrawLive(Shape s)
        {
            switch (s.kind)
            {
                case ShapeKind.Gate:
                    // Gates are behind the walls, so they slide into them.
                    PlaceAt(back, s.mover);
                    if (IsGlowing(s.part)) Glow(back, 0f, s.w, s.h);
                    Outlined(back, 0f, 0f, s.w, s.h, 0.1f, PartColor(s.part));
                    back.ResetPlace();
                    break;
                case ShapeKind.Ramp:
                    PlaceAt(moving, s.mover);
                    if (IsGlowing(s.part)) Glow(moving, 0f, s.w, s.h);
                    Outlined(moving, 0f, 0f, s.w, s.h, 0.08f, PartColor(s.part));
                    Ball(moving, Vector2.zero, 0.175f, Paint.Wall);
                    break;
                case ShapeKind.Flipper:
                    PlaceAt(moving, s.mover);
                    float x = s.dir * s.w / 2f;
                    if (IsGlowing(s.part)) Glow(moving, x, s.w, s.h);
                    var color = PartColor(s.part);
                    Outlined(moving, x, 0f, s.w, s.h, 0.08f, color);
                    Ball(moving, Vector2.zero, 0.25f, color);
                    moving.Disc(Vector2.zero, 0.1f, Paint.Night);
                    break;
                case ShapeKind.Bumper:
                    if (now >= s.bumper.flashUntil) break;
                    moving.Place(s.pos, 0f);
                    DrawBumper(moving, s, Paint.White);
                    break;
                case ShapeKind.Grill:
                    if (course.GrillHeat <= 0f) break;
                    moving.Place(s.pos, s.angle);
                    moving.Box(0f, 0f, s.w, s.h, 0.05f, Paint.WithAlpha(Paint.White, course.GrillHeat * 0.85f));
                    break;
                case ShapeKind.Danger:
                    DrawOil(s);
                    break;
                case ShapeKind.Bar:
                    if (s.sauce.kind == SauceKind.Tomato) DrawTomatoArrows(s);
                    else DrawMustard(s);
                    break;
                case ShapeKind.Band:
                    DrawLiveBand(s.track);
                    break;
                case ShapeKind.Rail:
                    DrawRail((Rail)s.part);
                    break;
            }
            moving.ResetPlace();
        }

        void PlaceAt(ShapeBrush b, Mover m) =>
            b.Place(Vector2.Lerp(m.prevPos, m.pos, blend), Mathf.Lerp(m.prevAngle, m.angle, blend));

        bool IsGlowing(TapPart p) => bigTaps && IsLit(p);

        void Glow(ShapeBrush b, float x, float w, float h) =>
            b.Box(x, 0f, w, h, 0.1f, Paint.WithAlpha(Paint.Tap, GlowAlpha), 0.22f);

        // Hot oil with a small wave.
        void DrawOil(Shape s)
        {
            float half = s.w / 2f, last = -half, lastTop = Wave(-half);
            moving.Place(s.pos, 0f);
            for (float x = -half + 0.25f; x < half + 0.24f; x += 0.25f)
            {
                float to = Mathf.Min(x, half), topY = Wave(to), h = s.h / 2f;
                moving.Quad(new Vector2(last, -h), new Vector2(to, -h), new Vector2(to, h + topY), new Vector2(last, h + lastTop), s.color);
                last = to;
                lastTop = topY;
            }
        }

        float Wave(float x) => -0.12f + Mathf.Sin(x * 4f + now * 3f) * 0.1f;

        // White arrows that run downhill.
        void DrawTomatoArrows(Shape s)
        {
            const float gap = 0.95f;
            float along = Vector2.Dot(s.sauce.downhill, Geo.Direction(s.angle)) > 0f ? 1f : -1f;
            float up = Mathf.Sign(Vector2.Dot(s.sauce.normal, Geo.Rotate(Vector2.up, s.angle)));
            float half = s.w / 2f, shift = Mathf.Repeat(now * 0.7f, gap);
            moving.Place(s.pos, s.angle, up);
            for (float x = -half + 0.2f + shift; x < half - 0.3f; x += gap)
            {
                float c = x * along;
                var tip = new Vector2(c + 0.1f * along, 0.12f);
                moving.Line(tip + new Vector2(-0.2f * along, 0.17f), tip, 0.1f, Paint.White);
                moving.Line(tip + new Vector2(-0.2f * along, -0.17f), tip, 0.1f, Paint.White);
            }
        }

        // A fat zigzag that jumps when it throws the sausage off.
        void DrawMustard(Shape s)
        {
            float age = now - s.sauce.usedAt, up = Mathf.Sign(Vector2.Dot(s.sauce.normal, Geo.Rotate(Vector2.up, s.angle)));
            float high = 0.24f * (age < 0.3f ? 1f + 1.3f * Mathf.Cos(age * 40f) * (1f - age / 0.3f) : 1f);
            int n = Mathf.RoundToInt(s.w / 0.36f);
            moving.Place(s.pos, s.angle, up);
            for (int pass = 0; pass < 2; pass++)
            {
                var last = Vector2.zero;
                for (int i = 0; i <= n; i++)
                {
                    var p = new Vector2(-s.w / 2f + 0.14f + (s.w - 0.28f) * i / n, 0.2f + (i % 2 == 1 ? high : -0.2f));
                    if (i > 0) moving.Line(last, p, pass == 0 ? 0.32f : 0.19f, pass == 0 ? Paint.Night : age < 0.12f ? Paint.White : Paint.Mustard);
                    last = p;
                }
            }
        }

        // ---------------------------------------------------------------- run 3

        void DrawLiveBand(Track t)
        {
            // One quarter of a loop is not solid until the sausage went over the top. It is see-through then.
            if (t.canChange)
            {
                moving.Alpha = t.on ? 1f : 0.3f;
                DrawBand(moving, t);
            }
            if (t.boost) DrawBoostArrows(t, Paint.BoostArrow);
            moving.Alpha = 1f;
        }

        // Double arrows that run along a boost strip.
        void DrawBoostArrows(Track t, Color32 color)
        {
            const float gap = 1.7f, size = 0.17f;
            float speed = now - t.usedAt < 0.25f ? 9f : 5f;
            t.flow = Mathf.Repeat(t.flow + speed * Mathf.Clamp(now - t.flowAt, 0f, 0.05f), gap);
            t.flowAt = now;
            float start = 0f;       // the length before the piece "k"
            int k = 0;
            for (float d = t.flow + 0.2f; d < t.length; d += gap)
                for (int twice = 0; twice < 2; twice++)
                {
                    float at = d + twice * 0.36f;
                    if (at > t.length - 0.2f) break;
                    while (k < t.segments.Length - 1 && at > start + t.segments[k].length) start += t.segments[k++].length;
                    var s = t.segments[k];
                    Vector2 c = s.from + s.along * (at - start) - s.normal * 0.21f, tip = c + s.along * (size * 0.7f);
                    moving.Line(tip - s.along * (size * 1.4f) + s.normal * size, tip, 0.12f, color);
                    moving.Line(tip - s.along * (size * 1.4f) - s.normal * size, tip, 0.12f, color);
                }
        }

        void DrawRail(Rail r)
        {
            const float width = 0.36f;
            float u = Mathf.Clamp01((now - r.changedAt) / 0.09f), k = r.open ? u : 1f - u;
            Track a = r.a, b = r.b;
            if (IsGlowing(r))
                moving.Band(a.points, a.normals, width, Paint.WithAlpha(Paint.Tap, GlowAlpha), 0.27f, b.points, b.normals, k);
            moving.Band(a.points, a.normals, width, Paint.Night, 0.07f, b.points, b.normals, k);
            moving.Band(a.points, a.normals, width, PartColor(r), 0f, b.points, b.normals, k);
            if (a.boost && (k <= 0f || k >= 1f)) DrawBoostArrows(k > 0.5f ? b : a, Paint.Night);
            if (r.hinge >= 0) Ball(moving, a.points[r.hinge] - a.normals[r.hinge] * 0.18f, 0.24f, Paint.Wall);
        }

        // White lines behind the sausage when it is fast.
        void DrawStreaks()
        {
            if (!(course is FastRun)) return;
            const float keep = 0.24f;
            if (trailSpawn != course.SpawnCount)
            {
                trailSpawn = course.SpawnCount;
                trailCount = 0;
            }
            int drop = trailCount == trail.Length ? 1 : 0;
            while (drop < trailCount && now - trail[drop].time > keep) drop++;
            trailCount -= drop;
            for (int i = 0; i < trailCount; i++) trail[i] = trail[i + drop];
            if (trailCount == 0 || now > trail[trailCount - 1].time)
                trail[trailCount++] = new TrailPoint { at = course.Center, time = now, fast = course.MeanVelocity.magnitude > 11f };

            for (int side = -1; side <= 1; side++)
            {
                var color = Paint.WithAlpha(Paint.White, side == 0 ? 0.2f : 0.35f);
                for (int i = 1; i < trailCount; i++)
                {
                    TrailPoint a = trail[i - 1], b = trail[i];
                    var d = b.at - a.at;
                    if (!b.fast || d.sqrMagnitude < 1e-4f) continue;
                    var across = new Vector2(-d.y, d.x).normalized * (side * 0.24f);
                    low.Line(a.at + across, b.at + across, 0.07f, color, false);
                }
            }
        }

        // ---------------------------------------------------------------- cheese and catapult

        // The strand from the ceiling to the sausage. It gets thinner as it stretches.
        void DrawStrand()
        {
            var link = course.HangingLink;
            if (link == null) return;
            var p = Vector2.Lerp(link.prevPos, link.pos, blend);
            float from = course.HeldFrom.y, length = Mathf.Max(0.05f, from - p.y);
            float part = Mathf.Min(1f, length / course.tune.cheeseStretch), topY = from + 0.35f;
            float wide = 0.62f - 0.12f * part, thin = Mathf.Max(0.06f, 0.4f - 0.36f * part);
            rows.Clear();
            const int n = 10;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, y = Mathf.Lerp(topY, p.y, t);
                float half = Mathf.Max(thin, Mathf.Max(Mathf.Lerp(wide, 0f, t * 2.5f), Mathf.Lerp(0.36f, 0f, (1f - t) * 3f)));
                rows.Add(new Vector3(p.x - half, p.x + half, y));
            }
            high.Column(rows, Paint.Night, 0.07f);
            high.Disc(p, 0.43f, Paint.Night);
            high.Column(rows, Paint.Cheese, 0f);
            high.Disc(p, 0.36f, Paint.Cheese);
        }

        // White dots show where a tap throws the sausage at this moment.
        void DrawFlingDots()
        {
            if (!course.CanFling) return;
            var path = course.FlingPath();
            int end = path.Count - 1;
            for (int i = 2; i < end; i++)
            {
                float r = (i + Mathf.FloorToInt(now * 14f)) % 4 == 0 ? 0.17f : 0.1f;
                high.Disc(path[i], r + 0.03f, Paint.Night, 12);
                high.Disc(path[i], r, Paint.White, 12);
            }
            Vector2 a = path[Mathf.Max(0, end - 1)], b = path[end];
            high.Place(b, Geo.Angle(b - a));
            for (int pass = 0; pass < 2; pass++)
            {
                float width = pass == 0 ? 0.32f : 0.2f;
                var color = pass == 0 ? Paint.Night : Paint.White;
                high.Line(new Vector2(-0.4f, 0.27f), Vector2.zero, width, color);
                high.Line(new Vector2(-0.4f, -0.27f), Vector2.zero, width, color);
            }
            high.ResetPlace();
        }

        // ---------------------------------------------------------------- the sauce bottle

        static readonly Color32 BottleRed = new Color32(0xEE, 0x3B, 0x24, 255);
        static readonly Color32 BottleShade = new Color32(0xB3, 0x18, 0x0F, 255);
        static readonly Color32 BottleLabel = new Color32(0xFF, 0xF6, 0xE2, 255);

        void DrawBottle()
        {
            float gone = course.SauceTaken ? now - course.SauceTakenAt : -1f;
            if (gone > 0.22f || Mathf.Abs(course.SauceBottle.y - viewY) > viewHalf + 2f) return;
            float grow = gone >= 0f ? 1f + gone * 3f : 1f;
            low.Alpha = gone >= 0f ? Mathf.Max(0f, 1f - gone / 0.22f) : 1f;
            var at = course.SauceBottle + new Vector2(0f, Mathf.Sin(now * 2.6f) * 0.1f);
            // A soft white ring, so that it does not look like a part to tap.
            low.Disc(at, 0.92f * grow, new Color32(255, 255, 255, 26));
            low.Circle(at, 0.92f * grow, 0.05f, new Color32(255, 255, 255, 140), 14, 0.6f, now * 0.5f);

            low.Place(at, -11.5f + Mathf.Sin(now * 2.6f + 1f) * 4f, 1f, grow);
            low.Box(0f, -0.19f, 0.62f, 0.86f, 0.13f, Paint.Night, 0.085f);
            low.Box(0f, 0.34f, 0.44f, 0.24f, 0.06f, Paint.Night, 0.085f);
            low.Box(0f, 0.55f, 0.1f, 0.34f, 0.03f, Paint.Night, 0.085f);
            low.Box(0f, -0.19f, 0.62f, 0.86f, 0.13f, BottleRed);
            low.Box(0.235f, -0.19f, 0.15f, 0.7f, 0.06f, BottleShade);
            low.Box(0f, 0.34f, 0.44f, 0.2f, 0.05f, BottleLabel);
            low.Box(0f, 0.55f, 0.1f, 0.34f, 0.03f, BottleLabel);
            low.Box(0f, -0.21f, 0.62f, 0.42f, 0f, BottleLabel);
            low.Star(new Vector2(0f, -0.215f), 0.165f, 0.08f, BottleRed);
            low.ResetPlace();
            low.Alpha = 1f;
        }

        // ---------------------------------------------------------------- taps

        void DrawRipples()
        {
            foreach (var r in ripples)
            {
                float t = (now - r.time) / 0.35f;
                if (t < 0f || t >= 1f) continue;
                top.Circle(r.at, 0.4f + t * 1.2f, 0.14f, Paint.WithAlpha(r.hit ? Paint.Tap : Paint.White, (1f - t) * (r.hit ? 1f : 0.5f)));
            }
        }

        // Thin dashed lines between the tap areas. The area that you press lights up.
        void DrawAreas(Camera cam)
        {
            float halfWidth = viewHalf * cam.aspect, x = cam.transform.position.x;
            var screen = Rect.MinMaxRect(x - halfWidth, viewY - viewHalf, x + halfWidth, viewY + viewHalf);
            var line = Paint.WithAlpha(Paint.Tap, 0.42f);
            for (int i = 0; i < areas.Count; i++)
            {
                var a = areas[i];
                float x0 = Mathf.Max(a.rect.xMin, screen.xMin), x1 = Mathf.Min(a.rect.xMax, screen.xMax);
                float y0 = Mathf.Max(a.rect.yMin, screen.yMin), y1 = Mathf.Min(a.rect.yMax, screen.yMax);
                if (x1 <= x0 || y1 <= y0) continue;
                if (now < a.part.flashUntil || (Pressed != null && (Pressed == a.part || course.MovesWith(Pressed, a.part))))
                    LightArea(i, x0, x1, y0, y1);
                if (x1 < screen.xMax - 0.01f) Dashes(new Vector2(x1, y0), new Vector2(x1, y1), line);
                if (y0 > screen.yMin + 0.01f) Dashes(new Vector2(x0, y0), new Vector2(x1, y0), line);
                if (!a.allLines) continue;
                if (x0 > screen.xMin + 0.01f) Dashes(new Vector2(x0, y0), new Vector2(x0, y1), line);
                if (y1 < screen.yMax - 0.01f) Dashes(new Vector2(x0, y1), new Vector2(x1, y1), line);
            }
        }

        // The first area on the list is on top of the others, so a later one leaves its part dark (one corner at most).
        void LightArea(int index, float x0, float x1, float y0, float y1)
        {
            var light = Paint.WithAlpha(Paint.Tap, 0.13f);
            for (int i = 0; i < index; i++)
            {
                var b = areas[i].rect;
                if (b.xMin >= x1 || b.xMax <= x0 || b.yMin >= y1 || b.yMax <= y0) continue;
                // Beside the other area, then what is left above and below it.
                if (b.xMin > x0) Fill(x0, b.xMin, y0, y1, light);
                if (b.xMax < x1) Fill(b.xMax, x1, y0, y1, light);
                float left = Mathf.Max(x0, b.xMin), right = Mathf.Min(x1, b.xMax);
                if (b.yMin > y0) Fill(left, right, y0, b.yMin, light);
                if (b.yMax < y1) Fill(left, right, b.yMax, y1, light);
                return;
            }
            Fill(x0, x1, y0, y1, light);
        }

        void Fill(float x0, float x1, float y0, float y1, Color32 color) =>
            top.Quad(new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), color);

        void Dashes(Vector2 a, Vector2 b, Color32 color)
        {
            float length = Vector2.Distance(a, b), step = viewHalf / 25f;
            var d = (b - a) / length;
            for (float at = 0f; at < length; at += step * 2f)
                top.Line(a + d * at, a + d * Mathf.Min(length, at + step), viewHalf * 0.005f, color, false);
        }
    }
}
