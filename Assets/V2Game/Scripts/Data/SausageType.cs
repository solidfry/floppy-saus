using UnityEngine;

namespace FloppySausage.V2Game
{
    /// <summary>One kind of sausage: how its body moves, how it looks, and the stars that unlock it.</summary>
    [CreateAssetMenu(menuName = "Floppy Sausage/Sausage Type")]
    public class SausageType : ScriptableObject
    {
        [Header("Menu")]
        public string displayName = "Floppy";
        [Tooltip("One or two words under the picture.")]
        public string shortText = "Soft";
        [Tooltip("Stars that this sausage needs, over all runs. 0 = always open.")]
        public int starsNeeded;
        public Sprite menuPicture;

        [Header("Look")]
        [Tooltip("The whole sausage, or one link if this is a chain.")]
        public Sprite bodyPicture;

        [Header("Body")]
        [Tooltip("How far each joint can bend, each way.")]
        public float bendDegrees = 30f;
        [Tooltip("The first joint. The head circle can roll, and a wide limit turns its tip sideways.")]
        public float headDegrees = 4f;
        [Tooltip("Above 0: each joint springs back towards straight, at this frequency.")]
        public float springHz;
        [Tooltip("0 = it wobbles for long. 1 = no wobble.")]
        [Range(0f, 1f)] public float springDamping;
        [Range(0f, 1f)] public float bounce = 1f;
        [Tooltip("Above 0: the whole body leaves a surface with this share of the speed that it hit with.")]
        [Range(0f, 1f)] public float rebound;
        [Tooltip("Slower hits than this do not rebound.")]
        public float reboundFrom = 3f;

        [Header("Chain")]
        [Tooltip("Above 0: the body is a chain of this many small sausages. A fryer eats one of them.")]
        public int chainLinks;

        [Header("Course changes for this sausage")]
        [Tooltip("The catapult dots keep this distance from walls, above and below.")]
        public float reach = 0.5f;
        [Tooltip("Run 2: how much taller the gaps for the catapult are.")]
        public float gapExtra;
        [Tooltip("Above 0: the bumpers use this kick for this sausage.")]
        public float bumperKick;

        public bool IsChain => chainLinks > 0;
    }
}
