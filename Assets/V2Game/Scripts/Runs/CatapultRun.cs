using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Run 2, the harder run. Each section asks for a tap at the right moment, or for two taps in the right order.
    ///   1. Catapult room: mustard throws the sausage up to the cheese. Fling it through a gap in the wall, twice.
    ///   2. Flipper jumps: one flipper at a time, across three fryers. The slides get faster: cheese, plain, tomato.
    ///   3. Three ramps: one tap turns all three, and the sausage needs left, right, left.
    ///   4. Bun shot: open the lid, then fling before it closes.
    /// </summary>
    public sealed class CatapultRun : Course
    {
        // Section heights.
        const float Jumps = -19.6f, Room = Jumps - 31f, Shot = Room - 17.5f;

        TapPart trapdoor, trayGate, exitGate, lid, ramp;
        readonly TapPart[] flippers = new TapPart[4];       // 1 to 3. 1 and 3 throw right, 2 throws left.

        public CatapultRun(CourseTuning tune, SausageType sausage, Transform root, Func<float> random)
            : base(tune, sausage, root, random) { }

        protected override void Build()
        {
            const float T = Room, S = Shot, J = Jumps, L = Left, R = Right;
            const float bottom = Shot - 20f;
            // A firm sausage does not fold, so its gaps in the walls and its bun lid are taller.
            float g = sausage.gapExtra / 2f;
            checkpoints = new[]
            {
                new Checkpoint("Start", -3.7f, 3.2f),
                new Checkpoint("Flipper jumps", -3.6f, J + 7f, true),
                new Checkpoint("Last jump", -3.6f, J - 15.4f, true),
                new Checkpoint("Three ramps", 7f, T - 1.2f),
                new Checkpoint("Bun shot", -4.2f, S + 0.6f, true)
            };
            OuterWalls(bottom);

            // 1. Catapult room
            Block("Start Tray Side", -2.3f, -2f, 0.4f, 2.4f);
            trapdoor = Trapdoor(-3.65f, 2.7f, -2.8f);
            CatapultCorner("First", L, -2.2f, 1);
            Block("Divider Top", 1.7f, 2.1f, -4f + g, 4.5f);
            Block("Divider Middle", 1.7f, 2.1f, -9.6f + g, -6f - g);
            Block("Divider Low", 1.7f, 2.1f, -15f, -11.7f - g);
            Fryer(-0.3f, 1.7f, -7.9f, -7.3f, "Into the fryer!", new FryOut(3.3f, -6.6f, Flat));
            Block("First Floor", L, 1.7f, -8.2f, -7.9f);
            Slide("Gap Lip", 2.15f, -11.68f - g, 1.45f, -11.9f - g);
            Slide("Second Lid", 2.1f, -7.6f, 3.7f, -8.2f);
            CatapultCorner("Second", R, -8.3f, -1);
            Fryer(2.1f, 3.8f, -14.2f, -13.6f, "Into the fryer!", new FryOut(0.2f, -12.2f, Hanging));
            Block("Second Floor", 2.1f, R, -15f, -14.2f);

            // 2. Flipper jumps
            CheckpointLine(L, 1.7f, -14.2f, 1);
            Jump(1, J, 1, SauceKind.Cheese);
            Jump(2, J - 10f, -1, SauceKind.Plain);
            CheckpointLine(L, -1f, J - 17f, 2);
            Jump(3, J - 20f, 1, SauceKind.Tomato);
            SauceBottle = new Vector2(5.2f, J - 17.6f);     // in the high part of the last jump

            // 3. Three ramps
            CheckpointLine(4.3f, R, T - 0.6f, 3);
            Slide("Tray", R, T - 3.6f, 4.3f, T - 4.4f);
            trayGate = AddGate("Tray Gate", 5.25f, T - 2.55f, 0.4f, 3.1f, 0f, 3.1f, tune.trayGateSeconds, "GO", Key.Space);
            ramp = AddRamp("Upper Ramp", 1.9f, T - 5.9f, 5.6f, Key.Q);
            AddRamp("Middle Ramp", -0.9f, T - 9.3f, 4.2f);
            AddRamp("Lower Ramp", 3.6f, T - 13.3f, 5.4f);
            Block("Fryer Wall", 4.3f, 4.6f, T - 9f, T - 7.4f);
            Block("Fryer Floor", 4.3f, R, T - 9.3f, T - 9f);
            Fryer(4.6f, R, T - 9f, T - 8.2f, "Into the fryer!", new FryOut(-3.7f, T - 5.4f, Flat));
            SauceSlide(SauceKind.Tomato, "Guide", L, T - 6f, -2.7f, T - 7.5f);
            Fryer(L, -1.95f, T - 12.6f, T - 11.9f, "Into the pit!", new FryOut(2.8f, T - 11.4f, Flat));
            Block("Pit Floor", L, -1.55f, T - 13.9f, T - 12.6f);
            Block("Pit Wall", -1.95f, -1.55f, T - 12.6f, T - 11f);
            Fryer(5.2f, R, T - 16.7f, T - 15.9f, "Into the fryer!", new FryOut(3.3f, T - 14.6f, Flat, -1f));
            Block("Low Fryer Wall", 4.9f, 5.2f, T - 16.7f, T - 15f);
            Slide("Slide", 4.9f, T - 15.1f, 0.4f, T - 15.9f);
            Grill("Grill", 0.4f, T - 15.9f, -1.6f, T - 16.25f);
            // The way out is 3 wide, so a sausage that lies flat (1.9 long) falls through.
            exitGate = AddGate("Exit Gate", -1.75f, T - 15.15f, 0.4f, 2.5f, 0f, 2.5f, tune.exitGateSeconds, "GATE", Key.E);
            Slide("Exit Guide", -1.7f, T - 17.5f, -2.4f, T - 18.8f);
            Block("Room Floor", -1.6f, R, T - 17.8f, T - 16.4f);

            // 4. Bun shot
            CheckpointLine(L, -1.6f, S - 0.2f, 4);
            CatapultCorner("Bun", L, S - 1.6f, 1);
            Block("Bun Roof", 5.1f, R, S - 1.6f, S - 0.2f);
            Block("Bun Wall Upper", 5.1f, 5.5f, S - 3.2f + g, S - 1.6f);
            Block("Bun Wall Lower", 5.1f, 5.5f, S - 9f, S - 4.9f - g);
            Fryer(-0.3f, 5.1f, S - 8.6f, S - 7.6f, "Into the fryer!", new FryOut(-4.2f, S - 1.4f, Hanging));
            Block("Bun Fill", L, -0.3f, S - 9f, S - 6.9f);
            Block("Bottom", L, R, bottom, S - 8.6f);
            Bun = new Vector2(7f, S - 7.8f);
            Goal(5.5f, R, S - 8.2f, S - 7f);
            lid = AddGate("Bun Lid", 5.3f, S - 4.05f, 0.4f, 1.7f + 2f * g, 0f, 1.7f + 2f * g, tune.fastLidSeconds, "LID", Key.E);
        }

        // Mustard at the bottom of a V throws the sausage up to a cheese ceiling, and the cheese flings it across.
        // x0 = the outer wall, o = the way it flings: 1 = right, -1 = left. y = the height of the ceiling.
        void CatapultCorner(string name, float x0, float y, int o)
        {
            // The top of the ceiling leans towards the mustard, so nothing can rest on it.
            CheeseCeiling(name + " Ceiling", x0 + o * 2.7f, y - 0.3f, x0 + o * 4.9f, y, o);
            SauceSlide(SauceKind.Mustard, name + " Mustard", x0, y - 4.3f, x0 + o * 2.5f, y - 4.95f);
            Slide(name + " Return", x0 + o * 4.7f, y - 4.3f, x0 + o * 2.5f, y - 5f);
        }

        // A slide, one flipper, a fryer, and a lane on the far side. o = the way it jumps.
        void Jump(int n, float y, int o, SauceKind sauce)
        {
            float X(float d) => Middle + o * d;
            // Cheese at the top stops the bounce, so the sausage always arrives in the same way.
            float top = o > 0 ? Left : Right;
            float cut = X(sauce == SauceKind.Cheese ? -3.4f : sauce == SauceKind.Plain ? -4.7f : -4.5f);
            float cutY = y - 1.55f * (cut - top) / (X(-3.4f) - top);
            SauceSlide(SauceKind.Cheese, "Jump Cheese " + n, top, y, cut, cutY);
            if (sauce != SauceKind.Cheese) SauceSlide(sauce, "Jump Slide " + n, cut, cutY, X(-3.4f), y - 1.55f);
            flippers[n] = AddFlipper("Flipper " + n, X(-3.25f), y - 1.75f, o > 0);
            Block("Fryer Side " + n, Mathf.Min(X(2.4f), X(2.7f)), Mathf.Max(X(2.4f), X(2.7f)), y - 6.2f, y - 1.6f);
            // The flipper throws the sausage up, and this roof turns the throw across the fryer.
            Roof("Jump Roof " + n, X(-3f), y + 0.6f, X(-0.3f), y + 3.3f);
            float a = o > 0 ? Left : X(2.4f), b = o > 0 ? X(2.4f) : Right;
            Block("Fryer Floor " + n, a, b, y - 6.5f, y - 6f);
            Fryer(a, b, y - 6f, y - 5.2f, "Into the fryer!", new FryOut(X(4.7f), y - 2.6f, Hanging));
        }

        // The flippers on the same side move together.
        public override bool MovesWith(TapPart a, TapPart b) =>
            base.MovesWith(a, b) || (a.mover is Flipper p && b.mover is Flipper q && p.up > 0f == q.up > 0f);

        public override bool IsHeld(TapPart p)
        {
            if (!(p.mover is Flipper)) return base.IsHeld(p);
            for (int i = 1; i < flippers.Length; i++)
                if (flippers[i] == p || MovesWith(flippers[i], p))
                    if (base.IsHeld(flippers[i])) return true;
            return false;
        }

        protected override bool MayRest(Vector2 at) =>
            (Checkpoint == 0 && at.y > 0f) || (Checkpoint == 3 && at.x > 5.4f && at.y > Room - 4.6f);

        public override float CameraTargetY()
        {
            float y = Center.y;
            // The catapult rooms and the ramp room stay still, so the player can look at all of them.
            if (y > -14f) return Still(-5.4f, 19f, y);
            if (y > Room - 0.4f) return y - 2f;
            if (y > Shot + 0.2f) return Still(Room - 8.5f, 17.4f, y);
            return Still(Shot - 4.2f, 11f, y);
        }

        float Still(float middle, float tall, float y) => ViewHalf >= tall / 2f ? middle
            : Mathf.Max(middle - tall / 2f + ViewHalf, Mathf.Min(middle + tall / 2f - ViewHalf, y - 1.5f));

        public override void FillAreas(List<TapArea> areas, float viewY)
        {
            if (Sunk) return;
            switch (Checkpoint)
            {
                case 0:
                    if (Center.y > 0f) areas.Add(Everywhere(trapdoor));
                    else if (CanFling) areas.Add(Everywhere(Catapult));
                    return;
                case 1:
                case 2:
                    if (IsHanging) return;
                    areas.Add(Area(flippers[1], x1: Middle));
                    areas.Add(Area(flippers[2], x0: Middle));
                    return;
                case 3:
                    if (!RoomIsReady()) return;
                    areas.Add(Area(trayGate, x0: 4.2f, y0: Room - 6.4f, allLines: true));
                    areas.Add(Area(exitGate, y1: Room - 14.2f, allLines: true));
                    areas.Add(Everywhere(ramp));
                    return;
                default:
                    areas.Add(Area(lid, x0: 2.6f, allLines: true));
                    if (CanFling) areas.Add(Everywhere(Catapult));
                    return;
            }
        }

        public override string Hint()
        {
            switch (Checkpoint)
            {
                case 0:
                    if (Center.y > 0f) return "Tap anywhere to drop the sausage.";
                    return IsHanging ? "Tap anywhere when the white dots go through the gap in the wall."
                        : "Mustard throws the sausage up to the cheese. The cheese is your catapult.";
                case 1: return "Tap left or right to flip. Wait until the sausage is past the middle of the flipper.";
                case 2: return "Last jump. Tomato makes the sausage fast, so flip sooner.";
                case 3: return "One tap turns all 3 ramps. It needs left, right, left. Tap as it leaves a ramp. Then GATE.";
                default: return "Dots at the lid? Tap the right side to open it, then the left side to fling. The lid closes fast.";
            }
        }
    }
}
