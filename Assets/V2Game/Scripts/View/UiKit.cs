using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FloppySausage.V2Game
{
    /// <summary>
    /// Makes simple UI pieces in code. All places are in canvas units from the left top corner of the screen,
    /// so there are no layout groups and no anchors to look after.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Night = Paint.Night;
        public static readonly Color Card = new Color32(0x32, 0x2D, 0x50, 255);
        public static readonly Color CardOn = new Color32(0x4A, 0x44, 0x70, 255);
        public static readonly Color Tap = Paint.Tap;
        public static readonly Color Soft = new Color32(0xCF, 0xC8, 0xE6, 255);
        public static readonly Color Gold = new Color32(0xFF, 0xC9, 0x3C, 255);
        public static readonly Color OldGold = new Color32(0xA0, 0x7A, 0x35, 255);
        public static readonly Color NoStar = new Color32(0x6E, 0x66, 0xA0, 255);

        static Sprite round, star, padlock;

        /// <summary>A white box with round corners. It stretches without changing the corners.</summary>
        public static Sprite Round => round != null ? round : round = MakeSprite("Round", 48, (x, y) =>
        {
            const float r = 0.4f;
            float dx = Mathf.Max(0f, Mathf.Abs(x) - (1f - r)), dy = Mathf.Max(0f, Mathf.Abs(y) - (1f - r));
            return r - Mathf.Sqrt(dx * dx + dy * dy);
        }, 20f);

        public static Sprite Star => star != null ? star : star = MakeSprite("Star", 96, (x, y) =>
        {
            // The distance to the edge of a star with five points, for the slice that this place is in.
            const float outer = 0.98f, inner = 0.5f, slice = Mathf.PI / 5f;
            y += 0.06f;
            float a = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(x, y) + slice, slice * 2f) - slice), d = Mathf.Sqrt(x * x + y * y);
            var p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * d;
            var tip = new Vector2(0f, outer);
            var edge = new Vector2(Mathf.Sin(slice), Mathf.Cos(slice)) * inner - tip;
            var normal = new Vector2(-edge.y, edge.x).normalized;
            return -Vector2.Dot(p - tip, normal);
        });

        public static Sprite Padlock => padlock != null ? padlock : padlock = MakeSprite("Lock", 64, (x, y) =>
        {
            float body = Mathf.Min(0.72f - Mathf.Abs(x), 0.5f - Mathf.Abs(y + 0.45f));
            float away = Mathf.Sqrt(x * x + Mathf.Max(0f, y - 0.35f) * Mathf.Max(0f, y - 0.35f));
            float ring = y > 0f ? 0.13f - Mathf.Abs(away - 0.42f) : -1f;
            return Mathf.Max(body, ring);
        });

        // inside gives how far a place is inside the shape. x and y go from -1 to 1.
        static Sprite MakeSprite(string name, int size, Func<float, float, float> inside, float border = 0f)
        {
            var pixels = new Color32[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = inside((x + 0.5f - half) / half, (y + 0.5f - half) / half) * half;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(d + 0.5f)));
                }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(pixels);
            t.Apply();
            var s = Sprite.Create(t, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            s.name = name;
            return s;
        }

        // ---------------------------------------------------------------- pieces

        /// <summary>An object that holds other pieces. It covers the screen, so places in it are places on the screen.</summary>
        public static RectTransform Group(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = Vector2.zero;
            return r;
        }

        static RectTransform Piece(string name, Transform parent)
        {
            var r = Group(name, parent);
            r.pivot = new Vector2(0.5f, 0.5f);      // so that a piece grows from its middle
            return r;
        }

        /// <summary>Puts a piece at a place: left, top, width and height.</summary>
        public static void Put(Component piece, float x, float y, float w, float h)
        {
            var r = (RectTransform)piece.transform;
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
        }

        public static Image Box(string name, Transform parent, Color color, bool rounded = true)
        {
            var i = Piece(name, parent).gameObject.AddComponent<Image>();
            i.raycastTarget = false;
            i.color = color;
            if (!rounded) return i;
            i.sprite = Round;
            i.type = Image.Type.Sliced;
            i.pixelsPerUnitMultiplier = 1.6f;
            return i;
        }

        public static Image Picture(string name, Transform parent, Sprite sprite, Color color)
        {
            var i = Piece(name, parent).gameObject.AddComponent<Image>();
            i.raycastTarget = false;
            i.color = color;
            i.sprite = sprite;
            i.preserveAspect = true;
            return i;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Piece(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.raycastTarget = false;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Changes a text only if it is new, because each change makes the text mesh again.</summary>
        public static void Say(TextMeshProUGUI t, string text)
        {
            if (t.text != text) t.text = text;
        }

        public static void Show(Component piece, bool on)
        {
            if (piece.gameObject.activeSelf != on) piece.gameObject.SetActive(on);
        }

        /// <summary>A pop: small, too big, then normal. t goes from 0 to 1.</summary>
        public static float Pop(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t < 0.5f ? Mathf.Lerp(0f, 1.35f, t / 0.5f) : t < 0.8f ? Mathf.Lerp(1.35f, 0.92f, (t - 0.5f) / 0.3f) : Mathf.Lerp(0.92f, 1f, (t - 0.8f) / 0.2f);
        }
    }

    /// <summary>A button: a round box with text. GameUi checks the taps, so no EventSystem is needed.</summary>
    public sealed class UiButton
    {
        public readonly RectTransform root;
        public readonly Image back;
        public readonly TextMeshProUGUI label;
        public Action onTap;
        Rect rect;
        Color color;
        float flashUntil;

        public UiButton(string name, Transform parent, TMP_FontAsset font, float size, string text, Color color, Color textColor)
        {
            root = UiKit.Group(name, parent);
            back = UiKit.Box("Back", root, color);
            label = UiKit.Text("Label", root, font, size, textColor);
            label.enableWordWrapping = false;
            label.text = text;
            this.color = color;
        }

        public void SetColor(Color c)
        {
            color = c;
            back.color = c;
        }

        public void Put(float x, float y, float w, float h)
        {
            rect = new Rect(x, y, w, h);
            UiKit.Put(back, x, y, w, h);
            UiKit.Put(label, x, y, w, h);
        }

        public Rect Rect => rect;
        public bool IsShown => root.gameObject.activeInHierarchy;

        public bool Press(Vector2 at, float now)
        {
            if (!IsShown || !rect.Contains(at)) return false;
            flashUntil = now + 0.12f;
            back.color = Color.Lerp(color, Color.white, 0.4f);
            onTap?.Invoke();
            return true;
        }

        public void Update(float now)
        {
            if (flashUntil <= 0f || now < flashUntil) return;
            flashUntil = 0f;
            back.color = color;
        }
    }
}
