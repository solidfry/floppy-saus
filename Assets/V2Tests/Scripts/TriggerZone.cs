using System;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>Calls OnEnter when a collider goes into this trigger.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class TriggerZone : MonoBehaviour
    {
        public event Action<Collider2D> OnEnter;

        void OnTriggerEnter2D(Collider2D other)
        {
            OnEnter?.Invoke(other);
        }
    }
}
