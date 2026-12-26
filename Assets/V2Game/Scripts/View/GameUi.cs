using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// The screen around the course: the bar with the time and the buttons, the labels on the yellow parts,
    /// and the two sheets (menu and result). The bar is on top on a tall screen and on the left on a wide one.
    /// </summary>
    public sealed class GameUi
    {
        const float BarHeight = 150f, SideWidth = 236f;

        readonly CourseGame game;
        readonly Canvas canvas, labelCanvas;
        readonly List<UiButton> buttons = new List<UiButton>(24);

        // The bar.
        readonly UnityEngine.UI.Image bar;
        readonly RectTransform hud;
        readonly TextMeshProUGUI time, target, misses, hint, message, messageShadow;
        readonly UnityEngine.UI.Image[] pips = new UnityEngine.UI.Image[3];
        readonly UiButton menuButton, backButton, restartButton;
        readonly UnityEngine.UI.Image menuPicture;

        readonly MenuSheet menu;
        readonly ResultSheet result;

        struct Label
        {
            public UnityEngine.UI.Image back;
            public TextMeshProUGUI text;
        }

        readonly Label[] labels = new Label[8];

        int width, height;
        Rect safe;
        float scale = 1f;
        int shownTenths = -1, shownMisses = -1, shownLinks = -1;
        float shownTarget = -1f;

        /// <summary>The part of the screen that shows the course, for Camera.rect.</summary>
        public Rect PlayArea { get; private set; } = new Rect(0f, 0f, 1f, 1f);

        public bool MenuIsOpen => menu.IsOpen;
        public bool SheetIsOpen => menu.IsOpen || result.IsOpen;

        public GameUi(CourseGame game, Transform parent)
        {
            this.game = game;
            labelCanvas = MakeCanvas("Labels", parent, 10);
            canvas = MakeCanvas("Screen", parent, 20);
            var title = game.TitleFont;
            var text = game.TextFont;

            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].back = UiKit.Box("Label", labelCanvas.transform, UiKit.Tap);
                labels[i].text = UiKit.Text("Text", labelCanvas.transform, title, 11f, UiKit.Night);
                labels[i].text.enableWordWrapping = false;
            }
            messageShadow = UiKit.Text("Message Shadow", labelCanvas.transform, title, 30f, UiKit.Night);
            message = UiKit.Text("Message", labelCanvas.transform, title, 30f, new Color32(0xFF, 0xE0, 0x8A, 255));

            hud = UiKit.Group("Bar", canvas.transform);
            bar = UiKit.Box("Back", hud, UiKit.Night, false);
            time = UiKit.Text("Time", hud, title, 20f, Color.white, TextAlignmentOptions.Left);
            target = UiKit.Text("Target", hud, text, 14f, UiKit.Soft, TextAlignmentOptions.Left);
            misses = UiKit.Text("Misses", hud, text, 14f, UiKit.Soft, TextAlignmentOptions.Left);
            hint = UiKit.Text("Hint", hud, text, 14f, Color.white, TextAlignmentOptions.TopLeft);
            time.enableWordWrapping = target.enableWordWrapping = misses.enableWordWrapping = false;
            for (int i = 0; i < 3; i++) pips[i] = UiKit.Picture("Star", hud, UiKit.Star, UiKit.NoStar);
            menuButton = AddButton("Menu", hud, title, 13f, "", UiKit.CardOn, Color.white, () => ShowMenu());
            menuPicture = UiKit.Picture("Sausage", menuButton.root, null, Color.white);
            backButton = AddButton("Checkpoint", hud, title, 13f, "Checkpoint", UiKit.CardOn, Color.white, game.BackToCheckpoint);
            restartButton = AddButton("Restart", hud, title, 13f, "Restart", UiKit.CardOn, Color.white, game.Restart);

            menu = new MenuSheet(this, game, canvas.transform);
            result = new ResultSheet(this, game, canvas.transform);
        }

        static Canvas MakeCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            return c;
        }

        public UiButton AddButton(string name, Transform parent, TMP_FontAsset font, float size, string text, Color color,
            Color textColor, System.Action onTap)
        {
            var b = new UiButton(name, parent, font, size, text, color, textColor) { onTap = onTap };
            buttons.Add(b);
            return b;
        }

        // ---------------------------------------------------------------- layout

        /// <summary>Puts all pieces in place, if the screen has a new size.</summary>
        public void Fit(int screenWidth, int screenHeight, Rect safeArea)
        {
            if (screenWidth == width && screenHeight == height && safeArea.center == safe.center && safeArea.size == safe.size) return;
            width = Mathf.Max(1, screenWidth);
            height = Mathf.Max(1, screenHeight);
            safe = safeArea;
            bool wide = width > height;
            scale = wide ? Mathf.Min(width / 760f, height / 400f) : Mathf.Min(width / 390f, height / 640f);
            canvas.scaleFactor = labelCanvas.scaleFactor = scale;

            // The screen without a camera notch, in canvas units from the left top.
            var area = Rect.MinMaxRect(safe.xMin / scale, (height - safe.yMax) / scale, safe.xMax / scale, (height - safe.yMin) / scale);
            float w = width / scale, h = height / scale;
            if (wide) LayoutSide(area, h);
            else LayoutTop(area, w);
            menu.Layout(area, wide, w, h);
            result.Layout(area, wide, w, h);
        }

        void LayoutTop(Rect a, float w)
        {
            float x = a.xMin + 12f, y = a.yMin + 8f, right = a.xMax - 12f, inside = right - x;
            float bottom = a.yMin + BarHeight;
            UiKit.Put(bar, 0f, 0f, w, bottom);
            UiKit.Put(time, x, y, 90f, 26f);
            UiKit.Put(target, x + 92f, y + 2f, 60f, 24f);
            UiKit.Put(misses, x, y + 25f, 150f, 18f);
            float menuWidth = Mathf.Min(120f, inside * 0.33f);
            for (int i = 0; i < 3; i++) UiKit.Put(pips[i], right - menuWidth - 92f + i * 28f, y + 8f, 26f, 26f);
            PutMenuButton(right - menuWidth, y, menuWidth);
            y += 50f;
            backButton.Put(x, y, inside / 2f - 4f, 40f);
            restartButton.Put(x + inside / 2f + 4f, y, inside / 2f - 4f, 40f);
            UiKit.Put(hint, x, y + 47f, inside, 38f);
            PlayArea = new Rect(0f, 0f, 1f, 1f - bottom * scale / height);
        }

        void LayoutSide(Rect a, float h)
        {
            float x = a.xMin + 12f, y = a.yMin + 12f, inside = SideWidth - 24f, right = a.xMin + SideWidth;
            UiKit.Put(bar, 0f, 0f, right, h);
            PutMenuButton(x, y, inside);
            y += 56f;
            UiKit.Put(time, x, y, 90f, 26f);
            UiKit.Put(target, x + 92f, y + 2f, 60f, 24f);
            UiKit.Put(misses, x, y + 27f, inside, 18f);
            y += 54f;
            for (int i = 0; i < 3; i++) UiKit.Put(pips[i], x + i * 34f, y, 30f, 30f);
            y += 42f;
            backButton.Put(x, y, inside, 40f);
            restartButton.Put(x, y + 48f, inside, 40f);
            UiKit.Put(hint, x, y + 102f, inside, 110f);
            float left = right * scale / width;
            PlayArea = new Rect(left, 0f, 1f - left, 1f);
        }

        void PutMenuButton(float x, float y, float w)
        {
            menuButton.Put(x, y, w, 44f);
            UiKit.Put(menuButton.label, x, y + 2f, w, 22f);
            UiKit.Put(menuPicture, x + 8f, y + 23f, w - 16f, 16f);
        }

        // ---------------------------------------------------------------- taps

        /// <summary>A tap at a place in screen pixels. True if a button or a sheet took it.</summary>
        public bool Press(Vector2 screen)
        {
            var at = new Vector2(screen.x / scale, (height - screen.y) / scale);
            float now = Time.unscaledTime;
            if (menu.IsOpen) return menu.Press(at, now);
            if (result.IsOpen) return result.Press(at, now);
            if (menuButton.Press(at, now) || backButton.Press(at, now) || restartButton.Press(at, now)) return true;
            var p = PlayArea;
            return screen.x < p.xMin * width || screen.y > p.yMax * height;      // a tap on the bar itself does nothing
        }

        public void EscapePressed()
        {
            if (menu.IsOpen)
            {
                if (game.IsPlaying) CloseSheet();
            }
            else if (!result.IsOpen) ShowMenu();
        }

        public void ShowMenu()
        {
            result.Close();
            menu.Open();
        }

        public void ShowResult(StarSave.Result r) => result.Open(r);

        public void CloseSheet()
        {
            menu.Close();
            result.Close();
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>extra = the part of a course step that has passed since the last one.</summary>
        public void Draw(CourseView view, Camera cam, float extra)
        {
            float now = Time.unscaledTime;
            foreach (var b in buttons) b.Update(now);
            result.Draw(now);
            UiKit.Show(hud, !SheetIsOpen);
            UiKit.Show(labelCanvas, !SheetIsOpen);
            if (SheetIsOpen) return;
            DrawBar();
            DrawMessage(extra);
            DrawLabels(view, cam, extra);
        }

        void DrawBar()
        {
            var c = game.Course;
            // The time changes 10 times a second. SetText with numbers makes no garbage.
            int tenths = Mathf.FloorToInt(c.RunTime * 10f);
            float goal = game.TargetSeconds;
            if (tenths != shownTenths)
            {
                shownTenths = tenths;
                time.SetText("{0:1} s", tenths / 10f);
                target.color = c.RunTime < goal ? UiKit.Soft : new Color32(0x8D, 0x86, 0xAB, 255);
                target.fontStyle = c.RunTime < goal ? FontStyles.Normal : FontStyles.Strikethrough;
            }
            if (goal != shownTarget)
            {
                shownTarget = goal;
                target.SetText("/ {0} s", goal);
            }
            int links = game.Sausage.IsChain ? c.links.Count : 0;
            if (c.Misses != shownMisses || links != shownLinks)
            {
                shownMisses = c.Misses;
                shownLinks = links;
                string m = c.Misses == 1 ? "{0} miss" : "{0} misses";
                if (links > 0) misses.SetText(m + (links == 1 ? ", {1} link" : ", {1} links"), c.Misses, links);
                else misses.SetText(m, c.Misses);
            }

            // Bright = from this try. Dull = from an earlier try.
            Stars now = game.StarsNow(), old = game.Save.Of(game.RunIndex);
            for (int i = 0; i < 3; i++) SetColor(pips[i], StarColor((Stars)(1 << i), now, old));

            UiKit.Say(menuButton.label, game.Run.displayName);
            if (menuPicture.sprite != game.Sausage.menuPicture) menuPicture.sprite = game.Sausage.menuPicture;
            UiKit.Say(hint, c.Sunk ? "" : c.Hint());
        }

        public static Color StarColor(Stars star, Stars now, Stars old) =>
            (now & star) != 0 ? UiKit.Gold : (old & star) != 0 ? UiKit.OldGold : UiKit.NoStar;

        static void SetColor(UnityEngine.UI.Image i, Color c)
        {
            if (i.color != c) i.color = c;
        }

        void DrawMessage(float extra)
        {
            var c = game.Course;
            bool on = c.Time + extra < c.MessageUntil && c.Message.Length > 0;
            UiKit.Show(message, on);
            UiKit.Show(messageShadow, on);
            if (!on) return;
            UiKit.Say(message, c.Message);
            UiKit.Say(messageShadow, c.Message);
            var p = PlayArea;
            float w = width / scale, h = height / scale, x = p.xMin * w, y = (1f - p.yMax) * h + p.height * h * 0.1f;
            UiKit.Put(message, x + 10f, y, p.width * w - 20f, 80f);
            UiKit.Put(messageShadow, x + 12f, y + 3f, p.width * w - 20f, 80f);
        }

        void DrawLabels(CourseView view, Camera cam, float extra)
        {
            int n = 0;
            var c = game.Course;
            float now = c.Time + extra;
            foreach (var p in c.parts)
            {
                if (n == labels.Length) break;
                if (p.label.Length == 0 || now < p.flashUntil || !view.IsLit(p)) continue;
                var at = p.LabelPos;
                if (Mathf.Abs(at.y - cam.transform.position.y) > cam.orthographicSize) continue;
                Vector2 screen = cam.WorldToScreenPoint(new Vector3(at.x, at.y, 0f));
                float w = 14f + p.label.Length * 10.5f, x = screen.x / scale - w / 2f, y = (height - screen.y) / scale - 11f;
                UiKit.Show(labels[n].back, true);
                UiKit.Show(labels[n].text, true);
                UiKit.Say(labels[n].text, p.label);
                UiKit.Put(labels[n].back, x, y, w, 22f);
                UiKit.Put(labels[n].text, x, y, w, 22f);
                n++;
            }
            for (; n < labels.Length; n++)
            {
                UiKit.Show(labels[n].back, false);
                UiKit.Show(labels[n].text, false);
            }
        }
    }
}
