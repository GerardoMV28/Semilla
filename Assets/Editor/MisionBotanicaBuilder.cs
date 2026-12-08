using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MisionBotanica.Core;
using MisionBotanica.UI;
using MisionBotanica.Level1;
using MisionBotanica.Level2;
using MisionBotanica.Level3;

namespace MisionBotanica.Editor
{
    [InitializeOnLoad]
    public static class MisionBotanicaBuilder
    {
        private const string ScenesFolder = "Assets/Scenes";

        static MisionBotanicaBuilder()
        {
            EditorApplication.delayCall += AutoSetupIfNeeded;
        }

        private static void AutoSetupIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string splashPath = Path.Combine(ScenesFolder, SceneNames.Splash + ".unity");
            if (!File.Exists(splashPath))
            {
                BuildAllScenesInternal(showDialog: false);
            }
        }

        [MenuItem("Misión Botánica/Construir Todas las Escenas")]
        public static void BuildAllScenesMenu()
        {
            BuildAllScenesInternal(showDialog: true);
        }

        [MenuItem("Misión Botánica/Resetear Progreso Guardado (PlayerPrefs)")]
        public static void ClearSavedProgress()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[Misión Botánica] Progreso guardado (PlayerPrefs) reiniciado.");
        }

        private static void BuildAllScenesInternal(bool showDialog)
        {
            if (!Directory.Exists(ScenesFolder))
            {
                Directory.CreateDirectory(ScenesFolder);
            }

            ConfigureSpriteImporters();
            ConfigureProjectAndWebGLSettings();

            string s0 = CreateSceneWithController<SplashController>(SceneNames.Splash, "SplashManager");
            string s1 = CreateSceneWithController<MainMenuController>(SceneNames.MainMenu, "MainMenuManager");
            string s2 = CreateSceneWithController<Level1Manager>(SceneNames.Level1, "Level1Manager");
            string s3 = CreateSceneWithController<Level2Manager>(SceneNames.Level2, "Level2Manager");
            string s4 = CreateSceneWithController<Level3Manager>(SceneNames.Level3, "Level3Manager");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(s0, true),
                new EditorBuildSettingsScene(s1, true),
                new EditorBuildSettingsScene(s2, true),
                new EditorBuildSettingsScene(s3, true),
                new EditorBuildSettingsScene(s4, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(s0, OpenSceneMode.Single);

            Debug.Log("[Misión Botánica] ¡5 escenas creadas y registradas en Build Settings! Presiona Play para iniciar desde 00_Splash.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Misión Botánica",
                    "Se construyeron las 5 escenas (Splash, Menú y Niveles 1, 2 y 3) y se configuró Build Settings + WebGL.\n\nYa puedes presionar Play ▶.",
                    "¡Genial!"
                );
            }
        }

        private static string CreateSceneWithController<T>(string sceneName, string managerObjectName) where T : Component
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.20f, 0.24f, 0.27f, 1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            var mgrGo = new GameObject(managerObjectName);
            mgrGo.AddComponent<T>();

            string path = ScenesFolder + "/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static void ConfigureSpriteImporters()
        {
            string spritesPath = "Assets/Resources/Sprites";
            if (!Directory.Exists(spritesPath)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { spritesPath });
            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (Math.Abs(importer.spritePixelsPerUnit - 100f) > 0.1f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                bool isTile = assetPath.Contains("tile_ground") || assetPath.Contains("dry_pit");
                if (isTile && importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureProjectAndWebGLSettings()
        {
            PlayerSettings.companyName = "GerardoMV28";
            PlayerSettings.productName = "Mision Botanica";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.WebGL.decompressionFallback = true;
        }
    }
}
