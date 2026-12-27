using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// The values of the course parts, for all runs. Same numbers as the phone test.
    /// Distances are in world units, times in seconds, angles in degrees.
    /// </summary>
    [CreateAssetMenu(menuName = "Floppy Sausage/Course Tuning")]
    public class CourseTuning : ScriptableObject
    {
        [Header("Flippers")]
        public float flipperLength = 2.7f;
        public float flipperRestDown = 25f;
        public float flipperActiveUp = 30f;
        public float flipperUpSpeed = 350f;
        public float flipperDownSpeed = 350f;
        [Tooltip("Height of the post above the flippers.")]
        public float postHeight = 3.4f;

        [Header("Bumpers")]
        public float bumperKick = 7f;

        [Header("Ramps, gates and grill")]
        public float rampAngle = 16f;
        public float rampTurnSpeed = 240f;
        public float gateSpeed = 12f;
        public float trapdoorSeconds = 1.5f;
        public float trayGateSeconds = 3f;
        public float exitGateSeconds = 2.5f;
        [Tooltip("Run 1. The lid of the bun stays open for this long.")]
        public float bunLidSeconds = 4f;
        [Tooltip("Run 2. The lid closes much sooner there.")]
        public float fastLidSeconds = 1.2f;
        public float grillBurnSeconds = 2f;

        [Header("Tomato sauce")]
        public float tomatoFriction = 0f;
        [Tooltip("Extra downhill acceleration.")]
        public float tomatoPull = 14f;
        [Tooltip("The pull stops at this speed.")]
        public float tomatoMaxSpeed = 14f;

        [Header("Mustard")]
        [Tooltip("Speed straight away from the surface after a bounce.")]
        public float mustardSpring = 10f;
        public float mustardCooldown = 0.25f;

        [Header("Cheese")]
        [Tooltip("Top speed of the sausage on a cheese slide.")]
        public float cheeseCreep = 1.8f;
        [Tooltip("The ceiling cheese lowers the sausage at this speed.")]
        public float cheeseLowerSpeed = 1f;
        [Tooltip("The ceiling cheese lets go by itself after this much stretch.")]
        public float cheeseStretch = 2.8f;
        [Tooltip("A tap does nothing until the cheese holds for this long.")]
        public float cheeseGrabSeconds = 0.35f;
        [Tooltip("After it lets go, it can't hold the sausage again for this long.")]
        public float cheeseRestSeconds = 1f;

        [Header("Catapult")]
        [Tooltip("Speed of a fling: sideways and up.")]
        public Vector2 flingSpeed = new Vector2(12f, 3f);
        [Tooltip("Game speed while the catapult is ready.")]
        [Range(0.1f, 1f)] public float slowMotion = 0.4f;

        [Header("Run 3: boost strips, loops and the jump")]
        [Tooltip("Push along a boost strip. A plain tomato slide has 14.")]
        public float boostPull = 34f;
        public float boostMaxSpeed = 17f;
        [Tooltip("The way out of a loop stays open for this long after a tap.")]
        public float loopExitSeconds = 0.9f;
        [Tooltip("The jump ramp stays up for this long after a tap.")]
        public float jumpSeconds = 0.5f;
        [Tooltip("Then a tap does nothing for this long.")]
        public float jumpRestSeconds = 0.5f;

        [Header("Flow")]
        [Tooltip("The sausage hangs at a checkpoint for this long before it drops.")]
        public float respawnDropDelay = 0.6f;
        [Tooltip("A sausage that stays in one place for this long gets a small push.")]
        public float stallSeconds = 2f;
    }
}
