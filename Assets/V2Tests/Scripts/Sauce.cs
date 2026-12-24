using System.Collections.Generic;
using UnityEngine;

namespace FloppySausage.V2Tests
{
    public enum SauceKind
    {
        /// <summary>Slippery. It pulls the sausage downhill.</summary>
        Tomato,
        /// <summary>Bouncy. It throws the sausage off.</summary>
        Mustard,
        /// <summary>Sticky. The sausage creeps down and does not bounce.</summary>
        Cheese
    }

    /// <summary>
    /// Sauce on one side of a slide. Put it on the GameObject that has the collider.
    /// A script is needed because the sausage material already has a bounciness of 1, so a bouncier
    /// surface material changes nothing, and less friction alone is hard to feel.
    /// </summary>
    public class Sauce : MonoBehaviour
    {
        public SauceKind kind;
        public SausageController sausage;

        [Tooltip("Points away from the side with sauce. The other side is a plain slide.")]
        public Vector2 normal = Vector2.up;

        [Tooltip("Direction along the surface that goes down.")]
        public Vector2 downhill = Vector2.right;

        [Tooltip("Tomato: extra downhill acceleration.")]
        public float pull = 14f;

        [Tooltip("Tomato: the pull stops at this speed along the surface.")]
        public float maxPullSpeed = 14f;

        [Tooltip("Mustard: speed straight away from the surface after a bounce. It is the same for every bounce.")]
        public float springSpeed = 10f;

        [Tooltip("Mustard: shortest time between two bounces.")]
        public float springCooldown = 0.25f;

        [Tooltip("Cheese: top speed of the sausage down the slide.")]
        public float creepSpeed = 1.8f;

        /// <summary>The sausage makes tiny hops on a slide, so tomato and cheese work a moment longer than the touch.</summary>
        const float Linger = 0.1f;

        readonly HashSet<Collider2D> touching = new HashSet<Collider2D>();
        readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        float lastTouch = -10f;

        /// <summary>Sprites that flash when mustard throws the sausage off.</summary>
        public void AddFlash(SpriteRenderer sr)
        {
            sprites.Add(sr);
            baseColors.Add(sr.color);
        }

        public void ResetSauce()
        {
            touching.Clear();
            lastTouch = -10f;
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (sausage != null && sausage.Owns(c.collider)) touching.Add(c.collider);
        }

        void OnCollisionExit2D(Collision2D c)
        {
            touching.Remove(c.collider);
        }

        void FixedUpdate()
        {
            if (sausage == null || !sausage.Exists) return;
            touching.RemoveWhere(c => c == null || !sausage.Owns(c));
            bool touched = SausageController.FirstOnSide(touching, transform.position, normal) != null;

            if (kind == SauceKind.Mustard)
            {
                if (!touched || Time.time - lastTouch < springCooldown) return;
                lastTouch = Time.time;
                sausage.SpringOff(normal, springSpeed);
                return;
            }

            if (touched) lastTouch = Time.time;
            if (Time.time - lastTouch >= Linger) return;
            if (kind == SauceKind.Tomato) sausage.PullAlong(downhill, pull, maxPullSpeed);
            else sausage.CreepAlong(downhill, normal, creepSpeed);
        }

        void Update()
        {
            bool flash = Time.time - lastTouch < 0.12f;
            for (int i = 0; i < sprites.Count; i++)
                if (sprites[i] != null)
                    sprites[i].color = flash ? Color.white : baseColors[i];
        }
    }
}
