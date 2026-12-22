# Floppy Sausage v2 tests

## Course run (the new design)

`Scenes/V2_CourseRun.unity` is one short run. You control the course, not the sausage.
**Yellow parts move when you tap or click them.**

1. **Pinball:** tap the trapdoor. Then flip the sausage into the lane on the right.
2. **Puzzle room:** the sausage rests on a tray, so take your time. One tap turns both ramps.
   Tap GO to release the sausage. Tap GATE to let it out before the grill burns it.
3. **Pinball:** tap LID to open the bun for 4 s. Then flip the sausage left into the bun.

A miss puts the sausage back at the last checkpoint. The two buttons at the top right are
BACK TO CHECKPOINT and RESTART.

Keys are an extra: A / D flippers, Space trapdoor and GO, Q ramps, E gate and lid, C back to checkpoint, R restart.

Tune the values on the `CourseRun` GameObject. Turn off **Linked Ramps** for an easier puzzle
(then each ramp turns alone, and W turns the lower one).

New parts to use again: `TapPart` makes any flipper, ramp or gate react to a tap on itself.
`PartTapper` finds the part under the mouse or finger.

## First tests

Two greybox tests for the v2 plan. They use the existing sausage prefab as it is.
Nothing outside `Assets/V2Tests` is changed.

### Scenes

- `Scenes/V2_PinballSlideTest.unity`: a tall chute. Two ramps, a checkpoint, three bumpers,
  two flippers and a drain. Flip the sausage up and right into the side lane. The bun is at the bottom of the lane.
- `Scenes/V2_SwitchPuzzleTest.unity`: one screen. Turn the ramp with the RAMP switch, drop the sausage,
  then open the GATE in time. The gate stays open for 2.5 s. The grill burns the sausage after 1.5 s.

Each scene has one GameObject. Its script builds the level, the camera and the sausage when you press Play.
Tune values (flipper speed, bumper kick, gate time and more) in the Inspector on that GameObject.

### Controls

| Test | Controls |
| --- | --- |
| Pinball | A / Left / Left Shift / left half of screen = left flipper. D / Right / Right Shift / right half = right flipper. Space = drop now. R = restart. |
| Puzzle | A / D = aim. Space or click empty space = drop. Q or click RAMP = turn ramp. E or click GATE = open gate. R = restart. |

## If a scene does not load

Use **Tools > Floppy Sausage > Rebuild V2 Test Scenes**. It makes the three scenes again and links the sausage prefab.

## Changes to the sausage at runtime

Only these settings change on the spawned sausage. The prefab is not edited.

- Continuous collision, so fast flipper hits do not pass through.
- Interpolation, so the follow camera is smooth.
- No sleeping, so the grill timer works.
