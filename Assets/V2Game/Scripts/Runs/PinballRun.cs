using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Run 1. Pinball, a puzzle room, and pinball again.
    ///   1. Open the trapdoor, then flip the sausage into the lane on the right.
    ///   2. The sausage rests on a tray. One tap turns both ramps. Then open the exit gate in time.
    ///   3. Open the bun lid, then flip the sausage left into the bun.
    /// </summary>
    public sealed class PinballRun : Course
    {
        const float Room = -30f;            // top of the puzzle room
        const float Last = Room - 14f;      // top of the last part
        const float LastFlippers = Last - 18.5f;

        TapPart trapdoor, trayGate, exitGate, lid, ramp;
        readonly TapPart[] flippers = new TapPart[4];

        public PinballRun(CourseTuning tune, SausageType sausage, Transform root, Func<float> random)
            : base(tune, sausage, root, random) { }

        protected override void Build()
        {
            const float T = Room, S = Last, F = LastFlippers, L = Left, R = Right;
            checkpoints = new[]
            {
                new Checkpoint("Start", -3f, 3.2f),
                new Checkpoint("Bumpers", 0.9f, -7.4f, true),
                new Checkpoint("Puzzle room", 7f, T - 1.2f),
                new Checkpoint("Last slide", 6.9f, S, true)
            };
            OuterWalls(S - 22.9f);

            // 1. Pinball
            Block("Start Tray Side", -1.2f, -0.9f, 0.4f, 2.4f);
            trapdoor = Trapdoor(-3.1f, 3.8f, -3.9f);
            Block("Chute Right Upper", 5f, 5.5f, -19.5f, 4.5f);
            Block("Fill Right", 5.5f, R, -19.5f, 4.5f);
            SauceSlide(SauceKind.Tomato, "Ramp", L, -2.5f, 1.5f, -6f);
            CheckpointLine(L, 5f, -9.2f, 1);
            AddBumper(-2f, -12f);
            AddBumper(2f, -12f);
            AddBumper(0f, -15.5f);
            FlipperPair("Flipper 1", 0f, -25.8f, true, 0);
            Fryer(L, 5f, -29.4f, -28.6f, "Drained!", new FryOut(7f, -27f, Hanging));
            Block("Drain Floor", L, 5.5f, T, -29.4f);

            // 2. Puzzle room
            Block("Lane Inner Wall", 5f, 5.5f, T - 1f, -22.6f);
            CheckpointLine(5.5f, R, T - 0.6f, 2);
            Slide("Tray", R, T - 3.6f, 4.3f, T - 4.4f);
            trayGate = AddGate("Tray Gate", 5.25f, T - 2.55f, 0.4f, 3.1f, 0f, 3.1f, tune.trayGateSeconds, "GO", Key.Space);
            ramp = AddRamp("Upper Ramp", 1.9f, T - 5.9f, 5.6f, Key.Q);
            AddRamp("Lower Ramp", -0.9f, T - 9.3f, 4.2f);
            Block("Fryer Wall", 4.3f, 4.6f, T - 9f, T - 7.4f);
            Block("Fryer Floor", 4.3f, R, T - 9.3f, T - 9f);
            Fryer(4.6f, R, T - 9f, T - 8.2f, "Into the fryer!", new FryOut(-3.7f, T - 5.4f, Flat));
            SauceSlide(SauceKind.Tomato, "Guide", L, T - 6f, -2.7f, T - 7.5f);
            Fryer(L, -1.3f, T - 13f, T - 12.2f, "Into the pit!", new FryOut(0.7f, T - 10.75f, Flat, 1f));
            Block("Pit Wall", -1.3f, -1f, T - 13f, T - 11.2f);
            Slide("Slide", -1.2f, T - 11.3f, 3f, T - 12.3f);
            Grill("Grill", 3f, T - 12.3f, 5f, T - 12.7f);
            exitGate = AddGate("Exit Gate", 5.2f, T - 10.95f, 0.4f, 3.3f, 0f, -3.7f, tune.exitGateSeconds, "GATE", Key.E);
            Slide("Exit Lip", 5f, T - 12.7f, 5.8f, T - 13f);
            Block("Room Floor", L, 5.4f, T - 13.6f, T - 12.9f);

            // 3. Pinball, then the bun
            Block("Exit Chute Wall", 5f, 5.4f, S - 2f, S + 0.9f);
            CheckpointLine(5.4f, R, S + 0.5f, 3);
            SauceSlide(SauceKind.Tomato, "Entry Slide", R, S - 3f, 4.5f, S - 5f);
            AddBumper(1.2f, S - 7.5f);
            AddBumper(4.5f, S - 8.5f);
            FlipperPair("Flipper 2", 3.5f, F, false, 2);
            Block("Bun Wall Upper", -2f, -1.5f, F + 6.3f, S);
            Block("Fill Left", L, -2f, F + 6.8f, S);
            Block("Bun Lane Roof", L, -1.5f, F + 6.3f, F + 6.8f);
            Block("Bun Wall Lower", -2f, -1.5f, F - 4f, F + 3.2f);
            Block("Bun Floor", L, -2f, F + 0.4f, F + 0.8f);
            Bun = new Vector2((L - 2f) / 2f, F + 1.2f);
            Goal(L, -2f, F + 0.8f, F + 2f);
            // Between the bumpers and the post. A good flip gets there.
            SauceBottle = new Vector2(2.8f, F + 8.5f);
            lid = AddGate("Bun Lid", -1.75f, F + 4.75f, 0.4f, 3.1f, 0f, 3.1f, tune.bunLidSeconds, "LID", Key.E);
            // In the last part of a run the chain jumps back up. No fryer throws it into the bun.
            Fryer(-1.5f, R, F - 3.6f, F - 2.8f, "Drained!", new FryOut(6.9f, S - 2f, Flat));
            Block("Bottom", L, R, F - 4.4f, F - 3.6f);
        }

        // Two flippers in a chute that is 10 wide, with an opening above them on one side.
        // The first pair has mustard on the roof of the opening, and the last pair on the wall slide across from the bun.
        void FlipperPair(string name, float cx, float y, bool openRight, int index)
        {
            const float pivot = 3.35f, half = 5f;
            int o = openRight ? 1 : -1;
            if (openRight) SauceSlide(SauceKind.Mustard, "Opening Roof", cx + o * half, y + 7.8f, cx + o * 2.8f, y + 6.4f, WallColor);
            else Roof("Opening Roof", cx + o * half, y + 7.8f, cx + o * 2.8f, y + 6.4f);
            Post(cx, y + tune.postHeight, 0.5f);
            Slide("Opening Sill", cx + o * half, y + 3.2f, cx + o * (half + 0.7f), y + 2.7f);
            SauceSlide(openRight ? SauceKind.Cheese : SauceKind.Mustard, "Inlane Closed Side", cx - o * half, y + 3.8f,
                cx - o * (pivot + 0.15f), y + 0.2f);
            CheeseCeiling("Cheese Ceiling", cx - o * half, y + 7.8f, cx - o * 2.8f, y + 6.4f, o);
            Slide("Inlane Open Side", cx + o * half, y + 3.2f, cx + o * (pivot + 0.15f), y + 0.2f);
            flippers[index] = AddFlipper(name + " Left", cx - pivot, y, true);
            flippers[index + 1] = AddFlipper(name + " Right", cx + pivot, y, false);
        }

        protected override bool MayRest(Vector2 at) =>
            (Checkpoint == 0 && at.y > 0f) || (Checkpoint == 2 && at.x > 5.4f && at.y > Room - 4.6f);

        public override float CameraTargetY()
        {
            float y = Center.y;
            // The puzzle room stays still on the screen, so the player can look at all of it.
            if (y < Room + 1f && y > Last + 0.5f) y = Room - 5.2f;
            return Mathf.Max(Last - 12f, Mathf.Min(0f, y - 1.5f));
        }

        public override void FillAreas(List<TapArea> areas, float viewY)
        {
            if (Sunk) return;
            if (Checkpoint == 0 && Center.y > 0f)
            {
                areas.Add(Everywhere(trapdoor));
                return;
            }
            // While the cheese holds the sausage, a tap anywhere is the catapult, so it can't move a flipper by mistake.
            if (IsHanging && !CanFling) return;
            if (Checkpoint == 2)
            {
                if (!RoomIsReady()) return;
                areas.Add(Area(ramp, x1: 4.2f));
                areas.Add(Area(trayGate, x0: 4.2f, y0: Room - 6.7f));
                areas.Add(Area(exitGate, x0: 4.2f, y1: Room - 6.7f));
                return;
            }
            bool last = Checkpoint == 3;
            // The lid has the top left, once it is on the screen.
            if (last && lid.Pos.y > viewY - ViewHalf) areas.Add(Area(lid, x1: 0.5f, y0: viewY - 3.6f));
            if (IsHanging)
            {
                areas.Add(Everywhere(Catapult));
                return;
            }
            // Split between the two flippers, not in the middle of the screen, so a tap on a flipper moves that flipper.
            float middle = last ? 3.5f : 0f;
            areas.Add(Area(flippers[last ? 2 : 0], x1: middle));
            areas.Add(Area(flippers[last ? 3 : 1], x0: middle));
        }

        public override string Hint()
        {
            if (IsHanging)
                return Checkpoint == 3
                    ? "Open the lid at the top left. Then tap anywhere else to fling the sausage along the dots."
                    : "Tap anywhere to fling the sausage along the dots. Wait, and the cheese lowers it.";
            switch (Checkpoint)
            {
                case 0:
                    return Center.y > 0f ? "Tap anywhere to drop the sausage."
                        : "Tap the left or right side to move a flipper. Tomato sauce is slippery. Mustard is bouncy.";
                case 1: return "Tap the left or right side to move a flipper. Aim for the lane on the right.";
                case 2: return "Left side turns both ramps. Top right is GO. Bottom right is GATE. Do not rest on the grill.";
                default: return "Top left opens the lid. The sides move the flippers. Mustard bounces.";
            }
        }
    }
}
