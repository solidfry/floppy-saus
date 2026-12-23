using UnityEngine;

namespace FloppySausage.V2Tests
{
    /// <summary>
    /// Shared setup for the v2 test scenes. The scene only holds one GameObject with a test
    /// component on it. The component builds the level, the camera and the sausage at runtime.
    /// </summary>
    public abstract class V2TestBase : MonoBehaviour
    {
        const string SausagePrefabPath = "Assets/Prefabs/Sausage.prefab";

        [Tooltip("The existing sausage prefab (Assets/Prefabs/Sausage.prefab). It is used as is.")]
        [SerializeField] protected GameObject sausagePrefab;

        protected SausageController sausage;
        protected Camera cam;
        protected Transform levelRoot;

        protected string message = "";
        protected float messageUntil;

        protected virtual void Awake()
        {
#if UNITY_EDITOR
            if (sausagePrefab == null)
            {
                sausagePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(SausagePrefabPath);
                if (sausagePrefab != null)
                    Debug.LogWarning("[V2Tests] Sausage prefab was not set, so it was loaded from " + SausagePrefabPath);
            }
#endif
            if (sausagePrefab == null)
                Debug.LogError("[V2Tests] Set the Sausage prefab on " + name + ".");

            Greybox.Init(sausagePrefab);
            sausage = new SausageController(sausagePrefab);

            levelRoot = new GameObject("Level (built at runtime)").transform;
            cam = MakeCamera();
        }

        protected Camera MakeCamera()
        {
            var existing = Camera.main;
            if (existing != null)
            {
                existing.orthographic = true;
                return existing;
            }

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var c = go.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 5f;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Greybox.Hex("#2B2838");
            c.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
            return c;
        }

        protected void ShowMessage(string text, float seconds = 1.5f)
        {
            message = text;
            messageUntil = Time.time + seconds;
        }

        // ---- Simple on-screen text (IMGUI, so no TextMesh Pro setup is needed) ----

        GUIStyle hudStyle;
        GUIStyle bigStyle;

        protected abstract string HudText();

        /// <summary>Real pixels for one unit of the on-screen text layout.</summary>
        protected virtual float GuiScale => Screen.height / 720f;

        /// <summary>Left, top and width of the text box, in layout units. w is the screen width.</summary>
        protected virtual Rect HudBox(float w) => new Rect(10f, 10f, 430f, 0f);

        /// <summary>Top of the big message, in layout units.</summary>
        protected virtual float MessageTop => 90f;

        /// <summary>Real pixels for one unit of the labels on course parts.</summary>
        protected virtual float LabelScale => 1f;

        protected virtual void OnGUI()
        {
            if (hudStyle == null)
            {
                hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
                hudStyle.normal.textColor = Color.white;
                bigStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 40, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
                };
                bigStyle.normal.textColor = Greybox.Hex("#FFE08A");
            }

            float scale = GuiScale;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;

            string text = HudText();
            var box = HudBox(w);
            float h = hudStyle.CalcHeight(new GUIContent(text), box.width - 20f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(box.x, box.y, box.width, h + 14f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 10f, box.y + 6f, box.width - 20f, h + 4f), text, hudStyle);

            if (!string.IsNullOrEmpty(message) && Time.time < messageUntil)
                GUI.Label(new Rect(0, MessageTop, w, 80), message, bigStyle);

            GUI.matrix = old;
        }

        protected void LabelAtWorld(Vector2 world, string text)
        {
            LabelAtWorld(world, text, Color.clear);
        }

        protected void LabelAtWorld(Vector2 world, string text, Color background)
        {
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0f) return;
            float k = LabelScale;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(14f * k), fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.black;
            // GUI y goes down. The caller's GUI.matrix is identity here.
            float y = Screen.height - sp.y;
            if (background.a > 0f)
            {
                float half = style.CalcSize(new GUIContent(text)).x * 0.5f + 4f * k;
                GUI.color = background;
                GUI.DrawTexture(new Rect(sp.x - half, y - 10f * k, half * 2f, 20f * k), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(sp.x - 60f * k, y - 12f * k, 120f * k, 24f * k), text, style);
        }
    }
}
