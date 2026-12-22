using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Makes simple placeholder shapes (boxes, circles) with sprites and colliders at runtime.
    /// No art assets are needed.
    /// </summary>
    public static class Greybox
    {
        public const int BackgroundOrder = -20;
        public const int ShapeOrder = -5;

        static Sprite square;
        static Sprite circle;
        static Material spriteMaterial;
        static PhysicsMaterial2D slippery;

        /// <summary>Low friction, no bounce. Use it on ramps and slides.</summary>
        public static PhysicsMaterial2D Slippery
        {
            get
            {
                if (slippery == null)
                    slippery = new PhysicsMaterial2D("V2 Slippery") { friction = 0.05f, bounciness = 0f };
                return slippery;
            }
        }

        /// <summary>
        /// Uses the same sprite material as the sausage prefab, so the shapes render
        /// the same way the old obstacles do in this URP 2D project.
        /// </summary>
        public static void Init(GameObject sausagePrefab)
        {
            spriteMaterial = null;
            if (sausagePrefab != null)
            {
                var sr = sausagePrefab.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) spriteMaterial = sr.sharedMaterial;
            }

            if (spriteMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null) spriteMaterial = new Material(shader);
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
                    {
                        name = "V2 Square", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                    };
                    var px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(px);
                    tex.Apply();
                    // 4 px at 4 px per unit = 1 world unit.
                    square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                    square.name = "V2 Square";
                }
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    const int size = 64;
                    var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    {
                        name = "V2 Circle", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                    };
                    var px = new Color32[size * size];
                    float r = size * 0.5f;
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                        px[y * size + x] = new Color32(255, 255, 255, a);
                    }
                    tex.SetPixels32(px);
                    tex.Apply();
                    // 64 px at 64 px per unit = 1 world unit across.
                    circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
                    circle.name = "V2 Circle";
                }
                return circle;
            }
        }

        static SpriteRenderer AddSprite(GameObject go, Sprite sprite, Color color, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            return sr;
        }

        /// <summary>A box shape. Size is in world units. Angle is in degrees.</summary>
        public static GameObject Box(string name, Transform parent, Vector2 center, Vector2 size, float angle,
            Color color, bool collider = true, bool trigger = false, PhysicsMaterial2D material = null,
            int order = ShapeOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            AddSprite(go, Square, color, order);
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = Vector2.one;
                bc.isTrigger = trigger;
                if (material != null) bc.sharedMaterial = material;
            }
            return go;
        }

        /// <summary>A solid bar from point a to point b.</summary>
        public static GameObject Segment(string name, Transform parent, Vector2 a, Vector2 b, float thickness,
            Color color, PhysicsMaterial2D material = null)
        {
            Vector2 d = b - a;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            return Box(name, parent, (a + b) * 0.5f, new Vector2(d.magnitude, thickness), angle, color,
                true, false, material);
        }

        /// <summary>A circle shape. Diameter is in world units.</summary>
        public static GameObject Disc(string name, Transform parent, Vector2 center, float diameter, Color color,
            bool collider = true, bool trigger = false, int order = ShapeOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = new Vector3(diameter, diameter, 1f);
            AddSprite(go, Circle, color, order);
            if (collider)
            {
                var cc = go.AddComponent<CircleCollider2D>();
                cc.radius = 0.5f;
                cc.isTrigger = trigger;
            }
            return go;
        }

        /// <summary>A trigger box with a TriggerZone on it. It can be shown or hidden.</summary>
        public static TriggerZone Zone(string name, Transform parent, Vector2 center, Vector2 size, Color color,
            bool visible = true)
        {
            var go = Box(name, parent, center, size, 0f, color, true, true, null, ShapeOrder - 1);
            if (!visible) go.GetComponent<SpriteRenderer>().enabled = false;
            return go.AddComponent<TriggerZone>();
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }
    }
}
