using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>Small drops of sauce and oil. A fixed number of them, used again and again.</summary>
    public sealed class SplashView
    {
        struct Drop
        {
            public Vector2 at, speed;
            public float size, life;
            public Color32 color;
        }

        static readonly Color32 BottleRed = new Color32(0xEE, 0x3B, 0x24, 255);
        static readonly Color32 Oil = new Color32(0xFF, 0xB2, 0x4D, 255);
        static readonly Color32 Foam = new Color32(0xFF, 0xF0, 0xC4, 255);

        readonly Course course;
        readonly Drop[] drops = new Drop[128];
        int next;
        float dripAt;

        public SplashView(Course course)
        {
            this.course = course;
            course.Happened += OnHappened;
        }

        public void Dispose() => course.Happened -= OnHappened;

        void Add(Vector2 at, Vector2 speed, float size, float life, Color32 color)
        {
            drops[next] = new Drop { at = at, speed = speed, size = size, life = life, color = color };
            next = (next + 1) % drops.Length;
        }

        void OnHappened(CourseEvent what, Vector2 where)
        {
            switch (what)
            {
                case CourseEvent.SauceBottle:
                    for (int i = 0; i < 16; i++)
                        Add(where, Geo.Direction(i * 22.5f) * Random.Range(4f, 8f) + Vector2.up * 2f, Random.Range(0.08f, 0.18f),
                            Random.Range(0.35f, 0.65f), BottleRed);
                    break;
                case CourseEvent.Eaten:
                    for (int i = 0; i < 14; i++)
                        Add(where, new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 9f)), Random.Range(0.07f, 0.17f),
                            Random.Range(0.4f, 0.75f), i % 3 == 0 ? Foam : Oil);
                    break;
                case CourseEvent.Mustard:
                    foreach (var s in course.sauces)
                    {
                        if (s.kind != SauceKind.Mustard || s.usedAt < course.Time) continue;
                        for (int i = 0; i < 10; i++)
                            Add(where, s.normal * Random.Range(2f, 9f) + s.downhill * Random.Range(-4.5f, 4.5f), Random.Range(0.07f, 0.17f),
                                Random.Range(0.35f, 0.65f), Paint.Mustard);
                    }
                    break;
            }
        }

        public void Draw(ShapeBrush brush, float dt)
        {
            Drip(dt);
            for (int i = 0; i < drops.Length; i++)
            {
                if (drops[i].life <= 0f) continue;
                drops[i].life -= dt;
                drops[i].speed.y -= 14f * dt;
                drops[i].at += drops[i].speed * dt;
                if (drops[i].life <= 0f) continue;
                brush.Disc(drops[i].at, drops[i].size + 0.03f, Paint.Night, 10);
                brush.Disc(drops[i].at, drops[i].size, drops[i].color, 10);
            }
        }

        // Tomato drops behind a sausage that slides on it, at most 50 each second.
        void Drip(float dt)
        {
            dripAt += dt;
            if (dripAt < 0.02f) return;
            dripAt = 0f;
            foreach (var s in course.sauces)
                if (s.kind == SauceKind.Tomato && s.usedAt >= course.Time - 0.001f)
                    Add(course.links[0].pos, s.normal * Random.Range(2f, 5f) - s.downhill * Random.Range(-1.8f, 1.8f),
                        Random.Range(0.07f, 0.17f), Random.Range(0.35f, 0.65f), Paint.Tomato);
            foreach (var t in course.boosts)
                if (t.usedAt >= course.Time - 0.001f)
                    Add(course.links[course.links.Count - 1].pos, course.MeanVelocity * 0.25f + new Vector2(Random.Range(-3f, 3f), Random.Range(0f, 4f)),
                        Random.Range(0.06f, 0.14f), Random.Range(0.25f, 0.45f), Paint.Tomato);
        }
    }
}
