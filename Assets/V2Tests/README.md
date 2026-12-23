# Floppy Sausage v2 tests

## Course run (the new design)

`Scenes/V2_CourseRun.unity` is one short run. You control the course, not the sausage.
**Glowing yellow parts move when you tap.**

1. **Pinball:** tap anywhere to open the trapdoor. Then flip the sausage into the lane on the right.
2. **Puzzle room:** the sausage rests on a tray, so take your time. One tap turns both ramps.
   GO releases the sausage. GATE lets it out before the grill burns it.
3. **Pinball:** LID opens the bun for 4 s. Then flip the sausage left into the bun.

A miss puts the sausage back at the last checkpoint. The two buttons at the top are
BACK TO CHECKPOINT and RESTART.

### Big taps

You do not have to hit a part. The screen has a few large areas, and each area moves one part.
Thin lines show the areas. Only the parts of the current section react. The others are dark.

| Section | Areas |
| --- | --- |
| Start | Anywhere = trapdoor |
| Pinball | Left side and right side = flippers. In the last part, the top left = LID. |
| Puzzle room | Left = both ramps. Top right = GO. Bottom right = GATE. |
| Held by cheese | Anywhere = throw. In the last part, the top left still opens LID. |

Turn off **Big Taps** on the `CourseRun` object to tap the parts themselves.

### Sauces

| Sauce | Effect | Where |
| --- | --- | --- |
| Tomato (red, white arrows) | Friction 0. Pulls downhill at 14 units/s2, up to 14 units/s. | First slide, left guide in the puzzle room, first slide of the last part |
| Mustard (zigzag) | Throws the sausage off at 10 units/s | Small roof over the first opening, right wall slide of the last part |
| Cheese on a slide (orange, holes) | No bounce, at most 1.8 units/s | Left wall slide at the first flippers |
| Cheese on a ceiling | Holds the sausage, lowers it at 1 unit/s, lets go after 2.8 units | Two new bars, one above each pair of flippers |

The sausage material already has a bounciness of 1. A bouncier surface material changes nothing, so mustard is a script.

**Catapult:** while the ceiling cheese holds the sausage, a tap throws it (12 sideways, 3 up). Dots show the path.
Time runs at 40% while the catapult is ready. `SlowMotion` changes `Time.timeScale` and sets it back after
a throw, a miss, a restart, or when the scene closes. The physics step stays the same.

Keys are an extra: A / D flippers, Space trapdoor and GO, Q ramps, E gate and lid, F throw from the cheese,
C back to checkpoint, R restart.

Tune the values on the `CourseRun` GameObject. Turn off **Linked Ramps** for an easier puzzle
(then each ramp turns alone, and W turns the lower one).

Parts to use again: `TapPart` makes any flipper, ramp or gate react to a tap. `PartTapper` finds the part
under the mouse or finger. `Sauce` goes on any slide, and `CheeseCeiling` on any ceiling bar.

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
