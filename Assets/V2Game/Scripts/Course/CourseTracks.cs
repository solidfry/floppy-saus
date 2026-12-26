using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Game
{
    // Smooth tracks, and yellow rails that switch between two tracks. Run 3 uses these.
    public abstract partial class Course
    {
        /// <summary>
        /// A smooth band. The points run in the direction of travel, in local units: x goes to the side that the sausage
        /// goes to, and o = -1 mirrors it. The sausage is on the side "side": 1 = left of the travel, -1 = right.
        /// boost = a tomato strip that pushes the sausage along.
        /// </summary>
        protected Track Band(string name, int o, IList<Vector2> local, int side, bool boost = false, bool draw = true)
        {
            int n = local.Count;
            float sd = side * o;
            var points = new Vector2[n];
            for (int i = 0; i < n; i++) points[i] = new Vector2(Middle + o * local[i].x, local[i].y);

            var segments = new Track.Segment[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                var d = points[i + 1] - points[i];
                float length = d.magnitude;
                var along = d / length;
                segments[i] = new Track.Segment
                {
                    from = points[i], along = along, normal = new Vector2(-along.y, along.x) * sd, length = length
                };
            }

            var normals = new Vector2[n];
            var back = new Vector2[n];      // the far edge of the band
            Vector2 min = points[0], max = points[0];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = segments[Mathf.Max(0, i - 1)].normal, b = segments[Mathf.Min(n - 2, i)].normal;
                normals[i] = (a + b).normalized;
                back[i] = points[i] - normals[i] * (BarThickness / Mathf.Max(0.5f, Vector2.Dot(normals[i], a)));
                min = Vector2.Min(min, Vector2.Min(points[i], back[i]));
                max = Vector2.Max(max, Vector2.Max(points[i], back[i]));
            }

            var t = new Track
            {
                name = name, points = points, normals = normals, segments = segments, boost = boost,
                box = Rect.MinMaxRect(min.x, min.y, max.x, max.y), go = NewObject(name, Vector2.zero)
            };
            // One convex collider for each piece, so there is nothing to work out at runtime.
            var surface = new Surface { track = true };
            for (int i = 0; i < n - 1; i++)
            {
                var c = t.go.AddComponent<PolygonCollider2D>();
                c.points = new[] { points[i], points[i + 1], back[i + 1], back[i] };
                c.sharedMaterial = boost ? boostTrack : track;
                surfaces[c] = surface;
            }
            foreach (var s in segments) t.length += s.length;
            if (boost) boosts.Add(t);
            if (draw) Draw(ShapeKind.Band, name, t.box.center.x, t.box.center.y, t.box.width, t.box.height, SlideColor).track = t;
            return t;
        }

        /// <summary>A yellow part with two positions: two lines with the same number of points.</summary>
        protected Rail AddRail(string name, int o, IList<Vector2> a, IList<Vector2> b, int side, int checkpoint, string label,
            bool boost = false)
        {
            var r = new Rail
            {
                a = Band(name + " a", o, a, side, boost, false),
                b = Band(name + " b", o, b, side, boost, false),
                checkpoint = checkpoint
            };
            r.b.SetSolid(false);

            int n = r.a.points.Length;
            var tapShapes = new TapShape[n * 2];
            var sum = Vector2.zero;
            Vector2 min = r.a.points[0], max = min;
            for (int i = 0; i < n * 2; i++)
            {
                var p = i < n ? r.a.points[i] : r.b.points[i - n];
                sum += p;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            r.pos = sum / (n * 2);
            for (int i = 0; i < n * 2; i++)
            {
                var p = (i < n ? r.a.points[i] : r.b.points[i - n]) - r.pos;
                tapShapes[i] = TapShape.Disc(p.x, p.y, 0.3f);
            }
            r.zone = Rect.MinMaxRect(min.x - 0.35f, min.y - 0.1f, max.x + 0.35f, max.y + 0.5f);
            // The label is on the far side of the part, so it does not cover the sausage.
            r.labelPos = r.a.points[n / 2] - r.a.normals[n / 2] * 0.95f;

            AddPart(r, name, null, 1.2f, label, new[] { Key.Space }, tapShapes);
            Draw(ShapeKind.Rail, name, r.pos.x, r.pos.y, r.zone.width, r.zone.height, TapColor).part = r;
            return r;
        }

        /// <summary>The points of an arc in local units, from angle a0 to a1 in degrees.</summary>
        protected static List<Vector2> Arc(float cx, float cy, float r, float a0, float a1)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / 6f - 0.0001f));
            var points = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++) points.Add(new Vector2(cx, cy) + Geo.Direction(a0 + (a1 - a0) * i / n) * r);
            return points;
        }
    }
}
