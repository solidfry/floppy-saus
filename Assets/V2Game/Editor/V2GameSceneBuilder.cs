using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FloppySausage.V2Game.EditorTools
{
    /// <summary>
    /// A backup. If V2_Runs does not open, or the Course Game object lost a link to an asset,
    /// use Tools > Floppy Sausage > Rebuild V2 Runs Scene. It makes the scene again from the assets.
    /// </summary>
    public static class V2GameSceneBuilder
    {
        const string Folder = "Assets/V2Game/";
        const string ScenePath = Folder + "Scenes/V2_Runs.unity";

        [MenuItem("Tools/Floppy Sausage/Rebuild V2 Runs Scene")]
        public static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("Rebuild V2 runs scene", "This replaces " + ScenePath, "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new SerializedObject(new GameObject("Course Game").AddComponent<CourseGame>());
            Set<CourseTuning>(game, "tuning", Folder + "Data/CourseTuning.asset");
            SetList<RunInfo>(game, "runs", Folder + "Data/Run1Pinball.asset", Folder + "Data/Run2Catapult.asset", Folder + "Data/Run3Fast.asset");
            SetList<SausageType>(game, "sausages", Folder + "Data/SausageFloppy.asset", Folder + "Data/SausageCooked.asset",
                Folder + "Data/SausageCocktail.asset");
            Set<Sprite>(game, "bunBack", Folder + "Art/bun-back.png");
            Set<Sprite>(game, "bunFront", Folder + "Art/bun-front.png");
            game.FindProperty("spriteMaterial").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            Set<TMP_FontAsset>(game, "titleFont", "Assets/UI/Fonts/CHANGO/CHANGO-REGULAR SDF.asset");
            Set<TMP_FontAsset>(game, "textFont", "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var splats = new string[6];
            for (int i = 0; i < splats.Length; i++) splats[i] = "Assets/Audio/MeatSplat/meat-splat-" + (i + 1) + ".wav";
            SetList<AudioClip>(game, "splats", splats);
            game.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[V2Game] Made " + ScenePath + " again.");
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogError("[V2Game] Could not find " + path);
            return asset;
        }

        static void Set<T>(SerializedObject o, string field, string path) where T : Object =>
            o.FindProperty(field).objectReferenceValue = Load<T>(path);

        static void SetList<T>(SerializedObject o, string field, params string[] paths) where T : Object
        {
            var list = o.FindProperty(field);
            list.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Load<T>(paths[i]);
        }
    }
}
