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

            float scale = Screen.height / 720f;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;

            string text = HudText();
            float h = hudStyle.CalcHeight(new GUIContent(text), 410f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(10, 10, 430, h + 14f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(20, 16, 410, h + 4f), text, hudStyle);

            if (!string.IsNullOrEmpty(message) && Time.time < messageUntil)
                GUI.Label(new Rect(0, 90, w, 80), message, bigStyle);

            GUI.matrix = old;
        }

        protected void LabelAtWorld(Vector2 world, string text)
        {
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0f) return;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.black;
            // GUI y goes down. The caller's GUI.matrix is identity here.
            GUI.Label(new Rect(sp.x - 60, Screen.height - sp.y - 12, 120, 24), text, style);
        }
    }
}
