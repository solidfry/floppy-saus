using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FloppySausage.V2Game
{
    /// <summary>The menu: pick a run and a sausage. It also has three tools for testing.</summary>
    public sealed class MenuSheet
    {
        static readonly string[] Goals = { "Reach the bun", "Get the sauce bottle" };

        sealed class RunCard
        {
            public UiButton button;
            public Image edge;
            public TextMeshProUGUI name;
            public readonly Image[] stars = new Image[3];
        }

        sealed class SausageCard
        {
            public UiButton button;
            public Image edge, picture, padlock;
            public TextMeshProUGUI note, lockNote;
        }

        readonly CourseGame game;
        readonly RectTransform root;
        readonly Image back, totalStar;
        readonly TextMeshProUGUI runTitle, total, sausageTitle, note, toolsNote;
        readonly List<RunCard> runs = new List<RunCard>();
        readonly List<SausageCard> sausages = new List<SausageCard>();
        readonly Image[] goalStars = new Image[3];
        readonly TextMeshProUGUI[] goalTexts = new TextMeshProUGUI[3];
        readonly UiButton unlockAll, bigTaps, reset, play;

        int run, sausage;
        bool sureToReset;
        float openedAt;

        public bool IsOpen => root.gameObject.activeSelf;

        public MenuSheet(GameUi ui, CourseGame game, Transform parent)
        {
            this.game = game;
            TMP_FontAsset title = game.TitleFont, text = game.TextFont;
            root = UiKit.Group("Menu", parent);
            back = UiKit.Box("Back", root, UiKit.Night, false);
            runTitle = UiKit.Text("Pick a run", root, title, 20f, Color.white, TextAlignmentOptions.Left);
            runTitle.text = "Pick a run";
            total = UiKit.Text("Total", root, title, 14f, UiKit.Tap, TextAlignmentOptions.Right);
            totalStar = UiKit.Picture("Star", root, UiKit.Star, UiKit.Gold);

            for (int i = 0; i < game.Runs.Length; i++)
            {
                int index = i;
                var c = new RunCard { edge = UiKit.Box("Edge", root, UiKit.Tap) };
                c.button = ui.AddButton("Run " + (i + 1), root, title, 14f, "Run " + (i + 1), UiKit.Card, Color.white, () => PickRun(index));
                c.name = UiKit.Text("Name", c.button.root, text, 13f, UiKit.Soft);
                c.name.text = game.Runs[i].displayName;
                for (int k = 0; k < 3; k++) c.stars[k] = UiKit.Picture("Star", c.button.root, UiKit.Star, UiKit.NoStar);
                runs.Add(c);
            }

            for (int i = 0; i < 3; i++)
            {
                goalStars[i] = UiKit.Picture("Star", root, UiKit.Star, UiKit.NoStar);
                goalTexts[i] = UiKit.Text("Goal", root, text, 14f, Color.white, TextAlignmentOptions.Left);
                goalTexts[i].enableWordWrapping = false;
            }

            sausageTitle = UiKit.Text("Sausage", root, title, 20f, Color.white, TextAlignmentOptions.Left);
            sausageTitle.text = "Sausage";
            for (int i = 0; i < game.Sausages.Length; i++)
            {
                int index = i;
                var s = game.Sausages[i];
                var c = new SausageCard { edge = UiKit.Box("Edge", root, UiKit.Tap) };
                c.button = ui.AddButton(s.displayName, root, title, 11.5f, s.displayName, UiKit.Card, Color.white, () => PickSausage(index));
                c.picture = UiKit.Picture("Picture", c.button.root, s.menuPicture, Color.white);
                c.padlock = UiKit.Picture("Lock", c.button.root, UiKit.Padlock, UiKit.Tap);
                c.note = UiKit.Text("Note", c.button.root, text, 13f, UiKit.Soft);
                c.note.text = s.shortText;
                c.lockNote = UiKit.Text("Lock Note", c.button.root, text, 13f, UiKit.Tap, TextAlignmentOptions.Left);
                c.lockNote.text = s.starsNeeded + " stars";
                sausages.Add(c);
            }

            note = UiKit.Text("Note", root, text, 14f, new Color32(0xFF, 0xE0, 0x8A, 255));
            toolsNote = UiKit.Text("Tools", root, text, 12f, UiKit.Soft, TextAlignmentOptions.Left);
            toolsNote.text = "For testing. Unlock all does not change your stars.";
            unlockAll = ui.AddButton("Unlock all", root, text, 13f, "", UiKit.Card, Color.white, () =>
            {
                game.SetUnlockAll(!game.UnlockAll);
                if (!game.CanUse(sausage)) sausage = 0;
                Refresh();
            });
            bigTaps = ui.AddButton("Big taps", root, text, 13f, "", UiKit.Card, Color.white, () =>
            {
                game.SetBigTaps(!game.BigTaps);
                Refresh();
            });
            reset = ui.AddButton("Reset stars", root, text, 13f, "", UiKit.Card, Color.white, Reset);
            play = ui.AddButton("Play", root, title, 18f, "Play", UiKit.Tap, UiKit.Night, () => game.Play(run, sausage));
            root.gameObject.SetActive(false);
        }

        public void Open()
        {
            root.gameObject.SetActive(true);
            run = game.RunIndex;
            sausage = game.SausageIndex;
            sureToReset = false;
            openedAt = Time.unscaledTime;
            UiKit.Say(note, "");
            Refresh();
        }

        public void Close() => root.gameObject.SetActive(false);

        // ---------------------------------------------------------------- layout

        public void Layout(Rect a, bool wide, float w, float h)
        {
            UiKit.Put(back, 0f, 0f, w, h);
            if (wide)
            {
                float column = Mathf.Min(400f, (a.width - 60f) / 2f), left = a.center.x - column - 12f, right = a.center.x + 12f;
                float y = a.yMin + Mathf.Max(12f, (a.height - 330f) / 2f);
                LayoutRuns(left, y, column);
                LayoutSausages(right, y, column);
                LayoutTools(left, y + 238f, column);
                play.Put(right, y + 256f, column, 52f);
            }
            else
            {
                float column = Mathf.Min(460f, a.width - 24f), left = a.center.x - column / 2f;
                float y = a.yMin + Mathf.Max(8f, (a.height - 542f) / 2f);
                LayoutRuns(left, y, column);
                LayoutSausages(left, y + 224f, column);
                LayoutTools(left, y + 396f, column);
                play.Put(left, y + 476f, column, 56f);
            }
        }

        void LayoutRuns(float x, float y, float w)
        {
            UiKit.Put(runTitle, x, y, w * 0.65f, 28f);
            UiKit.Put(total, x + w - 110f, y, 82f, 28f);
            UiKit.Put(totalStar, x + w - 24f, y + 2f, 22f, 22f);
            y += 36f;
            const float gap = 8f, tall = 88f;
            float each = (w - gap * (runs.Count - 1)) / runs.Count;
            for (int i = 0; i < runs.Count; i++)
            {
                float left = x + i * (each + gap);
                var c = runs[i];
                UiKit.Put(c.edge, left - 3f, y - 3f, each + 6f, tall + 6f);
                c.button.Put(left, y, each, tall);
                UiKit.Put(c.button.label, left, y + 8f, each, 20f);
                UiKit.Put(c.name, left, y + 29f, each, 18f);
                for (int k = 0; k < 3; k++) UiKit.Put(c.stars[k], left + each / 2f - 36f + k * 25f, y + 54f, 22f, 22f);
            }
            y += tall + 10f;
            for (int i = 0; i < 3; i++)
            {
                UiKit.Put(goalStars[i], x + 2f, y + i * 24f, 18f, 18f);
                UiKit.Put(goalTexts[i], x + 28f, y + i * 24f - 1f, w - 28f, 20f);
            }
        }

        void LayoutSausages(float x, float y, float w)
        {
            UiKit.Put(sausageTitle, x, y, w, 28f);
            y += 36f;
            const float gap = 8f, tall = 92f;
            float each = (w - gap * (sausages.Count - 1)) / sausages.Count;
            for (int i = 0; i < sausages.Count; i++)
            {
                float left = x + i * (each + gap);
                var c = sausages[i];
                UiKit.Put(c.edge, left - 3f, y - 3f, each + 6f, tall + 6f);
                c.button.Put(left, y, each, tall);
                UiKit.Put(c.button.label, left, y + 8f, each, 20f);
                UiKit.Put(c.picture, left + 8f, y + 32f, each - 16f, 28f);
                UiKit.Put(c.padlock, left + each / 2f - 35f, y + 65f, 16f, 16f);
                UiKit.Put(c.lockNote, left + each / 2f - 14f, y + 65f, each / 2f + 14f, 18f);
                UiKit.Put(c.note, left, y + 65f, each, 18f);
            }
            UiKit.Put(note, x, y + tall + 8f, w, 20f);
        }

        void LayoutTools(float x, float y, float w)
        {
            UiKit.Put(toolsNote, x, y, w, 16f);
            const float gap = 8f;
            float each = (w - gap * 2f) / 3f;
            unlockAll.Put(x, y + 22f, each, 44f);
            bigTaps.Put(x + each + gap, y + 22f, each, 44f);
            reset.Put(x + (each + gap) * 2f, y + 22f, each, 44f);
        }

        // ---------------------------------------------------------------- what it shows

        void PickRun(int index)
        {
            run = index;
            UiKit.Say(note, "");
            Refresh();
        }

        void PickSausage(int index)
        {
            var s = game.Sausages[index];
            if (game.CanUse(index))
            {
                sausage = index;
                UiKit.Say(note, "");
            }
            else
            {
                int more = s.starsNeeded - game.Save.Total;
                UiKit.Say(note, s.displayName + " is locked. Get " + more + (more == 1 ? " more star." : " more stars."));
            }
            Refresh();
        }

        // Two taps, because it can't be undone.
        void Reset()
        {
            if (sureToReset)
            {
                sureToReset = false;
                game.Save.ResetAll();
                if (!game.CanUse(sausage)) sausage = 0;
                UiKit.Say(note, "All stars are gone.");
            }
            else
            {
                sureToReset = true;
                UiKit.Say(note, "This removes all your stars and best times.");
            }
            Refresh();
        }

        void Refresh()
        {
            total.text = game.Save.Total + " of " + game.Save.Max;
            for (int i = 0; i < runs.Count; i++)
            {
                UiKit.Show(runs[i].edge, i == run);
                runs[i].button.SetColor(i == run ? UiKit.CardOn : UiKit.Card);
                for (int k = 0; k < 3; k++)
                    runs[i].stars[k].color = GameUi.StarColor((Stars)(1 << k), game.Save.Of(i), Stars.None);
            }

            float goal = game.Runs[run].TargetSeconds(game.Sausages[sausage]), best = game.Save.Best(run);
            for (int i = 0; i < 3; i++)
            {
                goalStars[i].color = GameUi.StarColor((Stars)(1 << i), game.Save.Of(run), Stars.None);
                goalTexts[i].text = i < 2 ? Goals[i]
                    : "Finish in less than " + goal.ToString("0.#") + " s" + (best > 0f ? ". Your best: " + best.ToString("0.0") + " s" : "");
            }

            for (int i = 0; i < sausages.Count; i++)
            {
                var c = sausages[i];
                bool open = game.CanUse(i);
                UiKit.Show(c.edge, i == sausage);
                UiKit.Show(c.padlock, !open);
                c.button.SetColor(i == sausage ? UiKit.CardOn : UiKit.Card);
                c.picture.color = open ? Color.white : new Color(0f, 0f, 0f, 0.55f);
                UiKit.Show(c.note, open);
                UiKit.Show(c.lockNote, !open);
            }

            unlockAll.label.text = "Unlock all: " + (game.UnlockAll ? "on" : "off");
            bigTaps.label.text = "Big taps: " + (game.BigTaps ? "on" : "off");
            unlockAll.SetColor(game.UnlockAll ? UiKit.CardOn : UiKit.Card);
            bigTaps.SetColor(game.BigTaps ? UiKit.CardOn : UiKit.Card);
            reset.label.text = sureToReset ? "Tap again" : "Reset stars";
            play.label.text = game.IsPlaying && run == game.RunIndex && sausage == game.SausageIndex ? "Keep playing" : "Play";
        }

        // ---------------------------------------------------------------- taps

        public bool Press(Vector2 at, float now)
        {
            // The tap that opened the menu, or a second finger, must not press a button in it.
            if (now - openedAt < 0.15f) return true;
            bool wasSure = sureToReset;
            foreach (var c in runs)
                if (c.button.Press(at, now)) { Forget(wasSure); return true; }
            foreach (var c in sausages)
                if (c.button.Press(at, now)) { Forget(wasSure); return true; }
            if (unlockAll.Press(at, now) || bigTaps.Press(at, now)) { Forget(wasSure); return true; }
            if (!reset.Press(at, now)) play.Press(at, now);
            return true;
        }

        // Any other button takes back the first tap on Reset stars.
        void Forget(bool wasSure)
        {
            if (!wasSure) return;
            sureToReset = false;
            Refresh();
        }
    }
}
