using System;
using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>The three stars of a run. They count only when the sausage reaches the bun.</summary>
    [Flags]
    public enum Stars { None = 0, Bun = 1, Sauce = 2, Time = 4, All = 7 }

    /// <summary>
    /// The saved progress, in PlayerPrefs. The best of every try is kept for each run, with any sausage,
    /// so a player can come back for a missing star.
    /// </summary>
    public class StarSave
    {
        const string Prefix = "FloppyV2.";

        /// <summary>What one finished try changed.</summary>
        public struct Result
        {
            public Stars earned, before;
            public int totalBefore, totalAfter;
            public bool record;
            /// <summary>The sausage that this try unlocked, or null.</summary>
            public SausageType unlocked;
        }

        readonly RunInfo[] runs;
        readonly SausageType[] sausages;
        readonly Stars[] stars;
        readonly float[] best;

        public StarSave(RunInfo[] runs, SausageType[] sausages)
        {
            this.runs = runs;
            this.sausages = sausages;
            stars = new Stars[runs.Length];
            best = new float[runs.Length];
            for (int i = 0; i < runs.Length; i++)
            {
                stars[i] = (Stars)PlayerPrefs.GetInt(StarKey(i), 0) & Stars.All;
                best[i] = Mathf.Max(0f, PlayerPrefs.GetFloat(BestKey(i), 0f));
            }
        }

        string StarKey(int run) => Prefix + runs[run].saveId + ".stars";
        string BestKey(int run) => Prefix + runs[run].saveId + ".best";

        public Stars Of(int run) => stars[run];
        public float Best(int run) => best[run];
        public int Max => runs.Length * 3;

        public int Total
        {
            get
            {
                int n = 0;
                foreach (var s in stars) n += Count(s);
                return n;
            }
        }

        public static int Count(Stars s) => ((int)s & 1) + ((int)s >> 1 & 1) + ((int)s >> 2 & 1);

        public bool IsUnlocked(SausageType s) => Total >= s.starsNeeded;

        /// <summary>The cheapest sausage that is still locked, or null.</summary>
        public SausageType NextLocked()
        {
            SausageType next = null;
            int total = Total;
            foreach (var s in sausages)
                if (s.starsNeeded > total && (next == null || s.starsNeeded < next.starsNeeded)) next = s;
            return next;
        }

        public Result Add(int run, Stars earned, float seconds)
        {
            var next = NextLocked();
            var r = new Result { earned = earned, before = stars[run], totalBefore = Total };
            stars[run] |= earned;
            r.record = best[run] <= 0f || seconds < best[run];
            if (r.record) best[run] = seconds;
            r.totalAfter = Total;
            if (next != null && r.totalAfter >= next.starsNeeded) r.unlocked = next;
            PlayerPrefs.SetInt(StarKey(run), (int)stars[run]);
            PlayerPrefs.SetFloat(BestKey(run), best[run]);
            PlayerPrefs.Save();
            return r;
        }

        public void ResetAll()
        {
            for (int i = 0; i < runs.Length; i++)
            {
                stars[i] = Stars.None;
                best[i] = 0f;
                PlayerPrefs.DeleteKey(StarKey(i));
                PlayerPrefs.DeleteKey(BestKey(i));
            }
            PlayerPrefs.Save();
        }

        public static int LoadInt(string key, int fallback) => PlayerPrefs.GetInt(Prefix + key, fallback);

        public static void SaveInt(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
