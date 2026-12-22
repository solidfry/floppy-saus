using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// v2 first test, part 1: a tall pinball slide.
    /// The sausage drops onto two ramps, passes a checkpoint, bounces off bumpers and reaches two
    /// flippers. Flip it up and right into the side lane to reach the bun at the bottom.
    /// If it falls between the flippers it drains and comes back at the last checkpoint.
    ///
    /// Controls: A / Left arrow / Left Shift / left half of the screen = left flipper.
    /// D / Right arrow / Right Shift / right half of the screen = right flipper.
    /// Space drops early. R restarts.
    /// </summary>
    public class PinballSlideTest : V2TestBase
    {
        [Header("Flippers")]
        [SerializeField] float flipperLength = 2.7f;
        [SerializeField] float flipperRestDown = 25f;
        [SerializeField] float flipperActiveUp = 30f;
        [SerializeField] float flipperUpSpeed = 1100f;
        [SerializeField] float flipperDownSpeed = 500f;

        [Header("Bumpers")]
        [SerializeField] float bumperKick = 7f;

        [Header("Flow")]
        [SerializeField] float autoDropDelay = 1.0f;
        [SerializeField] float respawnDropDelay = 0.6f;

        // Layout (world units). The chute runs from y = 4 down to about y = -38.
        const float ChuteHalfWidth = 5f;
        const float WallThickness = 0.5f;
        static readonly Vector2 StartHead = new Vector2(-3f, 2.5f);
        static readonly Vector2 CheckpointHead = new Vector2(0f, -13.5f);
        const float GapTop = -26.5f;     // side lane opening in the right wall
        const float GapBottom = -29.6f;
        const float FlipperY = -32.8f;
        const float FlipperPivotX = 3.35f;

        Vector2 respawnPoint;
        int checkpointReached;
        int drains;
        bool pendingRespawn;
        float dropAt = -1f;
        float runStart = -1f;
        bool sunk;
        float sunkTime;
        Flipper leftFlipper, rightFlipper;

        void Start()
        {
            BuildLevel();
            SetUpCamera();
            ResetRun();
        }

        void SetUpCamera()
        {
            cam.orthographicSize = 8f;
            var follow = cam.gameObject.AddComponent<FollowCamera>();
            follow.fixedX = 1.6f;
            follow.maxY = -0.5f;
            follow.minY = -38f;
            follow.Target = () => sausage.Exists ? sausage.Center : (Vector2?)null;
            follow.SnapTo(StartHead.y);
        }

        void ResetRun()
        {
            checkpointReached = 0;
            drains = 0;
            sunk = false;
            runStart = -1f;
            respawnPoint = StartHead;
            pendingRespawn = false;
            SpawnAt(respawnPoint, autoDropDelay);
            var follow = cam.GetComponent<FollowCamera>();
            if (follow != null) follow.SnapTo(respawnPoint.y);
        }

        void SpawnAt(Vector2 head, float delay)
        {
            sausage.Spawn(head, true);
            dropAt = Time.time + delay;
        }

        void Update()
        {
            if (V2Input.RestartPressed)
            {
                ResetRun();
                ShowMessage("Restart");
                return;
            }

            if (pendingRespawn)
            {
                pendingRespawn = false;
                SpawnAt(respawnPoint, respawnDropDelay);
            }

            if (sausage.IsHeld && (Time.time >= dropAt || V2Input.DropPressed))
            {
                sausage.Release();
                if (runStart < 0f) runStart = Time.time;
            }
        }

        void Drain(Collider2D c)
        {
            if (sunk || pendingRespawn || !sausage.Owns(c)) return;
            drains++;
            pendingRespawn = true;
            ShowMessage(checkpointReached > 0 ? "Drained! Back to checkpoint" : "Drained! Back to start");
        }

        void Checkpoint(Collider2D c)
        {
            if (!sausage.Owns(c) || checkpointReached >= 1) return;
            checkpointReached = 1;
            respawnPoint = CheckpointHead;
            ShowMessage("Checkpoint");
        }

        void Goal(Collider2D c)
        {
            if (sunk || !sausage.Owns(c)) return;
            sunk = true;
            sunkTime = runStart >= 0f ? Time.time - runStart : 0f;
            ShowMessage("Sunk!  " + sunkTime.ToString("0.0") + " s", 4f);
        }

        protected override string HudText()
        {
            float t = sunk ? sunkTime : (runStart >= 0f ? Time.time - runStart : 0f);
            return "PINBALL SLIDE TEST\n" +
                   "Left flipper: A / Left / L-Shift / tap left half\n" +
                   "Right flipper: D / Right / R-Shift / tap right half\n" +
                   "Goal: flip into the right side lane\n" +
                   "R restart    Space drop now\n" +
                   "Time " + t.ToString("0.0") + " s    Drains " + drains +
                   (sunk ? "    SUNK!" : "");
        }

        // ------------------------------------------------------------------
        // Level build
        // ------------------------------------------------------------------

        void BuildLevel()
        {
            var t = levelRoot;
            Color wall = Greybox.Hex("#8C86A8");
            Color ramp = Greybox.Hex("#B9A8E0");
            Color bumper = Greybox.Hex("#FF9DB5");
            Color flipper = Greybox.Hex("#FFD27A");
            Color drain = Greybox.Hex("#E2586A");
            Color checkpoint = Greybox.Hex("#7FD8BE");
            Color lane = Greybox.Hex("#3A3550");
            Color bun = Greybox.Hex("#E8B070");
            Color bg = Greybox.Hex("#34304A");

            float x = ChuteHalfWidth;
            float wt = WallThickness;

            // Backgrounds (no colliders).
            Greybox.Box("BG Chute", t, new Vector2(0f, -17f), new Vector2(x * 2f, 44f), 0f, bg, false, false, null,
                Greybox.BackgroundOrder);
            Greybox.Box("BG Lane", t, new Vector2(6.85f, -35f), new Vector2(3.2f, 18f), 0f, lane, false, false, null,
                Greybox.BackgroundOrder);

            // Chute walls. The right wall has a gap (the side lane opening).
            Greybox.Box("Wall Left", t, new Vector2(-x - wt * 0.5f, -17.5f), new Vector2(wt, 45f), 0f, wall);
            float rTopLen = 4f - GapTop;
            Greybox.Box("Wall Right Upper", t, new Vector2(x + wt * 0.5f, 4f - rTopLen * 0.5f),
                new Vector2(wt, rTopLen), 0f, wall);

            // Section 1: two slides that zig-zag.
            Greybox.Segment("Ramp 1", t, new Vector2(-x, -3f), new Vector2(1.5f, -6.5f), 0.35f, ramp,
                Greybox.Slippery);
            Greybox.Segment("Ramp 2", t, new Vector2(x, -9f), new Vector2(-1.5f, -12.5f), 0.35f, ramp,
                Greybox.Slippery);

            // Checkpoint line (trigger).
            Greybox.Zone("Checkpoint", t, new Vector2(0f, -15f), new Vector2(x * 2f, 0.25f), checkpoint)
                .OnEnter += Checkpoint;

            // Section 2: bumpers.
            MakeBumper(t, new Vector2(-2f, -19f), 1.6f, bumper);
            MakeBumper(t, new Vector2(2f, -19f), 1.6f, bumper);
            MakeBumper(t, new Vector2(0f, -22.5f), 1.6f, bumper);

            // Deflector above the side lane opening. A falling sausage is pushed left,
            // and a shot from the left flipper is guided right into the lane.
            Greybox.Segment("Lane Deflector", t, new Vector2(x, -25.0f), new Vector2(2.8f, -26.4f), 0.3f, wall);

            // Section 3: funnel (inlanes) to the flippers.
            Greybox.Segment("Inlane Left", t, new Vector2(-x, -29.0f), new Vector2(-FlipperPivotX - 0.15f, FlipperY + 0.2f),
                0.35f, wall, Greybox.Slippery);
            Greybox.Segment("Inlane Right", t, new Vector2(x, GapBottom), new Vector2(FlipperPivotX + 0.15f, FlipperY + 0.2f),
                0.35f, wall, Greybox.Slippery);

            leftFlipper = Flipper.Create("Flipper Left", t, new Vector2(-FlipperPivotX, FlipperY), true,
                flipperLength, flipperRestDown, flipperActiveUp, flipper, () => V2Input.LeftFlipperHeld);
            rightFlipper = Flipper.Create("Flipper Right", t, new Vector2(FlipperPivotX, FlipperY), false,
                flipperLength, flipperRestDown, flipperActiveUp, flipper, () => V2Input.RightFlipperHeld);
            leftFlipper.upSpeed = rightFlipper.upSpeed = flipperUpSpeed;
            leftFlipper.downSpeed = rightFlipper.downSpeed = flipperDownSpeed;

            // Drain under the flippers, with a floor to catch anything.
            Greybox.Zone("Drain", t, new Vector2(0f, -37f), new Vector2(x * 2f, 1f), drain).OnEnter += Drain;
            Greybox.Box("Drain Floor", t, new Vector2(0f, -38.6f), new Vector2(x * 2f + 1f, 0.5f), 0f, wall);
            // The lower part of the right chute wall is the inner wall of the side lane.
            Greybox.Box("Lane Inner Wall", t, new Vector2(x + 0.25f, (GapBottom - 44f) * 0.5f),
                new Vector2(0.5f, GapBottom + 44f), 0f, wall);

            // Side lane: roof, outer wall, floor and the bun at the bottom.
            Greybox.Box("Lane Roof", t, new Vector2(6.85f, GapTop + 0.25f), new Vector2(3.7f, 0.5f), 0f, wall);
            Greybox.Box("Lane Outer Wall", t, new Vector2(8.75f, -35.25f), new Vector2(0.5f, 18.5f), 0f, wall);
            Greybox.Box("Lane Floor", t, new Vector2(7f, -44.25f), new Vector2(4f, 0.5f), 0f, wall);
            Greybox.Box("Bun", t, new Vector2(7f, -43.6f), new Vector2(2.9f, 0.8f), 0f, bun, false);
            Greybox.Zone("Goal", t, new Vector2(7f, -43.2f), new Vector2(3f, 1.4f), bun, false).OnEnter += Goal;

            // Catch-all below everything.
            Greybox.Zone("Out Of Bounds", t, new Vector2(0f, -60f), new Vector2(60f, 4f), drain, false).OnEnter +=
                Drain;
        }

        void MakeBumper(Transform parent, Vector2 pos, float diameter, Color color)
        {
            var go = Greybox.Disc("Bumper", parent, pos, diameter, color);
            var b = go.AddComponent<Bumper>();
            b.kick = bumperKick;
        }
    }
}
