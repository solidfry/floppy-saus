using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Grill bars. If the sausage rests on them for too long, it burns.
    /// Uses enter and exit events and counts time in Update.
    /// </summary>
    public class Grill : MonoBehaviour
    {
        public float burnSeconds = 1.5f;

        [Tooltip("The sausage makes tiny bounces when it rests. A gap shorter than this still counts as resting.")]
        public float graceSeconds = 0f;

        public Func<Collider2D, bool> IsSausage;
        public event Action OnBurn;

        readonly HashSet<Collider2D> touching = new HashSet<Collider2D>();
        float heat;
        float lastTouch = -10f;
        SpriteRenderer sr;
        Color baseColor;

        public float Heat01 => burnSeconds > 0f ? Mathf.Clamp01(heat / burnSeconds) : 0f;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (IsSausage == null || !IsSausage(c.collider)) return;
            touching.Add(c.collider);
            lastTouch = Time.time;
        }

        void OnCollisionExit2D(Collision2D c)
        {
            touching.Remove(c.collider);
        }

        public void ResetHeat()
        {
            touching.Clear();
            heat = 0f;
            lastTouch = -10f;
        }

        void Update()
        {
            touching.RemoveWhere(c => c == null || IsSausage == null || !IsSausage(c));
            if (touching.Count > 0) lastTouch = Time.time;
            if (touching.Count > 0 || Time.time - lastTouch < graceSeconds) heat += Time.deltaTime;
            else heat = Mathf.Max(0f, heat - Time.deltaTime * 2f);

            if (sr != null) sr.color = Color.Lerp(baseColor, Color.white, Heat01);

            if (heat >= burnSeconds)
            {
                ResetHeat();
                OnBurn?.Invoke();
            }
        }
    }
}
