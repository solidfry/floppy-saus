using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Slows the game while Wanted is true, with a short blend in and out.
    /// The physics step stays 0.02 s of game time, so the physics gives the same result in slow motion.
    /// Timers that use Time.time slow down too. The normal speed comes back when Wanted is false,
    /// when ResetNow is called, and when this object is turned off or the scene closes.
    /// </summary>
    public class SlowMotion : MonoBehaviour
    {
        public float slowScale = 0.4f;
        public bool Wanted;

        /// <summary>0 = normal speed, 1 = full slow motion.</summary>
        public float Amount01 => active ? Mathf.Clamp01((1f - Time.timeScale) / Mathf.Max(0.01f, 1f - slowScale)) : 0f;

        bool active;

        public void ResetNow()
        {
            Wanted = false;
            if (!active) return;
            active = false;
            Time.timeScale = 1f;
        }

        void Update()
        {
            // Leave the time scale alone when slow motion is not in use, so a pause menu can own it.
            if (!Wanted && !active) return;
            active = true;
            float target = Wanted ? slowScale : 1f;
            float sharpness = Wanted ? 12f : 25f;
            // Real time, because the game time is what changes here.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Time.timeScale = Mathf.Lerp(Time.timeScale, target, 1f - Mathf.Exp(-sharpness * dt));
            if (!Wanted && Time.timeScale > 0.99f) ResetNow();
        }

        void OnDisable()
        {
            ResetNow();
        }
    }
}
