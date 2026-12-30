using System.Linq;
using BaggageRush.Core;
using BaggageRush.DebugTools;
using BaggageRush.Platform;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BaggageRush.EditorTools
{
    /// <summary>
    /// Настройка проекта и создание сцен из кода — без ручных кликов в инспекторе.
    /// Основная сцена не содержит временную диагностическую панель.
    /// </summary>
    public static class ProjectSetup
    {
        const string Menu = "YAGAMES/";
        const string MainScenePath = "Assets/_Game/Scenes/Main.unity";
        const string DebugScenePath = "Assets/_Game/Scenes/DebugServices.unity";
        const string UiFontPath = "Assets/_Game/Fonts/Rubik-Bold.ttf";

        static readonly string[] PlatformDefines = { "YANDEX_GAMES", "RUSTORE", "GOOGLE_PLAY" };

        [MenuItem(Menu + "1. Настроить проект под WebGL", priority = 1)]
        public static void ApplyWebGLSettings()
        {
            PlayerSettings.companyName = "YAGAMES";
            PlayerSettings.productName = "Baggage Rush";
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;

            SetPlatformDefine(NamedBuildTarget.WebGL, "YANDEX_GAMES");
            AssetDatabase.SaveAssets();
            Debug.Log("YAGAMES: настройки WebGL применены (Brotli, стриппинг, 540×960, YANDEX_GAMES).");
        }

        [MenuItem(Menu + "2. Собрать основную сцену Main", priority = 2)]
        public static void BuildMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureSceneFolder();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            // Арт рисуется под 1080×1920 при 100 px на юнит: по высоте 19.2 юнита.
            camera.orthographicSize = 9.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0xdd, 0xe5, 0xee, 0xff);
            cameraGo.AddComponent<AudioListener>();

            new GameObject("GameBootstrap").AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            Debug.Log("YAGAMES: основная сцена создана и добавлена в список сцен сборки.");
        }

        [MenuItem(Menu + "3. Создать диагностическую сцену сервисов", priority = 3)]
        public static void BuildDebugScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureSceneFolder();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            var panelObject = new GameObject("DebugPanel");
            var panel = panelObject.AddComponent<DebugPanel>();
            var serialized = new SerializedObject(panel);
            var fontProperty = serialized.FindProperty("font");
            if (fontProperty != null)
            {
                fontProperty.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.SaveScene(scene, DebugScenePath);
            Debug.Log("YAGAMES: диагностическая сцена создана. Она намеренно не добавлена в список сцен сборки.");
        }

        [MenuItem(Menu + "Платформа/Яндекс Игры (WebGL)", priority = 20)]
        public static void UseYandexGames() => SetPlatformDefine(NamedBuildTarget.WebGL, "YANDEX_GAMES");

        [MenuItem(Menu + "Сбросить локальное сохранение", priority = 40)]
        public static void DeleteLocalSave()
        {
            PlayerPrefs.DeleteKey(PlatformFactory.SaveKey);
            PlayerPrefs.Save();
            Debug.Log("YAGAMES: локальное сохранение удалено.");
        }

        static void EnsureSceneFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes"))
                AssetDatabase.CreateFolder("Assets/_Game", "Scenes");
        }

        static void SetPlatformDefine(NamedBuildTarget target, string define)
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(target)
                .Split(';')
                .Where(d => d.Length > 0 && !PlatformDefines.Contains(d))
                .Append(define);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
        }
    }
}
