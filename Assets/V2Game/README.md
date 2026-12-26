# V2 runs: the phone test in Unity

Scene: `Scenes/V2_Runs.unity`. Open it and press Play. The menu picks the run and the sausage.

- Run 1: Pinball. Run 2: Catapult. Run 3: Fast.
- Floppy (0 stars), Cooked (3 stars), Cocktail link (6 stars).
- Each run has 3 stars: reach the bun, get the sauce bottle, finish in time.
- **Unlock all** is a switch for tests. It does not change the stars.

Portrait and landscape both work. Use a portrait Game view, for example 1080 x 1920, to see what a phone shows.

## Keys (extra, for the editor)

Space: next yellow part. A / D: flippers. Q: ramps. E: gate and lid. F: fling. C: checkpoint. R: restart. Escape: menu.

## Where the values are

All values are in `Data/`. Click an asset and change it in the Inspector.

| Asset | What it holds |
|---|---|
| `SausageFloppy`, `SausageCooked`, `SausageCocktail` | Bend, spring, bounce, number of links, pictures, star cost |
| `Run1Pinball`, `Run2Catapult`, `Run3Fast` | Name and target time for each sausage |
| `CourseTuning` | Sauces, slow motion, catapult, push for a stuck sausage |

The places of the parts are in code, in `Scripts/Runs/`. There is one file for each run.

## How it works

- `CourseGame` is the only object in the scene. It makes the rest when you press Play.
- The course does its own physics steps of 0.02 s (`Physics2D.Simulate`). The order of work in a step is the same as on the phone page. The old physics mode comes back when the object is turned off.
- Slow motion makes fewer steps. It does not change `Time.timeScale`.
- Bounce is on the course parts, not on the sausage. Unity uses the larger bounce of two parts, so the sausage has 0.
- The links of one sausage do not hit each other. In the old game the round parts of the sausage overlap and push each other, so it may stay bent. The old prefab is not changed.
- Shapes are drawn as a few meshes with one material. The menu uses Unity UI and TextMesh Pro.
- Stars, best times and switches are in `PlayerPrefs`. The names start with `FloppyV2.`

If the scene breaks: **Tools > Floppy Sausage > Rebuild V2 Runs Scene**.

This folder uses three things from the rest of the project: the CHANGO font, the TextMesh Pro font and the sausage sounds.
