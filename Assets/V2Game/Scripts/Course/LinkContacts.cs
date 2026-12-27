using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>Tells the course what a link touches. It sits on the link.</summary>
    public sealed class LinkContacts : MonoBehaviour
    {
        public Course course;
        public Link link;

        void OnCollisionEnter2D(Collision2D c)
        {
            // Only the speed straight into the surface counts as a hit. A slide along it does not.
            float speed = c.contactCount > 0 ? Mathf.Abs(Vector2.Dot(c.relativeVelocity, c.GetContact(0).normal)) : 0f;
            course.AddTouch(link, c.collider, true, speed);
        }

        void OnCollisionExit2D(Collision2D c) => course.AddTouch(link, c.collider, false, 0f);
        void OnTriggerEnter2D(Collider2D other) => course.AddTouch(link, other, true, 0f);
        void OnTriggerExit2D(Collider2D other) => course.AddTouch(link, other, false, 0f);
    }
}
