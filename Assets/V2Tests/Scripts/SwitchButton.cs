using System;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>A switch the player taps or clicks. It has a trigger collider for the pointer check.</summary>
    public class SwitchButton : MonoBehaviour
    {
        public string label = "SWITCH";
        public event Action OnPressed;

        SpriteRenderer sr;
        Color baseColor;
        float flashUntil;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
        }

        public void Press()
        {
            flashUntil = Time.time + 0.15f;
            OnPressed?.Invoke();
        }

        void Update()
        {
            if (sr != null) sr.color = Time.time < flashUntil ? Color.white : baseColor;
        }
    }
}
