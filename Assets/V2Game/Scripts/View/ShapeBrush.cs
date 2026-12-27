using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Draws flat shapes into one mesh, with soft edges. A layer that moves is drawn again every frame:
    /// Clear, some shapes, Upload. The lists are used again, so this makes no garbage.
    /// Later shapes are on top of earlier ones.
    /// </summary>
    public sealed class ShapeBrush
    {
        readonly List<Vector3> vertices = new List<Vector3>(1024);
        readonly List<Color32> colors = new List<Color32>(1024);
        readonly List<Vector2> uvs = new List<Vector2>(1024);
        readonly List<int> triangles = new List<int>(4096);
        readonly List<Vector2> ring = new List<Vector2>(64);
        readonly Mesh mesh;

        /// <summary>Width of the soft edge, about one pixel in world units.</summary>
        public float Soft = 0.02f;
        /// <summary>All colors get this alpha.</summary>
        public float Alpha = 1f;

        // Where the next shapes go.
        Vector2 origin;
        float cos = 1f, sin, flip = 1f, size = 1f;

        public ShapeBrush(string name, Transform parent, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
        }

        public void Destroy() => Object.Destroy(mesh);

        public void Clear()
        {
            vertices.Clear();
            colors.Clear();
            uvs.Clear();
            triangles.Clear();
            Alpha = 1f;
            ResetPlace();
        }

        public void Upload()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0, false);
            // The layers cover the whole course, so they are always in view.
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
        }

        // ---------------------------------------------------------------- place

        /// <summary>The next shapes are in the space of a thing at this place. mirrorY = -1 turns up into down.</summary>
        public void Place(Vector2 at, float degrees, float mirrorY = 1f, float scale = 1f)
        {
            origin = at;
            cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            flip = mirrorY;
            size = scale;
        }

        public void ResetPlace() => Place(Vector2.zero, 0f);

        int Add(Vector2 p, Color32 color, float alpha = 1f)
        {
            float x = p.x * size, y = p.y * size * flip;
            vertices.Add(new Vector3(origin.x + x * cos - y * sin, origin.y + x * sin + y * cos, 0f));
            color.a = (byte)(color.a * Alpha * alpha);
            colors.Add(color);
            uvs.Add(Vector2.zero);
            return vertices.Count - 1;
        }

        void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        void Quad(int a, int b, int c, int d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        /// <summary>Four corners in one color, with hard edges.</summary>
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color) =>
            Quad(Add(a, color), Add(b, color), Add(c, color), Add(d, color));

        // ---------------------------------------------------------------- shapes

        // Fills the points in "ring" (a convex shape, or one that is round enough), and adds a soft edge.
        void FillRing(Vector2 center, Color32 color)
        {
            int n = ring.Count, first = vertices.Count;
            Add(center, color);
            for (int i = 0; i < n; i++)
            {
                Vector2 before = ring[(i + n - 1) % n], p = ring[i], after = ring[(i + 1) % n];
                var d = (after - before).normalized;
                var away = new Vector2(d.y, -d.x);
                if (Vector2.Dot(away, p - center) < 0f) away = -away;
                Add(p, color);
                Add(p + away * Soft, color, 0f);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + 1 + i * 2, b = first + 1 + (i + 1) % n * 2;
                Triangle(first, a, b);
                Quad(a, a + 1, b + 1, b);
            }
        }

        /// <summary>A box with round corners. grow makes it larger on each side, for a dark line behind it.</summary>
        public void Box(float x, float y, float w, float h, float round, Color32 color, float grow = 0f)
        {
            w = w / 2f + grow;
            h = h / 2f + grow;
            round = Mathf.Min(Mathf.Max(0f, round + grow), Mathf.Min(w, h));
            ring.Clear();
            int steps = round > 0.02f ? 4 : 0;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner == 0 || corner == 3 ? x + w - round : x - w + round;
                float cy = corner < 2 ? y + h - round : y - h + round;
                for (int i = 0; i <= steps; i++)
                {
                    float a = (corner + (steps == 0 ? 0.5f : (float)i / steps)) * Mathf.PI / 2f;
                    float r = steps == 0 ? round * 1.4142f : round;
                    ring.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r));
                }
            }
            FillRing(new Vector2(x, y), color);
        }

        public void Disc(Vector2 at, float r, Color32 color, int sides = 0)
        {
            if (sides == 0) sides = Mathf.Clamp(Mathf.CeilToInt(r * 40f), 8, 40);
            Ellipse(at, r, r, color, sides);
        }

        public void Ellipse(Vector2 at, float rx, float ry, Color32 color, int sides = 20)
        {
            ring.Clear();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                ring.Add(new Vector2(at.x + Mathf.Cos(a) * rx, at.y + Mathf.Sin(a) * ry));
            }
            FillRing(at, color);
        }

        /// <summary>A star with five points.</summary>
        public void Star(Vector2 at, float outer, float inner, Color32 color)
        {
            ring.Clear();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? outer : inner;
                ring.Add(new Vector2(at.x + Mathf.Cos(a) * r, at.y + Mathf.Sin(a) * r));
            }
            FillRing(at, color);
        }

        /// <summary>A circle line. part: how much of each dash is drawn (1 = no gaps).</summary>
        public void Circle(Vector2 at, float r, float width, Color32 color, int dashes = 0, float part = 1f, float turn = 0f)
        {
            int n = dashes > 0 ? dashes : 40;
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * Mathf.PI * 2f / n, b = a + Mathf.PI * 2f / n * part;
                Line(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, at + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r, width, color, false);
            }
        }

        /// <summary>A straight line. round = round ends.</summary>
        public void Line(Vector2 a, Vector2 b, float width, Color32 color, bool round = true)
        {
            float half = width / 2f;
            var d = b - a;
            if (d.sqrMagnitude > 1e-8f)
            {
                var side = new Vector2(-d.y, d.x).normalized;
                int i = Edge(a, side, half, color), j = Edge(b, side, half, color);
                Join(i, j);
            }
            if (!round) return;
            Disc(a, half, color, 10);
            Disc(b, half, color, 10);
        }

        // Four points across a line: soft, solid, solid, soft.
        int Edge(Vector2 p, Vector2 side, float half, Color32 color)
        {
            int i = Add(p + side * (half + Soft), color, 0f);
            Add(p + side * half, color);
            Add(p - side * half, color);
            Add(p - side * (half + Soft), color, 0f);
            return i;
        }

        void Join(int i, int j)
        {
            for (int k = 0; k < 3; k++) Quad(i + k, i + k + 1, j + k + 1, j + k);
        }

        /// <summary>
        /// A smooth band. The points are on one edge, and the band goes "width" away from them, against the normals.
        /// blend mixes the points with a second band (for a rail that bends from one place to the other).
        /// </summary>
        public void Band(Vector2[] points, Vector2[] normals, float width, Color32 color, float grow = 0f,
            Vector2[] otherPoints = null, Vector2[] otherNormals = null, float blend = 0f)
        {
            int n = points.Length, last = -1;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = At(points, otherPoints, blend, i), normal = At(normals, otherNormals, blend, i).normalized;
                if (grow > 0f && (i == 0 || i == n - 1))
                {
                    var next = At(points, otherPoints, blend, i == 0 ? 1 : n - 2);
                    p += (p - next).normalized * grow;
                }
                int e = Edge(p - normal * (width / 2f), normal, width / 2f + grow, color);
                if (last >= 0) Join(last, e);
                last = e;
            }
        }

        static Vector2 At(Vector2[] a, Vector2[] b, float blend, int i) => b == null ? a[i] : Vector2.Lerp(a[i], b[i], blend);

        /// <summary>The space between two lines with the same number of points: left x and right x at each height.</summary>
        public void Column(List<Vector3> rows, Color32 color, float grow)
        {
            int last = -1;
            foreach (var r in rows)
            {
                var middle = new Vector2((r.x + r.y) / 2f, r.z);
                int e = Edge(middle, Vector2.right, (r.y - r.x) / 2f + grow, color);
                if (last >= 0) Join(last, e);
                last = e;
            }
        }

        /// <summary>A dark edge around the screen: clear inside r0, and this color outside r1.</summary>
        public void Vignette(Vector2 at, float r0, float r1, float far, Color32 color)
        {
            const int sides = 40;
            int first = vertices.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Add(at + d * r0, color, 0f);
                Add(at + d * r1, color);
                Add(at + d * far, color);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i * 3, b = first + (i + 1) % sides * 3;
                Quad(a, a + 1, b + 1, b);
                Quad(a + 1, a + 2, b + 2, b + 1);
            }
        }

        // ---------------------------------------------------------------- pictures

        /// <summary>A piece of a picture, for a layer with a texture. The corners go around: left bottom, right bottom, right top, left top.</summary>
        public void Picture(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect uv, Color32 color)
        {
            int i = vertices.Count;
            Add(a, color);
            Add(b, color);
            Add(c, color);
            Add(d, color);
            uvs[i] = new Vector2(uv.xMin, uv.yMin);
            uvs[i + 1] = new Vector2(uv.xMax, uv.yMin);
            uvs[i + 2] = new Vector2(uv.xMax, uv.yMax);
            uvs[i + 3] = new Vector2(uv.xMin, uv.yMax);
            Quad(i, i + 1, i + 2, i + 3);
        }

        /// <summary>One cut across a long picture that bends: its lower and upper point, and u along the picture.</summary>
        public void Slice(Vector2 low, Vector2 high, float u, Rect uv, bool joinToLast)
        {
            int i = vertices.Count;
            Add(low, Paint.White);
            Add(high, Paint.White);
            float x = Mathf.Lerp(uv.xMin, uv.xMax, u);
            uvs[i] = new Vector2(x, uv.yMin);
            uvs[i + 1] = new Vector2(x, uv.yMax);
            if (joinToLast) Quad(i - 2, i, i + 1, i - 1);
        }
    }

    /// <summary>The colors that the drawing scripts share.</summary>
    public static class Paint
    {
        public static readonly Color32 White = new Color32(255, 255, 255, 255);
        public static readonly Color32 Night = new Color32(0x17, 0x00, 0x2E, 255);
        public static readonly Color32 Back = new Color32(0x34, 0x30, 0x4A, 255);
        public static readonly Color32 Outside = new Color32(0x2B, 0x28, 0x38, 255);
        public static readonly Color32 Wall = new Color32(0x8C, 0x86, 0xA8, 255);
        public static readonly Color32 Slide = new Color32(0xB9, 0xA8, 0xE0, 255);
        public static readonly Color32 Tap = new Color32(0xFF, 0xD2, 0x7A, 255);
        public static readonly Color32 Dim = new Color32(0x8F, 0x7F, 0x78, 255);
        public static readonly Color32 Tomato = new Color32(0xC8, 0x1D, 0x0E, 255);
        public static readonly Color32 Mustard = new Color32(0xB9, 0x89, 0x00, 255);
        public static readonly Color32 Cheese = new Color32(0xFF, 0x8A, 0x1F, 255);
        public static readonly Color32 CheeseHole = new Color32(0xB8, 0x54, 0x0A, 255);
        public static readonly Color32 BoostArrow = new Color32(0xFF, 0xE0, 0x8A, 255);

        public static Color32 WithAlpha(Color32 c, float alpha)
        {
            c.a = (byte)(255f * Mathf.Clamp01(alpha));
            return c;
        }

        /// <summary>The part of its texture that a sprite uses.</summary>
        public static Rect Uv(Sprite s)
        {
            var r = s.textureRect;
            float w = s.texture.width, h = s.texture.height;
            return new Rect(r.x / w, r.y / h, r.width / w, r.height / h);
        }
    }
}
