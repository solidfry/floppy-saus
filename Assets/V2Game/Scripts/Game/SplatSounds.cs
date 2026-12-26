using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>Plays the meat splats of the game for hits, sauces and fryers.</summary>
    public sealed class SplatSounds
    {
        const float SoftestHit = 3.5f, HardestHit = 16f;

        readonly AudioClip[] clips;
        readonly AudioSource[] sources = new AudioSource[4];
        readonly float volume;
        int next, lastClip = -1;
        float quietUntil;
        Course course;

        public SplatSounds(GameObject owner, AudioClip[] clips, float volume)
        {
            this.clips = clips;
            this.volume = volume;
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = owner.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }
        }

        public void Listen(Course c)
        {
            if (course != null) course.Happened -= OnHappened;
            course = c;
            if (course != null) course.Happened += OnHappened;
        }

        /// <summary>Call this once a frame. now is the real time.</summary>
        public void Update(float now)
        {
            float hit = course.HitSpeed;
            course.HitSpeed = 0f;
            if (hit < SoftestHit || now < quietUntil) return;
            quietUntil = now + 0.1f;
            float hard = Mathf.InverseLerp(SoftestHit, HardestHit, hit);
            Play(Mathf.Lerp(0.15f, 0.8f, hard), Random.Range(0.92f, 1.12f));
        }

        void OnHappened(CourseEvent what, Vector2 where)
        {
            switch (what)
            {
                case CourseEvent.Mustard: Play(0.9f, 1.35f); break;
                case CourseEvent.Fling: Play(0.7f, 1.5f); break;
                case CourseEvent.Bumper: Play(0.6f, 1.25f); break;
                case CourseEvent.SauceBottle: Play(1f, 1.6f); break;
                case CourseEvent.Eaten: Play(1f, 0.75f); break;
                case CourseEvent.Miss: Play(1f, 0.6f); break;
                case CourseEvent.Sunk: Play(1f, 1f); break;
            }
        }

        void Play(float loud, float pitch)
        {
            if (clips == null || clips.Length == 0) return;
            int i = Random.Range(0, clips.Length);
            if (i == lastClip) i = (i + 1) % clips.Length;      // not the same splat twice
            lastClip = i;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch;
            s.PlayOneShot(clips[i], loud * volume);
        }
    }
}
