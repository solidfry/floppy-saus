using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// v2 first test, part 2: a greybox switch puzzle on one fixed screen.
    ///
    /// The bun sits in a room behind a gate. A ramp in the middle starts tilted the wrong way,
    /// so a drop slides into the grease pit. To solve it:
    ///   1. Press the RAMP switch so the ramp tilts right.
    ///   2. Drop the sausage onto the ramp. It slides to the grill in front of the gate.
    ///   3. Press the GATE switch in time. The gate stays open for 2.5 seconds.
    ///      If the sausage rests on the grill for 1.5 seconds, it burns.
    ///
    /// Controls: A / D or arrows to aim. Space (or a tap on empty space) to drop.
    /// Q or tap RAMP to turn the ramp. E or tap GATE to open the gate. R restarts.
    /// </summary>
    public class SwitchPuzzleTest : V2TestBase
    {
        [Header("Puzzle")]
        [SerializeField] float gateOpenSeconds = 2.5f;
        [SerializeField] float grillBurnSeconds = 1.5f;
        [SerializeField] float rampAngle = 16f;
        [SerializeField] float aimSpeed = 6f;

        const float SpawnHeadY = 3.6f;
        const float AimMinX = -5.5f;
        const float AimMaxX = 2.0f;

        RotatingRamp ramp;
        TimedGate gate;
        Grill grill;
        SwitchButton rampSwitch, gateSwitch;

        float aimX = -1f;
        int tries = 1;
        float dropTime = -1f;
        bool sunk;
        float sunkTime;
        bool pendingReset;

        void Start()
        {
            cam.orthographicSize = 5.2f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            BuildLevel();
            ResetPuzzle();
        }

        void ResetPuzzle()
        {
            pendingReset = false;
            sunk = false;
            dropTime = -1f;
            ramp.ResetToA();
            gate.ResetClosed();
            grill.ResetHeat();
            sausage.Spawn(new Vector2(aimX, SpawnHeadY), true);
        }

        void Fail(string why)
        {
            if (sunk || pendingReset) return;
            tries++;
            pendingReset = true;
            ShowMessage(why);
        }

        void Update()
        {
            if (V2Input.RestartPressed)
            {
                tries = 1;
                ResetPuzzle();
                ShowMessage("Restart");
                return;
            }

            if (pendingReset) ResetPuzzle();

            if (V2Input.KeyPressed(Key.Q)) rampSwitch.Press();
            if (V2Input.KeyPressed(Key.E)) gateSwitch.Press();

            bool dropRequest = V2Input.DropPressed;

            if (V2Input.PointerPressedThisFrame(out var screen))
            {
                Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
                SwitchButton hit = null;
                foreach (var c in Physics2D.OverlapPointAll(world))
                {
                    hit = c.GetComponent<SwitchButton>();
                    if (hit != null) break;
                }

                if (hit != null) hit.Press();
                else dropRequest = true;
            }

            if (sausage.IsHeld)
            {
                aimX = Mathf.Clamp(aimX + V2Input.AimAxis * aimSpeed * Time.deltaTime, AimMinX, AimMaxX);
                if (dropRequest)
                {
                    sausage.Release();
                    dropTime = Time.time;
                }
            }
        }

        void FixedUpdate()
        {
            if (sausage.IsHeld) sausage.MoveHeld(new Vector2(aimX, SpawnHeadY));
        }

        void Goal(Collider2D c)
        {
            if (sunk || !sausage.Owns(c)) return;
            sunk = true;
            sunkTime = dropTime >= 0f ? Time.time - dropTime : 0f;
            ShowMessage("Sunk!  Try " + tries + "  " + sunkTime.ToString("0.0") + " s", 4f);
        }

        void Pit(Collider2D c)
        {
            if (!sausage.Owns(c)) return;
            Fail("Into the grease pit!");
        }

        protected override string HudText()
        {
            string gateText = gate != null && gate.IsOpen ? "OPEN " + gate.SecondsLeft.ToString("0.0") + " s" : "closed";
            string rampText = ramp != null && ramp.AtB ? "right" : "left";
            float t = sunk ? sunkTime : (dropTime >= 0f ? Time.time - dropTime : 0f);
            return "SWITCH PUZZLE TEST\n" +
                   "A / D aim.  Space or tap empty space: drop\n" +
                   "RAMP switch: Q or tap (turns the ramp)\n" +
                   "GATE switch: E or tap (opens " + gateOpenSeconds.ToString("0.#") + " s)\n" +
                   "Do not rest on the grill. Avoid the pit.\n" +
                   "R restart\n" +
                   "Try " + tries + "   Time " + t.ToString("0.0") + " s\n" +
                   "Ramp: " + rampText + "   Gate: " + gateText + (sunk ? "   SUNK!" : "");
        }

        protected override void OnGUI()
        {
            base.OnGUI();
            if (rampSwitch != null) LabelAtWorld(rampSwitch.transform.position, rampSwitch.label);
            if (gateSwitch != null) LabelAtWorld(gateSwitch.transform.position, gateSwitch.label);
            if (grill != null) LabelAtWorld(grill.transform.position + Vector3.down * 0.5f, "GRILL");
        }

        // ------------------------------------------------------------------
        // Level build
        // ------------------------------------------------------------------

        void BuildLevel()
        {
            var t = levelRoot;
            Color wall = Greybox.Hex("#8C86A8");
            Color rampColor = Greybox.Hex("#B9A8E0");
            Color pit = Greybox.Hex("#E2586A");
            Color grillColor = Greybox.Hex("#E8894A");
            Color gateColor = Greybox.Hex("#7FD8BE");
            Color bun = Greybox.Hex("#E8B070");
            Color switchColor = Greybox.Hex("#FFD27A");
            Color bg = Greybox.Hex("#34304A");

            Greybox.Box("BG", t, Vector2.zero, new Vector2(17.5f, 10f), 0f, bg, false, false, null,
                Greybox.BackgroundOrder);

            // Frame.
            Greybox.Box("Floor", t, new Vector2(0f, -5f), new Vector2(18.5f, 0.5f), 0f, wall);
            Greybox.Box("Wall Left", t, new Vector2(-9f, 0f), new Vector2(0.5f, 12f), 0f, wall);
            Greybox.Box("Wall Right", t, new Vector2(9f, 0f), new Vector2(0.5f, 12f), 0f, wall);

            // Grease pit on the left, with a low divider wall.
            Greybox.Box("Pit Divider", t, new Vector2(-3.2f, -3.65f), new Vector2(0.3f, 2.2f), 0f, wall);
            Greybox.Zone("Grease Pit", t, new Vector2(-6.05f, -4.25f), new Vector2(5.4f, 0.9f), pit).OnEnter += Pit;

            // Rotating ramp in the middle. Starts tilted left (the wrong way).
            var rampGo = new GameObject("Rotating Ramp");
            rampGo.transform.SetParent(t, false);
            rampGo.transform.localPosition = new Vector2(-0.5f, 0.8f);
            rampGo.AddComponent<Rigidbody2D>();
            Greybox.Box("Plank", rampGo.transform, Vector2.zero, new Vector2(6f, 0.3f), 0f, rampColor, true, false,
                Greybox.Slippery);
            Greybox.Disc("Hinge", rampGo.transform, Vector2.zero, 0.35f, wall, false);
            ramp = rampGo.AddComponent<RotatingRamp>();
            ramp.angleA = rampAngle;
            ramp.angleB = -rampAngle;

            // Slide under the ramp, down to the grill.
            Greybox.Segment("Slide", t, new Vector2(-3.2f, -2.55f), new Vector2(3.0f, -3.9f), 0.3f, wall,
                Greybox.Slippery);

            // Grill in front of the gate (slopes a little toward the gate).
            var grillGo = Greybox.Segment("Grill", t, new Vector2(3.0f, -3.9f), new Vector2(4.6f, -4.2f), 0.3f,
                grillColor, Greybox.Slippery);
            grill = grillGo.AddComponent<Grill>();
            grill.burnSeconds = grillBurnSeconds;
            grill.IsSausage = c => sausage.Owns(c);
            grill.OnBurn += () => Fail("Burnt on the grill!");

            // Bun room: roof, backstop above the roof, floor and the bun.
            Greybox.Box("Roof", t, new Vector2(6.675f, -1.0f), new Vector2(4.15f, 0.3f), 0f, wall);
            Greybox.Box("Backstop", t, new Vector2(4.6f, 0.6f), new Vector2(0.3f, 3.2f), 0f, wall);
            Greybox.Segment("Bun Room Floor", t, new Vector2(4.6f, -4.2f), new Vector2(8.75f, -4.6f), 0.3f, wall,
                Greybox.Slippery);
            Greybox.Box("Bun", t, new Vector2(7.4f, -4.1f), new Vector2(2.2f, 0.5f), -5.5f, bun, false);
            Greybox.Zone("Goal", t, new Vector2(7.4f, -3.85f), new Vector2(2.6f, 1.2f), bun, false).OnEnter += Goal;

            // Gate between the grill and the bun room. It slides down to open.
            var gateGo = Greybox.Box("Gate", t, new Vector2(4.75f, -2.675f), new Vector2(0.3f, 3.05f), 0f, gateColor,
                true, false, null, Greybox.ShapeOrder - 2);
            gateGo.AddComponent<Rigidbody2D>();
            gate = gateGo.AddComponent<TimedGate>();
            gate.openSeconds = gateOpenSeconds;
            gate.openOffset = new Vector2(0f, -3.2f);

            // Switches (top left). Trigger colliders, so they only take taps and clicks.
            rampSwitch = MakeSwitch(t, "RAMP (Q)", new Vector2(-7.3f, 2.8f), switchColor);
            rampSwitch.OnPressed += () => ramp.Toggle();
            gateSwitch = MakeSwitch(t, "GATE (E)", new Vector2(-7.3f, 1.2f), switchColor);
            gateSwitch.OnPressed += () => gate.Open();
        }

        SwitchButton MakeSwitch(Transform parent, string label, Vector2 pos, Color color)
        {
            var go = Greybox.Box("Switch " + label, parent, pos, new Vector2(1.9f, 1.0f), 0f, color, true, true);
            var s = go.AddComponent<SwitchButton>();
            s.label = label;
            return s;
        }
    }
}
