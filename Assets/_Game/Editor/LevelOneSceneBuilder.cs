#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BaggageRush.EditorTools
{
    public static class LevelOneSceneBuilder
    {
        private const string SceneFolder = "Assets/_Game/Scenes";
        private const string ScenePath = SceneFolder + "/Level01.unity";

        [MenuItem("YAGAMES/Создать сцену первого уровня")]
        public static void BuildLevelOneScene()
        {
            if (!Directory.Exists(SceneFolder))
                Directory.CreateDirectory(SceneFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 9.6f;
            camera.backgroundColor = new Color(0.08f, 0.10f, 0.15f);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            GameObject gameObject = new GameObject("Level 01 - Baggage Rush");
            gameObject.AddComponent<BaggageRush.Gameplay.LevelOnePrototypeController>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog(
                "Багаж-мастер",
                "Сцена первого уровня создана. Нажми Play, чтобы запустить прототип.",
                "Понятно");
        }
    }
}
#endif
