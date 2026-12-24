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
    /// Big taps: the screen is cut into a few large areas, and each area moves one part of the section
    /// that the sausage is in. The other yellow parts are dark and do nothing.
    /// Tomato sauce is slippery, mustard is bouncy, and cheese is sticky. Cheese on a ceiling holds the
    /// sausage, time slows down, and a tap throws it along the dots.
    ///
    /// Keys are an extra: A / D flippers, Space trapdoor and tray gate, Q ramps, E exit gate and bun lid,
    /// F throw from the cheese, C back to checkpoint, R restart.
    /// </summary>
    public class CourseRun : V2TestBase
    {
        [Header("Taps")]
        [Tooltip("On: tap a large area of the screen. Off: tap the part itself.")]
        [SerializeField] bool bigTaps = true;
        [Tooltip("The puzzle room ignores big taps for this long, so a late flipper tap cannot open its gate.")]
        [SerializeField] float roomTapDelay = 0.7f;

        [Header("Tomato sauce (slippery)")]
        [SerializeField] float tomatoFriction = 0f;
        [SerializeField] float tomatoPull = 14f;
        [SerializeField] float tomatoMaxSpeed = 14f;

        [Header("Mustard (bouncy)")]
        [SerializeField] float mustardSpring = 10f;
        [SerializeField] float mustardCooldown = 0.25f;

        [Header("Cheese (sticky)")]
        [SerializeField] float cheeseCreep = 1.8f;
        [SerializeField] float cheeseLowerSpeed = 1f;
        [SerializeField] float cheeseStretch = 2.8f;
        [SerializeField] float cheeseGrabSeconds = 0.35f;
        [SerializeField] float cheeseRestSeconds = 1f;
        [Tooltip("Speed of the catapult: sideways and up.")]
        [SerializeField] Vector2 flingSpeed = new Vector2(12f, 3f);
        [Tooltip("Game speed while the catapult is ready.")]
        [Range(0.1f, 1f)]
        [SerializeField] float catapultTimeScale = 0.4f;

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
        readonly List<Sauce> sauces = new List<Sauce>();
        readonly List<CheeseCeiling> ceilings = new List<CheeseCeiling>();
        Grill grill;
        SlowMotion slow;
        SpriteRenderer background;

        struct TapArea
        {
            public TapPart part;
            /// <summary>In screen pixels. Y goes up.</summary>
            public Rect rect;
        }

        readonly List<TapArea> areas = new List<TapArea>();
        readonly TapPart[] flippers = new TapPart[4];   // first left, first right, last left, last right
        TapPart trapdoor, trayGate, exitGate, bunLid, upperRamp, lowerRamp, catapult;
        int roomSpawn = -1;
        float roomSince;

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
            tapper.PickPart = PickPart;
            slow = gameObject.AddComponent<SlowMotion>();
            slow.slowScale = catapultTimeScale;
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
            slow.ResetNow();
            // The cheese must let go before the old sausage is removed.
            foreach (var c in ceilings) c.ResetCheese();
            foreach (var x in sauces) x.ResetSauce();
            foreach (var g in gates) g.ResetClosed();
            grill.ResetHeat();
            var start = checkpoints[checkpoint];
            var head = start.head;
            // A drop that starts at the same spot always falls the same way. Move it a little after each miss,
            // so one unlucky path does not repeat.
            if (start.autoDrop) head.x += (misses % 3 - 1) * 0.35f;
            sausage.Spawn(head, start.autoDrop);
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

            var held = HoldingCeiling();
            slow.Wanted = held != null && held.CanFling;
            background.color = Color.Lerp(BackColor, DarkBackColor, slow.Amount01);
            if (sausage.Exists) catapult.transform.position = sausage.Center;
            UpdateAreas();
        }

        CheeseCeiling HoldingCeiling()
        {
            foreach (var c in ceilings)
                if (c.IsHolding) return c;
            return null;
        }

        void Fling()
        {
            var held = HoldingCeiling();
            if (held != null) held.Fling();
        }

        // ------------------------------------------------------------------
        // Big taps
        // ------------------------------------------------------------------

        // The first area that holds the tap wins. OnGUI draws lines from the same list.
        void UpdateAreas()
        {
            areas.Clear();
            if (bigTaps) FillAreas();
            foreach (var p in tapper.parts) p.dimmed = bigTaps && !IsLive(p);
        }

        void FillAreas()
        {
            float w = Screen.width, h = Screen.height;
            if (sunk || !sausage.Exists) return;
            if (checkpoint == 0 && sausage.Center.y > 0f)
            {
                AddArea(trapdoor, 0f, w, 0f, h);
                return;
            }

            // While the cheese holds the sausage, a tap anywhere is the catapult, so it cannot move a flipper.
            var held = HoldingCeiling();
            if (held != null && !held.CanFling) return;

            if (checkpoint < 2)
            {
                if (held != null) AddArea(catapult, 0f, w, 0f, h);
                else AddFlipperAreas(0, 0f);
            }
            else if (checkpoint == 2)
            {
                if (roomSpawn != sausage.SpawnCount)
                {
                    roomSpawn = sausage.SpawnCount;
                    roomSince = Time.time;
                }
                if (Time.time - roomSince < roomTapDelay) return;
                float x = ScreenX(4.2f), y = Mathf.Clamp(ScreenY(RoomTop - 6.7f), 0f, h);
                AddArea(upperRamp, 0f, x, 0f, h);
                AddArea(trayGate, x, w, y, h);
                AddArea(exitGate, x, w, 0f, y);
            }
            else
            {
                // The lid has the top left, once it is on the screen.
                if (ScreenY(bunLid.transform.position.y) > 0f)
                    AddArea(bunLid, 0f, ScreenX(0.5f), h * 0.5f - 3.6f * h / (2f * cam.orthographicSize), h);
                if (held != null) AddArea(catapult, 0f, w, 0f, h);
                else AddFlipperAreas(2, 3.5f);
            }
        }

        // Split between the two flippers, not in the middle of the screen, so a tap on a flipper moves that flipper.
        void AddFlipperAreas(int first, float centerX)
        {
            float x = ScreenX(centerX);
            AddArea(flippers[first], 0f, x, 0f, Screen.height);
            AddArea(flippers[first + 1], x, Screen.width, 0f, Screen.height);
        }

        void AddArea(TapPart part, float x0, float x1, float y0, float y1)
        {
            areas.Add(new TapArea { part = part, rect = Rect.MinMaxRect(x0, y0, x1, y1) });
        }

        float ScreenX(float worldX) => cam.WorldToScreenPoint(new Vector3(worldX, 0f, 0f)).x;
        float ScreenY(float worldY) => cam.WorldToScreenPoint(new Vector3(0f, worldY, 0f)).y;

        // One tap turns both ramps, so both count as live.
        bool IsLive(TapPart part)
        {
            foreach (var a in areas)
                if (a.part == part || (linkedRamps && a.part == upperRamp && part == lowerRamp)) return true;
            // Ramps that turn alone need a tap on the ramp itself.
            return !linkedRamps && part == lowerRamp && areas.Count > 0 && areas[0].part == upperRamp;
        }

        TapPart PickPart(Vector2 screen)
        {
            Vector2 world = tapper.ToWorld(screen);
            var held = HoldingCeiling();
            bool canFling = held != null && held.CanFling;

            if (!bigTaps)
            {
                var near = tapper.PartAt(world);
                float d = canFling ? sausage.DistanceTo(world) : float.MaxValue;
                return d <= 1.2f && (near == null || d < near.DistanceTo(world)) ? catapult : near;
            }

            UpdateAreas();
            // A tap right on a live part always moves that part.
            TapPart best = null;
            float bestDistance = 0.4f;
            foreach (var p in tapper.parts)
            {
                if (!IsLive(p)) continue;
                float d = p == catapult ? sausage.DistanceTo(world) : p.DistanceTo(world);
                if (d >= bestDistance) continue;
                best = p;
                bestDistance = d;
            }
            if (best != null) return best;

            foreach (var a in areas)
                if (a.rect.Contains(screen)) return a.part;
            return null;
        }

        // The sausage can balance on a bumper or hang over the end of a ramp, so it gets a small push.
        // It may rest on the two trays and on a raised flipper.
        void PushIfStalled()
        {
            Vector2 at = sausage.Center;
            bool mayRest = sunk || sausage.IsHeld || HoldingCeiling() != null || (checkpoint == 0 && at.y > 0f) ||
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
            follow.useRealTime = true;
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

        const float ButtonHeight = 44f;
        const float NarrowWidth = 660f;

        // The layout is 720 units tall on a wide screen. On a tall phone it is 450 units wide instead,
        // with the buttons on top and the text box below them.
        protected override float GuiScale => Mathf.Min(Screen.height / 720f, Screen.width / 450f);
        protected override float LabelScale => Mathf.Max(1f, GuiScale);

        bool IsNarrow => Screen.width / GuiScale < NarrowWidth;

        /// <summary>Space for a camera notch, in layout units.</summary>
        float TopInset => Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / GuiScale;

        protected override Rect HudBox(float w)
        {
            return IsNarrow ? new Rect(10f, TopInset + ButtonHeight + 18f, w - 20f, 0f)
                : new Rect(10f, TopInset + 10f, 430f, 0f);
        }

        protected override float MessageTop => TopInset + (IsNarrow ? 190f : 90f);

        Rect ButtonRect(int index)
        {
            float w = Screen.width / GuiScale;
            if (IsNarrow)
            {
                float half = (w - 30f) * 0.5f;
                return new Rect(10f + index * (half + 10f), TopInset + 10f, half, ButtonHeight);
            }
            return new Rect(w - 200f, TopInset + 10f + index * (ButtonHeight + 8f), 190f, ButtonHeight);
        }

        // OnGUI gets no clicks when only the new Input System is on, so the two buttons are checked here.
        bool PressScreenButton(Vector2 screen)
        {
            float scale = GuiScale;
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
            if (HoldingCeiling() != null)
            {
                if (!bigTaps) return "Tap the sausage to throw it along the dots.";
                return checkpoint == 3
                    ? "Open the lid at the top left. Then tap anywhere else to throw the sausage along the dots."
                    : "Tap anywhere to throw the sausage along the dots. Wait, and the cheese lowers it.";
            }
            if (bigTaps) return BigTapHint();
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

        string BigTapHint()
        {
            switch (checkpoint)
            {
                case 0:
                    return sausage.Center.y > 0f
                        ? "Tap anywhere to drop the sausage."
                        : "Tap the left or right side to move a flipper. Tomato sauce is slippery. Mustard is bouncy.";
                case 1:
                    return "Tap the left or right side to move a flipper. Aim for the lane on the right. Cheese holds the sausage.";
                case 2:
                    return linkedRamps
                        ? "Left side turns both ramps. Top right is GO. Bottom right is GATE. Do not rest on the grill."
                        : "Tap the ramps. Top right is GO. Bottom right is GATE. Do not rest on the grill.";
                default:
                    return "Top left opens the lid. The sides move the flippers. Mustard bounces.";
            }
        }

        // Thin lines between the tap areas.
        void DrawAreaLines()
        {
            float t = Mathf.Max(1f, 1.5f * GuiScale);
            GUI.color = new Color(1f, 0.82f, 0.48f, 0.4f);
            foreach (var a in areas)
            {
                var r = a.rect;
                float top = Screen.height - r.yMax;
                if (r.xMax < Screen.width - 1f) GUI.DrawTexture(new Rect(r.xMax, top, t, r.height), Texture2D.whiteTexture);
                if (r.yMin > 1f) GUI.DrawTexture(new Rect(r.xMin, Screen.height - r.yMin, r.width, t), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        protected override void OnGUI()
        {
            if (tapper == null) return;
            DrawAreaLines();
            foreach (var p in tapper.parts)
                if (!string.IsNullOrEmpty(p.label) && !p.dimmed)
                    LabelAtWorld((Vector2)p.transform.position + p.labelOffset, p.label, TapColor);
            base.OnGUI();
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
        static readonly Color DarkBackColor = Greybox.Hex("#1B1030");
        static readonly Color TomatoColor = Greybox.Hex("#C81D0E");
        static readonly Color MustardColor = Greybox.Hex("#B98900");
        static readonly Color CheeseColor = Greybox.Hex("#FF8A1F");
        static readonly Color CheeseHoleColor = Greybox.Hex("#B8540A");

        void BuildCourse()
        {
            float bottom = LastTop - 22.9f;
            background = Block("BG", Left, Right, bottom, 5f, BackColor, false, Greybox.BackgroundOrder)
                .GetComponent<SpriteRenderer>();
            Block("Wall Left", Left - Wall, Left, bottom, 5f, WallColor);
            Block("Wall Right", Right, Right + Wall, bottom, 5f, WallColor);
            Block("Ceiling", Left - Wall, Right + Wall, 4.5f, 5f, WallColor);

            BuildFirstSlide();
            BuildPuzzleRoom();
            BuildLastSlide();

            // The catapult has no shape of its own. PickPart sends taps to it.
            var go = new GameObject("Catapult");
            go.transform.SetParent(levelRoot, false);
            catapult = Tappable(go, "", 0f, Key.F);
            catapult.OnPressed += Fling;

            Zone("Out Of Bounds", -40f, 40f, bottom - 14f, bottom - 10f, DangerColor, false)
                .OnEnter += c => { if (sausage.Owns(c)) Miss("Out of bounds!"); };
        }

        void BuildFirstSlide()
        {
            // Start tray. The floor is the trapdoor. It slides left into the wall.
            Block("Start Tray Side", -1.2f, -0.9f, 0.4f, 2.4f, WallColor);
            trapdoor = Gate("Trapdoor", new Vector2(-3.1f, 0.4f), new Vector2(3.8f, 0.4f), new Vector2(-3.9f, 0f),
                trapdoorSeconds, "TAP", Key.Space);
            trapdoor.OnPressed += () => { if (runStart < 0f) runStart = Time.time; };

            // The chute is x = -5 to 5. The lane on the right (5.5 to 8.5) goes to the puzzle room.
            Block("Chute Right Upper", 5f, 5.5f, -19.5f, 4.5f, WallColor);
            Block("Fill Right", 5.5f, Right, -19.5f, 4.5f, WallColor);
            SauceSlide("Ramp", SauceKind.Tomato, new Vector2(Left, -2.5f), new Vector2(1.5f, -6f));
            Reached("Checkpoint 1", Left, 5f, -9.2f, 1);

            MakeBumper(new Vector2(-2f, -12f));
            MakeBumper(new Vector2(2f, -12f));
            MakeBumper(new Vector2(0f, -15.5f));

            FlipperPair("Flipper 1", 0f, -25.8f, true, 0);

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
            trayGate = Gate("Tray Gate", new Vector2(5.25f, T - 2.55f), new Vector2(0.4f, 3.1f), new Vector2(0f, 3.1f),
                trayGateSeconds, "GO", Key.Space);

            // Two linked ramps. They start the wrong way round for the first one.
            upperRamp = Ramp("Upper Ramp", new Vector2(1.9f, T - 5.9f), 5.6f, -rampAngle, rampAngle);
            lowerRamp = Ramp("Lower Ramp", new Vector2(-0.9f, T - 9.3f), 4.2f, -rampAngle, rampAngle);
            foreach (var part in new[] { upperRamp, lowerRamp })
            {
                var own = part.GetComponent<RotatingRamp>();
                part.OnPressed += () =>
                {
                    if (!linkedRamps)
                    {
                        own.Toggle();
                        return;
                    }
                    foreach (var r in ramps) r.Toggle();
                    upperRamp.Flash();
                    lowerRamp.Flash();
                };
            }
            // One key press must turn linked ramps once, so only the upper ramp has a key then.
            upperRamp.keys = new[] { Key.Q };
            lowerRamp.keys = linkedRamps ? new Key[0] : new[] { Key.W };

            // Wrong way 1: the fryer on the right.
            Block("Fryer Wall", 4.3f, 4.6f, T - 9f, T - 7.4f, WallColor);
            Block("Fryer Floor", 4.3f, Right, T - 9.3f, T - 9f, WallColor);
            Pit("Fryer", 4.6f, Right, T - 9f, T - 8.2f);

            // Wrong way 2: the pit on the left. The guide keeps a flying sausage on the lower ramp.
            SauceSlide("Guide", SauceKind.Tomato, new Vector2(Left, T - 6f), new Vector2(-2.7f, T - 7.5f));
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
            exitGate = Gate("Exit Gate", new Vector2(5.2f, T - 10.95f), new Vector2(0.4f, 3.3f),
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
            SauceSlide("Entry Slide", SauceKind.Tomato, new Vector2(Right, S - 3f), new Vector2(4.5f, S - 5f));
            MakeBumper(new Vector2(1.2f, S - 7.5f));
            MakeBumper(new Vector2(4.5f, S - 8.5f));

            const float F = S - 18.5f;
            FlipperPair("Flipper 2", 3.5f, F, false, 2);

            Block("Bun Wall Upper", -2f, -1.5f, F + 6.3f, S - 0f, WallColor);
            Block("Fill Left", Left, -2f, F + 6.8f, S, WallColor);
            Block("Bun Lane Roof", Left, -1.5f, F + 6.3f, F + 6.8f, WallColor);
            Block("Bun Wall Lower", -2f, -1.5f, F - 4f, F + 3.2f, WallColor);
            Block("Bun Floor", Left, -2f, F + 0.4f, F + 0.8f, WallColor);
            Block("Bun", Left + 0.2f, -2.2f, F + 0.8f, F + 1.6f, BunColor, false);
            Zone("Goal", Left, -2f, F + 0.8f, F + 2f, BunColor, false)
                .OnEnter += c => { if (sausage.Owns(c)) Sink(); };
            bunLid = Gate("Bun Lid", new Vector2(-1.75f, F + 4.75f), new Vector2(0.4f, 3.1f),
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
        void FlipperPair(string name, float centerX, float y, bool openRight, int index)
        {
            const float pivot = 3.35f;
            const float half = 5f;
            float open = openRight ? 1f : -1f;

            // Roof over the opening. It keeps a falling sausage out and guides a flipped one in.
            // The first one has mustard on top.
            Vector2 roofA = new Vector2(centerX + open * half, y + 7.8f), roofB = new Vector2(centerX + open * 2.8f, y + 6.4f);
            if (openRight) SauceSlide("Opening Roof", SauceKind.Mustard, roofA, roofB, WallColor);
            else Greybox.Segment("Opening Roof", levelRoot, roofA, roofB, 0.3f, WallColor, Greybox.Slippery);

            // Cheese ceiling on the other side. It throws towards the opening.
            CheeseBar("Cheese Ceiling", new Vector2(centerX - open * half, y + 7.8f),
                new Vector2(centerX - open * 2.8f, y + 6.4f), open);

            // Post in the middle. A sausage that falls straight down lands on a flipper, not in the drain.
            Greybox.Disc("Post", levelRoot, new Vector2(centerX, y + postHeight), 1f, WallColor);

            // Sill of the opening. It slopes away from the flippers, so the sausage does not stop on it.
            Slide("Opening Sill", new Vector2(centerX + open * half, y + 3.2f),
                new Vector2(centerX + open * (half + 0.7f), y + 2.7f));

            // Slides from the walls to the flippers.
            // Cheese makes the first flipper shot slow. Mustard throws the sausage towards the bun.
            SauceSlide("Inlane Closed Side", openRight ? SauceKind.Cheese : SauceKind.Mustard, new Vector2(centerX - open * half, y + 3.8f),
                new Vector2(centerX - open * (pivot + 0.15f), y + 0.2f));
            Slide("Inlane Open Side", new Vector2(centerX + open * half, y + 3.2f),
                new Vector2(centerX + open * (pivot + 0.15f), y + 0.2f));

            flippers[index] = MakeFlipper(name + " Left", new Vector2(centerX - pivot, y), true, Key.A, Key.LeftArrow);
            flippers[index + 1] = MakeFlipper(name + " Right", new Vector2(centerX + pivot, y), false, Key.D, Key.RightArrow);
        }

        TapPart MakeFlipper(string name, Vector2 pivot, bool isLeft, params Key[] keys)
        {
            TapPart part = null;
            var f = Flipper.Create(name, levelRoot, pivot, isLeft, flipperLength, flipperRestDown, flipperActiveUp,
                TapColor, () => part.IsHeld);
            f.upSpeed = flipperUpSpeed;
            f.downSpeed = flipperDownSpeed;
            // Flippers need fast taps, so their tap area is large.
            part = Tappable(f.gameObject, "", 1.5f, keys);
            Glow(part, f.transform, new Vector2((isLeft ? 1f : -1f) * flipperLength * 0.5f, 0f),
                new Vector2(flipperLength, 0.32f));
            return part;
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
            Glow(part, go.transform, Vector2.zero, size);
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
            var part = Tappable(go, name == "Upper Ramp" && linkedRamps ? "TURN" : "", 0.6f);
            Glow(part, go.transform, Vector2.zero, new Vector2(length, 0.3f));
            return part;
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

        // A soft light behind a part that can be tapped now. Center is in the space of the part.
        void Glow(TapPart part, Transform parent, Vector2 center, Vector2 size)
        {
            const float edge = 0.44f;
            var scale = parent.localScale;
            var color = TapColor;
            color.a = 0.35f;
            var go = Greybox.Box("Glow", parent, center,
                new Vector2((size.x + edge) / scale.x, (size.y + edge) / scale.y), 0f, color, false, false, null,
                Greybox.ShapeOrder - 3);
            part.glow = go.GetComponent<SpriteRenderer>();
        }

        // ------------------------------------------------------------------
        // Sauces
        // ------------------------------------------------------------------

        void SauceSlide(string name, SauceKind kind, Vector2 a, Vector2 b)
        {
            SauceSlide(name, kind, a, b, SlideColor);
        }

        /// <summary>A slide with sauce on its upper side.</summary>
        void SauceSlide(string name, SauceKind kind, Vector2 a, Vector2 b, Color color)
        {
            var material = Greybox.Slippery;
            if (kind == SauceKind.Tomato)
                material = new PhysicsMaterial2D("V2 Tomato") { friction = tomatoFriction, bounciness = 0f };
            var go = Greybox.Segment(name, levelRoot, a, b, 0.3f, color, material);

            Vector2 down = (a.y > b.y ? b - a : a - b).normalized;
            var up = new Vector2(-down.y, down.x);
            if (up.y < 0f) up = -up;

            var sauce = go.AddComponent<Sauce>();
            sauce.kind = kind;
            sauce.sausage = sausage;
            sauce.normal = up;
            sauce.downhill = down;
            sauce.pull = tomatoPull;
            sauce.maxPullSpeed = tomatoMaxSpeed;
            sauce.springSpeed = mustardSpring;
            sauce.springCooldown = mustardCooldown;
            sauce.creepSpeed = cheeseCreep;
            sauces.Add(sauce);

            float length = Vector2.Distance(a, b);
            var middle = (a + b) * 0.5f;
            if (kind == SauceKind.Tomato) DrawTomato(middle, down, up, length);
            else if (kind == SauceKind.Mustard) DrawMustard(sauce, middle, down, up, length);
            else DrawCheese(middle, down, up, length, 0.1f);
        }

        /// <summary>A ceiling bar with cheese under it. side is the way it throws: 1 = right, -1 = left.</summary>
        void CheeseBar(string name, Vector2 a, Vector2 b, float side)
        {
            var go = Greybox.Segment(name, levelRoot, a, b, 0.3f, WallColor, Greybox.Slippery);
            Vector2 along = (b - a).normalized;
            var under = new Vector2(-along.y, along.x);
            if (under.y > 0f) under = -under;

            var cheese = go.AddComponent<CheeseCeiling>();
            cheese.sausage = sausage;
            cheese.normal = under;
            cheese.lowerSpeed = cheeseLowerSpeed;
            cheese.maxStretch = cheeseStretch;
            cheese.grabSeconds = cheeseGrabSeconds;
            cheese.restSeconds = cheeseRestSeconds;
            cheese.flingVelocity = new Vector2(side * flingSpeed.x, flingSpeed.y);
            cheese.BuildView(levelRoot);
            ceilings.Add(cheese);
            DrawCheese((a + b) * 0.5f, along, under, Vector2.Distance(a, b), 0.3f);
        }

        const int SauceOrder = Greybox.ShapeOrder + 1;

        SpriteRenderer SauceBox(Vector2 from, Vector2 to, float thickness, Color color, int order)
        {
            Vector2 d = to - from;
            var go = Greybox.Box("Sauce", levelRoot, (from + to) * 0.5f, new Vector2(d.magnitude, thickness),
                Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, color, false, false, null, order);
            return go.GetComponent<SpriteRenderer>();
        }

        // Red with drips, and white arrows that point downhill.
        void DrawTomato(Vector2 middle, Vector2 down, Vector2 up, float length)
        {
            Vector2 half = down * (length * 0.5f);
            SauceBox(middle - half + up * 0.08f, middle + half + up * 0.08f, 0.42f, TomatoColor, SauceOrder);
            int drips = Mathf.Max(2, Mathf.RoundToInt(length / 0.55f));
            for (int i = 0; i < drips; i++)
            {
                Vector2 p = middle - half + down * (length * (i + 0.5f) / drips) - up * (0.12f + 0.16f * Mathf.Abs(Mathf.Sin(i * 2.3f + 0.6f)));
                Greybox.Disc("Drip", levelRoot, p, 0.38f, TomatoColor, false, false, SauceOrder);
            }
            for (float x = 0.5f; x < length - 0.2f; x += 0.95f)
            {
                Vector2 tip = middle - half + down * (x + 0.1f) + up * 0.08f;
                SauceBox(tip, tip - down * 0.18f + up * 0.17f, 0.09f, Color.white, SauceOrder + 1);
                SauceBox(tip, tip - down * 0.18f - up * 0.17f, 0.09f, Color.white, SauceOrder + 1);
            }
        }

        // A thick zigzag. It flashes when it throws the sausage off.
        void DrawMustard(Sauce sauce, Vector2 middle, Vector2 down, Vector2 up, float length)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(length / 0.36f));
            Vector2 last = Vector2.zero;
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = middle + down * ((length - 0.28f) * ((float)i / n - 0.5f)) + up * (i % 2 == 0 ? 0f : 0.44f);
                if (i > 0) sauce.AddFlash(SauceBox(last, p, 0.19f, MustardColor, SauceOrder));
                last = p;
            }
        }

        // Orange with round holes, and soft drips on the side that points to "to".
        void DrawCheese(Vector2 middle, Vector2 along, Vector2 to, float length, float drip)
        {
            Vector2 half = along * (length * 0.5f);
            SauceBox(middle - half + to * 0.16f, middle + half + to * 0.16f, 0.42f, CheeseColor, SauceOrder);
            int n = Mathf.Max(3, Mathf.RoundToInt(length / 0.6f));
            for (int i = 0; i < n; i++)
            {
                Vector2 p = middle - half + along * (length * (i + 0.5f) / n);
                float low = 0.26f + drip * Mathf.Abs(Mathf.Sin(i * 1.9f + 0.8f));
                Greybox.Disc("Drip", levelRoot, p + to * low, 0.46f, CheeseColor, false, false, SauceOrder);
                Greybox.Disc("Hole", levelRoot, p + to * 0.17f, i % 2 == 0 ? 0.22f : 0.14f, CheeseHoleColor, false, false,
                    SauceOrder + 1);
            }
        }

        GameObject Block(string name, float x0, float x1, float y0, float y1, Color color, bool solid = true,
            int order = Greybox.ShapeOrder)
        {
            return Greybox.Box(name, levelRoot, new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f),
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
