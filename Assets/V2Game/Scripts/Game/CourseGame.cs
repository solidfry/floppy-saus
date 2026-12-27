using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// The three phone runs in Unity. This is the only object in the scene. It makes the camera, the menu, the course
    /// and the sausage when you press Play. The values are in the assets in Assets/V2Game/Data.
    ///
    /// The course does its own physics steps of 0.02 s, with Physics2D.Simulate. Slow motion makes fewer steps, so it does not
    /// change Time.timeScale. The old mode of Physics2D comes back when this object is turned off.
    ///
    /// Keys are an extra: Space for the next yellow part, A / D flippers, Q ramps, E gate and lid, F fling,
    /// C back to checkpoint, R restart, Escape menu.
    /// </summary>
    public class CourseGame : MonoBehaviour
    {
        [Header("Values")]
        [SerializeField] CourseTuning tuning;
        [Tooltip("The runs in the menu, in order.")]
        [SerializeField] RunInfo[] runs;
        [Tooltip("The sausages in the menu, in the order that they unlock. The first one must need 0 stars.")]
        [SerializeField] SausageType[] sausages;

        [Header("Look")]
        [SerializeField] Sprite bunBack;
        [SerializeField] Sprite bunFront;
        [Tooltip("Sprites-Default. All shapes use it.")]
        [SerializeField] Material spriteMaterial;
        [SerializeField] TMP_FontAsset titleFont;
        [SerializeField] TMP_FontAsset textFont;

        [Header("Sound")]
        [SerializeField] AudioClip[] splats;
        [Range(0f, 1f)] [SerializeField] float volume = 0.6f;

        public Course Course { get; private set; }
        public int RunIndex { get; private set; }
        public int SausageIndex { get; private set; }
        public bool UnlockAll { get; private set; }
        public bool BigTaps { get; private set; }
        public StarSave Save { get; private set; }
        public RunInfo[] Runs => runs;
        public SausageType[] Sausages => sausages;
        public RunInfo Run => runs[RunIndex];
        public SausageType Sausage => sausages[SausageIndex];
        public float TargetSeconds => Run.TargetSeconds(Sausage);
        public TMP_FontAsset TitleFont => titleFont;
        public TMP_FontAsset TextFont => textFont;
        /// <summary>1 = normal speed.</summary>
        public float Speed { get; private set; } = 1f;

        readonly PointerInput pointers = new PointerInput();
        readonly Dictionary<int, TapPart> fingers = new Dictionary<int, TapPart>();
        readonly List<TapArea> areas = new List<TapArea>(8);

        Camera cam;
        GameUi ui;
        CourseView view;
        SplatSounds sounds;
        Transform courseRoot;
        SimulationMode2D oldMode;
        float waiting;          // course time that is not used by a step yet
        float cameraY;
        float sunkFor;
        bool ready;

        // ---------------------------------------------------------------- start

        void OnEnable()
        {
            oldMode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
        }

        void OnDisable()
        {
            Physics2D.simulationMode = oldMode;
            LetGo();
        }

        void Start()
        {
            if (!HasEverything()) return;
            Application.targetFrameRate = 60;
            Save = new StarSave(runs, sausages);
            UnlockAll = StarSave.LoadInt("unlockAll", 0) == 1;
            BigTaps = StarSave.LoadInt("bigTaps", 1) == 1;
            RunIndex = Mathf.Clamp(StarSave.LoadInt("run", 0), 0, runs.Length - 1);
            SausageIndex = Mathf.Clamp(StarSave.LoadInt("sausage", 0), 0, sausages.Length - 1);
            if (!CanUse(SausageIndex)) SausageIndex = 0;

            cam = MakeCamera();
            sounds = new SplatSounds(gameObject, splats, volume);
            ui = new GameUi(this, transform);
            pointers.onDown = OnDown;
            pointers.onUp = OnUp;
            ready = true;
            MakeCourse();
            ui.ShowMenu();
        }

        bool HasEverything()
        {
            string missing = tuning == null ? "Tuning" : runs == null || runs.Length == 0 ? "Runs"
                : sausages == null || sausages.Length == 0 ? "Sausages" : bunBack == null || bunFront == null ? "Bun Back / Bun Front"
                : spriteMaterial == null ? "Sprite Material" : null;
            if (missing == null)
                foreach (var s in sausages)
                    if (s == null || s.bodyPicture == null) missing = "a sausage, or its Body Picture";
            if (missing == null)
                foreach (var r in runs)
                    if (r == null) missing = "a run";
            if (missing == null) return true;
            Debug.LogError("[V2Game] The Course Game object has no value for: " + missing +
                           ". Use Tools > Floppy Sausage > Rebuild V2 Runs Scene.", this);
            return false;
        }

        Camera MakeCamera()
        {
            var c = Camera.main;
            if (c == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                c = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            c.orthographic = true;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Paint.Outside;
            c.transform.position = new Vector3(Course.Middle, 0f, -10f);
            return c;
        }

        // ---------------------------------------------------------------- run and sausage

        public bool CanUse(int sausage) => UnlockAll || Save.IsUnlocked(sausages[sausage]);
        public bool IsPlaying => Course != null && Course.Started && !Course.Sunk;

        void MakeCourse()
        {
            LetGo();
            sounds.Listen(null);
            if (view != null) view.Destroy();
            if (Course != null) Course.Dispose();
            if (courseRoot != null)
            {
                // Destroy works at the end of the frame, so turn the old course off now.
                courseRoot.gameObject.SetActive(false);
                Destroy(courseRoot.gameObject);
            }

            courseRoot = new GameObject("Course (made at runtime)").transform;
            Course = Course.Create(Run.kind, tuning, Sausage, courseRoot, RandomValue);
            FitCamera();
            view = new CourseView(Course, courseRoot, spriteMaterial, bunBack, bunFront, 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight));
            sounds.Listen(Course);
            waiting = 0f;
            sunkFor = 0f;
            Speed = 1f;
        }

        static float RandomValue() => Random.value;

        /// <summary>Starts this run with this sausage. If it is the run that is on now, it goes on.</summary>
        public void Play(int run, int sausage)
        {
            ui.CloseSheet();
            if (IsPlaying && run == RunIndex && sausage == SausageIndex) return;
            RunIndex = run;
            SausageIndex = sausage;
            StarSave.SaveInt("run", run);
            StarSave.SaveInt("sausage", sausage);
            MakeCourse();
        }

        public void Restart()
        {
            LetGo();
            Course.Restart();
        }

        public void BackToCheckpoint()
        {
            LetGo();
            Course.BackToCheckpoint();
        }

        public void SetUnlockAll(bool on)
        {
            UnlockAll = on;
            StarSave.SaveInt("unlockAll", on ? 1 : 0);
        }

        public void SetBigTaps(bool on)
        {
            LetGo();
            BigTaps = on;
            StarSave.SaveInt("bigTaps", on ? 1 : 0);
        }

        /// <summary>The stars of this try, so far. The bun and the time count only at the end.</summary>
        public Stars StarsNow()
        {
            var s = Course.SauceTaken ? Stars.Sauce : Stars.None;
            if (!Course.Sunk) return s;
            s |= Stars.Bun;
            if (Course.RunTime < TargetSeconds) s |= Stars.Time;
            return s;
        }

        // ---------------------------------------------------------------- one frame

        void Update()
        {
            if (!ready) return;
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            FitCamera();
            pointers.Read();
            ReadKeys();

            float courseTime = 0f;
            if (!ui.MenuIsOpen)
            {
                // Time slows while the catapult is ready, and comes back fast after the throw.
                bool slow = Course.CanFling;
                Speed += ((slow ? tuning.slowMotion : 1f) - Speed) * (1f - Mathf.Exp(-(slow ? 12f : 25f) * dt));
                courseTime = dt * Speed;
                waiting += courseTime;
                while (waiting >= Course.Step - 0.00001f)
                {
                    waiting -= Course.Step;
                    Course.Tick();
                }
                waiting = Mathf.Max(0f, waiting);
            }

            // The bun shows for a moment, and then the result.
            if (!Course.Sunk) sunkFor = 0f;
            else if (!ui.SheetIsOpen && (sunkFor += dt) > 0.9f)
            {
                LetGo();
                ui.ShowResult(Save.Add(RunIndex, StarsNow(), Course.RunTime));
            }

            MoveCamera(dt);
            areas.Clear();
            Course.FillAreas(areas, cameraY);
            view.Pressed = null;
            foreach (var f in fingers) view.Pressed = f.Value;
            view.Draw(waiting, courseTime, Mathf.Clamp01((1f - Speed) / Mathf.Max(0.01f, 1f - tuning.slowMotion)), cam, areas, BigTaps);
            sounds.Update(Time.unscaledTime);
            ui.Draw(view, cam, waiting);
        }

        void FitCamera()
        {
            ui.Fit(Screen.width, Screen.height, Screen.safeArea);
            cam.rect = ui.PlayArea;
            // At least 16 units tall, and always wide enough for the whole course.
            float aspect = Screen.width * ui.PlayArea.width / Mathf.Max(1f, Screen.height * ui.PlayArea.height);
            cam.orthographicSize = Mathf.Max(8f, 7.6f / aspect);
            if (Course != null) Course.ViewHalf = cam.orthographicSize;
        }

        void MoveCamera(float dt)
        {
            float to = Course.CameraTargetY();
            if (Course.SnapCamera) cameraY = to;
            else cameraY += (to - cameraY) * (1f - Mathf.Exp(-Course.CameraSpeed * dt));
            Course.SnapCamera = false;
            cam.transform.position = new Vector3(Course.Middle, cameraY, -10f);
        }

        // ---------------------------------------------------------------- taps and keys

        void OnDown(int pointer, Vector2 screen)
        {
            if (ui.Press(screen) || ui.SheetIsOpen) return;
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            var part = PartFor(world);
            view.AddRipple(world, part != null);
            if (part == null) return;
            fingers[pointer] = part;
            part.holders++;
            Course.Press(part);
        }

        void OnUp(int pointer)
        {
            if (!fingers.TryGetValue(pointer, out var part)) return;
            fingers.Remove(pointer);
            part.holders = Mathf.Max(0, part.holders - 1);
        }

        void LetGo()
        {
            foreach (var f in fingers) f.Value.holders = 0;
            fingers.Clear();
            if (Course == null) return;
            foreach (var p in Course.parts) p.keyHeld = false;
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) LetGo();
        }

        /// <summary>The part that a tap at this place moves, or null.</summary>
        public TapPart PartFor(Vector2 world)
        {
            TapPart best = null;
            if (!BigTaps)
            {
                float nearest = float.MaxValue;
                foreach (var p in Course.parts)
                {
                    float d = Course.DistanceTo(p, world);
                    if (d > p.padding || d >= nearest) continue;
                    best = p;
                    nearest = d;
                }
                return best;
            }

            areas.Clear();
            Course.FillAreas(areas, cameraY);
            // A tap right on a part that can move always moves that part.
            float closest = 0.4f;
            foreach (var p in Course.parts)
            {
                float d = Course.DistanceTo(p, world);
                if (d >= closest || !IsLive(p)) continue;
                best = p;
                closest = d;
            }
            if (best != null) return best;
            foreach (var a in areas)
                if (a.rect.Contains(world)) return a.part;
            return null;
        }

        bool IsLive(TapPart p)
        {
            foreach (var a in areas)
                if (a.part == p || Course.MovesWith(a.part, p)) return true;
            return false;
        }

        void ReadKeys()
        {
            if (PointerInput.KeyPressed(Key.Escape)) ui.EscapePressed();
            if (ui.SheetIsOpen) return;
            if (PointerInput.KeyPressed(Key.R)) Restart();
            if (PointerInput.KeyPressed(Key.C)) BackToCheckpoint();

            // First look, then press: a press can change which part comes next.
            TapPart first = null, second = null;
            foreach (var p in Course.parts)
            {
                bool held = false;
                foreach (var key in p.keys)
                {
                    held |= PointerInput.KeyHeld(key);
                    if (!PointerInput.KeyPressed(key) || !Course.TakesKey(p, cameraY)) continue;
                    if (first == null) first = p;
                    else if (second == null && p != first) second = p;
                }
                p.keyHeld = held && (p.keyHeld || p == first || p == second);
            }
            if (first != null) Course.Press(first);
            if (second != null) Course.Press(second);
        }
    }
}
