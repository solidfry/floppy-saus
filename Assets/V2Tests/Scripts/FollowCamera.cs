using System;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>Follows a target down a tall level. X stays fixed. Y is smoothed and clamped.</summary>
    public class FollowCamera : MonoBehaviour
    {
        public Func<Vector2?> Target;
        public float fixedX;
        public float minY = -40f;
        public float maxY = 0f;
        public float lookAhead = -1.5f;
        public float sharpness = 5f;

        public void SnapTo(float y)
        {
            var p = transform.position;
            p.x = fixedX;
            p.y = Mathf.Clamp(y + lookAhead, minY, maxY);
            transform.position = p;
        }

        void LateUpdate()
        {
            var t = Target?.Invoke();
            if (t == null) return;
            var p = transform.position;
            float targetY = Mathf.Clamp(t.Value.y + lookAhead, minY, maxY);
            p.y = Mathf.Lerp(p.y, targetY, 1f - Mathf.Exp(-sharpness * Time.deltaTime));
            p.x = fixedX;
            transform.position = p;
        }
    }
}
