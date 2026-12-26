using System;
using UnityEngine;

namespace FloppySausage.V2Game
{
    public enum RunKind { Pinball, Catapult, Fast }

    /// <summary>One run in the menu: which course it builds, and the times for the third star.</summary>
    [CreateAssetMenu(menuName = "Floppy Sausage/Run")]
    public class RunInfo : ScriptableObject
    {
        [Serializable]
        public struct Target
        {
            public SausageType sausage;
            [Tooltip("Finish in less than this many seconds to get the time star.")]
            public float seconds;
        }

        public string displayName = "Pinball";
        public RunKind kind;
        [Tooltip("Name in the saved progress. Do not change it after a release, or players lose their stars for this run.")]
        public string saveId = "run1";
        public Target[] targets = new Target[0];

        public float TargetSeconds(SausageType sausage)
        {
            foreach (var t in targets)
                if (t.sausage == sausage) return t.seconds;
            return 60f;
        }
    }
}
