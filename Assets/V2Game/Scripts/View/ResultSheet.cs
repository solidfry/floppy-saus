using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FloppySausage.V2Game
{
    /// <summary>The end of a run: the stars of this try, and a new sausage if there is one.</summary>
    public sealed class ResultSheet
    {
        static readonly string[] StarNames = { "Bun", "Sauce", "Time" };

        readonly CourseGame game;
        readonly RectTransform root;
        readonly Image back, prizeBack, prizePicture;
        readonly TextMeshProUGUI title, time, linksText, prizeText;
        readonly Image[] stars = new Image[3];
        readonly TextMeshProUGUI[] names = new TextMeshProUGUI[3], notes = new TextMeshProUGUI[3];
        readonly UiButton allRuns, next;

        StarSave.Result shown;
        float openedAt;
        int nextRun, nextSausage;

        public bool IsOpen => root.gameObject.activeSelf;

        public ResultSheet(GameUi ui, CourseGame game, Transform parent)
        {
            this.game = game;
            TMP_FontAsset titleFont = game.TitleFont, text = game.TextFont;
            root = UiKit.Group("Result", parent);
            back = UiKit.Box("Back", root, UiKit.Night, false);
            title = UiKit.Text("Title", root, titleFont, 30f, Color.white);
            time = UiKit.Text("Time", root, titleFont, 20f, UiKit.Tap);
            for (int i = 0; i < 3; i++)
            {
                stars[i] = UiKit.Picture("Star", root, UiKit.Star, UiKit.NoStar);
                names[i] = UiKit.Text("Name", root, titleFont, 14f, Color.white);
                names[i].text = StarNames[i];
                notes[i] = UiKit.Text("Note", root, text, 13f, UiKit.Soft);
            }
            linksText = UiKit.Text("Links", root, text, 15f, Color.white);
            prizeBack = UiKit.Box("Prize", root, UiKit.Card);
            prizeText = UiKit.Text("Prize Text", root, titleFont, 16f, Color.white);
            prizePicture = UiKit.Picture("Prize Picture", root, null, Color.white);
            allRuns = ui.AddButton("All runs", root, titleFont, 14f, "All runs", UiKit.CardOn, Color.white, ui.ShowMenu);
            next = ui.AddButton("Next", root, titleFont, 15f, "Play again", UiKit.Tap, UiKit.Night, () => game.Play(nextRun, nextSausage));
            root.gameObject.SetActive(false);
        }

        public void Layout(Rect a, bool wide, float w, float h)
        {
            UiKit.Put(back, 0f, 0f, w, h);
            float column = wide ? Mathf.Min(340f, (a.width - 60f) / 2f) : Mathf.Min(460f, a.width - 24f);
            float left = wide ? a.center.x - column - 12f : a.center.x - column / 2f;
            float y = a.yMin + Mathf.Max(8f, (a.height - (wide ? 320f : 470f)) / 2f);
            float bottom = y + (wide ? 262f : 410f);

            UiKit.Put(title, left, y, column, 40f);
            UiKit.Put(time, left, y + 44f, column, 28f);
            float each = column / 3f;
            for (int i = 0; i < 3; i++)
            {
                float x = left + i * each, up = i == 1 ? 8f : 0f;
                UiKit.Put(stars[i], x + each / 2f - 38f, y + 88f - up, 76f, 76f);
                UiKit.Put(names[i], x, y + 168f - up, each, 20f);
                UiKit.Put(notes[i], x, y + 188f - up, each, 18f);
            }
            UiKit.Put(linksText, left, y + 216f, column, 22f);

            float prizeLeft = wide ? a.center.x + 12f : left, prizeTop = wide ? y + 60f : y + 252f;
            UiKit.Put(prizeBack, prizeLeft, prizeTop, column, 132f);
            UiKit.Put(prizeText, prizeLeft + 10f, prizeTop + 12f, column - 20f, 48f);
            UiKit.Put(prizePicture, prizeLeft + 20f, prizeTop + 66f, column - 40f, 50f);

            float whole = wide ? column * 2f + 24f : column;
            allRuns.Put(left, bottom, whole * 0.38f - 4f, 54f);
            next.Put(left + whole * 0.38f + 4f, bottom, whole * 0.62f - 4f, 54f);
        }

        public void Open(StarSave.Result r)
        {
            shown = r;
            openedAt = Time.unscaledTime;
            root.gameObject.SetActive(true);
            var c = game.Course;
            float goal = game.TargetSeconds, late = c.RunTime - goal;

            title.text = r.earned == Stars.All ? "Perfect!" : "In the bun!";
            time.text = c.RunTime.ToString("0.0") + " s" + (r.record && r.before != Stars.None ? ", your best" : "");
            notes[0].text = "Reached";
            notes[1].text = c.SauceTaken ? "Got it" : "Missed";
            notes[2].text = late < 0f ? "Under " + goal.ToString("0.#") + " s" : Mathf.Max(0.1f, late).ToString("0.0") + " s over";
            for (int i = 0; i < 3; i++) stars[i].color = GameUi.StarColor((Stars)(1 << i), r.earned, r.before);
            linksText.text = game.Sausage.IsChain ? c.links.Count + " of " + game.Sausage.chainLinks + " links left" : "";

            var prize = r.unlocked != null ? r.unlocked : game.Save.NextLocked();
            UiKit.Show(prizeBack, prize != null);
            UiKit.Show(prizeText, prize != null);
            UiKit.Show(prizePicture, prize != null);
            if (prize != null)
            {
                bool isNew = r.unlocked != null;
                int more = prize.starsNeeded - r.totalAfter;
                prizePicture.sprite = prize.menuPicture;
                prizePicture.color = isNew ? Color.white : new Color(0f, 0f, 0f, 0.5f);
                prizeBack.color = isNew ? new Color32(0x5A, 0x2F, 0x86, 255) : (Color32)UiKit.Card;
                prizeText.color = isNew ? UiKit.Tap : Color.white;
                prizeText.text = isNew ? "New sausage: " + prize.displayName + "!"
                    : more + (more == 1 ? " more star for " : " more stars for ") + prize.displayName;
            }

            ChooseNext(r);
            Draw(openedAt);
        }

        // The big button: try the new sausage, go to a run with a missing star, or play again.
        void ChooseNext(StarSave.Result r)
        {
            nextRun = game.RunIndex;
            nextSausage = game.SausageIndex;
            next.label.text = "Play again";
            if (r.unlocked != null)
            {
                nextSausage = System.Array.IndexOf(game.Sausages, r.unlocked);
                next.label.text = "Try " + r.unlocked.displayName;
                return;
            }
            if (game.Save.Of(game.RunIndex) != Stars.All) return;
            for (int i = 0; i < game.Runs.Length; i++)
            {
                if (game.Save.Of(i) == Stars.All) continue;
                nextRun = i;
                next.label.text = "Play run " + (i + 1);
                return;
            }
        }

        public void Close() => root.gameObject.SetActive(false);

        /// <summary>The stars of this try pop in, one after the other. Then the prize.</summary>
        public void Draw(float now)
        {
            if (!IsOpen) return;
            float t = now - openedAt;
            int n = 0;
            for (int i = 0; i < 3; i++)
            {
                bool earned = (shown.earned & (Stars)(1 << i)) != 0;
                SetScale(stars[i], earned ? UiKit.Pop((t - 0.18f - 0.3f * n) / 0.48f) : 1f);
                if (earned) n++;
            }
            SetScale(prizePicture, shown.unlocked != null ? UiKit.Pop((t - 0.4f - 0.3f * n) / 0.6f) : 1f);
        }

        static void SetScale(Component piece, float s)
        {
            if (piece.transform.localScale.x != s) piece.transform.localScale = new Vector3(s, s, 1f);
        }

        public bool Press(Vector2 at, float now)
        {
            // Fast taps from the end of the run must not press a button.
            if (now - openedAt < 0.5f) return true;
            if (!allRuns.Press(at, now)) next.Press(at, now);
            return true;
        }
    }
}
