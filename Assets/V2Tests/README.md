# Floppy Sausage v2: first test

Two greybox tests for the v2 plan. They use the existing sausage prefab as it is.
Nothing outside `Assets/V2Tests` is changed.

## Scenes

- `Scenes/V2_PinballSlideTest.unity`: a tall chute. Two ramps, a checkpoint, three bumpers,
  two flippers and a drain. Flip the sausage up and right into the side lane. The bun is at the bottom of the lane.
- `Scenes/V2_SwitchPuzzleTest.unity`: one screen. Turn the ramp with the RAMP switch, drop the sausage,
  then open the GATE in time. The gate stays open for 2.5 s. The grill burns the sausage after 1.5 s.

Each scene has one GameObject. Its script builds the level, the camera and the sausage when you press Play.
Tune values (flipper speed, bumper kick, gate time and more) in the Inspector on that GameObject.

## Controls

| Test | Controls |
| --- | --- |
| Pinball | A / Left / Left Shift / left half of screen = left flipper. D / Right / Right Shift / right half = right flipper. Space = drop now. R = restart. |
| Puzzle | A / D = aim. Space or click empty space = drop. Q or click RAMP = turn ramp. E or click GATE = open gate. R = restart. |

## If a scene does not load

Use **Tools > Floppy Sausage > Rebuild V2 Test Scenes**. It makes both scenes again and links the sausage prefab.

## Changes to the sausage at runtime

Only these settings change on the spawned sausage. The prefab is not edited.

- Continuous collision, so fast flipper hits do not pass through.
- Interpolation, so the follow camera is smooth.
- No sleeping, so the grill timer works.
