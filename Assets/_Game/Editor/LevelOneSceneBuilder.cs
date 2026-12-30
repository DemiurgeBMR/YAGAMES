#if UNITY_EDITOR
using BaggageRush.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BaggageRush.EditorTools
{
    public static class LevelOneSceneBuilder
    {
        const string SceneFolder = "Assets/_Game/Scenes";
        const string ScenePath = SceneFolder + "/Level01.unity";
        const string FontPath = "Assets/_Game/Fonts/Rubik-Medium.ttf";

        [MenuItem("YAGAMES/4. Создать сцену тестового уровня 1", priority = 4)]
        public static void BuildLevelOneScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/_Game", "Scenes");

            LevelDefinition definition = LevelOneDefinition.Create();
            if (!definition.IsValid)
            {
                EditorUtility.DisplayDialog("Ошибка конфигурации",
                    string.Join("\n", definition.ValidationErrors), "Закрыть");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x0F, 0x18, 0x29, 0xFF);

            GameObject levelObject = new GameObject("Level 01 - Baggage Rush");
            LevelOnePrototypeController controller = levelObject.AddComponent<LevelOnePrototypeController>();
            SerializedObject serialized = new SerializedObject(controller);
            SerializedProperty fontProperty = serialized.FindProperty("font");
            if (fontProperty != null)
            {
                fontProperty.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            bool exists = false;
            for (int i = 0; i < current.Length; i++)
                if (current[i].path == ScenePath) exists = true;

            if (!exists)
            {
                var updated = new EditorBuildSettingsScene[current.Length + 1];
                for (int i = 0; i < current.Length; i++) updated[i] = current[i];
                updated[current.Length] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = updated;
            }

            EditorUtility.DisplayDialog("Багаж-мастер",
                "Сцена первого уровня создана.\nОткрой Level01.unity и нажми Play.\n"
                + "Это временный прототип на IMGUI, без финальной графики.",
                "Понятно");
        }
    }
}
#endif