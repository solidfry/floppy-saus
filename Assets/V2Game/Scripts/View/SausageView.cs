using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Draws the sausage. The long sausage is one picture that bends along a smooth line through its seven circles.
    /// A chain is one picture for each link, with skin between them.
    /// The top of the picture is on the right side of the travel from head to tail, as on the phone page.
    /// </summary>
    public sealed class SausageView
    {
        // From each circle to the next one, on a straight sausage.
        static readonly float[] Gaps = { 0.166f, 0.182f, 0.24f, 0.211f, 0.21f, 0.206f };
        const float StraightLength = 1.215f;
        const float HeadTip = 0.445f, TailTip = 0.44f;      // from the last circles to the ends of the picture
        const float HalfHeight = 0.32f;
        const float SharpestBend = 40f;
        const int StepsPerPart = 6;

        static readonly Color32 Skin = new Color32(0xD9, 0x40, 0x2C, 255);
        static readonly Color32 SkinTwist = new Color32(0x7A, 0x10, 0x20, 255);

        readonly Course course;
        readonly ShapeBrush under, picture, over;
        readonly Rect uv;
        readonly float aspect;
        readonly Vector2[] pos = new Vector2[16];
        readonly float[] angle = new float[16];
        readonly Vector2[] line = new Vector2[9];
        readonly Vector2[] curve = new Vector2[8 * StepsPerPart + 1];

        /// <summary>under and over are layers for plain shapes. picture is a layer with the texture of the sausage.</summary>
        public SausageView(Course course, ShapeBrush under, ShapeBrush picture, ShapeBrush over)
        {
            this.course = course;
            this.under = under;
            this.picture = picture;
            this.over = over;
            var s = course.sausage.bodyPicture;
            uv = Paint.Uv(s);
            aspect = s.rect.width / s.rect.height;
        }

        /// <summary>blend: 0 = the place one step ago, 1 = the place now.</summary>
        public void Draw(float blend)
        {
            int n = course.links.Count;
            for (int i = 0; i < n; i++)
            {
                var l = course.links[i];
                pos[i] = Vector2.Lerp(l.prevPos, l.pos, blend);
                angle[i] = Mathf.Lerp(l.prevAngle, l.angle, blend);
            }
            if (course.sausage.IsChain) DrawChain(n);
            else DrawLong(n);
        }

        void DrawLong(int n)
        {
            // In a hard hit the circles press together for a moment, and the picture would fold over itself.
            // So it is drawn with even lengths, and with no sharp joint, around the same middle.
            float along = 0f;
            for (int i = 1; i < n; i++) along += Vector2.Dot(pos[i] - pos[i - 1], Geo.Direction(angle[i]));
            float squash = Mathf.Clamp(along / StraightLength, 0.75f, 1f);

            Vector2 middle = Vector2.zero, newMiddle = Vector2.zero, at = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                middle += pos[i] / n;
                if (i > 1) angle[i] = angle[i - 1] + Mathf.Clamp(angle[i] - angle[i - 1], -SharpestBend, SharpestBend);
                if (i > 0) at += Geo.Direction(angle[i]) * (Gaps[i - 1] * squash);
                pos[i] = at;
                newMiddle += at / n;
            }
            angle[0] = angle[1];
            for (int i = 0; i < n; i++) pos[i] += middle - newMiddle;

            line[0] = pos[0] - Geo.Direction(angle[0]) * HeadTip;
            for (int i = 0; i < n; i++) line[i + 1] = pos[i];
            line[n + 1] = pos[n - 1] + Geo.Direction(angle[n - 1]) * TailTip;

            // A smooth curve through the points.
            int last = n + 1, count = last * StepsPerPart + 1;
            float length = 0f;
            for (int i = 0; i < count; i++)
            {
                int k = Mathf.Min(i / StepsPerPart, last - 1);
                float t = (float)(i - k * StepsPerPart) / StepsPerPart;
                curve[i] = Smooth(line[Mathf.Max(0, k - 1)], line[k], line[k + 1], line[Mathf.Min(last, k + 2)], t);
                if (i > 0) length += Vector2.Distance(curve[i], curve[i - 1]);
            }

            float done = 0f;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) done += Vector2.Distance(curve[i], curve[i - 1]);
                var d = (curve[Mathf.Min(count - 1, i + 1)] - curve[Mathf.Max(0, i - 1)]).normalized;
                var up = new Vector2(-d.y, d.x) * HalfHeight;
                picture.Slice(curve[i] + up, curve[i] - up, done / length, uv, i > 0);
            }
        }

        static Vector2 Smooth(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        void DrawChain(int n)
        {
            const float height = 0.48f, half = Course.ChainPitch / 2f;
            const float edge = 0.21f;       // the part of the picture at each end that the skin covers
            float width = height * aspect;

            // The skin between two links is one short band, so it stays closed when the chain bends.
            for (int i = 1; i < n; i++) DrawSkin(under, i, 0.27f, Paint.Night, 0.14f, half);
            for (int i = 0; i < n; i++)
            {
                float a = i > 0 ? edge : 0f, b = i < n - 1 ? 1f - edge : 1f;
                Vector2 x = Geo.Direction(angle[i]) * width, y = Geo.Rotate(Vector2.up, angle[i]) * (height / 2f);
                Vector2 left = pos[i] + x * (a - 0.5f), right = pos[i] + x * (b - 0.5f);
                picture.Picture(left + y, right + y, right - y, left - y,
                    new Rect(uv.x + uv.width * a, uv.y, uv.width * (b - a), uv.height), Paint.White);
            }
            for (int i = 1; i < n; i++)
            {
                DrawSkin(over, i, 0.11f, Skin, 0.225f, half);
                // Two dark lines where the skin is twisted.
                var along = (Geo.Direction(angle[i - 1]) + Geo.Direction(angle[i])).normalized;
                var across = new Vector2(-along.y, along.x) * 0.045f;
                var c = Knot(i, half);
                over.Line(c - along * 0.03f - across, c - along * 0.03f + across, 0.022f, SkinTwist, false);
                over.Line(c + along * 0.03f - across, c + along * 0.03f + across, 0.022f, SkinTwist, false);
            }
        }

        Vector2 Knot(int i, float half) =>
            (pos[i - 1] + Geo.Direction(angle[i - 1]) * half + pos[i] - Geo.Direction(angle[i]) * half) / 2f;

        void DrawSkin(ShapeBrush brush, int i, float width, Color32 color, float from, float half)
        {
            Vector2 a = pos[i - 1] + Geo.Direction(angle[i - 1]) * from, b = pos[i] - Geo.Direction(angle[i]) * from, c = Knot(i, half);
            var last = a;
            const int steps = 5;
            for (int k = 1; k <= steps; k++)
            {
                float t = (float)k / steps;
                var p = Vector2.Lerp(Vector2.Lerp(a, c, t), Vector2.Lerp(c, b, t), t);
                brush.Line(last, p, width, color, false);
                brush.Disc(p, width / 2f, color, 10);
                last = p;
            }
        }

        /// <summary>The link that a fryer eats: it gets brown, shrinks and sinks. layer has the texture of the link.</summary>
        public void DrawEaten(ShapeBrush layer, float now)
        {
            var e = course.Eaten;
            if (!e.any) return;
            float t = (now - e.at) / 0.8f;
            if (t < 0f || t >= 1f) return;
            const float h = 0.24f;
            float w = h * aspect;
            layer.Place(e.pos + new Vector2(0f, -t * 0.5f + Mathf.Sin(t * 22f) * 0.07f * (1f - t)), e.angle + t * 70f, 1f, 1f - t * 0.55f);
            var color = Color32.Lerp(Paint.White, new Color32(0x6E, 0x38, 0x1A, 255), t * 1.6f);
            color.a = (byte)(255f * Mathf.Min(1f, (1f - t) * 2.5f));
            layer.Picture(new Vector2(-w, h), new Vector2(w, h), new Vector2(w, -h), new Vector2(-w, -h), uv, color);
            layer.ResetPlace();
        }
    }
}
