using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FloppySausage.V2Tests.EditorTools
{
    /// <summary>
    /// Backup tool. If a test scene does not open or the test object loses its prefab link,
    /// use Tools > Floppy Sausage > Rebuild V2 Test Scenes. It makes the scenes again.
    /// </summary>
    public static class V2TestSceneBuilder
    {
        const string SausagePath = "Assets/Prefabs/Sausage.prefab";
        const string PinballPath = "Assets/V2Tests/Scenes/V2_PinballSlideTest.unity";
        const string PuzzlePath = "Assets/V2Tests/Scenes/V2_SwitchPuzzleTest.unity";
        const string CoursePath = "Assets/V2Tests/Scenes/V2_CourseRun.unity";

        [MenuItem("Tools/Floppy Sausage/Rebuild V2 Test Scenes")]
        public static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("Rebuild V2 test scenes",
                    "This replaces:\n" + PinballPath + "\n" + PuzzlePath + "\n" + CoursePath, "Rebuild", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SausagePath);
            if (prefab == null)
            {
                Debug.LogError("[V2Tests] Could not find " + SausagePath);
                return;
            }

            Make<PinballSlideTest>(PinballPath, "PinballSlideTest", prefab);
            Make<SwitchPuzzleTest>(PuzzlePath, "SwitchPuzzleTest", prefab);
            Make<CourseRun>(CoursePath, "CourseRun", prefab);
            AssetDatabase.Refresh();
            Debug.Log("[V2Tests] Rebuilt the v2 test scenes.");
        }

        static void Make<T>(string path, string objectName, GameObject prefab) where T : V2TestBase
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject(objectName);
            var comp = go.AddComponent<T>();
            var so = new SerializedObject(comp);
            so.FindProperty("sausagePrefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
