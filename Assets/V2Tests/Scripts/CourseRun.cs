using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// v2 course run: one short run that shows the new design.
    /// The player controls the course, not the sausage. Tap a part and it moves.
    ///
    ///   1. Pinball: open the trapdoor, then flip the sausage into the lane on the right.
    ///   2. Puzzle room: the sausage rests on a tray while the player thinks. The two ramps are linked,
    ///      so one tap turns both. The start position is wrong. Then open the exit gate in time.
    ///   3. Pinball: open the bun lid, then flip the sausage left into the bun.
    ///
    /// Tap or click any part. Keys are an extra: A / D flippers, Space trapdoor and tray gate,
    /// Q ramps, E exit gate and bun lid, C back to checkpoint, R restart.
    /// </summary>
    public class CourseRun : V2TestBase
    {
        [Header("Flippers")]
        [SerializeField] float flipperLength = 2.7f;
        [SerializeField] float flipperRestDown = 25f;
        [SerializeField] float flipperActiveUp = 30f;
        [SerializeField] float flipperUpSpeed = 350f;
        [SerializeField] float flipperDownSpeed = 350f;
        [Tooltip("Height of the post above the flippers.")]
        [SerializeField] float postHeight = 3.4f;

        [Header("Bumpers")]
        [SerializeField] float bumperKick = 7f;

        [Header("Puzzle room")]
        [Tooltip("On: one tap turns both ramps. Off: each ramp turns alone, which is much easier.")]
        [SerializeField] bool linkedRamps = true;
        [SerializeField] float rampAngle = 16f;
        [SerializeField] float trayGateSeconds = 3f;
        [SerializeField] float exitGateSeconds = 2.5f;
        [SerializeField] float grillBurnSeconds = 2f;

        [Header("Bun")]
        [SerializeField] float bunLidSeconds = 4f;

        [Header("Flow")]
        [SerializeField] float trapdoorSeconds = 1.5f;
        [SerializeField] float respawnDropDelay = 0.6f;
        [Tooltip("If the sausage stands still this long outside a tray, it gets a small push.")]
        [SerializeField] float stallSeconds = 2f;

        // Layout in world units. The course is 14 wide (x = -5 to 8.5) and runs down.
        const float Left = -5f;
        const float Right = 8.5f;
        const float Wall = 0.5f;
        const float CameraX = 1.75f;
        const float RoomTop = -30f;
        const float LastTop = RoomTop - 14f;

        struct Checkpoint
        {
            public string name;
            public Vector2 head;
            public bool autoDrop;
        }

        readonly Checkpoint[] checkpoints =
        {
            new Checkpoint { name = "Start", head = new Vector2(-3f, 3.2f) },
            new Checkpoint { name = "Bumpers", head = new Vector2(0.9f, -7.4f), autoDrop = true },
            new Checkpoint { name = "Puzzle room", head = new Vector2(7f, RoomTop - 1.2f) },
            new Checkpoint { name = "Last slide", head = new Vector2(6.9f, LastTop), autoDrop = true },
        };

        PartTapper tapper;
        readonly List<RotatingRamp> ramps = new List<RotatingRamp>();
        readonly List<TimedGate> gates = new List<TimedGate>();
        Grill grill;

        int checkpoint;
        int misses;
        bool pendingRespawn;
        float dropAt = -1f;
        float runStart = -1f;
        bool sunk;
        float sunkTime;
        float stalledFor;
        float pushSide = -1f;

        void Start()
        {
            tapper = gameObject.AddComponent<PartTapper>();
            tapper.cam = cam;
            tapper.ScreenPressFilter = PressScreenButton;
            BuildCourse();
            SetUpCamera();
            Restart();
        }

        // ------------------------------------------------------------------
        // Flow
        // ------------------------------------------------------------------

        void Restart()
        {
            checkpoint = 0;
            misses = 0;
            sunk = false;
            runStart = -1f;
            foreach (var r in ramps) r.ResetToA();
            Respawn();
            cam.GetComponent<FollowCamera>().SnapTo(checkpoints[0].head.y);
        }

        void Respawn()
        {
            pendingRespawn = false;
            foreach (var g in gates) g.ResetClosed();
            grill.ResetHeat();
            var c = checkpoints[checkpoint];
            var head = c.head;
            // A drop that starts at the same spot always falls the same way. Move it a little after each miss,
            // so one unlucky path does not repeat.
            if (c.autoDrop) head.x += (misses % 3 - 1) * 0.35f;
            sausage.Spawn(head, c.autoDrop);
            dropAt = Time.time + respawnDropDelay;
        }

        void Miss(string why)
        {
            if (sunk || pendingRespawn) return;
            misses++;
            pendingRespawn = true;
            ShowMessage(why);
        }

        void Reach(int index)
        {
            if (index <= checkpoint) return;
            checkpoint = index;
            ShowMessage(checkpoints[index].name);
        }

        void Sink()
        {
            if (sunk) return;
            sunk = true;
            sunkTime = runStart >= 0f ? Time.time - runStart : 0f;
            ShowMessage("Sunk!  " + sunkTime.ToString("0.0") + " s", 6f);
        }

        void Update()
        {
            if (V2Input.RestartPressed) Restart();
            else if (V2Input.KeyPressed(Key.C)) BackToCheckpoint();

            if (pendingRespawn) Respawn();
            if (sausage.IsHeld && Time.time >= dropAt) sausage.Release();
            PushIfStalled();
        }

        // The sausage can balance on a bumper or hang over the end of a ramp, so it gets a small push.
        // It may rest on the two trays and on a raised flipper.
        void PushIfStalled()
        {
            Vector2 at = sausage.Center;
            bool mayRest = sunk || sausage.IsHeld || (checkpoint == 0 && at.y > 0f) ||
                           (checkpoint == 2 && at.x > 4.3f && at.y > RoomTop - 4.6f);
            foreach (var p in tapper.parts) mayRest |= p.IsHeld;

            if (mayRest || sausage.MaxSpeed > 0.4f) stalledFor = 0f;
            else stalledFor += Time.deltaTime;

            if (stalledFor < stallSeconds) return;
            stalledFor = 0f;
            pushSide = -pushSide;
            sausage.Push(new Vector2(2f * pushSide, 1f));
        }

        void BackToCheckpoint()
        {
            if (!sunk) Respawn();
        }

        // ------------------------------------------------------------------
        // Camera and screen
        // ------------------------------------------------------------------

        void SetUpCamera()
        {
            // At least 16 units tall, and always wide enough for the whole course (also on a tall phone screen).
            cam.orthographicSize = Mathf.Max(8f, 7.6f / cam.aspect);
            var follow = cam.gameObject.AddComponent<FollowCamera>();
            follow.fixedX = CameraX;
            follow.maxY = 0f;
            follow.minY = LastTop - 12f;
            follow.Target = CameraTarget;
        }

        Vector2? CameraTarget()
        {
            if (!sausage.Exists) return null;
            var c = sausage.Center;
            // The puzzle room stays still on the screen, so the player can look at all of it.
            if (c.y < RoomTop + 1f && c.y > LastTop + 0.5f) c.y = RoomTop - 5.2f;
            return c;
        }

        const float ButtonWidth = 190f;
        const float ButtonHeight = 44f;

        static Rect ButtonRect(int index)
        {
            float w = Screen.width / (Screen.height / 720f);
            return new Rect(w - ButtonWidth - 10f, 10f + index * (ButtonHeight + 8f), ButtonWidth, ButtonHeight);
        }

        // OnGUI gets no clicks when only the new Input System is on, so the two buttons are checked here.
        bool PressScreenButton(Vector2 screen)
        {
            float scale = Screen.height / 720f;
            var p = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            if (ButtonRect(0).Contains(p)) { BackToCheckpoint(); return true; }
            if (ButtonRect(1).Contains(p)) { Restart(); return true; }
            return false;
        }

        protected override string HudText()
        {
            float t = sunk ? sunkTime : (runStart >= 0f ? Time.time - runStart : 0f);
            return Hint() + "\nTime " + t.ToString("0.0") + " s    Misses " + misses + (sunk ? "    SUNK!" : "");
        }

        string Hint()
        {
            if (sunk) return "Done. Press RESTART to play again.";
            switch (checkpoint)
            {
                case 0: return "Yellow parts move when you tap them. Tap the trapdoor. Then tap the flippers.";
                case 1: return "Tap the flippers. Aim for the lane on the right.";
                case 2:
                    return linkedRamps
                        ? "Take your time. One tap turns both ramps. The gates close again. Do not rest on the grill."
                        : "Take your time. Tap the ramps and the gates. Do not rest on the grill.";
                default: return "Tap the lid to open the bun. Flip the sausage in before it closes.";
            }
        }

        protected override void OnGUI()
        {
            base.OnGUI();
            foreach (var p in tapper.parts)
                if (!string.IsNullOrEmpty(p.label))
                    LabelAtWorld((Vector2)p.transform.position + p.labelOffset, p.label);
            if (grill != null) LabelAtWorld(grill.transform.position + Vector3.down * 0.5f, "GRILL");

            float scale = Screen.height / 720f;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
            GUI.Box(ButtonRect(0), "BACK TO CHECKPOINT", style);
            GUI.Box(ButtonRect(1), "RESTART", style);
            GUI.matrix = old;
        }

        // ------------------------------------------------------------------
        // Course build
        // ------------------------------------------------------------------

        static readonly Color WallColor = Greybox.Hex("#8C86A8");
        static readonly Color SlideColor = Greybox.Hex("#B9A8E0");
        static readonly Color TapColor = Greybox.Hex("#FFD27A");      // everything yellow can be tapped
        static readonly Color BumperColor = Greybox.Hex("#FF9DB5");
        static readonly Color DangerColor = Greybox.Hex("#E2586A");
        static readonly Color GrillColor = Greybox.Hex("#E8894A");
        static readonly Color CheckpointColor = Greybox.Hex("#7FD8BE");
        static readonly Color BunColor = Greybox.Hex("#E8B070");
        static readonly Color BackColor = Greybox.Hex("#34304A");

        void BuildCourse()
        {
            float bottom = LastTop - 22.9f;
            Block("BG", Left, Right, bottom, 5f, BackColor, false, Greybox.BackgroundOrder);
            Block("Wall Left", Left - Wall, Left, bottom, 5f, WallColor);
            Block("Wall Right", Right, Right + Wall, bottom, 5f, WallColor);
            Block("Ceiling", Left - Wall, Right + Wall, 4.5f, 5f, WallColor);

            BuildFirstSlide();
            BuildPuzzleRoom();
            BuildLastSlide();

            Zone("Out Of Bounds", -40f, 40f, bottom - 14f, bottom - 10f, DangerColor, false)
                .OnEnter += c => { if (sausage.Owns(c)) Miss("Out of bounds!"); };
        }

        void BuildFirstSlide()
        {
            // Start tray. The floor is the trapdoor. It slides left into the wall.
            Block("Start Tray Side", -1.2f, -0.9f, 0.4f, 2.4f, WallColor);
            var trapdoor = Gate("Trapdoor", new Vector2(-3.1f, 0.4f), new Vector2(3.8f, 0.4f), new Vector2(-3.9f, 0f),
                trapdoorSeconds, "TAP", Key.Space);
            trapdoor.OnPressed += () => { if (runStart < 0f) runStart = Time.time; };

            // The chute is x = -5 to 5. The lane on the right (5.5 to 8.5) goes to the puzzle room.
            Block("Chute Right Upper", 5f, 5.5f, -19.5f, 4.5f, WallColor);
            Block("Fill Right", 5.5f, Right, -19.5f, 4.5f, WallColor);
            Slide("Ramp", new Vector2(Left, -2.5f), new Vector2(1.5f, -6f));
            Reached("Checkpoint 1", Left, 5f, -9.2f, 1);

            MakeBumper(new Vector2(-2f, -12f));
            MakeBumper(new Vector2(2f, -12f));
            MakeBumper(new Vector2(0f, -15.5f));

            FlipperPair("Flipper 1", 0f, -25.8f, true);

            Zone("Drain", Left, 5f, -29.4f, -28.6f, DangerColor)
                .OnEnter += c => { if (sausage.Owns(c)) Miss("Drained!"); };
            Block("Drain Floor", Left, 5.5f, RoomTop, -29.4f, WallColor);
        }

        void BuildPuzzleRoom()
        {
            const float T = RoomTop;

            // Lane from the first slide, then the tray where the sausage rests.
            Block("Lane Inner Wall", 5f, 5.5f, T - 1f, -22.6f, WallColor);
            Reached("Checkpoint 2", 5.5f, Right, T - 0.6f, 2);
            Slide("Tray", new Vector2(Right, T - 3.6f), new Vector2(4.3f, T - 4.4f));
            Gate("Tray Gate", new Vector2(5.25f, T - 2.55f), new Vector2(0.4f, 3.1f), new Vector2(0f, 3.1f),
                trayGateSeconds, "GO", Key.Space);

            // Two linked ramps. They start the wrong way round for the first one.
            var upper = Ramp("Upper Ramp", new Vector2(1.9f, T - 5.9f), 5.6f, -rampAngle, rampAngle);
            var lower = Ramp("Lower Ramp", new Vector2(-0.9f, T - 9.3f), 4.2f, -rampAngle, rampAngle);
            foreach (var part in new[] { upper, lower })
            {
                var own = part.GetComponent<RotatingRamp>();
                part.OnPressed += () =>
                {
                    if (linkedRamps) foreach (var r in ramps) r.Toggle();
                    else own.Toggle();
                };
            }
            // One key press must turn linked ramps once, so only the upper ramp has a key then.
            upper.keys = new[] { Key.Q };
            lower.keys = linkedRamps ? new Key[0] : new[] { Key.W };

            // Wrong way 1: the fryer on the right.
            Block("Fryer Wall", 4.3f, 4.6f, T - 9f, T - 7.4f, WallColor);
            Block("Fryer Floor", 4.3f, Right, T - 9.3f, T - 9f, WallColor);
            Pit("Fryer", 4.6f, Right, T - 9f, T - 8.2f);

            // Wrong way 2: the pit on the left. The guide keeps a flying sausage on the lower ramp.
            Slide("Guide", new Vector2(Left, T - 6f), new Vector2(-2.7f, T - 7.5f));
            Pit("Pit", Left, -1.3f, T - 13f, T - 12.2f);
            Block("Pit Wall", -1.3f, -1f, T - 13f, T - 11.2f, WallColor);

            // Right way: slide, grill, exit gate.
            Slide("Slide", new Vector2(-1.2f, T - 11.3f), new Vector2(3f, T - 12.3f));
            var g = Greybox.Segment("Grill", levelRoot, new Vector2(3f, T - 12.3f), new Vector2(5f, T - 12.7f), 0.3f,
                GrillColor, Greybox.Slippery);
            grill = g.AddComponent<Grill>();
            grill.burnSeconds = grillBurnSeconds;
            grill.graceSeconds = 0.3f;
            grill.IsSausage = c => sausage.Owns(c);
            grill.OnBurn += () => Miss("Burnt on the grill!");
            Gate("Exit Gate", new Vector2(5.2f, T - 10.95f), new Vector2(0.4f, 3.3f),
                new Vector2(0f, -3.7f), exitGateSeconds, "GATE", Key.E);
            Slide("Exit Lip", new Vector2(5f, T - 12.7f), new Vector2(5.8f, T - 13f));
            Block("Room Floor", Left, 5.4f, T - 13.6f, T - 12.9f, WallColor);
        }

        void BuildLastSlide()
        {
            const float S = LastTop;
            // The chute is x = -1.5 to 8.5. The bun is in the lane on the left (-5 to -2).
            // The exit gate slides down behind this wall.
            Block("Exit Chute Wall", 5f, 5.4f, S - 2f, S + 0.9f, WallColor);
            Reached("Checkpoint 3", 5.4f, Right, S + 0.5f, 3);
            Slide("Entry Slide", new Vector2(Right, S - 3f), new Vector2(4.5f, S - 5f));
            MakeBumper(new Vector2(1.2f, S - 7.5f));
            MakeBumper(new Vector2(4.5f, S - 8.5f));

            const float F = S - 18.5f;
            FlipperPair("Flipper 2", 3.5f, F, false);

            Block("Bun Wall Upper", -2f, -1.5f, F + 6.3f, S - 0f, WallColor);
            Block("Fill Left", Left, -2f, F + 6.8f, S, WallColor);
            Block("Bun Lane Roof", Left, -1.5f, F + 6.3f, F + 6.8f, WallColor);
            Block("Bun Wall Lower", -2f, -1.5f, F - 4f, F + 3.2f, WallColor);
            Block("Bun Floor", Left, -2f, F + 0.4f, F + 0.8f, WallColor);
            Block("Bun", Left + 0.2f, -2.2f, F + 0.8f, F + 1.6f, BunColor, false);
            Zone("Goal", Left, -2f, F + 0.8f, F + 2f, BunColor, false)
                .OnEnter += c => { if (sausage.Owns(c)) Sink(); };
            Gate("Bun Lid", new Vector2(-1.75f, F + 4.75f), new Vector2(0.4f, 3.1f),
                new Vector2(0f, 3.1f), bunLidSeconds, "LID", Key.E);

            Zone("Last Drain", -1.5f, Right, F - 3.6f, F - 2.8f, DangerColor)
                .OnEnter += c => { if (sausage.Owns(c)) Miss("Drained!"); };
            Block("Bottom", Left, Right, F - 4.4f, F - 3.6f, WallColor);
        }

        // ------------------------------------------------------------------
        // Part helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Two flippers in a 10 wide chute with a side opening above them.
        /// The opening is on the right if openRight is true, else on the left.
        /// </summary>
        void FlipperPair(string name, float centerX, float y, bool openRight)
        {
            const float pivot = 3.35f;
            const float half = 5f;
            float open = openRight ? 1f : -1f;

            // Roof over the opening. It keeps a falling sausage out and guides a flipped one in.
            Greybox.Segment("Opening Roof", levelRoot, new Vector2(centerX + open * half, y + 7.8f),
                new Vector2(centerX + open * 2.8f, y + 6.4f), 0.3f, WallColor, Greybox.Slippery);

            // Post in the middle. A sausage that falls straight down lands on a flipper, not in the drain.
            Greybox.Disc("Post", levelRoot, new Vector2(centerX, y + postHeight), 1f, WallColor);

            // Sill of the opening. It slopes away from the flippers, so the sausage does not stop on it.
            Slide("Opening Sill", new Vector2(centerX + open * half, y + 3.2f),
                new Vector2(centerX + open * (half + 0.7f), y + 2.7f));

            // Slides from the walls to the flippers.
            Slide("Inlane Closed Side", new Vector2(centerX - open * half, y + 3.8f),
                new Vector2(centerX - open * (pivot + 0.15f), y + 0.2f));
            Slide("Inlane Open Side", new Vector2(centerX + open * half, y + 3.2f),
                new Vector2(centerX + open * (pivot + 0.15f), y + 0.2f));

            MakeFlipper(name + " Left", new Vector2(centerX - pivot, y), true, Key.A, Key.LeftArrow);
            MakeFlipper(name + " Right", new Vector2(centerX + pivot, y), false, Key.D, Key.RightArrow);
        }

        void MakeFlipper(string name, Vector2 pivot, bool isLeft, params Key[] keys)
        {
            TapPart part = null;
            var f = Flipper.Create(name, levelRoot, pivot, isLeft, flipperLength, flipperRestDown, flipperActiveUp,
                TapColor, () => part.IsHeld);
            f.upSpeed = flipperUpSpeed;
            f.downSpeed = flipperDownSpeed;
            // Flippers need fast taps, so their tap area is large.
            part = Tappable(f.gameObject, "", 1.5f, keys);
        }

        TapPart Gate(string name, Vector2 center, Vector2 size, Vector2 openOffset, float seconds, string label,
            params Key[] keys)
        {
            var go = Greybox.Box(name, levelRoot, center, size, 0f, TapColor, true, false, null,
                Greybox.ShapeOrder - 2);
            go.AddComponent<Rigidbody2D>();
            var gate = go.AddComponent<TimedGate>();
            gate.openOffset = openOffset;
            gate.openSeconds = seconds;
            // Do not close on the sausage. It could lift it or pin it.
            gate.IsBlocked = () => sausage.IsInBox(gate.ClosedPosition, size + new Vector2(0.7f, 0.7f));
            gates.Add(gate);
            var part = Tappable(go, label, 0.7f, keys);
            part.OnPressed += gate.Open;
            return part;
        }

        TapPart Ramp(string name, Vector2 pivot, float length, float startAngle, float otherAngle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(levelRoot, false);
            go.transform.localPosition = pivot;
            go.AddComponent<Rigidbody2D>();
            Greybox.Box("Plank", go.transform, Vector2.zero, new Vector2(length, 0.3f), 0f, TapColor, true, false,
                Greybox.Slippery);
            Greybox.Disc("Hinge", go.transform, Vector2.zero, 0.35f, WallColor, false);
            var ramp = go.AddComponent<RotatingRamp>();
            ramp.angleA = startAngle;
            ramp.angleB = otherAngle;
            ramps.Add(ramp);
            return Tappable(go, "", 0.6f);
        }

        TapPart Tappable(GameObject go, string label, float padding, params Key[] keys)
        {
            var part = go.AddComponent<TapPart>();
            part.label = label;
            part.tapPadding = padding;
            part.keys = keys;
            tapper.parts.Add(part);
            return part;
        }

        void Block(string name, float x0, float x1, float y0, float y1, Color color, bool solid = true,
            int order = Greybox.ShapeOrder)
        {
            Greybox.Box(name, levelRoot, new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f),
                new Vector2(x1 - x0, y1 - y0), 0f, color, solid, false, null, order);
        }

        void Slide(string name, Vector2 a, Vector2 b)
        {
            Greybox.Segment(name, levelRoot, a, b, 0.3f, SlideColor, Greybox.Slippery);
        }

        void MakeBumper(Vector2 pos)
        {
            Greybox.Disc("Bumper", levelRoot, pos, 1.6f, BumperColor).AddComponent<Bumper>().kick = bumperKick;
        }

        TriggerZone Zone(string name, float x0, float x1, float y0, float y1, Color color, bool visible = true)
        {
            return Greybox.Zone(name, levelRoot, new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f),
                new Vector2(x1 - x0, y1 - y0), color, visible);
        }

        void Pit(string name, float x0, float x1, float y0, float y1)
        {
            Zone(name, x0, x1, y0, y1, DangerColor)
                .OnEnter += c => { if (sausage.Owns(c)) Miss("Into the " + name.ToLowerInvariant() + "!"); };
        }

        void Reached(string name, float x0, float x1, float y, int index)
        {
            Zone(name, x0, x1, y - 0.12f, y + 0.12f, CheckpointColor)
                .OnEnter += c => { if (sausage.Owns(c)) Reach(index); };
        }
    }
}
